namespace Gametest.Generators.Tests;

public class HighlandGrassTests
{
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly HighlandGround Ground = new(HighlandGround.TrialSeed);
    private static readonly HighlandMesh Mesh = new(Ground);
    private static readonly HighlandCover Cover = new(Mesh, Chance, new HighlandMarks(Chance, HighlandYard.Bench));
    private static readonly IReadOnlyList<HighlandTufts> Sown = HighlandGrass.Sow(Mesh, Cover, Chance, HighlandGround.TrialSeed);

    private static IEnumerable<(double X, double Y, double Z, double High, double Order)> Tufts(HighlandTufts cell) => Enumerable.Range(0, cell.Count)
        .Select(i => i * HighlandTufts.NumbersEach).Select(i => ((double)cell.Numbers[i + 3], (double)cell.Numbers[i + 7], (double)cell.Numbers[i + 11], (double)cell.Numbers[i + 5], (double)cell.Numbers[i + 16]));

    [Fact]
    public void EachStandsOnTheGroundAndWhereGrassIsSeen() => Assert.All(Sown, cell => Assert.All(Tufts(cell).Where((_, i) => i % 7 == 0), t =>
    {
        Assert.InRange(t.Y - Mesh.Drawn(t.X, t.Z).Height, -0.02, 0);
        var seen = Cover.At(t.X, t.Z);
        Assert.True(seen.Grown > 0 || seen.Mark.Lush > 0);
        Assert.InRange(t.High, 0.02, 0.75);
    }));

    [Fact]
    public void ThereIsEnoughAndNotTooMuch()
    {
        Assert.InRange(Sown.Where(c => !c.IsTall).Sum(c => c.Count), 40_000, 130_000);
        Assert.InRange(Sown.Where(c => c.IsTall).Sum(c => c.Count), 800, 9_000);
    }

    [Fact]
    public void TheyAreTakenAwayInOrderAndEvenlyOverTheCell() => Assert.All(Sown.Where(c => c.Count > 400), cell =>
    {
        var tufts = Tufts(cell).ToArray();
        Assert.Equal(tufts.Select(t => t.Order).Order(), tufts.Select(t => t.Order));
        var fourth = tufts.Take(tufts.Length / 4).ToArray();
        Assert.InRange(fourth.Average(t => t.X) - tufts.Average(t => t.X), -0.9, 0.9);
        Assert.InRange(fourth.Average(t => t.Z) - tufts.Average(t => t.Z), -0.9, 0.9);
    });

    [Fact]
    public void ATuftIsAFewTriangles()
    {
        Assert.InRange(HighlandGrass.ShortTuft().Mesh.Indices.Length / 3, 5, 12);
        Assert.InRange(HighlandGrass.TallTuft().Mesh.Indices.Length / 3, 15, 100);
        Assert.All(new[] { HighlandGrass.ShortTuft(), HighlandGrass.NearTuft(), HighlandGrass.TallTuft() }, t =>
        {
            Assert.Equal(t.Mesh.Positions.Length, t.Ways.Length);
            Assert.All(t.Ways.Chunk(3), w => Assert.InRange(Math.Sqrt((w[0] * w[0]) + (w[1] * w[1]) + (w[2] * w[2])), 0.999, 1.001));
        });
        Assert.InRange(HighlandGrass.TallTuft().Mesh.Positions.Where((_, i) => i % 3 == 1).Max(), 0.6f, 1f);
    }

    [Fact]
    public void ALowSunThrowsTheRisesShadowAwayFromIt()
    {
        var shade = new HighlandShade(Ground);
        static int At(double x, double z) => ((int)((z + HighlandShade.HalfMetres) / 1.25) * HighlandShade.Size) + (int)((x + HighlandShade.HalfMetres) / 1.25);
        // From the south-east, over the rise, five degrees up: the hollow's southern side is dark and the rise's far side light.
        var low = shade.Towards(0.34 * 0.996, 0.087, -0.94 * 0.996);
        Assert.InRange(low[At(5, -17)], 0, 90);
        Assert.InRange(low[At(15, -42)], 200, 255);
        Assert.InRange(low[At(300, 300)], 250, 255);
        // And from the other three sides it is the other sides that are dark: what lies behind the red edge in the north-east when the sun is in the south-west.
        var evening = shade.Towards(-0.7071 * 0.996, 0.087, -0.7071 * 0.996);
        var morning = shade.Towards(0.7071 * 0.996, 0.087, 0.7071 * 0.996);
        Assert.InRange(morning[At(20, 20)], 0, 60);
        Assert.InRange(evening[At(20, 20)], 200, 255);
        Assert.All(shade.Towards(0.1, 0.99, 0.1), b => Assert.Equal(255, b));
        Assert.Equal(low, new HighlandShade(Ground).Towards(0.34 * 0.996, 0.087, -0.94 * 0.996));
    }
}
