using System.Numerics;
using Gametest.Logic.Things;

namespace Gametest.Generators.Tests;

public class GearFormTests
{
    public static readonly TheoryData<string> Kinds = ["torch", "tool", "pack", "cassette", "buoy"];

    private static CrateRecipe Recipe(string kind) => kind switch { "torch" => GearThings.CuttingTorch, "tool" => GearThings.TestTool, "pack" => CellThings.Pack, _ => CellThings.Cassette };

    private static ThingRules Rules(string kind) => new(kind == "buoy" ? BuoyForm.Build() : GearForm.Build(Recipe(kind)));

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryBodyIsSoundAndThereAreNotTooManyTriangles(string kind)
    {
        var rules = Rules(kind);
        ThingRules.None(rules.Unsound());
        Assert.InRange(rules.Triangles, 100, kind == "buoy" ? BuoyForm.MostTriangles : GearForm.MostTriangles);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void NothingFloats(string kind) => ThingRules.None(Rules(kind).Floating());

    [Theory]
    [InlineData("torch")]
    [InlineData("tool")]
    [InlineData("pack")]
    [InlineData("cassette")]
    public void ItFillsTheBoxThatTheRulesGiveIt(string kind)
    {
        var measures = CrateMeasures.Of(Recipe(kind));
        var (min, max) = Rules(kind).Box;
        var half = new Vector3(measures.WidthMm, 0, measures.DepthMm) / 2000;
        var high = measures.HeightMm / 1000f * Vector3.UnitY;
        Assert.True((min + half).Length() < 0.0015f && (max - half - high).Length() < 0.0015f, $"{min} to {max}, and not {-half} to {half + high}");
    }

    [Fact]
    public void AnythingElseIsACrateAsBefore() =>
        Assert.Equal(CrateForm.Build(CrateRecipe.First).Select(p => p.Name), GearForm.Build(CrateRecipe.First).Select(p => p.Name));

    [Fact]
    public void TheBuoyIsAsHighAsTheMatchsPostAndHidesNobody()
    {
        var points = BuoyForm.Build().SelectMany(p => MeshAssert.Positions(p.Mesh)).ToArray();
        Assert.InRange(points.Max(p => p.Y), 2.28f, 2.33f);
        Assert.All(points.Where(p => p.Y > LandGrowth.HighestMetres), p => Assert.InRange(new Vector2(p.X, p.Z).Length(), 0, 0.18f));
    }

    [Theory]
    [InlineData(0, null, "closed")]
    [InlineData(1, 70, "casing-open")]
    [InlineData(3, 70, "lock-open")]
    [InlineData(3, null, "lock-open")]
    [InlineData(3, 0, "lock-broken")]
    [InlineData(7, 70, "vessel-free")]
    [InlineData(15, 70, "vessel-gone")]
    public void TheSiloIsSeenAsTheJobTellsIt(int done, int? lockNow, string name) =>
        Assert.Equal(SiloState.Named.Single(n => n.Name == name).State, SiloState.Of(done, lockNow));

    [Fact]
    public void ABrokenLockIsSeenUntilItIsMended()
    {
        Assert.Equal(new SiloState(true, SiloLock.Broken, SiloVessel.Gone), SiloState.Of(15, 0));
        Assert.Equal(new SiloState(true, SiloLock.Open, SiloVessel.Gone), SiloState.Of(15, 50));
        // The vessel may be freed before the lock.
        Assert.Equal(new SiloState(true, SiloLock.Shut, SiloVessel.Free), SiloState.Of(5, 70));
        // And what cannot be is seen as the nearest that can.
        Assert.Equal(SiloState.Closed, SiloState.Of(2, 70));
        Assert.Equal(new SiloState(true, SiloLock.Open, SiloVessel.Gone), SiloState.Of(9, 70));
    }
}
