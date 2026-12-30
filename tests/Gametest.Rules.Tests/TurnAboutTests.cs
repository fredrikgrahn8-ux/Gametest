using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class TurnAboutTests
{
    private const double Tolerance = 1e-9;

    private static void Same(Facing expected, Facing actual)
    {
        Assert.Equal(expected.HeadingDegrees, actual.HeadingDegrees, Tolerance);
        Assert.Equal(expected.CameraOffsetDegrees, actual.CameraOffsetDegrees, Tolerance);
    }

    [Fact]
    public void LookingTurnsNobody() => Same(new(30, 100), TurnAbout.Looks(new(30, 0), 100));

    [Theory]
    [InlineData(190, 170, 20, -170, -170)]
    [InlineData(-180, 0, -180, 180, 180)]
    public void BothAreWrapped(double heading, double offset, double degrees, double wrappedHeading, double wrappedOffset) =>
        Same(new(wrappedHeading, wrappedOffset), TurnAbout.Looks(new(heading, offset), degrees));

    [Fact]
    public void ItStaysWhereItWasPut() => Same(new(30, 100), TurnAbout.Looks(new(30, 100), 0));

    [Theory]
    [InlineData(-179)]
    [InlineData(-90)]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(180)]
    public void ComingRoundTakesTheCameraNowhere(double offset)
    {
        var after = TurnAbout.ComesRound(new(100, offset), 0.1);
        Assert.Equal(0, Math.IEEERemainder(after.HeadingDegrees + after.CameraOffsetDegrees - (100 + offset), 360), Tolerance);
    }

    [Fact]
    public void AHalfTurnTakesAQuarterOfASecond()
    {
        Same(new(28.8, 151.2), TurnAbout.ComesRound(new(0, 180), 0.04));
        Same(new(180, 0), TurnAbout.ComesRound(new(0, 180), 0.25));
    }

    [Theory]
    [InlineData(0.01, 177.2, 12.8)]
    [InlineData(0.02, -175.6, 5.6)]
    [InlineData(0.1, -170, 0)]
    public void TheShorterWay(double seconds, double heading, double offset) => Same(new(heading, offset), TurnAbout.ComesRound(new(170, 20), seconds));

    [Fact]
    public void ADragOfAFrameIsFollowedAtOnce() => Same(new(20, 0), TurnAbout.ComesRound(new(0, 20), 0.04));

    [Fact]
    public void WithNoOffsetNothingHappens() => Same(new(30, 0), TurnAbout.ComesRound(new(30, 0), 0.04));

    // A frame as the client has it: asked first, then the camera is dragged, then the character comes.
    private static (bool Coming, Facing Facing) Frame(bool was, Facing facing, MouseDoes does, bool staysPut, double drag)
    {
        var coming = TurnAbout.IsComingRound(was, does, staysPut, facing.CameraOffsetDegrees);
        facing = TurnAbout.Looks(facing, drag);
        return (coming, coming ? TurnAbout.ComesRound(facing, 0.04) : facing);
    }

    [Fact]
    public void HeldWorkLetsTheCameraTurnAndNotTheCharacter()
    {
        var (coming, facing) = (false, new Facing(30, 0));
        for (var i = 0; i < 4; i++)
        {
            (coming, facing) = Frame(coming, facing, MouseDoes.Turns, staysPut: true, 40);
        }

        Same(new(30, 160), facing);
    }

    [Fact]
    public void ATurnUnderWayEndsWhereTheWorkBegins()
    {
        Assert.True(TurnAbout.IsComingRound(true, MouseDoes.Nothing, false, 100));
        var atWork = TurnAbout.IsComingRound(true, MouseDoes.Nothing, true, 100);
        Assert.False(atWork);
        Assert.False(TurnAbout.IsComingRound(atWork, MouseDoes.Nothing, false, 100));
    }

    [Fact]
    public void WhoLetsGoOfTheWorkWithTheRightButtonDownComesRound()
    {
        var (coming, facing) = Frame(false, new(30, 100), MouseDoes.Turns, staysPut: true, 0);
        Assert.False(coming);
        (coming, facing) = Frame(coming, facing, MouseDoes.Turns, staysPut: false, 0);
        Assert.True(coming);
        Same(new(58.8, 71.2), facing);
    }

    [Fact]
    public void ALeftDragEndsATurn()
    {
        var coming = TurnAbout.IsComingRound(true, MouseDoes.Looks, false, 100);
        Assert.False(coming);
        Assert.False(TurnAbout.IsComingRound(coming, MouseDoes.Nothing, false, 100));
    }

    [Theory]
    [InlineData(MouseDoes.Nothing)]
    [InlineData(MouseDoes.OnWindow)]
    public void ItComesAllTheWayRoundAlsoWhenTheButtonIsLetGo(MouseDoes does)
    {
        Assert.True(TurnAbout.IsComingRound(true, does, false, 1));
        Assert.False(TurnAbout.IsComingRound(true, does, false, 0));
        Assert.False(TurnAbout.IsComingRound(false, does, false, 1));
    }
}
