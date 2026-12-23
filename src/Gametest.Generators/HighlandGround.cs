namespace Gametest.Generators;

/// <summary>
/// The height of one place in the Fjord World's highlands, from a whole-number seed: a shallow hollow with a level place in its middle, where
/// the silo stands; a rise in the south-south-east that one comes over (<see cref="HighlandPath"/>); a cliff of red rock in the north-east, to the left for who comes that way; a tarn in the west;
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

    // The red edge is a scanned cliff (client/rocks/cliff.glb), and the ground is laid after it. So far north-east of the silo its own middle line is, from which its two
    // lines below are measured out towards the silo. The ground before it is levelled at one height, and the cliff stands a little down in that.
    internal const double EdgeMetres = 36;

    // And so far along that line its own first metre is moved.
    private const double EdgeMoved = 9;
    internal const double FootHigh = 1.7;
    private const double SunkMetres = 0.45;

    // The ground's own step stands inside the rock: from so far behind its face it rises, and so far behind it is up.
    private const double StepFrom = 1.6;
    private const double StepTo = 3.2;

    // Along the cliff, from its first metre to its last with two between each: what no part of its face stands behind, and where the lowest of it ends. Both out from the middle line.
    internal const double EdgeFirst = -46;
    internal const double EdgeLast = 38;
    private static readonly double[] Core =
    [
        -7.2, -7.2, -6.6, -5.7, -5.5, -5, -4.5, -3.8, -3.2, -3, -2.4, -2.6, -3, -3.3, -3.3, -3.5, -3.5, -4.2, -4.2, -4.2, -4, -4,
        -4, 0.4, 0.9, 1.2, 1.9, 4.4, 5.4, 5.8, 6.4, 5.8, 5.8, 4.3, 3.4, 0.5, 0.5, 0.5, -0.1, -1.4, -2.3, -4.3, -4.3,
    ];

    private static readonly double[] Foot =
    [
        1.7, 2.4, 2.4, 1, 1.4, 2.7, 2.8, 2.5, 3.3, 3.3, 3, 6.9, 8.9, 8.4, 8.8, 8.9, 8.4, 6.8, 4.6, 11.7, 13.3, 14.1,
        15.1, 15.1, 14.8, 14.6, 14.2, 9.2, 9.8, 10.1, 11.2, 11.7, 12.4, 12.7, 12.4, 10.6, 10.5, 11.1, 9.7, 7.9, 7.7, 6.5, 6.3,
    ];

    // And how high its top is over its own origin.
    private static readonly double[] Top =
    [
        -1.3, -0.4, 1, 2.9, 4.5, 6.3, 8, 9.1, 9.9, 11.2, 11.7, 11.6, 11, 10.3, 9.8, 9.8, 9.8, 9.6, 9, 8.7, 8.7, 9.2,
        10.4, 9.5, 9.2, 8.7, 8.5, 8.3, 8.3, 7.7, 7, 6.6, 6.6, 7, 7.2, 6.6, 5.5, 4.6, 3.7, 2.8, 1.8, 0.4, -0.1,
    ];

    // Half of the square root of two: the edge runs across the compass's quarters.
    private const double Half = 0.70710678118654757;

    private readonly FastNoiseLite broad;
    private readonly FastNoiseLite small;
    private readonly FastNoiseLite steppe;
    private readonly FastNoiseLite ridges;
    private readonly FastNoiseLite massifs;
    private readonly FastNoiseLite edge;
    private readonly double tarnLevel;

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
        // As high as the ground would be in its middle, and a little lower, so that it lies in a hollow of its own.
        tarnLevel = Math.Round((Rolling(HighlandWay.Tarn.X, HighlandWay.Tarn.Z) - 0.5) * 1000) / 1000;
    }

    /// <summary>How high the water of the tarn stands.</summary>
    public double TarnLevel => tarnLevel;

    /// <summary>The height at a point, in metres.</summary>
    public double Height(double x, double z)
    {
        var ground = Rolling(x, z);
        var from = FromTarn(x, z);
        if (from < 2.6)
        {
            // Down to the water, on along its bed, and up again.
            var bed = tarnLevel + Math.Clamp(0.55 * ((from * from) - 1), -0.7, 2);
            ground += (bed - ground) * (1 - Smooth(1.05, 2.6, from));
        }

        return Math.Round(ground * 1000) / 1000;
    }

    /// <summary>How far a point is from the tarn's middle, where its shore is at 1.</summary>
    private double FromTarn(double x, double z)
    {
        var (dx, dz) = ((x - HighlandWay.Tarn.X) / HighlandWay.Tarn.HalfBroad, (z - HighlandWay.Tarn.Z) / HighlandWay.Tarn.HalfLong);
        var from = Math.Sqrt((dx * dx) + (dz * dz));
        return from > 4 ? from : from * (1 + (0.3 * edge.GetNoise((float)(0.7 * x), (float)(0.7 * z))));
    }

    /// <summary>The ground without the tarn.</summary>
    private double Rolling(double x, double z)
    {
        var far = Math.Sqrt((x * x) + (z * z));
        var ground = Near(x, z, far);
        var beyond = Smooth(110, 900, far);
        if (beyond > 0)
        {
            ground = (ground * (1 - beyond)) + (beyond * Far(x, z, far));
        }

        // Nothing of the ground's own is left where the silo stands.
        return ground * Smooth(LevelMetres, LevelEndMetres, far);
    }

    /// <summary>The same in whole millimetres, at a point in whole millimetres.</summary>
    public int HeightMm(int xMm, int zMm) => (int)Math.Round(Height(xMm / 1000.0, zMm / 1000.0) * 1000);

    /// <summary>How much of the red rock is bare at a point, 0 to 1: at the cliff's foot, under it and behind its lip.</summary>
    public static double RedRock(double x, double z)
    {
        var (along, front, behind) = Edge(x, z);
        // Never so much that it is the only thing seen: it is broken up by what has fallen on it.
        return 0.36 * (1 - Smooth(30, 41, Math.Abs(along - ((EdgeFirst + EdgeLast) / 2)))) * (1 - Smooth(-1.2, 0.9, front)) * (1 - Smooth(2.5, 5, behind));
    }

    /// <summary>How much of what has come down from the cliff lies at a point, 0 to 1: gravel and dust of the red rock, thinning out into the grass.</summary>
    public double Scree(double x, double z)
    {
        var (along, front, behind) = Edge(x, z);
        return EdgeShare(along) * (1 - Smooth(-0.5, 6 + (4 * edge.GetNoise((float)(2 * along), 90)), front + (2.6 * edge.GetNoise((float)(1.6 * x), (float)(1.6 * z))))) * (1 - Smooth(3, 7, behind));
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
        var noise = (1.3 * broad.GetNoise((float)x, (float)z)) + (0.07 * small.GetNoise((float)x, (float)z));
        var (edgeAlong, front, behind) = Edge(x, z);
        var share = EdgeShare(edgeAlong) * (1 - Smooth(3, 13, front)) * (1 - Smooth(9, 38, behind));
        // Behind it the hill that it is the side of goes gently down again, and is no longer as uneven as the rock.
        var spread = 11 * Smooth(StepTo, 16, behind);
        var high = spread > 0 ? (EdgeHigh(edgeAlong - spread) + EdgeHigh(edgeAlong - (spread / 2)) + EdgeHigh(edgeAlong) + EdgeHigh(edgeAlong + (spread / 2)) + EdgeHigh(edgeAlong + spread)) / 5 : EdgeHigh(edgeAlong);
        var step = high * Smooth(StepFrom, StepTo, behind) * (1 - Smooth(8, 85, behind));
        return step + ((ground + noise) * (1 - share)) + ((FootHigh + (0.3 * noise)) * share);
    }

    /// <summary>The cliff at a point: how far along it that is, how far before its foot, taken broadly, and how far behind its face.</summary>
    internal static (double Along, double Front, double Behind) Edge(double x, double z)
    {
        var (along, out_) = (((z - x) * Half) - EdgeMoved, EdgeMetres - ((x + z) * Half));
        return (along, out_ - Broad(Foot, along), Line(Core, along) - out_);
    }

    /// <summary>The point so far along the cliff and so far out of its middle line, towards the silo.</summary>
    internal static (double X, double Z) OnEdge(double along, double out_)
    {
        var far = EdgeMetres - out_;
        return ((far - along - EdgeMoved) * Half, (far + along + EdgeMoved) * Half);
    }

    /// <summary>The point so far along the cliff and so far before its foot.</summary>
    internal static (double X, double Z) BeforeEdge(double along, double front) => OnEdge(along, Line(Foot, along) + front);

    /// <summary>Where the cliff's own origin is.</summary>
    public static (double X, double Z) EdgeMiddle => OnEdge(0, 0);

    /// <summary>How far a point is from the foot of the cliff, near enough, in metres; 0 on it and behind it.</summary>
    public static double FromCliff(double x, double z)
    {
        var (along, front, _) = Edge(x, z);
        var beside = Math.Max(Math.Max(EdgeFirst - along, along - EdgeLast), 0);
        return Math.Sqrt((beside * beside) + (Math.Max(front, 0) * Math.Max(front, 0)));
    }

    /// <summary>The height of the cliff's own origin over the silo's ground.</summary>
    public static double EdgeBase => FootHigh - SunkMetres;

    /// <summary>How much of a cliff there is at all at a place along it.</summary>
    internal static double EdgeShare(double along) => 1 - Smooth(38, 50, Math.Abs(along - ((EdgeFirst + EdgeLast) / 2)));

    /// <summary>How much higher the ground is behind the cliff than before it.</summary>
    internal static double EdgeHigh(double along) => Math.Max(Line(Top, along) - SunkMetres - 0.1, 0);

    /// <summary>The same for what lies before it: a fallen block ends all at once, and the ground is not to be seen doing so.</summary>
    private static double Broad(double[] line, double along)
    {
        var (sum, weights) = (0.0, 0.0);
        for (var off = -9; off <= 9; off += 3)
        {
            var weight = 1 - (Math.Abs(off) / 12.0);
            (sum, weights) = (sum + (weight * Line(line, along + off)), weights + weight);
        }

        return sum / weights;
    }

    private static double Line(double[] line, double along)
    {
        var at = Math.Clamp((along - EdgeFirst) / 2, 0, line.Length - 1);
        var i = Math.Min((int)at, line.Length - 2);
        return line[i] + ((line[i + 1] - line[i]) * (at - i));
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
