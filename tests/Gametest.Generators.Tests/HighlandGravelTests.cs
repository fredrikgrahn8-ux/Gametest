namespace Gametest.Generators.Tests;

public class HighlandGravelTests
{
    private const int Each = HighlandRockGroup.NumbersEach;
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly HighlandMesh Mesh = new(new HighlandGround(HighlandGround.TrialSeed));
    private static readonly HighlandCover Cover = new(Mesh, Chance, new HighlandMarks(Chance, HighlandYard.Bench));
    private static readonly IReadOnlyList<HighlandPebbles> Laid = HighlandGravel.Lay(Mesh, Cover, HighlandGround.TrialSeed);

    private static IEnumerable<(double X, double Y, double Z, double Order, double Size)> Stones(HighlandPebbles cell) =>
        Enumerable.Range(0, cell.Count).Select(i => i * Each).Select(i => ((double)cell.Numbers[i + 3], (double)cell.Numbers[i + 7], (double)cell.Numbers[i + 11], (double)cell.Numbers[i + 14], (double)cell.Numbers[i + 15]));

    [Fact]
    public void EachLiesInTheGroundWhereGravelIsSeen() => Assert.All(Laid, cell => Assert.All(Stones(cell).Where((_, i) => i % 5 == 0), s =>
    {
        var (over, half) = (s.Y - Mesh.Drawn(s.X, s.Z).Height, 1.3 * s.Size * HighlandStone.HalfHeight(cell.Shape));
        Assert.InRange(over, 0, 0.5 * half);
        Assert.InRange(s.Size, 0.013, 0.073);
        Assert.True(Cover.At(s.X, s.Z).Stony > 0);
        Assert.InRange(Math.Max(Math.Abs(s.X - cell.X), Math.Abs(s.Z - cell.Z)), 0, (HighlandGravel.CellMetres / 2) + 1e-3);
    }));

    [Fact]
    public void ItLiesWhereThereIsGravelAndNotInTheTurf()
    {
        var stones = Laid.SelectMany(Stones).Select(s => Cover.At(s.X, s.Z)).ToArray();
        Assert.InRange(stones.Length, 20_000, 120_000);
        Assert.True(stones.Count(s => s.Grown > 0.7) < 0.12 * stones.Length);
        // But a few over the edge, or the edge would be seen.
        Assert.True(stones.Count(s => s.Grown > 0.3) > 0.03 * stones.Length);
    }

    [Fact]
    public void TheyAreTakenAwayInOrderAndTwoSortsLieInOneCell()
    {
        Assert.All(Laid, cell => Assert.Equal(Stones(cell).Select(s => s.Order).Order(), Stones(cell).Select(s => s.Order)));
        Assert.All(Laid.GroupBy(c => (c.X, c.Z)).Where(g => g.Count() > 1), g => Assert.Equal(g.Count(), g.Select(c => c.Shape).Distinct().Count()));
        Assert.All(Laid, cell => Assert.InRange(cell.Shape, HighlandStone.FirstSmall, HighlandStone.Shapes - 1));
    }
}
