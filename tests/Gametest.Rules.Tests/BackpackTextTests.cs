using Gametest.Logic.Things;

namespace Gametest.Rules.Tests;

// The backpack line and the refusal words.
public class BackpackTextTests
{
    private static CrateMeasures Of(int weightG, int volumeMl) => new(500, 350, 300, weightG, volumeMl, 1750);

    [Fact]
    public void TheFirstCrateReadsFivePointEightOfThirtyKilograms() =>
        Assert.Equal("backpack 5.8 of 30 kg, 53 of 65 l", BackpackText.Line([CrateMeasures.Of(CrateRecipe.First)]));

    [Fact]
    public void NothingCarriedIsAnEmptyLine() =>
        Assert.Equal("", BackpackText.Line([]));

    [Theory]
    [InlineData(5849, 52_499, "backpack 5.8 of 30 kg, 52 of 65 l")]
    [InlineData(5850, 52_500, "backpack 5.9 of 30 kg, 53 of 65 l")]
    [InlineData(49, 499, "backpack 0.0 of 30 kg, 0 of 65 l")]
    [InlineData(50, 500, "backpack 0.1 of 30 kg, 1 of 65 l")]
    [InlineData(30_000, 65_000, "backpack 30.0 of 30 kg, 65 of 65 l")]
    public void TheRoundingIsHalfUp(int weightG, int volumeMl, string expected) =>
        Assert.Equal(expected, BackpackText.Line([Of(weightG, volumeMl)]));

    [Fact]
    public void SeveralCratesAreSummedBeforeRounding() =>
        Assert.Equal("backpack 0.1 of 30 kg, 1 of 65 l", BackpackText.Line([Of(30, 300), Of(30, 300)]));

    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "out of reach")]
    [InlineData(2, "too heavy")]
    [InlineData(3, "too big")]
    [InlineData(4, "not yours")]
    [InlineData(5, "someone else has it")]
    [InlineData(6, "no one to give to")]
    [InlineData(7, "")]
    public void EachRefusalHasItsWords(byte code, string expected) =>
        Assert.Equal(expected, BackpackText.Refusal(code));
}
