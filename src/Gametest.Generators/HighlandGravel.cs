namespace Gametest.Generators;

/// <summary>A cell of small stones, in the order in which they are taken away as the camera goes: the first of them stay the longest.</summary>
/// <param name="X">The cell's middle.</param>
/// <param name="Y">The height of the ground there.</param>
/// <param name="Z">The cell's middle.</param>
/// <param name="Shape">Which of <see cref="HighlandStone"/>'s small shapes they all are; the same cell has another sort too, and the next cell others.</param>
/// <param name="Numbers">Sixteen numbers a stone, as in <see cref="HighlandRockGroup"/>, but for the third of the last four: that is its place in the order, 0 to 1.</param>
public sealed record HighlandPebbles(double X, double Y, double Z, int Shape, float[] Numbers)
{
    /// <summary>How many stones there are.</summary>
    public int Count => Numbers.Length / HighlandRockGroup.NumbersEach;
}

/// <summary>
/// The gravel of the highland place that stands up from the ground at one's feet: stones from a thumb's size to a fist's, where the ground's picture shows gravel and a little way
/// out over its edges, so that no edge is seen. They are gone some fifteen metres off, where the picture is enough.
/// </summary>
public static class HighlandGravel
{
    /// <summary>The side of a cell.</summary>
    public const double CellMetres = 4;

    /// <summary>The middle of where they are laid, along x and z, and how far out: where one walks.</summary>
    public static readonly (double X, double Z, double Reach) Laid = (3, -16, 42);

    private const double Step = 0.18;

    /// <summary>How many shapes there are among the stones of one cell.</summary>
    internal const int Sorts = 2;

    /// <summary>All of them, cell by cell.</summary>
    public static IReadOnlyList<HighlandPebbles> Lay(IHighlandLie ground, HighlandCover cover, int seed, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(cover);
        var half = (int)Math.Ceiling(Laid.Reach / CellMetres);
        var laid = new HighlandPebbles?[Sorts * 4 * half * half];
        Parallel.For(0, laid.Length, new ParallelOptions { CancellationToken = given }, i =>
        {
            var (c, sort) = (i / Sorts, i % Sorts);
            var (west, south) = (Laid.X + (((c % (2 * half)) - half) * CellMetres), Laid.Z + (((c / (2 * half)) - half) * CellMetres));
            var (x, z) = (west + (CellMetres / 2), south + (CellMetres / 2));
            if (Math.Pow(x - Laid.X, 2) + Math.Pow(z - Laid.Z, 2) > Laid.Reach * Laid.Reach)
            {
                return;
            }

            var shape = ShapeOf(HighlandStone.Chance(c, seed + 31), sort);
            laid[i] = LayCell(ground, cover, west, south, shape, sort, seed + 17 + (c * 7919));
        });
        return [.. laid.OfType<HighlandPebbles>()];
    }

    /// <summary>Which of the small shapes a sort of stones in a cell has, by the cell's number of chance, 0 to 1.</summary>
    internal static int ShapeOf(double chance, int sort)
    {
        const int kinds = HighlandStone.Shapes - HighlandStone.FirstSmall;
        return HighlandStone.FirstSmall + (((int)(chance * (kinds - 1e-6)) + (4 * sort)) % kinds);
    }

    /// <summary>One sort of stones in one cell, or null where there are none; only where it is within, if that is given.</summary>
    internal static HighlandPebbles? LayCell(IHighlandLie ground, HighlandCover cover, double west, double south, int shape, int sort, int seed, Func<double, double, bool>? isWithin = null)
    {
        var side = (int)(CellMetres / Step);
        var stones = new List<(double Order, float[] Numbers)>();
        for (var n = sort; n < side * side; n += Sorts)
        {
            double Chance(int row) => HighlandStone.Chance((n * 8) + row, seed);
            var (x, z) = (west + (((n % side) + Chance(0)) * Step), south + (((n / side) + Chance(1)) * Step));
            if (isWithin?.Invoke(x, z) == false)
            {
                continue;
            }

            var seen = cover.At(x, z);
            // Those that have been trodden or driven on are in the ground.
            if (Chance(2) > seen.Stony * (1 - (0.75 * seen.Mark.Bare)) || seen.Mark.Burnt > 0.4)
            {
                continue;
            }

            var size = 0.014 + (0.058 * Math.Pow(Chance(3), 2.6));
            var (sin, cos) = Math.SinCos(2 * Math.PI * Chance(4));
            var high = size * (0.75 + (0.5 * Chance(5)));
            var red = ground.Lie(x, z).Scree;
            var height = ground.Drawn(x, z).Height + (high * HighlandStone.HalfHeight(shape) * 0.35);
            stones.Add((Chance(6),
            [
                (float)(size * cos), 0, (float)(size * sin), (float)x,
                0, (float)high, 0, (float)height,
                (float)(-size * sin), 0, (float)(size * cos), (float)z,
                (float)Chance(7), Chance(5) < red ? 1 : 0, (float)Chance(6), (float)size,
            ]));
        }

        const double middle = CellMetres / 2;
        return stones.Count == 0
            ? null
            : new HighlandPebbles(west + middle, ground.Drawn(west + middle, south + middle).Height, south + middle, shape, [.. stones.OrderBy(s => s.Order).SelectMany(s => s.Numbers)]);
    }
}
