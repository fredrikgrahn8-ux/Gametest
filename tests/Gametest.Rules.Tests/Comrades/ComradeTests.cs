using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Comrades;

// Two windows in one test: what one says the other hears, and each walks its player as it is told, at sixty steps a second.
public class ComradeTests
{
    private const double Turn = 1 / 60.0;

    private static readonly (double X, double Z) InTheOutpost = (DistressSignal.WakesAt(1).XCm / 100.0, DistressSignal.WakesAt(1).ZCm / 100.0);

    private readonly ComradeTalk asker = new();
    private readonly ComradeTalk comrade = new();
    private readonly List<double> gaps = [];
    private readonly List<double> speeds = [];
    private (double X, double Z) me;
    private (double X, double Z) other;
    private long nowMs = 1_000;
    private int carriedG;
    private bool otherHasControls;
    private bool otherWorks;
    private bool otherDowned;
    private bool otherAnswers = true;
    private DistressState mine;
    private DistressState others;
    private Func<double, double, bool> solid = (_, _) => false;

    // Sixty turns a second: the played one walks at a speed in a direction, the other as its window is told.
    private void Walk(double vx, double vz, double seconds, bool played = true)
    {
        var pace = Paces.FromSpeed((int)(Math.Sqrt((vx * vx) + (vz * vz)) * 100));
        for (var i = 0; i < seconds * 60; i++)
        {
            nowMs = 1_000 + (long)Math.Round((((nowMs - 1_000) * 60 / 1_000.0) + 1) * 1_000 / 60.0);
            me = (me.X + (vx * Turn), me.Z + (vz * Turn));
            asker.Look(new(me.X, me.Z, pace, 0, played, true, false, mine != DistressState.Up, mine), nowMs);
            var seen = new ComradeSeen(other.X, other.Z, Pace.Still, carriedG, otherHasControls, true, otherWorks, otherDowned, others);
            while (asker.TryNext(out var line))
            {
                if (otherAnswers)
                {
                    comrade.Hear(line, seen, nowMs);
                }
            }

            var step = comrade.Look(seen, nowMs);
            speeds.Add(Math.Sqrt((step.X * step.X) + (step.Z * step.Z)));
            Move(step);
            while (comrade.TryNext(out var line))
            {
                asker.Hear(line, new(me.X, me.Z, pace, 0, played, true, false, mine != DistressState.Up, mine), nowMs);
            }

            gaps.Add(Apart());
        }
    }

    // As a body slides: the whole step, or what of it goes along one axis.
    private void Move((double X, double Z) step)
    {
        var (x, z) = (other.X + (step.X * Turn), other.Z + (step.Z * Turn));
        other = !solid(x, z) ? (x, z) : !solid(x, other.Z) ? (x, other.Z) : !solid(other.X, z) ? (other.X, z) : other;
    }

    private double Apart() => Math.Sqrt(((me.X - other.X) * (me.X - other.X)) + ((me.Z - other.Z) * (me.Z - other.Z)));

    [Fact]
    public void ItWalksSomeMetresBehindAndALittleToTheSideAndStopsWhenTheOtherStops()
    {
        other = (0, 6);
        asker.Press(nowMs);
        Walk(0, -5, 20);

        Assert.InRange(gaps[^1], 3.5, 6.5);
        Assert.InRange(other.X - me.X, 0.9, 1.5);
        Assert.Equal("you come along with the other player", comrade.Words);
        Assert.StartsWith("your comrade comes along, 6 m behind", asker.Words, StringComparison.Ordinal);

        // The quiet screen says none of it while it goes well.
        Assert.Equal(new Rules.Gui.ComradeSays("Your comrade comes along", "6 m behind", false), asker.Says());
        Assert.Equal(new Rules.Gui.ComradeSays("You come along with the other player", "", false), comrade.Says());

        Walk(0, 0, 3);
        Assert.InRange(Apart(), 3.5, 4.2);
        Assert.True(speeds[^1] < 0.01);
        var stood = other;
        Walk(0, 0, 60);
        Assert.Equal(stood, other);
        Assert.True(comrade.Comes);
    }

    [Theory]
    [InlineData(1.5, 1.5)]
    [InlineData(5, 5)]
    [InlineData(8, 8)]
    public void ItGoesAtTheOthersPace(double speed, double itsOwn)
    {
        other = (0, 5);
        asker.Press(nowMs);
        Walk(speed, 0, 10);
        Assert.InRange(speeds[^1], itsOwn - 0.01, itsOwn + 0.01);
    }

