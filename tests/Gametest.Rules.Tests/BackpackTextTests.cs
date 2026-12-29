using Gametest.Logic.Things;

namespace Gametest.Rules.Tests;

// The backpack line and the refusal words.
public class BackpackTextTests
{
    // 100 by 100 by 100 mm with a 6 mm wall: a density more is a third of a gram.
    private static CrateRecipe Crate(int weightG, int densityKgM3)
    {
        var crate = new CrateRecipe(100, 100, 100, 6, densityKgM3, 1);
        Assert.Equal(weightG, CrateMeasures.Of(crate).WeightG);
        return crate;
    }

    [Fact]
    public void TheFirstCrateReadsFivePointEightOfThirtyKilograms() =>
        Assert.Equal("backpack 5.8 of 30 kg, 1 of 16 slots", BackpackText.Line([CrateRecipe.First]));

    [Fact]
    public void AToolAndASuitAreTwoSlots() =>
        Assert.Equal("backpack 13.3 of 30 kg, 2 of 16 slots", BackpackText.Line([GearThings.TestTool, GearThings.TestSuit]));

    [Fact]
    public void NothingCarriedIsAnEmptyLine() =>
        Assert.Equal("", BackpackText.Line([]));

    [Theory]
    [InlineData(949, 2979, "backpack 0.9 of 30 kg, 1 of 16 slots")]
    [InlineData(950, 2982, "backpack 1.0 of 30 kg, 1 of 16 slots")]
    public void TheRoundingIsHalfUp(int weightG, int densityKgM3, string expected) =>
        Assert.Equal(expected, BackpackText.Line([Crate(weightG, densityKgM3)]));

