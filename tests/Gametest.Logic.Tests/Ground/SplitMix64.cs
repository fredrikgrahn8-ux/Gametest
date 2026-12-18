namespace Gametest.Logic.Tests;

/// <summary>
/// A fixed sequence of whole numbers (SplitMix64, Steele, Lea and Flood 2014), so the test points are the same on
/// every machine. Never System.Random: its sequence is not promised to stay the same between .NET versions.
/// </summary>
internal sealed class SplitMix64(ulong seed)
{
    private ulong state = seed;

    public ulong Next()
    {
        state += 0x9E3779B97F4A7C15UL;
        var z = state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A coordinate anywhere in the small world, −200 000 to 200 000.</summary>
    public int NextCoordinateCm() => (int)(Next() % ((2UL * CoarseMap.HalfSizeCm) + 1)) - CoarseMap.HalfSizeCm;

    /// <summary>A coordinate exactly on one of the coarse map's grid lines.</summary>
    public int NextGridLineCm() => ((int)(Next() % CoarseMap.Points) * CoarseMap.StepCm) - CoarseMap.HalfSizeCm;
}
