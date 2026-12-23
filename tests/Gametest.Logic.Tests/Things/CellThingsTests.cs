using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class CellThingsTests
{
    [Fact]
    public void ThePackIsItsSixNumbers()
    {
        var r = CellThings.Pack;
        Assert.Equal(200, r.WidthMm);
        Assert.Equal(200, r.DepthMm);
        Assert.Equal(150, r.HeightMm);
        Assert.Equal(30, r.WallMm);
        Assert.Equal(900, r.DensityKgM3);
        Assert.Equal(3, r.Seed);
    }

    [Fact]
    public void TheCassetteIsItsSixNumbers()
    {
        var r = CellThings.Cassette;
        Assert.Equal(400, r.WidthMm);
        Assert.Equal(300, r.DepthMm);
        Assert.Equal(200, r.HeightMm);
        Assert.Equal(30, r.WallMm);
        Assert.Equal(900, r.DensityKgM3);
        Assert.Equal(4, r.Seed);
    }

    [Fact]
    public void ThePackAndTheCassetteAreTheirKinds()
    {
        Assert.Equal(ThingKind.Pack, CellThings.KindOf(CellThings.Pack));
        Assert.Equal(ThingKind.Cassette, CellThings.KindOf(CellThings.Cassette));
    }

    [Fact]
    public void TheOtherCratesAreCrates()
    {
        Assert.Equal(ThingKind.Crate, CellThings.KindOf(CrateRecipe.First));
        Assert.Equal(ThingKind.Crate, CellThings.KindOf(CrateRecipe.Heavy));
    }

    [Fact]
    public void ThePackWithAnotherSeedIsACrate()
    {
        Assert.Equal(ThingKind.Crate, CellThings.KindOf(new CrateRecipe(200, 200, 150, 30, 900, 5)));
    }

    [Fact]
    public void AnEqualRecipeIsTheSameKind()
    {
        Assert.Equal(ThingKind.Pack, CellThings.KindOf(new CrateRecipe(200, 200, 150, 30, 900, 3)));
        Assert.Equal(ThingKind.Cassette, CellThings.KindOf(new CrateRecipe(400, 300, 200, 30, 900, 4)));
    }

    [Fact]
    public void ANullRecipeIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => CellThings.KindOf(null!));
    }

    [Fact]
    public void TheCapacitiesAreFixed()
    {
        Assert.Equal(0, CellThings.CapacityWh(ThingKind.Crate));
        Assert.Equal(1000, CellThings.CapacityWh(ThingKind.Pack));
        Assert.Equal(10_000, CellThings.CapacityWh(ThingKind.Cassette));
    }

    [Fact]
    public void AnUndefinedKindIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CellThings.CapacityWh((ThingKind)6));
    }

    [Fact]
    public void TheFiguresAreOneKilowattHourAndOneAndTenCells()
    {
        Assert.Equal(1000, CellThings.WhPerCell);
        Assert.Equal(1, CellThings.PackCells);
        Assert.Equal(10, CellThings.CassetteCells);
        Assert.Equal(CellThings.CassetteCells * CellThings.WhPerCell, CellThings.CapacityWh(ThingKind.Cassette));
        Assert.Equal(CellThings.PackCells * CellThings.WhPerCell, CellThings.CapacityWh(ThingKind.Pack));
    }

    [Fact]
    public void TheKindValuesAreFixed()
    {
        Assert.Equal(0, (int)ThingKind.Crate);
        Assert.Equal(1, (int)ThingKind.Pack);
        Assert.Equal(2, (int)ThingKind.Cassette);
    }

    [Fact]
    public void AToolAndASuitAreTheirOwnKindsAndHoldNoCharge()
    {
        Assert.Equal(ThingKind.Tool, CellThings.KindOf(GearThings.TestTool));
        Assert.Equal(ThingKind.Suit, CellThings.KindOf(GearThings.TestSuit));
        Assert.Equal(0, CellThings.CapacityWh(ThingKind.Tool));
        Assert.Equal(0, CellThings.CapacityWh(ThingKind.Suit));
    }

    [Fact]
    public void OnlyAPackAndACassetteAreCells()
    {
        Assert.True(CellThings.IsCell(ThingKind.Pack));
        Assert.True(CellThings.IsCell(ThingKind.Cassette));
        Assert.False(CellThings.IsCell(ThingKind.Crate));
        Assert.False(CellThings.IsCell(ThingKind.Tool));
        Assert.False(CellThings.IsCell(ThingKind.Suit));
    }

    [Fact]
    public void TheTorchIsNotACell()
    {
        Assert.Equal(ThingKind.Torch, CellThings.KindOf(GearThings.CuttingTorch));
        Assert.Equal(0, CellThings.CapacityWh(ThingKind.Torch));
        Assert.False(CellThings.IsCell(ThingKind.Torch));
    }
}