    [Fact]
    public void SeveralCratesAreSummedBeforeRounding() =>
        Assert.Equal("backpack 0.3 of 30 kg, 2 of 16 slots", BackpackText.Line([Crate(125, 392), Crate(125, 392)]));

    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "out of reach")]
    [InlineData(2, "too heavy")]
    [InlineData(3, "no room")]
    [InlineData(4, "not yours")]
    [InlineData(5, "not free now")]
    [InlineData(6, "no one to give to")]
    [InlineData(7, "it does not go there")]
    [InlineData(8, "that place is taken")]
    [InlineData(9, "busy with another")]
    [InlineData(10, "nothing to put there")]
    [InlineData(11, "not in hand")]
    [InlineData(12, "no such ability")]
    [InlineData(13, "two things go with you: put one back first")]
    [InlineData(14, "you carry no sealed cell: only a full one is taken")]
    [InlineData(15, "not that many cells on your account")]
    [InlineData(16, "the vault has no such cell left")]
    [InlineData(17, "no room in the silo")]
    [InlineData(18, "")]
    [InlineData(255, "")]
    public void EachRefusalHasItsWords(byte code, string expected) =>
        Assert.Equal(expected, BackpackText.Refusal(code));

    [Fact]
    public void TheAbilityRefusalsHaveWords()
    {
        Assert.Equal("not in hand", BackpackText.Refusal(11));
        Assert.Equal("no such ability", BackpackText.Refusal(12));
    }

    [Fact]
    public void AFullCassetteReadsTenOfTen() =>
        Assert.Equal("cells: cassette 10.00 of 10 kWh", BackpackText.Charges([CellThings.Cassette], [10_000]));

    [Fact]
    public void OnlyCellsAreListedInCarriedOrder() =>
        Assert.Equal(
            "cells: cassette 7.25 of 10 kWh, cell pack 0.50 of 1 kWh",
            BackpackText.Charges([CellThings.Cassette, CrateRecipe.First, CellThings.Pack], [7250, 0, 500]));

    [Fact]
    public void ACrateAloneIsAnEmptyChargeLine() =>
        Assert.Equal("", BackpackText.Charges([CrateRecipe.First], [0]));

    [Fact]
    public void NothingCarriedIsAnEmptyChargeLine() =>
        Assert.Equal("", BackpackText.Charges([], []));

    [Theory]
    [InlineData(5, "cells: cell pack 0.01 of 1 kWh")]
    [InlineData(4, "cells: cell pack 0.00 of 1 kWh")]
    [InlineData(-3, "cells: cell pack 0.00 of 1 kWh")]
    public void TheChargeRoundsHalfUpAndNegativeReadsZero(int wh, string expected) =>
        Assert.Equal(expected, BackpackText.Charges([CellThings.Pack], [wh]));

    [Fact]
    public void AMissingListReadsZero() =>
        Assert.Equal("cells: cassette 0.00 of 10 kWh", BackpackText.Charges([CellThings.Cassette], null));

    [Fact]
    public void AShortListReadsZeroForTheMissing() =>
        Assert.Equal(
            "cells: cassette 10.00 of 10 kWh, cell pack 0.00 of 1 kWh",
            BackpackText.Charges([CellThings.Cassette, CellThings.Pack], [10_000]));

    [Fact]
    public void ANullRecipeInTheCarriedListIsRefused() =>
        Assert.Throws<ArgumentException>(() => BackpackText.Charges([null!], [0]));

    private static readonly (int Id, CrateRecipe Recipe)[] OnePack = [(18, CellThings.Pack)];

    [Fact]
    public void AnUnwantedLampIsAnEmptyLine() =>
        Assert.Equal("", BackpackText.Lamp(false, 18, OnePack, [30]));

    [Fact]
    public void ALampDrawingFromThePackNamesItAndItsCharge() =>
        Assert.Equal("lamp: on, 3600 W from cell pack, 30 Wh left", BackpackText.Lamp(true, 18, OnePack, [30]));

    [Fact]
    public void ALampDrawingFromTheCassetteNamesTheCassette() =>
        Assert.Equal(
            "lamp: on, 3600 W from cassette, 10000 Wh left",
            BackpackText.Lamp(true, 19, [(18, CellThings.Pack), (19, CellThings.Cassette)], [0, 10_000]));

    [Fact]
    public void ACellWithChargeAndNoNamedCellIsLighting() =>
        Assert.Equal("lamp: lighting", BackpackText.Lamp(true, 0, OnePack, [30]));

    [Fact]
    public void CellsWithoutChargeAreOut() =>
        Assert.Equal("lamp: out, the cells are empty", BackpackText.Lamp(true, 0, OnePack, [0]));

    [Fact]
    public void ACrateOnlyOrNothingCarriedIsNoCell()
    {
        Assert.Equal("lamp: out, no cell carried", BackpackText.Lamp(true, 0, [(1, CrateRecipe.First)], [0]));
        Assert.Equal("lamp: out, no cell carried", BackpackText.Lamp(true, 0, [], []));
    }

    [Fact]
    public void AMissingChargeReadsZero() =>
        Assert.Equal("lamp: on, 3600 W from cell pack, 0 Wh left", BackpackText.Lamp(true, 18, OnePack, null));

    [Fact]
    public void ALampIdNotAmongTheCarriedIsNoId() =>
        Assert.Equal("lamp: lighting", BackpackText.Lamp(true, 99, OnePack, [30]));

    [Fact]
    public void ANullRecipeInTheLampListIsRefused() =>
        Assert.Throws<ArgumentException>(() => BackpackText.Lamp(true, 0, [(1, null!)], [0]));

    [Fact]
    public void AToolIsNotACellOnTheChargeLine()
    {
        Assert.Equal("cells: cell pack 0.50 of 1 kWh", BackpackText.Charges([GearThings.TestTool, CellThings.Pack], [0, 500]));
        Assert.Equal("lamp: out, no cell carried", BackpackText.Lamp(true, 0, [(1, GearThings.TestTool)], [0]));
    }

    [Fact]
    public void TheOreIsInTheBackpackWithTheRest()
    {
        Assert.Equal("backpack 20.0 of 30 kg, 10 of 16 slots", BackpackText.Line([], 500));
        Assert.Equal("backpack 26.0 of 30 kg, 11 of 16 slots", BackpackText.Line([GearThings.CuttingTorch], 500));
        Assert.Equal("backpack 30.0 of 30 kg, 15 of 16 slots", BackpackText.Line([], 750));
    }
}
