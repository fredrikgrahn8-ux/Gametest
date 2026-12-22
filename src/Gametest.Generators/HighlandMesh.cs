namespace Gametest.Generators;

/// <summary>One piece of the highland place's ground.</summary>
/// <param name="Mesh">Its form.</param>
/// <param name="Traits">
/// Four bytes a vertex for the ground's shader: how much of a hollow it lies in (128 is even ground), how open it is to the sky, how much of the
/// red rock is bare, and one that is free.
/// </param>
/// <param name="IsFar">Whether it is beyond the place itself, where nothing stands.</param>
public sealed record HighlandPatch(Mesh Mesh, byte[] Traits, bool IsFar);

/// <summary>
/// The highland place's ground as triangles: rings round the silo, each cut into cells about as broad as they are deep, small near by
/// and larger the farther away. It is in pieces, so that what is behind the camera is not drawn.
/// </summary>
public sealed class HighlandMesh
{
    private const int Sectors = 12;

    // From a ring's number of cells to twice as many: so far out.
    private static readonly (double From, int Cells)[] Bands = [(0, 60), (8, 120), (24, 240), (480, 480)];

    // The place itself in one piece, what lies round it in twelve, and what is far away in twelve more.
    private const double NearMetres = 24;
    private const double FarMetres = 480;

    private readonly double[] radii;
    private readonly int[] cells;
    private readonly float[][] heights;
    private readonly HighlandGround ground;

    /// <summary>Works out the ground; it takes about a second of one processor, and any thread can do it.</summary>
    public HighlandMesh(HighlandGround ground, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(ground);
        this.ground = ground;
        radii = [.. Rings()];
        cells = [.. radii.Select(r => Bands.Last(b => r >= b.From - 1e-9).Cells)];
        heights = new float[radii.Length][];
        var options = new ParallelOptions { CancellationToken = given };
        Parallel.For(0, radii.Length, options, i => heights[i] = [.. Enumerable.Range(0, cells[i]).Select(k =>
        {
            var (x, z) = At(i, k);
            return (float)ground.Height(x, z);
        })]);
        var patches = new HighlandPatch[1 + (2 * Sectors)];
        var near = Array.FindIndex(radii, r => r >= NearMetres - 1e-9);
        var far = Array.FindIndex(radii, r => r >= FarMetres - 1e-9);
        Parallel.For(0, patches.Length, options, i => patches[i] = i == 0
            ? Patch(0, near, 0, Sectors, false)
            : i <= Sectors ? Patch(near, far, i - 1, 1, false) : Patch(far, radii.Length - 1, i - 1 - Sectors, 1, true));
        Patches = patches;
    }

    /// <summary>The pieces.</summary>
    public IReadOnlyList<HighlandPatch> Patches { get; }

    /// <summary>The drawn ground at a point: its height, which between the vertices is a little off the ground's own, and its slope along x and z.</summary>
    public (float Height, float RiseX, float RiseZ) Drawn(double x, double z)
    {
        const double step = 0.12;
        var here = DrawnHeight(x, z);
        return (here, (float)((DrawnHeight(x + step, z) - DrawnHeight(x - step, z)) / (2 * step)), (float)((DrawnHeight(x, z + step) - DrawnHeight(x, z - step)) / (2 * step)));
    }

    /// <summary>The rings' distances from the middle, the first of them the middle itself.</summary>
    private static IEnumerable<double> Rings()
    {
        yield return 0;
        var r = 0.4;
        foreach (var end in Bands.Skip(1).Select(b => b.From).Append(HighlandGround.EndMetres))
        {
            while (r < end - (0.4 * Step(r)))
            {
                yield return r;
                r += Step(r);
            }

            r = end;
        }

        yield return HighlandGround.EndMetres;

        // Up to the rise and a little behind it cells are small enough for its crest to be round.
        static double Step(double r) => r < 70 ? Math.Clamp(0.045 * r, 0.45, 1.2) : r < FarMetres ? 0.055 * r : 0.085 * r;
    }

    private (double X, double Z) At(int ring, int cell)
    {
        var (sin, cos) = Math.SinCos(2 * Math.PI * cell / cells[ring]);
        return (radii[ring] * sin, radii[ring] * cos);
    }

