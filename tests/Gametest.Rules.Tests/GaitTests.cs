using Gametest.Rules.Bodies;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class GaitTests
{
    private const double Tolerance = 1e-9;

    private static void Near(double expected, double actual) => Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

    // The switch speeds, worked out by hand: sqrt(1.006 * 5.968) and sqrt(5.968 * 8.69) at leg-length ratio 1.
    private const double WalkToJog = 2.4502669242349904;
    private const double JogToSprint = 7.2015220613423105;
    private const double Just = 1e-6;

    // How late the one late state is in SteadyMotionWithNormalPacketGapsNeverDropsToZero, in milliseconds.
    private const long LateMs = 150;

    private static readonly string[] SlowToFast = ["Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop"];

    [Theory]
    [InlineData(0)]
    [InlineData(0.19)]
    public void StandingIsIdle(double speed)
    {
        var pick = Gait.Pick(speed);
        Assert.Equal("Idle_Loop", pick.Clip);
        Near(1, pick.PlayRate);
    }

    [Theory]
    [InlineData("Walk_Loop", Gait.WalkSpeed)]
    [InlineData("Jog_Fwd_Loop", Gait.JogSpeed)]
    [InlineData("Sprint_Loop", Gait.SprintSpeed)]
    public void AtAClipsNaturalSpeedItPlaysAtRateOne(string clip, double speed)
    {
        var pick = Gait.Pick(speed);
        Assert.Equal(clip, pick.Clip);
        Near(1, pick.PlayRate);
    }

    [Fact]
    public void TheNaturalSpeedsAreTheFootMeasuredOnes()
    {
        Near(1.006, Gait.WalkSpeed);
        Near(5.968, Gait.JogSpeed);
        Near(8.69, Gait.SprintSpeed);
    }

    // The calm walk has a clip of its own, with a longer step, so that it is no hurried patter at 1.7 m/s: some two steps a second.
    [Theory]
    [InlineData(1.7, 1.0)]
    [InlineData(1.44, 1.0)]
    [InlineData(1.7, 1.1)]
    public void WhoStrollsHasItsOwnClipAndItsFeetKeepUp(double speed, double legs)
    {
        var pick = Gait.AsSaid(Gait.Pick(speed, legs), true, speed, legs);

        Assert.Equal(Gait.Stroll, pick.Clip);
        Near(speed, pick.PlayRate * Gait.NaturalSpeed(pick, legs));
        Assert.True(pick.PlayRate < Gait.Pick(speed, legs).PlayRate);
        Assert.Equal(Gait.Pick(speed, legs), Gait.AsSaid(Gait.Pick(speed, legs), false, speed, legs));
    }

    // It is asked for by speed and bearing, whoever asks: at every speed that is no jog, also where the body still holds the jog's clip.
    [Theory]
    [InlineData(0.8)]
    [InlineData(1.5)]
    [InlineData(2.4)]
    [InlineData(PersonBearing.CreepsBelow)]
    public void TheCalmStepIsThereAtEverySpeedBelowTheJog(double speed)
    {
        foreach (var clip in new[] { Gait.Walk, Gait.Jog })
        {
            var pick = Gait.AsSaid(Gait.Play(clip, speed), true, speed);

            Assert.Equal(Gait.Stroll, pick.Clip);
            Near(speed, pick.PlayRate * Gait.NaturalSpeed(pick));
        }
    }

    // They jog and run by movements of their own, at the speeds where the clips do, and their feet keep up; whoever walks or stands does it as before.
    [Theory]
    [InlineData(5, 1.0, Gait.Trot)]
    [InlineData(5, 0.95, Gait.Trot)]
    [InlineData(3, 1.0, Gait.Trot)]
    [InlineData(8, 1.0, Gait.Run)]
    [InlineData(8, 0.95, Gait.Run)]
    public void TheTwoPeopleHaveAJogAndARunOfTheirOwn(double speed, double legs, string clip)
    {
        var pick = Gait.OfPeople(Gait.Pick(speed, legs), speed, legs);

        Assert.Equal(clip, pick.Clip);
        Near(speed, pick.PlayRate * Gait.NaturalSpeed(pick, legs));
        foreach (var slow in new[] { 0, 0.5, 2 })
        {
            Assert.Equal(Gait.Pick(slow, legs), Gait.OfPeople(Gait.Pick(slow, legs), slow, legs));
        }
    }

    [Theory]
    [InlineData(0, -1, 0)]
    [InlineData(1, 0, 90)]
    [InlineData(0, 1, 180)]
    [InlineData(-1, 0, -90)]
    [InlineData(2, -2, 45)]
    public void AWayIsSaidAsAHeadingIs(double x, double z, double degrees) => Near(degrees, Gait.Bearing(x, z));

    // Another's way is read from where it is seen, in whole centimetres and sixty times a second: at a stroll less than three of them at a time.
    [Theory]
    [InlineData(1.7, 20)]
    [InlineData(1.7, 205)]
    [InlineData(5, 77)]
    [InlineData(8, -60)]
    public void AnothersWayIsReadFromItsMoves(double speed, double heading)
    {
        var tracker = new GaitTracker();
        var (sin, cos) = Math.SinCos(heading * Math.PI / 180);
        for (var i = 0; i < 90; i++)
        {
            var ms = i * 1000L / 60;
            tracker.Observe(ms, Math.Round(speed * ms * sin / 10) / 100, Math.Round(-speed * ms * cos / 10) / 100);
            if (i > 20)
            {
                Assert.InRange(Math.Abs(Math.IEEERemainder(tracker.Way - heading, 360)), 0, 5);
            }
        }
    }

    [Fact]
    public void WhoStopsAndGoesAnotherWayHasTheNewOneAtOnce()
    {
        var tracker = new GaitTracker();
        for (var i = 0; i <= 10; i++)
        {
            tracker.Observe(i * 20, i * 0.1, 0);
        }

        Near(90, tracker.Way);
        tracker.Observe(1000, 1, 0.1);
        Near(180, tracker.Way);

        // Nor is where one has been put a way that one went.
        tracker.Observe(1020, -500, 0.1);
        tracker.Observe(1040, -500, 0);
        Near(0, tracker.Way);
    }

    // Who turns about while running has the legs straight under the body all the way: read in the world they came after, by 54 degrees in a quick turn.
    [Theory]
    [InlineData(360, 0)]
    [InlineData(-360, 0)]
    [InlineData(180, 45)]
    [InlineData(360, -90)]
    public void WhoTurnsWhileMovingHasTheLegsWithTheBody(double turnsASecond, double way)
    {
        var tracker = new GaitTracker();
        var (x, z) = (0.0, 0.0);
        for (var i = 0; i < 120; i++)
        {
            var facing = Math.Max(0, i - 40) / 60.0 * turnsASecond;
            var (sin, cos) = Math.SinCos((facing + way) * Math.PI / 180);
            (x, z) = (x + (5 / 60.0 * sin), z - (5 / 60.0 * cos));
            tracker.Observe(i * 1000L / 60, Math.Round(x, 2), Math.Round(z, 2), facing);
            if (i > 20)
            {
                Assert.InRange(Math.Abs(Math.IEEERemainder(tracker.Way - way, 360)), 0, 5);
            }
        }
    }

    // One who faces about in a moment and runs back takes no steps backward meanwhile.
    [Fact]
    public void AnAboutFaceIsNoStepBackward()
    {
        var tracker = new GaitTracker();
        for (var i = 0; i <= 60; i++)
        {
            tracker.Observe(i * 16L, 0, (i <= 30 ? -i : i - 60) * 0.12, i <= 30 ? 0 : 180);
            if (i > 0)
            {
                Near(0, tracker.Way);
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(8)]
    public void WhoStandsJogsOrRunsDoesItAsBeforeWhateverIsSaid(double speed) =>
        Assert.Equal(Gait.Pick(speed), Gait.AsSaid(Gait.Pick(speed), true, speed));

    [Fact]
    public void TheSwitchesAreAtTheGeometricMeansOfNeighbouringSpeeds()
    {
        Near(WalkToJog, Gait.WalkToJog);
        Near(JogToSprint, Gait.JogToSprint);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.2)]
    public void TheClipSwitchesAtTheScaledGeometricMean(double ratio)
    {
        Assert.Equal("Walk_Loop", Gait.Pick((WalkToJog * ratio) - Just, ratio).Clip);
        Assert.Equal("Jog_Fwd_Loop", Gait.Pick((WalkToJog * ratio) + Just, ratio).Clip);
        Assert.Equal("Jog_Fwd_Loop", Gait.Pick((JogToSprint * ratio) - Just, ratio).Clip);
        Assert.Equal("Sprint_Loop", Gait.Pick((JogToSprint * ratio) + Just, ratio).Clip);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.2)]
    public void OnEachSideOfASwitchTheRateCarriesTheSpeed(double ratio)
    {
        // At the walk-jog switch the walk plays 2.436 times as fast as authored and the jog 0.411 times, whatever the leg.
        Assert.InRange(Gait.Pick((WalkToJog * ratio) - Just, ratio).PlayRate, 2.4356, 2.4357);
        Assert.InRange(Gait.Pick((WalkToJog * ratio) + Just, ratio).PlayRate, 0.4105, 0.4106);
        Assert.InRange(Gait.Pick((JogToSprint * ratio) - Just, ratio).PlayRate, 1.2066, 1.2067);
        Assert.InRange(Gait.Pick((JogToSprint * ratio) + Just, ratio).PlayRate, 0.8287, 0.8288);
    }

    [Fact]
    public void TheMatchsWalkIsAJogAndItsRunASprint()
    {
        var walk = Gait.Pick(5);
        Assert.Equal("Jog_Fwd_Loop", walk.Clip);
        Near(5 / Gait.JogSpeed, walk.PlayRate);
        var run = Gait.Pick(8);
        Assert.Equal("Sprint_Loop", run.Clip);
        Near(8 / Gait.SprintSpeed, run.PlayRate);
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(0.5)]
    [InlineData(2)]
    public void SlowerThanTheSwitchTheWalkPlays(double speed)
    {
        var pick = Gait.Pick(speed);
        Assert.Equal("Walk_Loop", pick.Clip);
        Near(speed / Gait.WalkSpeed, pick.PlayRate);
    }

    [Fact]
    public void PlayRateTimesNaturalSpeedIsShownSpeed()
    {
        foreach (var ratio in new[] { 1.0, 0.8, 1.2 })
        {
            for (var speed = 0.3; speed <= 12; speed += 0.07)
            {
                var pick = Gait.Pick(speed, ratio);
                var natural = Gait.NaturalSpeed(pick, ratio);
                var sprintLimit = Gait.MaxSprintRate * Gait.SprintSpeed * ratio;
                Near(Math.Min(speed, sprintLimit), pick.PlayRate * natural);
            }
        }
    }

    [Fact]
    public void ALongerLegPlaysSlower()
    {
        // At every speed shown the longer leg plays the same clip more slowly, or a slower clip.
        for (var speed = 0.0; speed <= Gait.MaxShownSpeed; speed += 0.01)
        {
            var normal = Gait.Pick(speed);
            var tall = Gait.Pick(speed, 1.2);
            var normalOrder = Array.IndexOf(SlowToFast, normal.Clip);
            var tallOrder = Array.IndexOf(SlowToFast, tall.Clip);
            Assert.True(tallOrder <= normalOrder, $"at {speed} m/s the longer leg plays {tall.Clip}, faster than {normal.Clip}");
            if (tallOrder == normalOrder && normal.Clip != "Idle_Loop")
            {
                Assert.True(tall.PlayRate < normal.PlayRate, $"at {speed} m/s the longer leg plays {tall.Clip} no slower");
            }
        }
    }

    [Fact]
    public void TheSprintRateIsCapped()
    {
        var pick = Gait.Pick(100);
        Assert.Equal("Sprint_Loop", pick.Clip);
        Near(Gait.MaxSprintRate, pick.PlayRate);
        Near(1.5, Gait.MaxSprintRate);
    }

    [Fact]
    public void ShownSpeedSmoothsOver150Milliseconds()
    {
        Near(0, Gait.ShownSpeed(0, 0, 0.1));
        var after150 = Gait.ShownSpeed(0, 8, 0.15);
        Near(8 * (1 - Math.Exp(-1)), after150);
        Near(8, Gait.ShownSpeed(8, 8, 0.05));
        Near(4, Gait.ShownSpeed(4, 4, 0));
        Assert.True(Gait.ShownSpeed(0, 8, 1) > 7.9);
    }

    [Fact]
    public void ShownSpeedIsCappedAtTenMetresPerSecond()
    {
        Near(10, Gait.MaxShownSpeed);
        Near(10, Gait.ShownSpeed(10, 500, 1));
        Near(10, Gait.ShownSpeed(500, 500, 0.016));
    }

    [Fact]
    public void ATrackerReadsSpeedFromPositions()
    {
        var tracker = new GaitTracker();
        Near(0, tracker.Shown(0));
        for (var i = 0; i <= 40; i++)
        {
            tracker.Observe(i * 50L, i * 0.25, 0); // 5 m/s along x
        }

        Assert.InRange(tracker.Shown(2000), 4.9, 5.01);
        tracker.Observe(2050, 10, 0.05 * 5); // a sideways step of the same size
        Assert.InRange(tracker.Shown(2050), 4.9, 7.1);
    }

    [Fact]
    public void AStopReachesZeroWithin200Milliseconds()
    {
        var tracker = new GaitTracker();
        for (var i = 0; i <= 60; i++)
        {
            tracker.Observe(i * 16L, i * 0.08, 0); // 5 m/s, a frame every 16 ms
        }

        // The body stands at 4.8 m from 960 ms on; it is still drawn there every frame.
        for (var t = 976L; t <= 1400; t += 16)
        {
            tracker.Observe(t, 4.8, 0);
        }

        Assert.True(GaitTracker.StallMs <= 200);
        Assert.True(tracker.Shown(960 + GaitTracker.StallMs - 1) > 4);
        Near(0, tracker.Shown(960 + GaitTracker.StallMs));
        Near(0, tracker.Shown(1400));
    }

    [Theory]
    [InlineData(150, 0.5)]
    [InlineData(150, 5)]
    [InlineData(150, 8)]
    [InlineData(67, 5)]
    [InlineData(67, 8)]
    public void SteadyMotionWithNormalPacketGapsNeverDropsToZero(int cadenceMs, double speed)
    {
        // A sender moving at a steady speed, its states arriving every cadenceMs give or take 20 ms, and one state
        // 150 ms late, the states after it held up behind it; the interpolator shows them, in whole centimetres, every
        // 16 or 17 ms, and the tracker reads them.
        var interpolator = new Interpolator();
        var tracker = new GaitTracker();
        var arrivals = new List<(long At, State State)>();
        long sent = 0;
        long heldUntil = 0;
        for (var n = 0; sent <= 12000; n++)
        {
            sent = n * (long)cadenceMs;
            var jitter = ((n * 7 % 5) - 2) * 10; // -20 to +20 ms, in a fixed order
            var at = sent + 1000 + jitter;
            if (n == 40)
            {
                heldUntil = at + LateMs;
            }

            arrivals.Add((Math.Max(at, heldUntil), new State((int)Math.Round(speed * sent / 10.0), 0, 0)));
        }

        var next = 0;
        var frame = 0;
        for (long now = 1000; now <= 13000; now += frame++ % 3 == 0 ? 17 : 16)
        {
            while (next < arrivals.Count && arrivals[next].At <= now)
            {
                interpolator.Add(arrivals[next].At, arrivals[next].State);
                next++;
            }

            if (interpolator.Sample(now) is { } state)
            {
                tracker.Observe(now, state.XCm / 100.0, state.ZCm / 100.0);
            }

            if (now >= 2000)
            {
                Assert.True(tracker.Shown(now) >= Gait.IdleBelow, $"at {now} ms the shown speed is {tracker.Shown(now)}");
            }
        }
    }

    [Fact]
    public void AMoveAfterAStopStartsFromStanding()
    {
        var tracker = new GaitTracker();
        for (var i = 0; i <= 20; i++)
        {
            tracker.Observe(i * 50L, i * 0.4, 0); // 8 m/s
        }

        Assert.True(tracker.Shown(1000) > 6);
        tracker.Observe(1000 + GaitTracker.StallMs, 8.4, 0); // the first move after a stop
        Near(0, tracker.Shown(1000 + GaitTracker.StallMs));
        tracker.Observe(1050 + GaitTracker.StallMs, 8.45, 0); // then 1 m/s for 50 ms, smoothed from 0
        Assert.InRange(tracker.Shown(1050 + GaitTracker.StallMs), 0.2834, 0.2835);
    }

    [Fact]
    public void AMoveJustBeforeTheStallIsStillMeasured()
    {
        var tracker = new GaitTracker();
        tracker.Observe(0, 0, 0);
        tracker.Observe(GaitTracker.StallMs - 1, 1, 0);
        Assert.True(tracker.Shown(GaitTracker.StallMs - 1) > 1);
    }

    [Fact]
    public void APositionThatDidNotMoveIsNotASample()
    {
        var tracker = new GaitTracker();
        tracker.Observe(0, 0, 0);
        tracker.Observe(100, 0.5, 0); // 5 m/s
        var shown = tracker.Shown(100);
        tracker.Observe(116, 0.5 + (0.9 * GaitTracker.MovedMetres), 0); // within a millimetre: the same place
        Near(shown, tracker.Shown(116));
        tracker.Observe(132, 0.5 + (2 * GaitTracker.MovedMetres), 0); // 2 mm in 32 ms: a sample, slower
        Assert.True(tracker.Shown(132) < shown);
    }

    [Fact]
    public void AMoveOfExactlyAMillimetreIsNotASample()
    {
        var tracker = new GaitTracker();
        tracker.Observe(0, 0, 0);
        tracker.Observe(100, GaitTracker.MovedMetres, 0);
        Near(0, tracker.Shown(100));
    }

    [Fact]
    public void TheOwnSpeedIsShownAsItIs()
    {
        Near(5, Gait.OwnShownSpeed(0, 5, false));
        Near(0, Gait.OwnShownSpeed(8, 0, false));
        Near(Gait.MaxShownSpeed, Gait.OwnShownSpeed(0, 50, false));
        Near(0, Gait.OwnShownSpeed(3, -1, false));
    }

    [Fact]
    public void AGlideBackHoldsTheOwnSpeed()
    {
        Near(5, Gait.OwnShownSpeed(5, 0, true));
        Near(5, Gait.OwnShownSpeed(5, 9, true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void ALegLengthRatioMustBePositiveAndFinite(double ratio)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Gait.Pick(5, ratio));
        Assert.Throws<ArgumentOutOfRangeException>(() => Gait.Pick(0, ratio));
    }

    [Fact]
    public void ATrackerIgnoresARepeatedOrOlderTimestampAndCapsATeleport()
    {
        var tracker = new GaitTracker();
        tracker.Observe(100, 0, 0);
        tracker.Observe(100, 50, 0);
        tracker.Observe(50, 90, 0);
        Near(0, tracker.Shown(100));
        tracker.Observe(150, 40, 0);
        Assert.InRange(tracker.Shown(150), 0, Gait.MaxShownSpeed);
        Assert.True(tracker.Shown(150) > 1);
    }

    [Fact]
    public void ARepeatedTimestampDoesNotMoveTheBaseline()
    {
        var tracker = new GaitTracker();
        tracker.Observe(100, 0, 0);
        tracker.Observe(100, 50, 0);
        tracker.Observe(200, 0, 0);
        Near(0, tracker.Shown(200));
    }

    [Fact]
    public void ADiagonalStepIsMeasuredByItsLength()
    {
        var tracker = new GaitTracker();
        for (var i = 0; i <= 60; i++)
        {
            tracker.Observe(i * 100L, 3 * 0.1 * i, 4 * 0.1 * i); // 5 m/s along a 3-4-5 line
        }

        Assert.InRange(tracker.Shown(6000), 4.99, 5.01);
    }

    [Fact]
    public void WhoIsSuddenlyInAnotherPlaceHasNotRunThere()
    {
        var tracker = new GaitTracker();
        tracker.Observe(0, 0, 0);
        tracker.Observe(16, 750, 0);

        Assert.Equal(0, tracker.Shown(16));
    }
}