    [Fact]
    public void ALoadedOneFallsBehindAndCatchesUpWhenTheOtherWaits()
    {
        carriedG = 26_000;
        other = (0, 5);
        asker.Press(nowMs);
        Walk(0, -5, 60);
        Assert.InRange(speeds[^1], 4.3, 4.4);
        Assert.InRange(Apart(), 38, 46);

        Walk(0, 0, 12);
        Assert.InRange(Apart(), 3.5, 4.2);
    }

    // The way through the line of buoys: the one behind must not walk where the one ahead crept.
    [Fact]
    public void ItCreepsWhereTheOtherCreptAndWhileItCreeps()
    {
        other = (0, 5);
        asker.Press(nowMs);
        Walk(0, -5, 4);
        Walk(0, -1.5, 0.2);
        Assert.InRange(speeds[^1], 1.4, 1.6);
        Walk(0, -1.5, 19.8);
        var crept = me.Z;
        Walk(0, -5, 1);
        Assert.True(other.Z > crept);
        Assert.InRange(speeds[^1], 1.4, 1.6);
        Walk(0, -5, 5);
        Assert.InRange(speeds[^1], 4.9, 5.1);
    }

    [Fact]
    public void ItGoesRoundWhatTheOtherWentRound()
    {
        // A wall of twenty metres with the other's way round its end.
        solid = (x, z) => z is > -11 and < -10 && x is > -10 and < 10;
        other = (0, 5);
        asker.Press(nowMs);
        Walk(0, -5, 1.6);
        Walk(5, 0, 2.6);
        Walk(0, -5, 2);
        Walk(-5, 0, 2.6);
        Walk(0, 0, 8);

        Assert.True(comrade.Comes);
        Assert.InRange(Apart(), 3, 4.2);
        Assert.True(other.Z < -11);
    }

    [Fact]
    public void AskedFromBehindASolidThingItFindsAWayRoundIt()
    {
        solid = (x, z) => (x * x) + (z * z) < 16;
        other = (0, 12);
        me = (0, -12);
        asker.Press(nowMs);
        Walk(0, 0, 25);

        Assert.True(comrade.Comes);
        Assert.InRange(Apart(), 3.5, 4.2);
    }

    [Fact]
    public void ShutInItSaysSoAfterSomeSecondsAndStopsForGood()
    {
        solid = (x, z) => Math.Max(Math.Abs(x), Math.Abs(z)) > 2;
        me = (0, -40);
        asker.Press(nowMs);
        Walk(0, 0, 9);
        Assert.True(comrade.Comes);
        Walk(0, 0, 5);

        Assert.False(comrade.Comes);
        Assert.Equal("your comrade cannot get to you", asker.Words);
        Assert.Equal(new Rules.Gui.ComradeSays("Your comrade cannot get to you", "", true), asker.Says());
        Assert.Equal("you cannot get to the other player", comrade.Words);
        Walk(0, 0, 10);
        Assert.Equal(("", ""), (asker.Words, comrade.Words));
    }

    [Fact]
    public void TheKeyAgainAndItsOwnWindowAndWorkAndAHitEachStopIt()
    {
        void Ask()
        {
            asker.Press(nowMs);
            Walk(0, -5, 2);
            Assert.True(comrade.Comes);
        }

        other = (0, 5);
        Ask();
        asker.Press(nowMs);
        Walk(0, -5, 1);
        Assert.False(comrade.Comes);
        Assert.Equal(("your comrade stays", "you stay"), (asker.Words, comrade.Words));

        Ask();
        otherHasControls = true;
        Walk(0, 0, 1);
        Assert.False(comrade.Comes);
        otherHasControls = false;
        Walk(0, 0, 1);
        Assert.False(comrade.Comes);

        Ask();
        otherWorks = true;
        Walk(0, 0, 1);
        Assert.False(comrade.Comes);
        Assert.Equal("your comrade works, and stays", asker.Words);
        asker.Press(nowMs);
        Walk(0, 0, 1);
        Assert.Equal("your comrade works, and stays", asker.Words);
        otherWorks = false;

        Ask();
        otherDowned = true;
        Walk(0, 0, 1);
        Assert.False(comrade.Comes);
        Assert.Equal("your comrade is down", asker.Words);
    }

    // The one who walks with another reads that it is down, that it has called and that it has woken, whichever of them falls;
    // and does not walk after one who has woken far away.
    [Fact]
    public void WhoWalksWithOneWhoFallsReadsHowItIs()
    {
        other = (0, 5);
        asker.Press(nowMs);
        Walk(0, -5, 2);
        (otherDowned, others) = (true, DistressState.Down);
        Walk(0, 0, 1);
        Assert.Equal("your comrade is down", asker.Words);
        Walk(0, 0, 10);
        others = DistressState.Called;
        Walk(0, 0, 1);
        Assert.Equal("your comrade is down, and has called for help", asker.Words);
        Walk(0, 0, 20);
        (other, otherDowned, others) = (InTheOutpost, false, DistressState.Up);
        Walk(0, 0, 1);
        Assert.Equal("your comrade has woken", asker.Words);
        Assert.False(comrade.Comes);
    }

