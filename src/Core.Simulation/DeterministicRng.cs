namespace ShenbingLegend.Core.Simulation;

/// <summary>
/// Deterministic XorShift64 PRNG supporting --seed injection for SDD regression testing.
/// </summary>
public sealed class DeterministicRng
{
    private ulong _state;

    public DeterministicRng(ulong seed = 0x5EED_2026_1222UL)
    {
        _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
    }

    public ulong NextUInt64()
    {
        ulong x = _state;
        x ^= x << 13;
        x ^= x >> 7;
        x ^= x << 17;
        _state = x;
        return x;
    }

    public float NextFloat() => (NextUInt64() >> 40) / (float)(1UL << 24);

    public float Range(float min, float max) => min + (max - min) * NextFloat();

    public int RangeInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive) return minInclusive;
        return minInclusive + (int)(NextUInt64() % (ulong)(maxExclusive - minInclusive));
    }

    public bool Chance(float probability) => NextFloat() < probability;
}
