using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class CrateMeasuresTests
{
    [Fact]
    public void ACellPackWeighsThirtyEightHundredTwelveGramsAndHoldsSixLitres()
    {
        var m = CrateMeasures.Of(CellThings.Pack);
        Assert.Equal(3812, m.WeightG);
        Assert.Equal(6000, m.VolumeMl);
        Assert.Equal(400, m.FootprintCm2);
    }

    [Fact]
    public void ACassetteWeighsElevenKilogramsAndHoldsTwentyFourLitres()
    {
        var m = CrateMeasures.Of(CellThings.Cassette);
        Assert.Equal(11_318, m.WeightG);
        Assert.Equal(24_000, m.VolumeMl);
        Assert.Equal(1200, m.FootprintCm2);
    }

    [Fact]
    public void AFirstCrateWeighsFiveThousandEightHundredThreeGrams()
    {
        Assert.Equal(5803, CrateMeasures.Of(CrateRecipe.First).WeightG);
    }

    [Fact]
    public void AFirstCrateHoldsFiftyTwoThousandFiveHundredMillilitres()
    {
        Assert.Equal(52_500, CrateMeasures.Of(CrateRecipe.First).VolumeMl);
    }

    [Fact]
    public void AFirstCrateCoversSeventeenHundredFiftySquareCentimetres()
    {
        Assert.Equal(1750, CrateMeasures.Of(CrateRecipe.First).FootprintCm2);
    }

    [Fact]
    public void TheSizeIsTheRecipesSize()
    {
        var m = CrateMeasures.Of(new CrateRecipe(321, 456, 187, 9, 450, 3));
        Assert.Equal(321, m.WidthMm);
        Assert.Equal(456, m.DepthMm);
        Assert.Equal(187, m.HeightMm);
    }

    [Fact]
    public void AWeightThatIsExactlyAHalfGramRoundsUp()
    {
        // Shell 1 140 000 mm3 x 325 = 370 500 000: exactly 370.5 g.
        var m = CrateMeasures.Of(new CrateRecipe(200, 202, 152, 6, 325, 0));
        Assert.Equal(371, m.WeightG);
    }

    [Fact]
    public void AVolumeThatIsExactlyAHalfMillilitreRoundsUp()
    {
        // 201 x 250 x 150 = 7 537 500 mm3 = 7537.5 ml.
        var m = CrateMeasures.Of(new CrateRecipe(201, 250, 150, 6, 600, 0));
        Assert.Equal(7538, m.VolumeMl);
    }

    [Fact]
    public void AFootprintThatIsExactlyAHalfSquareCentimetreRoundsUp()
    {
        // 201 x 250 = 50 250 mm2 = 502.5 cm2.
        var m = CrateMeasures.Of(new CrateRecipe(201, 250, 150, 6, 600, 0));
        Assert.Equal(503, m.FootprintCm2);
    }

    [Fact]
    public void ThreeQuartersOfAMillilitreRoundsUp()
    {
        // 205 x 201 x 150 = 6 180 750 mm3 = 6180.75 ml.
        var m = CrateMeasures.Of(new CrateRecipe(205, 201, 150, 6, 600, 0));
        Assert.Equal(6181, m.VolumeMl);
    }

    [Fact]
    public void JustOverAWholeSquareCentimetreRoundsDown()
    {
        // 205 x 201 = 41 205 mm2 = 412.05 cm2.
        var m = CrateMeasures.Of(new CrateRecipe(205, 201, 150, 6, 600, 0));
        Assert.Equal(412, m.FootprintCm2);
    }

    [Fact]
    public void ALargestCrateDoesNotOverflow()
    {
        var m = CrateMeasures.Of(new CrateRecipe(1200, 1200, 1000, 30, 900, 0));
        Assert.Equal(1_440_000, m.VolumeMl);
        Assert.Equal(14_400, m.FootprintCm2);
        // outer 1.44e9 - inner 1140 x 1140 x 940 = 1 221 624 000 -> shell 218 376 000 mm3 x 900 / 1e6 = 196 538.4
        Assert.Equal(196_538, m.WeightG);
    }

    [Fact]
    public void ANullRecipeIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => CrateMeasures.Of(null!));
    }

    [Fact]
    public void TheHeavyCrateWeighsTwentySevenThousandFourHundredSeventyFiveGrams() =>
        Assert.Equal(27_475, CrateMeasures.Of(CrateRecipe.Heavy).WeightG);

    [Fact]
    public void TheHeavyCrateHoldsSixtyFourThousandEightHundredMillilitres() =>
        Assert.Equal(64_800, CrateMeasures.Of(CrateRecipe.Heavy).VolumeMl);

    [Fact]
    public void TheHeavyCrateCoversThirtySixHundredSquareCentimetres() =>
        Assert.Equal(3600, CrateMeasures.Of(CrateRecipe.Heavy).FootprintCm2);
}
