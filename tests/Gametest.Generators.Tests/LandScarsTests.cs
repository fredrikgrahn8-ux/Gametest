namespace Gametest.Generators.Tests;

public class LandScarsTests
{
    internal static readonly LandScars Scars = new(LandGroundTests.World, new HighlandField(HighlandGround.TrialSeed));

    private static readonly LandGround World = LandGroundTests.World;

    /// <summary>The rules know nothing of a crater, so it is only where their ground is a hollow all round already.</summary>
    [Fact]
    public void ACraterLiesInAHollowOfTheGroundsOwn()
    {
        Assert.InRange(Scars.Craters.Count, 12, LandScars.Count);
        Assert.All(Scars.Craters, c =>
        {
            var middle = World.Drawn(c.X, c.Z).Height;
            var round = Enumerable.Range(0, 24).Select(i => World.Drawn(c.X + (c.Radius * Math.Cos(i * Math.PI / 12)), c.Z + (c.Radius * Math.Sin(i * Math.PI / 12))).Height).ToArray();
            Assert.True(round.Average() > middle + 0.3, $"{c}: {round.Average() - middle:0.00} m");
            Assert.True(round.Count(h => h > middle) >= 20, $"{c}: lower on {round.Count(h => h <= middle)} sides");
        });
    }

    [Fact]
    public void NoTwoCratersLieInEachOther() =>
        Assert.All(from a in Scars.Craters from b in Scars.Craters where a != b select (a, b), p => Assert.True(Math.Sqrt(Math.Pow(p.a.X - p.b.X, 2) + Math.Pow(p.a.Z - p.b.Z, 2)) > p.a.Radius + p.b.Radius));

    [Fact]
    public void TheRimIsARingAndTheMiddleHasNone()
    {
        foreach (var c in Scars.Craters)
        {
            Assert.InRange(Scars.At(c.X, c.Z).Rim, 0, 0.05);
            var ring = Enumerable.Range(0, 72).Select(i => Enumerable.Range(14, 13).Max(r => Scars.At(c.X + (c.Radius * r / 20 * Math.Cos(i * Math.PI / 36)), c.Z + (c.Radius * r / 20 * Math.Sin(i * Math.PI / 36))).Rim)).ToArray();
            Assert.True(ring.Count(r => r > 0.4) > 20, $"{c}: {ring.Count(r => r > 0.4)} of 72");
        }
    }

    [Fact]
    public void MostOfTheLandHasNothingOfIt()
    {
        var all = Enumerable.Range(0, 40_000).Select(i => Scars.At((3900 * HighlandStone.Chance(i, 11)) - 1950, (3900 * HighlandStone.Chance(i, 12)) - 1950)).ToArray();
        Assert.All(all, s => Assert.All(new[] { s.Rim, s.Glass, s.Bed, s.Vein }, v => Assert.InRange(v, 0, 1)));
        double Share(Func<LandScar, double> of) => all.Count(s => of(s) > 0.4) / (double)all.Length;
        Assert.InRange(Share(s => s.Rim), 0.002, 0.06);
        Assert.InRange(Share(s => s.Glass), 0.001, 0.05);
        Assert.InRange(Share(s => s.Bed), 0.02, 0.2);
        Assert.InRange(Share(s => s.Vein), 0.002, 0.04);
    }

    [Fact]
    public void NoCraterIsWhereSomethingIsBuilt()
    {
        var first = Scars.Craters[0];
        var built = new LandPlace((first.X, first.Z), 20, (x, z) => Math.Max(Math.Abs(x - first.X), Math.Abs(z - first.Z)) - 20);
        Assert.All(new LandScars(World, new HighlandField(HighlandGround.TrialSeed), [built]).Craters, c => Assert.True(built.Away(c.X, c.Z) > c.Radius));
    }

    [Fact]
    public void TheMapHoldsWhatIsThere()
    {
        var bytes = Scars.Bytes();
        var each = 2 * World.Half / LandScars.Size;
        foreach (var i in Enumerable.Range(0, 200).Select(i => (int)(HighlandStone.Chance(i, 3) * LandScars.Size * (LandScars.Size - 1))))
        {
            var here = Scars.At(World.West - (World.Step / 2) + (((i % LandScars.Size) + 0.5) * each), World.West - (World.Step / 2) + (((i / LandScars.Size) + 0.5) * each));
            Assert.Equal(here.Rim * 255, bytes[4 * i], 0.51);
            Assert.Equal(here.Vein * 255, bytes[(4 * i) + 3], 0.51);
        }
    }
}

public class LandFungusTests
{
    [Fact]
    public void EachFormIsLowAndClosedAndSeenFromOutside()
    {
        for (var i = 0; i < LandFungus.Sorts * LandFungus.FormsEach; i++)
        {
            var form = LandFungus.Build(i / LandFungus.FormsEach, i % LandFungus.FormsEach);
            Assert.InRange(form.High, 0.05f, 0.6f);
            Assert.InRange(form.Wide, 0.3f, 0.7f);
            Assert.InRange(form.Mesh.Indices.Length / 3, 100, 1500);
            Assert.True(LandFungus.Build(i / LandFungus.FormsEach, i % LandFungus.FormsEach, isFar: true).Mesh.Indices.Length < 0.55 * form.Mesh.Indices.Length);
            Assert.Equal(form.Mesh.Positions.Length / 3 * 4, form.Colours.Length);
            // What is highest of it looks up.
            var top = Enumerable.Range(0, form.Mesh.Positions.Length / 3).MaxBy(p => form.Mesh.Positions[(3 * p) + 1]);
            Assert.True(form.Mesh.Normals[(3 * top) + 1] > 0.3f, $"form {i}: {form.Mesh.Normals[(3 * top) + 1]}");
        }
    }
}
