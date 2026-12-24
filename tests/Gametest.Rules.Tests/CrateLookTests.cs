using Gametest.Logic.Outposts;
using Gametest.Logic.Things;

namespace Gametest.Rules.Tests;

// The label over a crate: kilograms to one decimal, rounded half up, from whole grams.
public class CrateLookTests
{
    private static string LabelOf(int weightG) => CrateLook.Label(new CrateMeasures(500, 350, 300, weightG, 52_500, 1750));

    [Theory]
    [InlineData(5803, "crate, 5.8 kg")]
    [InlineData(5850, "crate, 5.9 kg")]
    [InlineData(5849, "crate, 5.8 kg")]
    [InlineData(950, "crate, 1.0 kg")]
    [InlineData(949, "crate, 0.9 kg")]
    [InlineData(30_000, "crate, 30.0 kg")]
    public void TheLabelShowsKilogramsToOneDecimalRoundedHalfUp(int weightG, string expected) =>
        Assert.Equal(expected, LabelOf(weightG));

    [Fact]
    public void TheFirstCratesLabelIsFivePointEightKilograms() =>
        Assert.Equal("crate, 5.8 kg", CrateLook.Label(CrateMeasures.Of(CrateRecipe.First)));

    [Fact]
    public void ANullMeasuresIsRefused() =>
        Assert.Throws<ArgumentNullException>(() => CrateLook.Label((CrateMeasures)null!));

    [Fact]
    public void ACassetteIsLabelledByItsName() =>
        Assert.Equal("cassette, 11.0 kg", CrateLook.Label(CellThings.Cassette));

    // Its recipe is a crate's, and its weight without what lies in it says nothing.
    [Fact]
    public void ABackpackSomebodyLeftIsLabelledAsOne()
    {
        Assert.Equal("backpack", CrateLook.Label(Backpacks.IdOf(2, 1), Backpacks.Recipe));
        Assert.Equal("cassette, 11.0 kg", CrateLook.Label(7, CellThings.Cassette));
    }

    [Fact]
    public void ACellPackIsLabelledByItsName() =>
        Assert.Equal("cell pack, 1.0 kg", CrateLook.Label(CellThings.Pack));

    [Fact]
    public void TheFirstCrateRecipeIsLabelledAsACrate() =>
        Assert.Equal("crate, 5.8 kg", CrateLook.Label(CrateRecipe.First));

    [Fact]
    public void ANullRecipeIsRefused() =>
        Assert.Throws<ArgumentNullException>(() => CrateLook.Label((CrateRecipe)null!));

    [Theory]
    [InlineData(ThingKind.Crate, "crate")]
    [InlineData(ThingKind.Pack, "cell pack")]
    [InlineData(ThingKind.Cassette, "cassette")]
    [InlineData(ThingKind.Tool, "breaching tool")]
    [InlineData(ThingKind.Torch, "cutting torch")]
    [InlineData(ThingKind.Suit, "test suit")]
    public void EachKindHasItsName(ThingKind kind, string expected) =>
        Assert.Equal(expected, CrateLook.Name(kind));

    [Fact]
    public void AnUndefinedKindHasNoName() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CrateLook.Name((ThingKind)6));

    [Fact]
    public void ATestToolAndATestSuitAreLabelledByTheirNamesAndWeights()
    {
        Assert.Equal("breaching tool, 2.5 kg", CrateLook.Label(GearThings.TestTool));
        Assert.Equal("test suit, 8.3 kg", CrateLook.Label(GearThings.TestSuit));
    }

    [Fact]
    public void TheToolsAreNamed()
    {
        Assert.Equal("breaching tool", CrateLook.Name(ThingKind.Tool));
        Assert.Equal("cutting torch", CrateLook.Name(ThingKind.Torch));
        Assert.Equal("breaching tool, 2.5 kg", CrateLook.Label(GearThings.TestTool));
        Assert.Equal("cutting torch, 3.4 kg", CrateLook.Label(GearThings.CuttingTorch));
    }
}
