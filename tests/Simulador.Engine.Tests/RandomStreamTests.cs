using Simulador.Engine.Randomness;
using Xunit;

namespace Simulador.Engine.Tests;

// Expected values come from an independent implementation of the published reference algorithms
// (SplitMix64, xoshiro256**, FNV-1a 64), not from this C# code. If one fails, the stream changed:
// every seeded result of the simulator would change with it.
public sealed class RandomStreamTests
{
    [Fact]
    public void SplitMix64_matches_reference_sequence_from_zero()
    {
        var state = 0UL;
        Assert.Equal(0xE220A8397B1DCDAFUL, SplitMix64.Next(ref state));
        Assert.Equal(0x6E789E6AA1B965F4UL, SplitMix64.Next(ref state));
        Assert.Equal(0x06C45D188009454FUL, SplitMix64.Next(ref state));
    }

    [Fact]
    public void Xoshiro256StarStar_matches_reference_sequence_from_known_state()
    {
        var stream = RandomStream.FromState(1, 2, 3, 4);
        Assert.Equal(0x0000000000002D00UL, stream.NextUInt64());
        Assert.Equal(0x0000000000000000UL, stream.NextUInt64());
        Assert.Equal(0x000000005A007080UL, stream.NextUInt64());
        Assert.Equal(0x10E0000000009D80UL, stream.NextUInt64());
        Assert.Equal(0x10E0B61CE1009D80UL, stream.NextUInt64());
    }

    [Fact]
    public void Seeded_stream_produces_fixed_values_and_doubles()
    {
        var raw = new RandomStream(42);
        Assert.Equal(0x15780B2E0C2EC716UL, raw.NextUInt64());
        Assert.Equal(0x6104D9866D113A7EUL, raw.NextUInt64());
        Assert.Equal(0xAE17533239E499A1UL, raw.NextUInt64());

        var doubles = new RandomStream(42);
        Assert.Equal(0.08386297105988216, doubles.NextDouble());
        Assert.Equal(0.3789802506626686, doubles.NextDouble());
        Assert.Equal(0.6800434110281394, doubles.NextDouble());
    }

    [Fact]
    public void Doubles_stay_in_half_open_unit_interval_and_repeat_for_same_seed()
    {
        var first = new RandomStream(7);
        var second = new RandomStream(7);
        for (var i = 0; i < 100_000; i++)
        {
            var value = first.NextDouble();
            Assert.InRange(value, 0d, Math.BitDecrement(1d));
            Assert.Equal(value, second.NextDouble());
        }
    }

    [Fact]
    public void Fnv1a_hash_of_ids_is_stable_and_utf8_based()
    {
        Assert.Equal(0xCBF29CE484222325UL, StreamSeed.HashId(""));
        Assert.Equal(0xEA15AD09E58B0909UL, StreamSeed.HashId("maquina"));
        Assert.Equal(0xC1B84C9E35FDCDC4UL, StreamSeed.HashId("máquina"));
    }

    [Fact]
    public void Derived_seeds_are_fixed_and_separate_ids_and_purposes()
    {
        Assert.Equal(0x6D0DFF2CDAB042A4UL, StreamSeed.Derive(42, "maquina", StreamPurpose.Routing));
        Assert.Equal(0x5E001C4F3353933BUL, StreamSeed.Derive(42, "maquina", StreamPurpose.Arrival));
        Assert.Equal(0x24CDDFB30601826DUL, StreamSeed.Derive(-1, "a", StreamPurpose.Routing));

        var seeds = new HashSet<ulong>();
        foreach (var master in new[] { 0, 1, 42 })
            foreach (var id in new[] { "a", "b", "maquina", "máquina" })
                foreach (var purpose in Enum.GetValues<StreamPurpose>())
                    Assert.True(seeds.Add(StreamSeed.Derive(master, id, purpose)));
    }
}
