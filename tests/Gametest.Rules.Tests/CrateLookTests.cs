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
        Assert.Throws<ArgumentNullException>(() => CrateLook.Label(null!));
}