    [Fact]
    public void WhoFollowsOneWhoFallsReadsItAndStaysWhenItWakesFarAway()
    {
        other = (0, 5);
        asker.Press(nowMs);
        Walk(0, -5, 2);
        mine = DistressState.Down;
        Walk(0, 0, 1);
        Assert.Equal((true, "your comrade is down"), (comrade.Comes, comrade.Words));
        mine = DistressState.Called;
        Walk(0, 0, 20);
        Assert.Equal("your comrade is down, and has called for help", comrade.Words);
        var stood = other;
        (me, mine) = (InTheOutpost, DistressState.Up);
        Walk(0, 0, 1);

        Assert.False(comrade.Comes);
        Assert.Equal("your comrade has woken", comrade.Words);
        Walk(5, 0, 5);
        Assert.InRange(Math.Abs(other.X - stood.X) + Math.Abs(other.Z - stood.Z), 0, 0.5);
    }

    // Its server fell before it had saved the fall: it stands where it was, and nobody has woken.
    [Fact]
    public void WhoIsUpWhereItFellHasNotWoken()
    {
        other = (0, 5);
        asker.Press(nowMs);
        Walk(0, -5, 2);
        mine = DistressState.Down;
        Walk(0, 0, 1);
        mine = DistressState.Up;
        Walk(0, 0, 1);
        Assert.Equal("your comrade is down", comrade.Words);
        Walk(0, 0, 2);
        Assert.Equal((true, "you come along with the other player"), (comrade.Comes, comrade.Words));

        // The one who came along has stopped, and is told of as before when it falls again.
        (otherDowned, others) = (true, DistressState.Down);
        Walk(0, 0, 1);
        (otherDowned, others) = (false, DistressState.Up);
        Walk(0, 0, 3);
        Assert.Equal("your comrade is up again", asker.Words);
        (otherDowned, others) = (true, DistressState.Down);
        Walk(0, 0, 1);
        Assert.Equal("your comrade is down", asker.Words);
    }

    [Fact]
    public void WhoWalksAloneIsToldNothing()
    {
        other = (0, 5);
        others = DistressState.Called;
        Walk(0, -5, 1);
        others = DistressState.Up;
        Walk(0, -5, 1);
        Assert.Equal(("", ""), (asker.Words, comrade.Words));
    }

    [Fact]
    public void AWindowThatIsNotHeardIsNotWaitedFor()
    {
        other = (0, 5);
        otherAnswers = false;
        asker.Press(nowMs);
        Walk(0, -5, 3);
        Assert.Equal("the other window does not answer", asker.Words);

        otherAnswers = true;
        asker.Press(nowMs);
        Walk(0, -5, 3);
        Assert.True(comrade.Comes);
        otherAnswers = false;
        Walk(0, -5, 3);
        Assert.False(comrade.Comes);
        Assert.Equal("you stay: the other window is not heard", comrade.Words);
    }

    [Fact]
    public void NothingIsSaidOrWalkedUnasked()
    {
        other = (0, 50);
        Walk(0, -5, 5);
        comrade.Hear(new ComradeSaid(ComradeWord.Here, 1, 2, 2).ToLine(), default, nowMs);
        Walk(0, -5, 1);
        Assert.Equal((0, 50), other);
        Assert.Equal(("", ""), (asker.Words, comrade.Words));
        Assert.Null(asker.Says());
    }

    [Fact]
    public void TheWordsGoAndComeBackAndOthersAreNone()
    {
        var said = new ComradeSaid(ComradeWord.Here, -120_000, 35, 2);
        Assert.Equal("comrade 3 -120000 35 2", said.ToLine());
        Assert.Equal(said, ComradeSaid.Read(said.ToLine()));
        Assert.All(["take", "", "comrade", "comrade 9 0 0 0", "comrade 1 0 0", "comrade 3 a 0 0", "comrade 3 99999999999 0 0"], l => Assert.Null(ComradeSaid.Read(l)));
    }

    [Theory]
    [InlineData(0, 1, 0, 0.25, 45)]
    [InlineData(350, 0, -1, 1, 0)]
    [InlineData(10, 0, 1, 0.5, 100)]
    [InlineData(200, 0, 0, 1, 200)]
    public void ItTurnsTheWayItWalksHalfATurnASecondAtMost(double heading, double x, double z, double seconds, double then) =>
        Assert.InRange(ComradeWalk.Turned(heading, (x, z), seconds), then - 0.001, then + 0.001);
}
