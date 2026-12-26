namespace Gametest.Generators;

/// <summary>An old crater where something once came down: in a hollow that the rules' ground has there already.</summary>
/// <param name="X">Its middle.</param>
/// <param name="Z">Its middle.</param>
/// <param name="Radius">From there to its rim, in metres.</param>
/// <param name="Own">Its number of chance, 0 to 1.</param>
public readonly record struct LandCrater(double X, double Z, double Radius, double Own);

/// <summary>What is seen on the ground that no moor on Earth has, each 0 to 1.</summary>
/// <param name="Rim">How much of a crater's rim is there: pale rock that the blow has broken, thrown up in a ring.</param>
/// <param name="Glass">How much of the black glass that the blow made of the ground.</param>
/// <param name="Bed">How good a bed it is for what grows in the wet and has no leaves.</param>
/// <param name="Vein">How much of a vein of ore comes up there.</param>
public readonly record struct LandScar(double Rim, double Glass, double Bed, double Vein);

/// <summary>
/// The marks of the world's own past on the rules' ground: the craters that the ore is dug in (the concept's section 14.1), with their rims and their glass; veins of the rare earths; and the beds of fungus where it is wet.
/// All of it is colour: the heights are the rules' and stay so.
/// </summary>
public sealed class LandScars
{
    /// <summary>How many points along each side the map of it has.</summary>
    public const int Size = 2048;

    /// <summary>How many craters there are.</summary>
    public const int Count = 30;

    // Craters are looked for this far apart, and are so large.
    private const double LooksEvery = 21;
    private const double Edge = 90;
    private static readonly double[] Radii = [22, 34, 52, 78];

    // What the blow threw out lies as far as this from the middle, in the crater's own radii.
    private const double Thrown = 2.7;

    // No crater this near the silo's middle: its yard has marks of its own.
    private const double FromSilo = 95;

    private readonly LandGround ground;
    private readonly HighlandField chance;
    private readonly LandCrater[] craters;

    /// <summary>The marks of a ground.</summary>
    /// <param name="ground">The ground.</param>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="places">What is built on it besides the silo; there is no crater there.</param>
    public LandScars(LandGround ground, HighlandField chance, IReadOnlyList<LandPlace>? places = null)
    {
        (this.ground, this.chance) = (ground, chance);
        craters = Find(places ?? []);
    }

    /// <summary>The craters, the plainest hollow first.</summary>
    public IReadOnlyList<LandCrater> Craters => craters;

    /// <summary>What is seen at a point.</summary>
    public LandScar At(double x, double z)
    {
        var (rim, glass, pit) = (0.0, 0.0, 0.0);
        foreach (var crater in craters)
        {
            var (dx, dz) = (x - crater.X, z - crater.Z);
            var away = Math.Sqrt((dx * dx) + (dz * dz)) / crater.Radius;
            if (away > Thrown)
            {
                continue;
            }

            var (alongX, alongZ) = away > 1e-6 ? (dx / (away * crater.Radius), dz / (away * crater.Radius)) : (1, 0);
            // Round the middle by the way out, so that nothing jumps where it has gone all round.
            var round = chance.At((0.21 * alongX) + crater.Own, (0.21 * alongZ) + (3.7 * crater.Own));
            var finer = chance.At((0.8 * alongX) + (2.3 * crater.Own), (0.8 * alongZ) + crater.Own);
            var rough = chance.At(x / 31, z / 31).X - 0.5;
            var bent = away * (1 + (0.34 * (round.X - 0.5))) + (0.13 * rough);
            // It has weathered for a long time, and is gone in places.
            var left = HighlandGround.Smooth(0.22, 0.5, round.Y);
            var ring = Math.Exp(-Math.Pow((bent - 1) / 0.12, 2)) * left;
            // In rays, as it was thrown.
            var rays = HighlandGround.Smooth(0.5, 0.72, finer.Z) * HighlandGround.Smooth(0.95, 1.15, bent) * (1 - HighlandGround.Smooth(1.3, Thrown - 0.2, bent));
            rim = Math.Max(rim, Math.Max(ring, 0.6 * rays));
            glass = Math.Max(glass, Math.Max(0.75 * ring * HighlandGround.Smooth(0.4, 0.6, finer.X), rays * (0.55 + (0.45 * finer.Y))));
            pit = Math.Max(pit, 1 - HighlandGround.Smooth(0.35, 0.8, bent));
        }

        var (hollow, steep, red, _) = ground.Lie(x, z);
        var patches = chance.At(x / 57, z / 57);
        var wet = HighlandGround.Smooth(0.1, 0.42, hollow + (0.5 * (patches.W - 0.5))) * HighlandGround.Smooth(0.44, 0.6, patches.X);
        // Under the lift's line it is always wet.
        var belt = LandTether.Belt(chance, x, z) * HighlandGround.Smooth(0.25, 0.5, patches.Y);
        var bed = Math.Max(Math.Max(wet, belt), pit * HighlandGround.Smooth(0.3, 0.55, patches.Y)) * (1 - HighlandGround.Smooth(0.12, 0.3, steep)) * (1 - Math.Min(2 * rim, 1));
        return new LandScar(rim, glass, bed, Vein(x, z, steep, red));
    }

