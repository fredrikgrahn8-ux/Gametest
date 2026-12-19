namespace Gametest.Logic.Tests;

public class CoarseMarkerTests
{
    [Fact]
    public void AMarkerIsSentEveryTwentyTurns() => Assert.Equal(20, CoarseMarker.EveryTurns);

    [Theory]
    [InlineData(1, 0, 9000)]
    [InlineData(0, 1, 18000)]
    [InlineData(0, -1, 0)]
    [InlineData(-1, 0, -9000)]
    [InlineData(0, 0, 0)]
    public void TheBearingFollowsTheHeadingConvention(int dx, int dz, int expected) =>
        Assert.Equal(expected, CoarseMarker.BearingCentiDegrees(dx, dz));

    [Fact]
    public void FiveDegreesRoundsUpToTenAndJustUnderRoundsToZero()
    {
        // Angle from -z toward +x: dx = sin a, dz = -cos a, scaled to centi-degrees of precision.
        Assert.Equal(1000, CoarseMarker.BearingCentiDegrees(8_716, -99_619));
        Assert.Equal(0, CoarseMarker.BearingCentiDegrees(8_700, -99_619));
    }

    [Fact]
    public void ExactlyFiveDegreesRoundsAwayFromZeroAtBothSigns()
    {
        // Large vectors make the angle exactly 500 centi-degrees to within a hundredth of a centi-degree.
        Assert.Equal(1000, CoarseMarker.BearingCentiDegrees(874_887, -10_000_000));
        Assert.Equal(-1000, CoarseMarker.BearingCentiDegrees(-874_887, -10_000_000));
    }

    [Fact]
    public void JustUnderFiveDegreesRoundsToZeroAtBothSigns()
    {
        Assert.Equal(0, CoarseMarker.BearingCentiDegrees(874_000, -10_000_000));
        Assert.Equal(0, CoarseMarker.BearingCentiDegrees(-874_000, -10_000_000));
    }

    [Fact]
    public void JustUnderAHalfStepRoundsDownAtBothSigns()
    {
        // About 4.995 degrees (499.5 centi-degrees): the nearest multiple of 1000 is 0.
        Assert.Equal(0, CoarseMarker.BearingCentiDegrees(874_040, -10_000_000));
        Assert.Equal(0, CoarseMarker.BearingCentiDegrees(-874_040, -10_000_000));
    }

    [Fact]
    public void AboutFifteenDegreesRoundsToTen() =>
        Assert.Equal(1000, CoarseMarker.BearingCentiDegrees(2_678_744, -10_000_000));

    [Fact]
    public void MinusOneHundredSeventyFiveDegreesIsWrittenPlusEighteenThousand()
    {
        Assert.Equal(18000, CoarseMarker.BearingCentiDegrees(-874_880, 10_000_000));
        Assert.Equal(18000, CoarseMarker.BearingCentiDegrees(-1, 1_000_000));
    }

    [Fact]
    public void PlusOneHundredSeventyFiveDegreesIsAlsoEighteenThousand() =>
        Assert.Equal(18000, CoarseMarker.BearingCentiDegrees(874_880, 10_000_000));

    [Fact]
    public void AnAngleJustOverMinusNinetyIsMinusNine() =>
        Assert.Equal(-9000, CoarseMarker.BearingCentiDegrees(-1_000_000, 1_000));

    [Theory]
    [InlineData(112_400L, 1000)]
    [InlineData(112_500L, 1250)]
    [InlineData(125_000L, 1250)]
    [InlineData(0L, 250)]
    [InlineData(1L, 250)]
    [InlineData(18_749L, 250)]
    [InlineData(18_750L, 250)]
    [InlineData(37_499L, 250)]
    [InlineData(37_500L, 500)]
    public void TheDistanceIsRoundedToTwoHundredFiftyMetresHalfUp(long distanceCm, int expected) =>
        Assert.Equal(expected, CoarseMarker.RoughDistanceMetres(distanceCm));
}
