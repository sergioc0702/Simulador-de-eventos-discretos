using System.Numerics;

namespace Simulador.Engine.Randomness;

/// <summary>
/// xoshiro256** generator (Blackman &amp; Vigna), seeded through SplitMix64. Its sequence is defined
/// by this code, not by the .NET runtime, so a seed reproduces the same numbers on any version.
/// Mutable struct: store it in a field and call it through that field, never through a copy.
/// </summary>
internal struct RandomStream
{
    private ulong _s0, _s1, _s2, _s3;

    internal RandomStream(ulong seed)
    {
        // SplitMix64 never yields four zero words in a row, so the state is always valid.
        _s0 = SplitMix64.Next(ref seed);
        _s1 = SplitMix64.Next(ref seed);
        _s2 = SplitMix64.Next(ref seed);
        _s3 = SplitMix64.Next(ref seed);
    }

    /// <summary>Raw state constructor for reference-vector tests. The state must not be all zero.</summary>
    internal static RandomStream FromState(ulong s0, ulong s1, ulong s2, ulong s3)
    {
        if ((s0 | s1 | s2 | s3) == 0) throw new ArgumentException("xoshiro256** state cannot be all zero.");
        return new RandomStream { _s0 = s0, _s1 = s1, _s2 = s2, _s3 = s3 };
    }

    internal ulong NextUInt64()
    {
        var result = BitOperations.RotateLeft(_s1 * 5, 7) * 9;
        var t = _s1 << 17;
        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;
        _s2 ^= t;
        _s3 = BitOperations.RotateLeft(_s3, 45);
        return result;
    }

    /// <summary>Uniform double in [0, 1) from the 53 high bits: every value is exactly representable.</summary>
    internal double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));
}

internal static class SplitMix64
{
    private const ulong Golden = 0x9E3779B97F4A7C15UL;

    internal static ulong Next(ref ulong state)
    {
        state += Golden;
        return Finalize(state);
    }

    /// <summary>Stateless mix of one value: the SplitMix64 step applied to <paramref name="value"/>.</summary>
    internal static ulong Mix(ulong value) => Finalize(value + Golden);

    private static ulong Finalize(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