    /// <summary>The same as the bytes of a texture over all of the ground, row by row from the south-west, four a point: rim, glass, bed and vein.</summary>
    public byte[] Bytes(CancellationToken given = default)
    {
        var bytes = new byte[4 * Size * Size];
        var each = 2 * ground.Half / Size;
        Parallel.For(0, Size, new ParallelOptions { CancellationToken = given }, row =>
        {
            for (var column = 0; column < Size; column++)
            {
                var here = At(ground.Middle - ground.Half + ((column + 0.5) * each), ground.Middle - ground.Half + ((row + 0.5) * each));
                var at = 4 * ((row * Size) + column);
                (bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]) = (Byte(here.Rim), Byte(here.Glass), Byte(here.Bed), Byte(here.Vein));
            }
        });
        return bytes;
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);

    /// <summary>Narrow lines that wind over the bare slopes, in some parts of the land and not in others, and break off and go on.</summary>
    private double Vein(double x, double z, double steep, double red)
    {
        var where = chance.At(x / 640, z / 640, 1);
        var part = HighlandGround.Smooth(0.5, 0.62, where.W) * HighlandGround.Smooth(0.015, 0.07, steep + (0.2 * red));
        if (part <= 0)
        {
            return 0;
        }

        var line = chance.At(x / 260, z / 260);
        var broken = chance.At(x / 43, z / 43);
        var off = Math.Abs(line.Z - 0.5 + (0.03 * (broken.X - 0.5)));
        return part * (1 - HighlandGround.Smooth(0.006, 0.022, off)) * HighlandGround.Smooth(0.36, 0.52, broken.Y);
    }

    /// <summary>Looks for round hollows: where the ground is higher all round at one distance than in the middle.</summary>
    private LandCrater[] Find(IReadOnlyList<LandPlace> places)
    {
        var half = ground.Half - Edge;
        var side = (int)(2 * half / LooksEvery);
        var found = new (double Score, LandCrater Crater)[side * side];
        Parallel.For(0, found.Length, i =>
        {
            var (x, z) = (ground.Middle - half + (((i % side) + 0.5) * LooksEvery), ground.Middle - half + (((i / side) + 0.5) * LooksEvery));
            var middle = ground.Drawn(x, z).Height;
            if (middle < 6 || Math.Sqrt(Math.Pow(x - LandWay.Silo.X, 2) + Math.Pow(z - LandWay.Silo.Z, 2)) < FromSilo)
            {
                return;
            }

            foreach (var radius in Radii)
            {
                var (all, least) = (0.0, double.PositiveInfinity);
                for (var k = 0; k < 12; k++)
                {
                    var (sin, cos) = Math.SinCos(Math.PI * k / 6);
                    var lifts = ground.Drawn(x + (radius * cos), z + (radius * sin)).Height - middle;
                    (all, least) = (all + (lifts / 12), Math.Min(least, lifts));
                }

                // One lower side is a valley, and no crater.
                var score = ((0.5 * all) + least) / Math.Pow(radius, 0.75);
                if (score > found[i].Score && places.All(p => p.HasRoom(x, z, 1.4 * radius)))
                {
                    found[i] = (score, new LandCrater(x, z, radius, HighlandStone.Chance(i, 77)));
                }
            }
        });
        var taken = new List<LandCrater>();
        foreach (var (_, one) in found.Where(f => f.Score > 0).OrderByDescending(f => f.Score))
        {
            if (taken.Count < Count && taken.All(t => Math.Pow(t.X - one.X, 2) + Math.Pow(t.Z - one.Z, 2) > Math.Pow(1.7 * (t.Radius + one.Radius), 2)))
            {
                taken.Add(one);
            }
        }

        return [.. taken];
    }
}
