namespace Gametest.Generators;

/// <summary>
/// The height of one place in the Fjord World's highlands, from a whole-number seed: a shallow hollow with a level place in its middle, where
/// the silo stands; a rise in the south-south-east that one comes over (<see cref="HighlandPath"/>); an edge of red rock in the north-east, to the left for who comes that way;
/// steppe round about, and ridges far away. A trial for the bench and not the planet: what lies where is only for this place.
/// </summary>
/// <remarks>
/// In metres; x runs east, y up and z north, and the origin is the level place's middle, whose height is 0. Only the four rules of arithmetic, the
/// square root and FastNoiseLite are used, and the height is rounded to whole millimetres, so it is the same on every machine.
/// </remarks>
public sealed class HighlandGround
{
    /// <summary>The seed of the place that is shown.</summary>
    public const int TrialSeed = 7;

    /// <summary>How far from the middle there is ground.</summary>
    public const double EndMetres = 6500;

    // The level place: so far out it is quite level, and from there on more and more as the ground is.
    private const double LevelMetres = 3.4;
    private const double LevelEndMetres = 11;

    // The rise: how far off its crest is, how high, and half its breadth; it falls less to the side that one comes from.
    private const double CrestMetres = 33;
    private const double CrestHigh = 6.0;
    private const double CrestHalfBreadth = 14;
    private const double CrestHalfLength = 60;

    // The red edge: a step in the ground, along a line that is this far north-east of the silo.
    private const double EdgeMetres = 36;

    // Its two ledges: the lower one's share of the height, how far behind the foot its top is, and where the upper one begins and ends.
    private const double LowerShare = 0.62;
    private const double LowerMetres = 1.9;
    private const double UpperMetres = 3.2;
    private const double TopMetres = 4.8;
    internal const double EdgeHigh = 8.5;
    internal const double EdgeHalfLength = 40;

    // Half of the square root of two: the edge runs across the compass's quarters.
    private const double Half = 0.70710678118654757;

    private readonly FastNoiseLite broad;
    private readonly FastNoiseLite small;
    private readonly FastNoiseLite steppe;
    private readonly FastNoiseLite ridges;
    private readonly FastNoiseLite massifs;
    private readonly FastNoiseLite edge;

    /// <summary>The place of this seed.</summary>
    public HighlandGround(int seed)
    {
        broad = Noise(seed, 1 / 46f, 3);
        small = Noise(seed + 101, 1 / 3.4f, 3);
        steppe = Noise(seed + 202, 1 / 520f, 4);
        ridges = Noise(seed + 303, 1 / 3100f, 5);
        ridges.SetFractalGain(0.42f);
        massifs = Noise(seed + 505, 1 / 3700f, 2);
        ridges.SetFractalType(FastNoiseLite.FractalType.Ridged);
        edge = Noise(seed + 404, 1 / 17f, 3);
    }

    /// <summary>The height at a point, in metres.</summary>
    public double Height(double x, double z)
    {
        var far = Math.Sqrt((x * x) + (z * z));
        var ground = Near(x, z, far);
        var beyond = Smooth(110, 900, far);
        if (beyond > 0)
        {
            ground = (ground * (1 - beyond)) + (beyond * Far(x, z, far));
        }

        // Nothing of the ground's own is left where the silo stands.
        return Math.Round(ground * Smooth(LevelMetres, LevelEndMetres, far) * 1000) / 1000;
    }

    /// <summary>The same in whole millimetres, at a point in whole millimetres.</summary>
    public int HeightMm(int xMm, int zMm) => (int)Math.Round(Height(xMm / 1000.0, zMm / 1000.0) * 1000);

    /// <summary>How much of the red rock is bare at a point, 0 to 1.</summary>
    public double RedRock(double x, double z)
    {
        var (line, along) = Edge(x, z);
        return along * Smooth(-1.4, -0.2, line) * (1 - Smooth(4.6, 7.5, line));
    }