    private float DrawnHeight(double x, double z)
    {
        var r = Math.Sqrt((x * x) + (z * z));
        var ring = Math.Clamp(Array.BinarySearch(radii, r) is var i && i < 0 ? ~i - 1 : i, 0, radii.Length - 2);
        // As the triangles lie: first along both rings, then between them. The two differ by less than a cell's own twist.
        var turn = Math.Atan2(x, z) / (2 * Math.PI);
        var across = Math.Clamp((r - radii[ring]) / (radii[ring + 1] - radii[ring]), 0, 1);
        return (float)((Along(ring) * (1 - across)) + (Along(ring + 1) * across));

        double Along(int of)
        {
            var at = (turn - Math.Floor(turn)) * cells[of];
            var cell = (int)at;
            var row = heights[of];
            return (row[cell % row.Length] * (1 - (at - cell))) + (row[(cell + 1) % row.Length] * (at - cell));
        }
    }

    /// <summary>The rings from one to another, in some of the sectors.</summary>
    private HighlandPatch Patch(int first, int last, int sector, int sectors, bool isFar)
    {
        var builder = new MeshBuilder();
        var traits = new List<byte>();
        var rows = new int[last - first + 1];
        for (var ring = first; ring <= last; ring++)
        {
            rows[ring - first] = traits.Count / 4;
            var count = cells[ring] / Sectors * sectors;
            for (var k = 0; k <= count; k++)
            {
                var cell = (sector * (cells[ring] / Sectors)) + k;
                Vertex(ring, cell % cells[ring], builder, traits);
            }
        }

        for (var ring = first; ring < last; ring++)
        {
            var (inner, outer) = (rows[ring - first], rows[ring + 1 - first]);
            var count = cells[ring] / Sectors * sectors;
            var twice = cells[ring + 1] > cells[ring];
            for (var k = 0; k < count; k++)
            {
                if (twice)
                {
                    var o = outer + (2 * k);
                    builder.Triangle(inner + k, o, o + 1);
                    builder.Triangle(inner + k, o + 1, inner + k + 1);
                    builder.Triangle(inner + k + 1, o + 1, o + 2);
                }
                else
                {
                    builder.Triangle(inner + k, outer + k, outer + k + 1);
                    if (ring > 0)
                    {
                        builder.Triangle(inner + k, outer + k + 1, inner + k + 1);
                    }
                }
            }
        }

        return new HighlandPatch(builder.Build(), [.. traits], isFar);
    }

    private void Vertex(int ring, int cell, MeshBuilder builder, List<byte> traits)
    {
        var (x, z) = At(ring, cell);
        var here = heights[ring][cell];
        // As far to the sides as the cells are, so that no more is shaded than there is form for.
        var side = Math.Max(0.35, 0.5 * 2 * Math.PI * radii[ring] / cells[ring]);
        var riseX = (ground.Height(x + side, z) - ground.Height(x - side, z)) / (2 * side);
        var riseZ = (ground.Height(x, z + side) - ground.Height(x, z - side)) / (2 * side);
        var length = Math.Sqrt(1 + (riseX * riseX) + (riseZ * riseZ));
        builder.Vertex((float)x, here, (float)z, (float)(-riseX / length), (float)(1 / length), (float)(-riseZ / length));

        var reach = Math.Max(2.5, 2 * side);
        var (round, open) = (0.0, 0.0);
        const int ways = 8;
        for (var i = 0; i < ways; i++)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * i / ways);
            round += (ground.Height(x + (reach * sin), z + (reach * cos)) - here) / reach / ways;
            var steepest = 0.0;
            foreach (var far in stackalloc[] { 0.5, 1.2, 3.0 })
            {
                var d = far * reach;
                steepest = Math.Max(steepest, (ground.Height(x + (d * sin), z + (d * cos)) - here) / d);
            }

            open += 1 - (steepest / Math.Sqrt(1 + (steepest * steepest)));
        }

        traits.AddRange([Byte(0.5 + (2 * round)), Byte(open / ways), Byte(ground.RedRock(x, z)), 0]);
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);
}
