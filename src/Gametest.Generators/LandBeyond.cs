namespace Gametest.Generators;

/// <summary>
/// What is seen beyond the rules' ground, where nobody comes: the plain goes on, the fjord opens out in the south-west, the valley goes in between the mountains in the north, and mountains stand round it
/// all, high in the north and the south, and low in the west, where the sun goes down and is to be seen from the silo until it does.
/// </summary>
/// <remarks>
/// Rings round the rules' ground, whose innermost lies along its outermost points at their own heights, so that there is no step; cells are small there and large far off. In the coordinates that the ground is drawn in.
/// </remarks>
public sealed class LandBeyond : IHighlandLie
{
    /// <summary>So far out from the rules' ground it goes.</summary>
    public const double Reach = 6600;

    private const int Sectors = 16;
    private const double Degrees = 180 / Math.PI;

    // The fjord's middle line and what is known of its shore, as the rules' coarse map has them; and how much broader it grows for each metre farther out.
    private static readonly (double X, double Z) FjordHead = (-1301, -1101);
    private static readonly (double X, double Z) FjordWay = Unit(-1100, -1300);
    private const double FjordHalf = 450;
    private const double FjordShore = 200;
    private const double FjordOpens = 0.16;

    // The valley's floor runs north and south, as far west as this.
    private const double ValleyX = -1201;

    // Where it is low, in degrees from north towards east and how much; a sector's half breadth, and where it is over.
    private static readonly (double Way, double Low)[] Lows = [(262, 0.93), (218, 0.86), (92, 0.55)];
    private const double LowHalf = 17;
    private const double LowEnds = 46;

    // Slabs of the crust. The giant pulls the ground open the same way each time the world has gone round it, and what lay between two cracks has tipped, all of it to the same side: a cliff where it broke, and behind it a
    // long back that goes down as evenly as it was laid. Few, and no two of a size: where the middle of its edge is, half as long as it is, and how high.
    internal static readonly (double X, double Z, double Half, double High)[] Slabs =
    [
        (-2250, 4350, 1750, 960), (-4700, 2900, 1300, 300), (-2050, 2950, 520, 230), (520, 4700, 1500, 760), (3300, 3300, 1900, 930), (1900, 2450, 640, 250), (3700, -2300, 1250, 520), (900, -4300, 2000, 1010), (-900, -3300, 760, 330),
    ];

    // The way to the giant, and the way that the cracks run; and how much a slab's back falls for each metre.
    internal static readonly (double X, double Z) ToGiant = Unit(Math.Sin(321 * Math.PI / 180), Math.Cos(321 * Math.PI / 180));
    internal const double Falls = 0.6;

    private readonly LandGround land;
    private readonly FastNoiseLite steppe;
    private readonly FastNoiseLite ridges;
    private readonly FastNoiseLite massifs;
    private readonly double[] outs;
    private readonly int[] counts;

    // How high each point of each ring is drawn.
    private readonly float[][] drawn;

    /// <summary>What is beyond this ground; it takes one to two seconds of all the processor's cores.</summary>
    public LandBeyond(LandGround land, int seed, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(land);
        this.land = land;
        steppe = Noise(seed + 212, 1 / 430f, 4);
        ridges = Noise(seed + 313, 1 / 2700f, 5);
        ridges.SetFractalGain(0.44f);
        ridges.SetFractalType(FastNoiseLite.FractalType.Ridged);
        massifs = Noise(seed + 515, 1 / 3300f, 2);
        outs = [.. Rings()];
        counts = [.. outs.Select(o => o < 30 ? 3456 : o < 130 ? 1728 : 864)];
        drawn = [.. counts.Select(c => new float[c])];
        var patches = new HighlandPatch[Sectors];
        Parallel.For(0, Sectors, new ParallelOptions { CancellationToken = given }, i => patches[i] = Patch(i));
        Patches = patches;
    }

    /// <summary>The pieces, for what is behind the camera not to be drawn.</summary>
    public IReadOnlyList<HighlandPatch> Patches { get; }

