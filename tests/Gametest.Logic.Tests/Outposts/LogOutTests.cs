using Gametest.Logic.Outposts;

namespace Gametest.Logic.Tests.Outposts;

// How long a body stands when its player leaves, and when somebody still counts as standing where they asked.
public class LogOutTests
{
    [Fact]
    public void FreeLandTakesThirtySeconds() =>
        Assert.Equal(30, LogOut.SecondsFor(Zone.FreeLand, underThreat: false));

    [Fact]
    public void AWorldWithoutAnOutpostIsFreeLand() =>
        Assert.Equal(LogOut.Seconds, LogOut.SecondsFor(null, underThreat: false));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATownTakesNoTimeAlsoUnderThreat(bool underThreat) =>
        Assert.Equal(0, LogOut.SecondsFor(Zone.Town, underThreat));

    [Theory]
    [InlineData(Zone.FreeLand)]
    [InlineData(null)]
    public void UnderThreatItTakesFiveMinutes(Zone? zone) =>
        Assert.Equal(300, LogOut.SecondsFor(zone, underThreat: true));

    [Fact]
    public void TheFiguresAreTheOnesTheConceptNames()
    {
        Assert.Equal(30, LogOut.Seconds);
        Assert.Equal(300, LogOut.UnderThreatSeconds);
        Assert.Equal(30, LogOut.BackSeconds);
        Assert.Equal(50, LogOut.StillCm);
        Assert.Equal(1.0, LogOut.HoldSeconds);
    }

    [Fact]
    public void FarOppositeCoordinatesAreNotStill() =>
        Assert.False(LogOut.StandsStill(int.MaxValue, int.MaxValue, int.MinValue, int.MinValue));

    // As far as numbers go along one axis alone: the square of it overflows, so each axis needs its own guard.
    [Theory]
    [InlineData(int.MinValue, 0)]
    [InlineData(0, int.MinValue)]
    public void FarAlongOneAxisAloneIsNotStill(int xCm, int zCm) =>
        Assert.False(LogOut.StandsStill(xCm == 0 ? 0 : int.MaxValue, zCm == 0 ? 0 : int.MaxValue, xCm, zCm));

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(50, 0, true)]
    [InlineData(51, 0, false)]
    [InlineData(0, 50, true)]
    [InlineData(0, 51, false)]
    [InlineData(-50, 0, true)]
    [InlineData(0, -51, false)]
    [InlineData(36, 36, false)]
    public void FiftyCentimetresIsStillAndFiftyOneIsAStep(int dxCm, int dzCm, bool still) =>
        Assert.Equal(still, LogOut.StandsStill(1_000, 2_000, 1_000 + dxCm, 2_000 + dzCm));

    [Theory]
    [InlineData(3_300u, 300, 6_100u)]
    [InlineData(9_000u, 30, 9_000u)]
    public void AThreatMovesTheTurnLaterAndNeverEarlier(uint leavesAt, int seconds, uint expected) =>
        Assert.Equal(expected, LogOut.Later(leavesAt, 3_100, seconds, 10));
}
