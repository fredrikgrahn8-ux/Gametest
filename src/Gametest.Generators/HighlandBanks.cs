using Gametest.Logic.Things;

namespace Gametest.Generators;

/// <summary>
/// The earth against what stands in the highland place: pushed up round the crates that were set down hard, round the corners of the plates that fell, and gathered by the wind against the
/// silo's legs. A low bank round each, uneven, highest against the thing and running out into the ground.
/// </summary>
public static class HighlandBanks
{
    // Across a bank, from under the thing and out: how far from its side, as a share of the bank's breadth, and how much of its height is there.
    private static readonly (double Out, double High)[] Across = [(-0.3, 0.9), (0.02, 1), (0.16, 0.92), (0.36, 0.55), (0.62, 0.2), (1, -0.12)];

    private static readonly (int, int)[] Corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)];

    /// <summary>All of them as one mesh in the place's own coordinates.</summary>
    /// <param name="ground">The ground, drawn.</param>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="yard">The silo that they are round.</param>
    public static Mesh Build(IHighlandLie ground, HighlandField chance, HighlandYard yard)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(chance);
        ArgumentNullException.ThrowIfNull(yard);
        var builder = new MeshBuilder();
        foreach (var (outline, high, broad) in Footprints(yard))
        {
            Round(builder, ground, chance, outline, high, broad);
        }

        return builder.Build();
    }

    /// <summary>What stands on the ground, by the outline of its foot, counter-clockwise as x and z are drawn on paper; and how high and how broad the bank round it is.</summary>
    internal static IEnumerable<((double X, double Z)[] Outline, double High, double Broad)> Footprints(HighlandYard yard)
    {
        var crateSides = CrateMeasures.Of(CrateRecipe.First);
        foreach (var crate in yard.Crates)
        {
            yield return (Box(crate.X, crate.Z, crateSides.WidthMm / 2000.0, crateSides.DepthMm / 2000.0, crate.Turn), 0.075, 0.2);
        }

        var turn = yard.Turn * Math.PI / 180;
        var (sin, cos) = Math.SinCos(turn);
        (double X, double Z) Placed(double x, double z) => ((x * cos) + (z * sin), (z * cos) - (x * sin));
        foreach (var (i, k) in Corners)
        {
            var (x, z) = Placed(i * HighlandStead.LegMetres, k * HighlandStead.LegMetres);
            yield return (Box(x, z, 0.085, 0.085, turn), 0.13, 0.34);
        }

        foreach (var piece in SiloForm.CutPieces)
        {
            // The corner that a fallen plate stands on.
            var low = piece.Now.OrderBy(p => p.Y).First();
            if (low.Y < 0.2)
            {
                var (x, z) = Placed(low.X, low.Z);
                yield return (Box(x, z, 0.2, 0.05, turn), 0.13, 0.26);
            }
        }
    }

    private static (double X, double Z)[] Box(double x, double z, double halfWide, double halfDeep, double turn)
    {
        var (sin, cos) = Math.SinCos(turn);
        return [.. Corners.Select(c => (x + (c.Item1 * halfWide * cos) + (c.Item2 * halfDeep * sin), z + (c.Item2 * halfDeep * cos) - (c.Item1 * halfWide * sin)))];
    }

    private static void Round(MeshBuilder builder, IHighlandLie ground, HighlandField chance, (double X, double Z)[] outline, double high, double broad)
    {
        // Points along the outline, each with the way out from it; three more at each corner, that the bank goes round.
        var points = new List<(double X, double Z, double OutX, double OutZ)>();
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b, c) = (outline[i], outline[(i + 1) % outline.Length], outline[(i + 2) % outline.Length]);
            var (one, next) = (Out(a, b), Out(b, c));
            var steps = Math.Max((int)(Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Z - a.Z, 2)) / 0.045), 2);
            points.AddRange(Enumerable.Range(0, steps).Select(s => (a.X + ((b.X - a.X) * s / steps), a.Z + ((b.Z - a.Z) * s / steps), one.X, one.Z)));
            for (var turn = 0; turn < 4; turn++)
            {
                var share = turn / 4.0;
                var (x, z) = (one.X + (share * (next.X - one.X)), one.Z + (share * (next.Z - one.Z)));
                var length = Math.Sqrt((x * x) + (z * z));
                points.Add((b.X, b.Z, x / length, z / length));
            }
        }

        var places = new Vec[points.Count, Across.Length];
        for (var i = 0; i < points.Count; i++)
        {
            var (x, z, outX, outZ) = points[i];
            var (large, small) = (chance.At(x / 2.3, z / 2.3), chance.At(z / 0.55, x / 0.55));
            // Here it is thick, and there hardly anything.
            var thick = Math.Clamp(0.15 + (1.5 * (large.X - 0.25)) + (0.5 * (small.Y - 0.5)), 0.12, 1.25);
            for (var k = 0; k < Across.Length; k++)
            {
                var far = broad * Across[k].Out * (Across[k].Out > 0 ? 0.6 + (0.7 * thick) : 1);
                var (px, pz) = (x + (far * outX), z + (far * outZ));
                var lump = 0.75 + (0.5 * chance.At(px / 0.7, pz / 0.7).Z);
                places[i, k] = new Vec(px, ground.Drawn(px, pz).Height + (high * thick * lump * Across[k].High) - 0.004, pz);
            }
        }

        var first = new int[points.Count, Across.Length];
        for (var i = 0; i < points.Count; i++)
        {
            var (before, after) = ((i + points.Count - 1) % points.Count, (i + 1) % points.Count);
            for (var k = 0; k < Across.Length; k++)
            {
                var along = places[after, k] - places[before, k];
                var across = places[i, Math.Min(k + 1, Across.Length - 1)] - places[i, Math.Max(k - 1, 0)];
                var normal = across.Cross(along).Unit();
                normal = normal.Y < 0 ? normal * -1 : normal;
                var at = places[i, k];
                first[i, k] = builder.Vertex((float)at.X, (float)at.Y, (float)at.Z, (float)normal.X, (float)normal.Y, (float)normal.Z);
            }
        }

        for (var i = 0; i < points.Count; i++)
        {
            var next = (i + 1) % points.Count;
            for (var k = 0; k + 1 < Across.Length; k++)
            {
                Up(builder, places, first, (i, k), (next, k), (next, k + 1));
                Up(builder, places, first, (i, k), (next, k + 1), (i, k + 1));
            }
        }

        static (double X, double Z) Out((double X, double Z) a, (double X, double Z) b)
        {
            var length = Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Z - a.Z, 2));
            return ((b.Z - a.Z) / length, -(b.X - a.X) / length);
        }
    }

    /// <summary>A triangle that looks upwards, whichever way its corners were given.</summary>
    private static void Up(MeshBuilder builder, Vec[,] places, int[,] first, (int I, int K) a, (int I, int K) b, (int I, int K) c)
    {
        var up = (places[b.I, b.K] - places[a.I, a.K]).Cross(places[c.I, c.K] - places[a.I, a.K]).Y;
        if (Math.Abs(up) < 1e-9)
        {
            return;
        }

        var (one, two) = up > 0 ? (b, c) : (c, b);
        builder.Triangle(first[a.I, a.K], first[one.I, one.K], first[two.I, two.K]);
    }
}