    /// <summary>
    /// The ground at a point as it is seen, on the rules' ground and beyond it. Beyond, the cells are up to sixty metres long and <see cref="Height"/> lies metres over or under them in between: what is to stand on it asks here.
    /// </summary>
    public (float Height, float RiseX, float RiseZ) Drawn(double x, double z)
    {
        var (dx, dz) = (x - land.Middle, z - land.Middle);
        var (half, far) = (land.Half - (land.Step / 2), Math.Max(Math.Abs(dx), Math.Abs(dz)));
        if (far <= half)
        {
            return land.Drawn(x, z);
        }

        // Each ring's points lie straight out from the middle: that way says which of them are near, and how far out which ring.
        var (wayX, wayZ) = (dx / far, dz / far);
        var share = wayZ >= 1 ? (wayX + 1) / 2 : wayX >= 1 ? 1 + ((1 - wayZ) / 2) : wayZ <= -1 ? 2 + ((1 - wayX) / 2) : 3 + ((wayZ + 1) / 2);
        var out_ = Math.Sqrt((dx * dx) + (dz * dz)) * (1 - (half / far));
        var ring = Math.Max(Array.FindLastIndex(outs, o => o <= out_), 0);
        foreach (var r in new[] { ring, ring - 1, ring + 1 }.Where(r => r >= 0 && r + 1 < outs.Length))
        {
            var cell = (int)(share / 4 * counts[r + 1]);
            foreach (var (a, b, c) in new[] { cell, cell - 1, cell + 1 }.SelectMany(k => Between(r, (k + counts[r + 1]) % counts[r + 1])))
            {
                if (On(a, b, c, x, z) is { } found)
                {
                    return found;
                }
            }
        }

        return ((float)Height(x, z), 0, 0);
    }

    /// <summary>What it is like at a point of the rules' ground; beyond that, as at its end.</summary>
    public (float Hollow, float Steep, float Red, float Scree) Lie(double x, double z) => land.Lie(x, z);

    /// <summary>The triangles between a ring and the next at one of the next one's cells, as <see cref="Patch"/> lays them.</summary>
    private IEnumerable<(Vec A, Vec B, Vec C)> Between(int ring, int cell)
    {
        var times = counts[ring] / counts[ring + 1];
        for (var i = 0; i < times; i++)
        {
            var at = (cell * times) + i;
            yield return (Point(ring, at), Point(ring + 1, cell + (2 * i >= times ? 1 : 0)), Point(ring, at + 1));
        }

        yield return (Point(ring, (cell * times) + ((times + 1) / 2)), Point(ring + 1, cell), Point(ring + 1, cell + 1));
    }

    private Vec Point(int ring, int cell)
    {
        var (x, z) = At(ring, cell);
        return new Vec(x, drawn[ring][cell % counts[ring]], z);
    }

    /// <summary>The height and the slope of a triangle at a place; null where it is not.</summary>
    private static (float Height, float RiseX, float RiseZ)? On(Vec a, Vec b, Vec c, double x, double z)
    {
        var (p, q) = (b - a, c - a);
        var twice = (p.X * q.Z) - (p.Z * q.X);
        var (s, t) = ((((x - a.X) * q.Z) - ((z - a.Z) * q.X)) / twice, (((z - a.Z) * p.X) - ((x - a.X) * p.Z)) / twice);
        const double line = 1e-6;
        return s < -line || t < -line || s + t > 1 + line
            ? null
            : ((float)(a.Y + (s * p.Y) + (t * q.Y)), (float)(((p.Y * q.Z) - (q.Y * p.Z)) / twice), (float)(((q.Y * p.X) - (p.Y * q.X)) / twice));
    }

    /// <summary>How high it is at a point beyond the rules' ground; at a point on it, the height there.</summary>
    public double Height(double x, double z)
    {
        var end = land.Half - (land.Step / 2);
        var (nearX, nearZ) = (Math.Clamp(x, land.Middle - end, land.Middle + end), Math.Clamp(z, land.Middle - end, land.Middle + end));
        var edge = (double)land.Drawn(nearX, nearZ).Height;
        var beyond = Math.Sqrt(((x - nearX) * (x - nearX)) + ((z - nearZ) * (z - nearZ)));
        if (beyond < 1e-6)
        {
            return edge;
        }

        // The plain's own height takes over from the edge's.
        var plain = 74 + (30 * steppe.GetNoise((float)x, (float)z));
        var height = edge + ((plain - Math.Max(edge, 0)) * HighlandGround.Smooth(0, 700, beyond)) + (3.5 * HighlandGround.Smooth(0, 60, beyond) * steppe.GetNoise((float)(4 * x), (float)(4 * z)));
        height += Mountain(x, z, beyond);
        var (across, along) = FromFjord(x, z);
        var half = FjordHalf + (FjordOpens * Math.Max(along - 1500, 0));
        if (along > 0 && across < half + (2.5 * FjordShore))
        {
            var water = across < half ? -1 - ((half - across) / 10) : height * HighlandGround.Smooth(half, half + (2.5 * FjordShore), across);
            height += (water - height) * HighlandGround.Smooth(0, 160, beyond);
        }

        return height;
    }

    private static (double X, double Z) Unit(double x, double z) => (x / Math.Sqrt((x * x) + (z * z)), z / Math.Sqrt((x * x) + (z * z)));

