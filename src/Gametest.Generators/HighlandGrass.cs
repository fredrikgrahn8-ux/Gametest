namespace Gametest.Generators;

/// <summary>A cell of tufts, in the order in which they are taken away as the camera goes: the first of them stay the longest.</summary>
/// <param name="X">The cell's middle.</param>
/// <param name="Y">The height of the ground there.</param>
/// <param name="Z">The cell's middle.</param>
/// <param name="IsTall">Whether they are the tall dry sort, that stands by itself, or the short that covers the ground.</param>
/// <param name="Numbers">
/// Twenty numbers a tuft: its turning, size and place as three rows of four; its colour as the light sees it, and one; and its number in the order from 0 to 1, how it leans in the wind, how much darker the ground under it is, and one that nothing uses yet.
/// </param>
public sealed record HighlandTufts(double X, double Y, double Z, bool IsTall, float[] Numbers)
{
    /// <summary>How many numbers there are for each tuft.</summary>
    public const int NumbersEach = 20;

    /// <summary>How many tufts there are.</summary>
    public int Count => Numbers.Length / NumbersEach;
}

/// <summary>How grass is sown.</summary>
/// <param name="IsTall">Whether it is the tall dry sort, that stands by itself, or the short that covers the ground.</param>
/// <param name="Step">From one tuft to the next, in metres.</param>
/// <param name="Highest">No tuft is higher than this, in metres.</param>
public sealed record HighlandSward(bool IsTall, double Step, double Highest = double.PositiveInfinity);

/// <summary>The form of one tuft.</summary>
/// <param name="Mesh">Its blades. Its normals tell something else: x and z the way across a blade, which it is made broader along, and y how high up the blade the point is.</param>
/// <param name="Ways">Three numbers a point: the way that the blade goes on there, of length one. Seen from the edge it is made broader across that instead.</param>
/// <param name="HalfBlade">Half of how broad a blade is at its root, before the tuft's own size: what a blade lacks of a pixel is reckoned from that.</param>
public sealed record HighlandTuft(Mesh Mesh, float[] Ways, double HalfBlade);

/// <summary>
/// The grass of the highland place that stands up: short on the open steppe, higher in the lee, in hollows and where nobody treads, and here and there a tall dry
/// tuft; none where the ground is seen as gravel, earth or rock. Each has the colour of the ground under it.
/// </summary>
public static class HighlandGrass
{
    /// <summary>The side of a cell.</summary>
    public const double CellMetres = 4;

    /// <summary>The middle of all that grows, along x and z, and how far out it goes: it covers what one walks through, and more.</summary>
    public static readonly (double X, double Z, double Reach) Grown = (4, -16, 56);

    /// <summary>Half of how broad a blade of the short sort is at its root, before the tuft's own size.</summary>
    private const double ShortHalfBlade = 0.025;

    /// <summary>The same of the tall sort.</summary>
    private const double TallHalfBlade = 0.0072;

    // Half of how broad a pod is, before the tuft's own size.
    private const double PodHalf = 0.017;

    private static readonly HighlandSward[] Sorts = [new(false, 0.2), new(true, 0.62)];

    // The colours of the ground's two pictures of what grows, as in the ground's shader, and of what is dead and dry since last year.
    private static readonly (double R, double G, double B) Straw = (0.205, 0.165, 0.082);
    private static readonly (double R, double G, double B) Moss = (0.088, 0.082, 0.040);
    private static readonly (double R, double G, double B) Dry = (0.30, 0.235, 0.125);

    /// <summary>One tuft of the short sort: blades of one triangle each, a metre high and a metre out, to be drawn smaller. The place along a blade is its height.</summary>
    public static HighlandTuft ShortTuft() => Tuft(8, 1, ShortHalfBlade * 1.15, 0.45, 3);

