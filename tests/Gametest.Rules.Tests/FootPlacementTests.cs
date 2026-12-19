using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class FootPlacementTests
{
    private const double Tolerance = 1e-9;

    private static void Near(double expected, double? actual)
    {
        Assert.NotNull(actual);
        Assert.InRange(actual.Value, expected - Tolerance, expected + Tolerance);
    }

    [Fact]
    public void FlatGroundGivesNoDrop()
    {
        var placed = FootPlacement.Place(standing: 12.5, left: 12.5, right: 12.5);
        Near(0, placed.HipDrop);
        Near(0, placed.LeftRaise);
        Near(0, placed.RightRaise);
    }

    [Fact]
    public void AStepLowersTheHipsAndRaisesTheHighFoot()
    {
        var placed = FootPlacement.Place(standing: 3.0, left: 3.0, right: 2.7);
        Near(0.3, placed.HipDrop);
        Near(0.3, placed.LeftRaise);
        Near(0, placed.RightRaise);
    }

    [Fact]
    public void ACliffIsCappedAtHalfAMetre()
    {
        var placed = FootPlacement.Place(standing: 0, left: 0, right: -2);
        Near(FootPlacement.MaxHipDrop, placed.HipDrop);
        Near(0.5, placed.HipDrop);
        Near(0.5, placed.LeftRaise);
        Near(0, placed.RightRaise);
    }

    [Theory]
    [InlineData(1.0, 1.0, 0.8)]
    [InlineData(1.0, 0.9, 0.6)]
    [InlineData(0.0, 0.0, -2.0)]
    [InlineData(5.0, 5.2, 4.95)]
    public void WhichFootIsLowerDoesNotMatter(double standing, double one, double other)
    {
        var a = FootPlacement.Place(standing, one, other);
        var b = FootPlacement.Place(standing, other, one);
        Near(a.HipDrop, b.HipDrop);
        Near(a.LeftRaise!.Value, b.RightRaise);
        Near(a.RightRaise!.Value, b.LeftRaise);
    }

    [Fact]
    public void FeetAboveTheStandingHeightAreRaisedWithoutADropAndAtMostHalfAMetre()
    {
        var placed = FootPlacement.Place(standing: 0, left: 0.2, right: 1.5);
        Near(0, placed.HipDrop);
        Near(0.2, placed.LeftRaise);
        Near(FootPlacement.MaxRaise, placed.RightRaise);
    }

    [Fact]
    public void AnUnknownFootIsLeftAsAnimatedAndDoesNotDropTheHips()
    {
        var placed = FootPlacement.Place(standing: 1, left: double.NaN, right: 0.8);
        Near(0.2, placed.HipDrop);
        Assert.Null(placed.LeftRaise);
        Near(0, placed.RightRaise);
    }

    [Fact]
    public void AnUnknownStandingHeightPlacesNothing()
    {
        var placed = FootPlacement.Place(standing: double.NaN, left: 0, right: 0);
        Near(0, placed.HipDrop);
        Assert.Null(placed.LeftRaise);
        Assert.Null(placed.RightRaise);
    }

    [Fact]
    public void ABodyMoreThanSixtyCentimetresUpIsInTheAir()
    {
        Near(0.6, FootPlacement.AirborneAbove);
        Assert.True(FootPlacement.Airborne(standing: 12.61, ground: 12));
        Assert.True(FootPlacement.Airborne(standing: 40, ground: 12));
    }

    [Fact]
    public void ABodyOnOrNearTheGroundIsNotInTheAir()
    {
        Assert.False(FootPlacement.Airborne(standing: 12, ground: 12));
        Assert.False(FootPlacement.Airborne(standing: 12.59, ground: 12));
        Assert.False(FootPlacement.Airborne(standing: 0.6, ground: 0)); // exactly 0.6 m up is not over it
        Assert.False(FootPlacement.Airborne(standing: 11, ground: 12)); // below its ground (the hips drop there)
    }

    [Fact]
    public void AnUnknownHeightIsNotInTheAir()
    {
        Assert.False(FootPlacement.Airborne(standing: 12, ground: double.NaN));
        Assert.False(FootPlacement.Airborne(standing: double.NaN, ground: 12));
    }
}