    private static FastNoiseLite Noise(int seed, float frequency, int octaves)
    {
        var noise = new FastNoiseLite(seed);
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFractalType(FastNoiseLite.FractalType.FBm);
        noise.SetFractalOctaves(octaves);
        noise.SetFrequency(frequency);
        return noise;
    }

    private static IEnumerable<double> Rings()
    {
        yield return 0;
        // Never larger steps than this: a cliff is not to be a slope.
        for (var (at, step) = (4.6, 4.6); at < Reach; at += step, step = Math.Min(step * 1.095, 62))
        {
            yield return at;
        }

        yield return Reach;
    }

    /// <summary>How far a point is from the fjord's middle line, drawn on out to the open sea, and how far along it.</summary>
    private static (double Across, double Along) FromFjord(double x, double z)
    {
        var (dx, dz) = (x - FjordHead.X, z - FjordHead.Z);
        return (Math.Abs((dx * FjordWay.Z) - (dz * FjordWay.X)), (dx * FjordWay.X) + (dz * FjordWay.Z));
    }

    private double Mountain(double x, double z, double beyond)
    {
        // Seen from the silo: it is there that one stands in the evening.
        var way = Math.Atan2(x - LandWay.Silo.X, z - LandWay.Silo.Z) * Degrees;
        var low = Lows.Max(l => l.Low * (1 - HighlandGround.Smooth(LowHalf, LowEnds, Math.Abs(Math.IEEERemainder(way - l.Way, 360)))));
        // The valley goes on in between them.
        var valley = z > 0 ? HighlandGround.Smooth(280, 1500, Math.Abs(x - ValleyX - (0.12 * beyond))) : 1;
        var massif = HighlandGround.Smooth(-0.75, 0.45, massifs.GetNoise((float)x, (float)z));
        var ridge = 0.5 + (0.5 * ridges.GetNoise((float)x, (float)z));
        // Not one row of peaks like another: in places the ridge has been worn down to a table with steep sides, at a height of its own.
        var table = 0.47 + (0.6 * HighlandGround.Smooth(-0.35, 0.45, massifs.GetNoise((float)(1.9 * x) + 7_771, (float)(1.9 * z) - 3_313)));
        ridge = ridge > table ? table + (0.14 * (ridge - table)) : ridge;
        return (1 - low) * valley * ((HighlandGround.Smooth(120, 1500, beyond) * 150 * ridge) + (HighlandGround.Smooth(350, 3600, beyond) * (0.25 + (0.75 * massif)) * 330 * Math.Pow(ridge, 1.25)) + (HighlandGround.Smooth(300, 1500, beyond) * Slab(x, z)))
            + (low * HighlandGround.Smooth(500, 4000, beyond) * 130 * ridge);
    }

    /// <summary>How high the highest slab is at a point over what it stands on.</summary>
    private double Slab(double x, double z)
    {
        var highest = 0.0;
        // The edges are broken in three sizes: whole pieces have gone out of them, and notches, and stones.
        var along = (x * -ToGiant.Z) + (z * ToGiant.X);
        foreach (var slab in Slabs)
        {
            var (dx, dz) = (x - slab.X, z - slab.Z);
            var on = ((dx * -ToGiant.Z) + (dz * ToGiant.X)) / slab.Half;
            var wide = slab.High / Falls;
            var behind = (dx * ToGiant.X) + (dz * ToGiant.Z);
            if (Math.Abs(on) > 1.2 || behind < -0.6 * wide || behind > 1.3 * wide)
            {
                continue;
            }

            var own = (float)(slab.X + (3 * slab.Z));
            var large = steppe.GetNoise((float)(along * 0.24), own);
            var small = steppe.GetNoise((float)(along * 1.9), own + 900);
            var back = steppe.GetNoise((float)(x * 1.3), (float)(z * 1.3));
            behind += wide * ((0.2 * large) + (0.025 * small));
            // Pieces of it have sunk by themselves: it is as high for a stretch, and then there is a step.
            var pieces = 0.5 + (0.9 * steppe.GetNoise((float)(along * 0.26), own - 700));
            var step = Math.Floor(3 * pieces);
            var stands = 0.66 + (0.34 * Math.Clamp((step + HighlandGround.Smooth(0.86, 1, (3 * pieces) - step)) / 3, 0, 1)) + (0.05 * small);
            var ends = 1 - HighlandGround.Smooth(0.62, 1.02, Math.Abs(on) + (0.2 * large));
            // What has fallen lies against its foot; then the cliff; then the back, where water has cut into it.
            var foot = 0.3 * HighlandGround.Smooth(-0.34, 0, behind / wide);
            var cliff = 0.7 * HighlandGround.Smooth(-0.015, 0.075, behind / wide);
            var fall = Math.Max(1 - Math.Max(behind / wide, 0), 0);
            highest = Math.Max(highest, slab.High * stands * ends * (foot + cliff) * fall * (1 + (0.16 * back * HighlandGround.Smooth(0.05, 0.4, behind / wide))));
        }

        return highest;
    }