    /// <summary>How much of what has come down from the red edge lies at a point, 0 to 1: gravel and dust of the red rock, thinning out into the grass.</summary>
    public double Scree(double x, double z)
    {
        var (line, along) = Edge(x, z);
        return along * Smooth(-7 - (3 * edge.GetNoise((float)(2 * (x - z)), 90)), -0.5, line) * (1 - Smooth(5, 8, line));
    }

    /// <summary>From 0 at one value to 1 at the other, without a corner at either.</summary>
    internal static double Smooth(double from, double to, double value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - (2 * t));
    }

    private static FastNoiseLite Noise(int seed, float frequency, int octaves)
    {
        var noise = new FastNoiseLite(seed);
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFractalType(FastNoiseLite.FractalType.FBm);
        noise.SetFractalOctaves(octaves);
        noise.SetFrequency(frequency);
        return noise;
    }

    /// <summary>The place itself: the hollow, the rise, the red edge, and what the wind and the frost have made of it.</summary>
    private double Near(double x, double z, double far)
    {
        // Out of the hollow it goes up a little on every side.
        var ground = 2.6 * Smooth(8, 46, far);
        // Along the way that one comes, and across it.
        var along = (x * HighlandPath.FromEast) + (z * HighlandPath.FromNorth);
        var across = (x * -HighlandPath.FromNorth) + (z * HighlandPath.FromEast);
        var before = along - CrestMetres;
        var rise = 1 - Smooth(0, 1, Math.Abs(before) / (before > 0 ? 1.4 * CrestHalfBreadth : 1.6 * CrestHalfBreadth));
        ground += (CrestHigh - 2) * rise * (1 - Smooth(0.35, 1, Math.Abs(across) / CrestHalfLength));
        var (line, share) = Edge(x, z);
        // Two ledges, the lower one the higher.
        ground += EdgeHigh * share * ((LowerShare * Smooth(0, LowerMetres, line)) + ((1 - LowerShare) * Smooth(UpperMetres, TopMetres, line)));
        return ground + (1.3 * broad.GetNoise((float)x, (float)z)) + (0.07 * small.GetNoise((float)x, (float)z));
    }

    /// <summary>The red edge at a point: how far behind its foot that is, in metres, and how much of an edge there is at all.</summary>
    private (double Line, double Share) Edge(double x, double z)
    {
        var along = (x - z) * Half;
        return (((x + z) * Half) - Foot(along), EdgeShare(along));
    }

    /// <summary>How far out the edge's foot is at a place along it: it bends round the hollow, and wanders in and out.</summary>
    private double Foot(double along) =>
        EdgeMetres - (along * along / 190) - (4.2 * edge.GetNoise((float)along, 0)) - (0.8 * edge.GetNoise((float)(4 * along), 50));

    /// <summary>How much of its height the edge has at a place along it.</summary>
    internal static double EdgeShare(double along) => 1 - Smooth(0.55, 1, Math.Abs(along + 4) / EdgeHalfLength);

    /// <summary>The point so far along the edge and so far behind its foot.</summary>
    internal (double X, double Z) OnEdge(double along, double line)
    {
        var far = Foot(along) + line;
        return ((far + along) * Half, (far - along) * Half);
    }

    /// <summary>What is far away: the steppe, that rolls, and ridges behind it, lower where one looks from the rise over the silo.</summary>
    private double Far(double x, double z, double far)
    {
        var rolls = 16 * steppe.GetNoise((float)x, (float)z);
        var ridge = 0.5 + (0.5 * ridges.GetNoise((float)x, (float)z));
        // Here a mountain and there only high steppe, so that they do not stand in a row.
        var massif = Smooth(-0.55, 0.6, massifs.GetNoise((float)x, (float)z));
        return rolls + (Smooth(300, 1500, far) * 14) + (Smooth(600, 3600, far) * (30 + (massif * 560 * ridge)));
    }
}