    /// <summary>
    /// Another growth than any grass: stiff bare stems from one root, each with a flat pod at its end that hangs over when it is ripe. It stands in patches of its own on the match's ground.
    /// </summary>
    public static HighlandTuft WireTuft()
    {
        // How broad a stem is on its way up, against the pod's own half; and where those places are.
        (double Up, double Wide)[] along = [(0, 0.24), (0.35, 0.17), (0.7, 0.14), (0.84, 0.16), (0.9, 1), (0.95, 0.8), (1, 0.1)];
        var (builder, ways) = (new MeshBuilder(), new List<float>());
        for (var i = 0; i < 9; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 8) + row, 61);
            var (sin, cos) = Math.SinCos((2.4 * i) + Chance(0));
            var (stands, out_, tall) = (0.95 * Math.Sqrt(Chance(3)), 0.05 + (0.3 * Chance(1)), 0.45 + (0.55 * Chance(2)));
            var (acrossSin, acrossCos) = Math.SinCos(2 * Math.PI * Chance(4));
            var before = (-1, -1);
            foreach (var (up, wide) in along)
            {
                // Straight up, and over at the very end.
                var hangs = Math.Max(up - 0.75, 0) / 0.25;
                var away = stands + (out_ * up * up) + (0.12 * hangs * hangs);
                var y = tall * (up - (0.16 * hangs * hangs));
                var goes = new Vec(((2 * out_ * up) + (0.9 * hangs)) * cos, tall * (1.05 - (1.2 * hangs)), ((2 * out_ * up) + (0.9 * hangs)) * sin).Unit();
                int Point(double side)
                {
                    ways.AddRange([(float)goes.X, (float)goes.Y, (float)goes.Z]);
                    return builder.Vertex((float)((away * cos) + (side * wide * PodHalf * acrossCos)), (float)y, (float)((away * sin) + (side * wide * PodHalf * acrossSin)), (float)(side * acrossCos), (float)up, (float)(side * acrossSin));
                }

                var now = (Point(-1), Point(1));
                if (before.Item1 >= 0)
                {
                    builder.Triangle(before.Item1, before.Item2, now.Item2);
                    builder.Triangle(before.Item1, now.Item2, now.Item1);
                }

                before = now;
            }
        }

        return new HighlandTuft(builder.Build(), [.. ways], 0.2 * PodHalf);
    }

    /// <summary>The same for those at one's feet: more blades, and each bent.</summary>
    public static HighlandTuft NearTuft() => Tuft(15, 3, ShortHalfBlade * 0.55, 0.5, 3);

    /// <summary>One of the tall sort: thinner blades that hang over at their ends.</summary>
    public static HighlandTuft TallTuft() => Tuft(12, 4, TallHalfBlade, 0.42, 4, isBlunt: true);

    /// <summary>All of them, cell by cell.</summary>
    public static IReadOnlyList<HighlandTufts> Sow(IHighlandLie ground, HighlandCover cover, HighlandField chance, int seed, CancellationToken given = default)
    {
        var half = (int)Math.Ceiling(Grown.Reach / CellMetres);
        var cells = (from i in Enumerable.Range(-half, 2 * half) from k in Enumerable.Range(-half, 2 * half) from tall in Sorts select (i, k, tall)).ToArray();
        var sown = new HighlandTufts?[cells.Length];
        Parallel.For(0, cells.Length, new ParallelOptions { CancellationToken = given }, c =>
        {
            var (i, k, tall) = cells[c];
            var (west, south) = (Grown.X + (i * CellMetres), Grown.Z + (k * CellMetres));
            sown[c] = SowCell(ground, cover, chance, west, south, tall, seed + (c * 7919), (x, z) => Math.Pow(x - Grown.X, 2) + Math.Pow(z - Grown.Z, 2) <= Grown.Reach * Grown.Reach);
        });
        return [.. sown.OfType<HighlandTufts>()];
    }

    /// <summary>One cell of it.</summary>
    /// <param name="ground">The ground.</param>
    /// <param name="cover">What is seen of it.</param>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="west">The cell's west side.</param>
    /// <param name="south">And its south side.</param>
    /// <param name="sward">How it is sown.</param>
    /// <param name="seed">The cell's own number of chance.</param>
    /// <param name="isWithin">Where it grows at all; everywhere when null.</param>
    /// <returns>The tufts, or null where nothing grows.</returns>
    public static HighlandTufts? SowCell(IHighlandLie ground, HighlandCover cover, HighlandField chance, double west, double south, HighlandSward sward, int seed, Func<double, double, bool>? isWithin = null)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(cover);
        ArgumentNullException.ThrowIfNull(chance);
        ArgumentNullException.ThrowIfNull(sward);
        var (tall, step) = (sward.IsTall, sward.Step);
        var side = (int)(CellMetres / step);
        var tufts = new List<(double Order, float[] Numbers)>();
        for (var n = 0; n < side * side; n++)
        {
            double Chance(int row) => HighlandStone.Chance((n * 8) + row, seed);
            var (x, z) = (west + (((n % side) + Chance(0)) * step), south + (((n / side) + Chance(1)) * step));
            if (isWithin?.Invoke(x, z) == false)
            {
                continue;
            }

            var seen = cover.At(x, z);
            var clumps = chance.At(x / 6.3, z / 6.3);
            // Not a lawn: thin in some places and thick in others, and thinner where it gives way to what is bare.
            var likely = tall
                ? Math.Max(HighlandGround.Smooth(0.6, 0.78, clumps.Y) * seen.Grown * 0.75, 0.85 * seen.Mark.Lush * (1 - seen.Mark.Burnt) * (1 - (0.9 * seen.Mark.Bare)))
                : Math.Max(seen.Grown, seen.Mark.Lush * 0.9 * (1 - (0.9 * seen.Mark.Bare))) * (0.45 + (0.55 * HighlandGround.Smooth(0.3, 0.55, clumps.X)));
            if (Chance(2) > likely || seen.Mark.Burnt > 0.5)
            {
                continue;
            }

            var (height, riseX, riseZ) = ground.Drawn(x, z);
            // The wind comes from the west-south-west: where the ground was higher a few steps that way there is lee.
            var lee = Math.Clamp((ground.Drawn(x - 3.7, z - 1.6).Height - height - (0.4 * ((-3.7 * riseX) - (1.6 * riseZ)))) * 1.3, -0.35, 0.6);
            var hollow = Math.Max(ground.Lie(x, z).Hollow, 0);
            var high = tall
                ? 0.2 + (0.15 * Chance(3)) + (0.12 * lee)
                : (0.055 + (0.06 * Chance(3)) + (0.07 * lee) + (0.08 * hollow) + (0.02 * seen.Green)) * (0.75 + (0.5 * clumps.Z));
            high = Math.Min(high * (1 + ((tall ? 0.25 : 0.7) * seen.Mark.Lush)), sward.Highest);
            var wide = tall ? 0.2 + (0.12 * Chance(4)) : 0.15 + (0.08 * Chance(4));
            var (sin, cos) = Math.SinCos(2 * Math.PI * Chance(5));
            var under = Mixed(Straw, Moss, seen.Green);
            var (r, g, b) = Mixed(under, Dry, tall ? 0.42 : 0.12 * Chance(6));
            var bright = seen.Bright * (0.9 + (0.25 * Chance(6)));
            // The first are spread evenly, for the order is chance's own.
            var order = Chance(7);
            tufts.Add((order,
            [
                (float)(wide * cos), 0, (float)(wide * sin), (float)x,
                0, (float)high, 0, height - 0.008f,
                (float)(-wide * sin), 0, (float)(wide * cos), (float)z,
                (float)(r * bright), (float)(g * bright), (float)(b * bright), 1,
                (float)order, (float)(0.6 + (0.8 * Chance(3))), (float)((under.R + under.G + under.B) / (r + g + b)), 0,
            ]));
        }

        const double middle = CellMetres / 2;
        return tufts.Count == 0
            ? null
            : new HighlandTufts(west + middle, ground.Drawn(west + middle, south + middle).Height, south + middle, tall, [.. tufts.OrderBy(t => t.Order).SelectMany(t => t.Numbers)]);
    }

    private static (double R, double G, double B) Mixed((double R, double G, double B) a, (double R, double G, double B) b, double share) =>
        (a.R + ((b.R - a.R) * share), a.G + ((b.G - a.G) * share), a.B + ((b.B - a.B) * share));

    /// <summary>Blades round a middle, each leaning its own way; blunt ones can be drawn a pixel broad to the very end.</summary>
    private static HighlandTuft Tuft(int blades, int joints, double halfWide, double lean, int shape, bool isBlunt = false)
    {
        var (builder, ways) = (new MeshBuilder(), new List<float>());
        for (var i = 0; i < blades; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 8) + row, shape);
            var (sin, cos) = Math.SinCos((2 * Math.PI * (i + (0.8 * Chance(0))) / blades) + 0.4);
            var away = 0.12 + (0.5 * Math.Sqrt(Chance(1)));
            // It leans outwards, and turns its flat side any way.
            var (rootX, rootZ) = (away * cos, away * sin);
            var tipOut = lean * (0.5 + Chance(2));
            var tall = 0.62 + (0.38 * Chance(3));
            var (acrossSin, acrossCos) = Math.SinCos(2 * Math.PI * Chance(4));
            var before = (-1, -1);
            for (var joint = 0; joint <= joints; joint++)
            {
                var up = joint / (double)joints;
                var bent = Math.Pow(up, 1.6) * tipOut;
                var (x, z) = (rootX + (bent * cos), rootZ + (bent * sin));
                var y = tall * (up - (joints > 1 ? 0.16 * up * up : 0));
                // As the two above change with the height.
                var (goesOut, goesUp) = (1.6 * Math.Pow(Math.Max(up, 0.05), 0.6) * tipOut, tall * (1 - (joints > 1 ? 0.32 * up : 0)));
                var goes = new Vec(goesOut * cos, goesUp, goesOut * sin).Unit();
                var wide = halfWide * (isBlunt ? 1 - (0.8 * up) : 1 - up);
                int Point(double side)
                {
                    ways.AddRange([(float)goes.X, (float)goes.Y, (float)goes.Z]);
                    return builder.Vertex((float)(x + (side * wide * acrossCos)), (float)y, (float)(z + (side * wide * acrossSin)), (float)(side * acrossCos), (float)up, (float)(side * acrossSin));
                }

                if (joint == joints && !isBlunt)
                {
                    builder.Triangle(before.Item1, before.Item2, Point(0));
                }
                else
                {
                    var now = (Point(-1), Point(1));
                    if (joint > 0)
                    {
                        builder.Triangle(before.Item1, before.Item2, now.Item2);
                        builder.Triangle(before.Item1, now.Item2, now.Item1);
                    }

                    before = now;
                }
            }
        }

        return new HighlandTuft(builder.Build(), [.. ways], halfWide);
    }
}