    /// <summary>The points of its outermost ring, one after the other.</summary>
    internal IEnumerable<(double X, double Z)> Outline(double reach) => Enumerable.Range(0, counts[^1]).Select(k => At(Array.FindLastIndex(outs, o => o <= reach), k));

    /// <summary>A point on a ring: from the rules' ground's outline, straight out from its middle.</summary>
    private (double X, double Z) At(int ring, int cell)
    {
        var share = 4.0 * (cell % counts[ring]) / counts[ring];
        var (side, along) = ((int)share, (2 * (share - (int)share)) - 1);
        var (x, z) = side switch { 0 => (along, 1.0), 1 => (1.0, -along), 2 => (-along, -1.0), _ => (-1.0, along) };
        var half = land.Half - (land.Step / 2);
        var length = Math.Sqrt((x * x) + (z * z));
        return (land.Middle + (x * half) + (x / length * outs[ring]), land.Middle + (z * half) + (z / length * outs[ring]));
    }

    private HighlandPatch Patch(int sector)
    {
        var builder = new MeshBuilder();
        var traits = new List<byte>();
        var rows = new int[outs.Length];
        for (var ring = 0; ring < outs.Length; ring++)
        {
            rows[ring] = traits.Count / 4;
            var count = Count(ring);
            for (var k = 0; k <= count; k++)
            {
                Vertex(ring, (int)((long)sector * counts[ring] / Sectors) + k, builder, traits);
            }
        }

        for (var ring = 0; ring + 1 < outs.Length; ring++)
        {
            var (inner, outer, few, many) = (rows[ring], rows[ring + 1], Count(ring + 1), Count(ring));
            var times = many / few;
            for (var k = 0; k < few; k++)
            {
                for (var i = 0; i < times; i++)
                {
                    var at = inner + (k * times) + i;
                    // To the outer cell's near corner in its first half, and to its far one in the second.
                    builder.Triangle(at, outer + k + (2 * i >= times ? 1 : 0), at + 1);
                }

                builder.Triangle(inner + (k * times) + ((times + 1) / 2), outer + k, outer + k + 1);
            }
        }

        return new HighlandPatch(builder.Build(), [.. traits]);

        int Count(int ring) => counts[ring] / Sectors;
    }

    private void Vertex(int ring, int cell, MeshBuilder builder, List<byte> traits)
    {
        var (x, z) = At(ring, cell);
        var here = Height(x, z);
        drawn[ring][cell % counts[ring]] = (float)here;
        var side = Math.Max(2.3, 0.4 * (ring + 1 < outs.Length ? outs[ring + 1] - outs[ring] : outs[ring] - outs[ring - 1]));
        var (riseX, riseZ) = ((Height(x + side, z) - Height(x - side, z)) / (2 * side), (Height(x, z + side) - Height(x, z - side)) / (2 * side));
        var length = Math.Sqrt(1 + (riseX * riseX) + (riseZ * riseZ));
        var (round, open) = (0.0, 0.0);
        const int ways = 6;
        var reach = Math.Max(16, 1.5 * side);
        for (var i = 0; i < ways; i++)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * i / ways);
            var rises = (Height(x + (reach * sin), z + (reach * cos)) - here) / reach;
            round += rises / ways;
            var far = Math.Max((Height(x + (4 * reach * sin), z + (4 * reach * cos)) - here) / (4 * reach), Math.Max(rises, 0));
            open += 1 - (far / Math.Sqrt(1 + (far * far)));
        }

        var steep = 1 - (1 / length);
        // The high ground is bare rock and what has come down from it, and the steepest of it is red here and there.
        var high = HighlandGround.Smooth(150, 420, here);
        var red = 0.5 * HighlandGround.Smooth(0.1, 0.3, steep) * HighlandGround.Smooth(-0.1, 0.35, massifs.GetNoise((float)(2.3 * x) + 999, (float)(2.3 * z)));
        builder.Vertex((float)x, (float)here, (float)z, (float)(-riseX / length), (float)(1 / length), (float)(-riseZ / length));
        traits.AddRange([Byte(0.5 + (0.8 * round) - (0.22 * high)), Byte(open / ways), Byte(red), Byte(Math.Max(0.55 * high, 0.8 * red))]);
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);
}
