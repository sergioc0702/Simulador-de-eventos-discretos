using System.Text;

namespace Simulador.Engine.Randomness;

/// <summary>What a stream is used for. Each purpose of a node draws from its own stream.</summary>
internal enum StreamPurpose
{
    Routing = 1,
    Arrival = 2,
    Service = 3,
    EntityType = 4,
    Failure = 5,
    Repair = 6,
    Setup = 7,
    Stay = 8,
    Attribute = 9,
    Expression = 10,
    QueueOrder = 11
}

/// <summary>
/// Derives independent stream seeds from the run's master seed, the node's Id and the purpose.
/// Using the Id instead of the declaration index means reordering or adding nodes leaves the
/// numbers of existing nodes unchanged. Renaming a node gives it a new stream.
/// </summary>
internal static class StreamSeed
{
    internal static ulong Derive(int masterSeed, string nodeId, StreamPurpose purpose)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        var master = SplitMix64.Mix(unchecked((ulong)(long)masterSeed));
        var node = SplitMix64.Mix(master ^ HashId(nodeId));
        return SplitMix64.Mix(node ^ (ulong)purpose);
    }

    /// <summary>FNV-1a 64 over UTF-8. Stable across processes, unlike string.GetHashCode.</summary>
    internal static ulong HashId(string id)
    {
        const ulong offset = 0xCBF29CE484222325UL;
        const ulong prime = 0x100000001B3UL;
        Span<byte> buffer = stackalloc byte[256];
        var bytes = Encoding.UTF8.GetByteCount(id) <= buffer.Length
            ? buffer[..Encoding.UTF8.GetBytes(id, buffer)]
            : Encoding.UTF8.GetBytes(id);
        var hash = offset;
        foreach (var value in bytes)
        {
            hash ^= value;
            hash *= prime;
        }
        return hash;
    }
}
