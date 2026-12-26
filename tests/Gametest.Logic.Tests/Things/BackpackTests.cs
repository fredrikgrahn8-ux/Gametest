using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class BackpackTests
{
    private static CrateMeasures Thing(int weightG, int volumeMl) => new(100, 100, 100, weightG, volumeMl, 1);

    [Fact]
    public void TheLimitsAreThirtyKilogramsAndSixtyFiveLitres()
    {
        Assert.Equal(30_000, Backpack.MaxWeightG);
        Assert.Equal(65_000, Backpack.MaxVolumeMl);
    }

    [Fact]
    public void OneFirstCrateFitsAnEmptyBackpack()
    {
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([], CrateMeasures.Of(CrateRecipe.First)));
    }

    [Fact]
    public void ASecondFirstCrateIsTooBig()
    {
        var first = CrateMeasures.Of(CrateRecipe.First);
        Assert.Equal(BackpackFit.TooBig, Backpack.Fits([first], first));
    }

    [Fact]
    public void TheEnumValuesAreFixed()
    {
        Assert.Equal(0, (int)BackpackFit.Fits);
        Assert.Equal(1, (int)BackpackFit.TooHeavy);
        Assert.Equal(2, (int)BackpackFit.TooBig);
    }

    [Fact]
    public void ExactlyTheWeightLimitFitsAndOneGramMoreIsTooHeavy()
    {
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([Thing(10_000, 1)], Thing(20_000, 1)));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits([Thing(10_000, 1)], Thing(20_001, 1)));
    }

    [Fact]
    public void ExactlyTheVolumeLimitFitsAndOneMillilitreMoreIsTooBig()
    {
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([Thing(1, 30_000)], Thing(1, 35_000)));
        Assert.Equal(BackpackFit.TooBig, Backpack.Fits([Thing(1, 30_000)], Thing(1, 35_001)));
    }

    [Fact]
    public void ThingsAlreadyCarriedAllCount()
    {
        var carried = new[] { Thing(10_000, 1), Thing(10_000, 1), Thing(9_000, 1) };
        Assert.Equal(BackpackFit.Fits, Backpack.Fits(carried, Thing(1_000, 1)));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits(carried, Thing(1_001, 1)));
    }

    [Fact]
    public void AThingBothTooHeavyAndTooBigIsTooHeavy()
    {
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits([], Thing(30_001, 65_001)));
    }

    [Fact]
    public void AThingFarOverTheVolumeIsTooBigNotTooHeavy()
    {
        Assert.Equal(BackpackFit.TooBig, Backpack.Fits([], Thing(1, 65_001)));
    }

    [Fact]
    public void NothingIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => Backpack.Fits(null!, Thing(1, 1)));
        Assert.Throws<ArgumentNullException>(() => Backpack.Fits([], null!));
    }

    [Fact]
    public void ANullAmongTheCarriedIsRefusedByName()
    {
        var e = Assert.Throws<ArgumentException>(() => Backpack.Fits([Thing(1, 1), null!], Thing(1, 1)));
        Assert.Equal("carried", e.ParamName);
    }

    [Fact]
    public void TheHeavyCrateFitsAnEmptyBackpack() =>
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([], CrateMeasures.Of(CrateRecipe.Heavy)));

    [Fact]
    public void NothingHeavyFitsBesideTheHeavyCrate() =>
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits([CrateMeasures.Of(CrateRecipe.Heavy)], CrateMeasures.Of(CrateRecipe.First)));

    [Fact]
    public void TheWeightOfNothingIsZero() => Assert.Equal(0, Backpack.WeightG([]));

    [Fact]
    public void TheWeightIsTheSumOfTheWeights()
    {
        var first = CrateMeasures.Of(CrateRecipe.First);
        Assert.Equal(11_606, Backpack.WeightG([first, first]));
    }

    [Fact]
    public void AWeightOfANullListOrEntryThrows()
    {
        Assert.Throws<ArgumentNullException>(() => Backpack.WeightG(null!));
        var e = Assert.Throws<ArgumentException>(() => Backpack.WeightG([Thing(1, 1), null!]));
        Assert.Equal("carried", e.ParamName);
    }

    [Fact]
    public void ASecondCassetteFits()
    {
        var cassette = CrateMeasures.Of(CellThings.Cassette);
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([cassette], cassette));
    }

    [Fact]
    public void ACassetteAndTwoFirstCratesAreTooBigAndOneIsNot()
    {
        var (cassette, crate) = (CrateMeasures.Of(CellThings.Cassette), CrateMeasures.Of(CrateRecipe.First));
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([cassette], crate));
        Assert.Equal(BackpackFit.TooBig, Backpack.Fits([cassette, crate], crate));
    }

    [Fact]
    public void ThirtyPacksFitAndOneMoreIsTooHeavy()
    {
        var pack = CrateMeasures.Of(CellThings.Pack);
        Assert.Equal(BackpackFit.Fits, Backpack.Fits(Enumerable.Repeat(pack, 29).ToArray(), pack));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits(Enumerable.Repeat(pack, 30).ToArray(), pack));
    }
}
