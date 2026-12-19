using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class GaitTests
{
    private const double Tolerance = 1e-9;

    private static void Near(double expected, double actual) => Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

    // The switch speeds, worked out by hand: sqrt(0.975 * 5.357...) and sqrt(5.357... * 8.25) at leg-length ratio 1.
    private const double WalkToJog = 2.285435250825165;
    private const double JogToSprint = 6.648039453209387;
    private const double Just = 1e-6;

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
    public void TheNaturalSpeedsAreTheMeasuredOnes()
    {
        Near(1.3 / (4.0 / 3.0), Gait.WalkSpeed);
        Near(5.0 / (28.0 / 30.0), Gait.JogSpeed);
        Near(5.5 / (2.0 / 3.0), Gait.SprintSpeed);
    }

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
        // At the walk-jog switch the walk plays 2.344 times as fast as authored and the jog 0.427 times, whatever the leg.
        Assert.InRange(Gait.Pick((WalkToJog * ratio) - Just, ratio).PlayRate, 2.3440, 2.3441);
        Assert.InRange(Gait.Pick((WalkToJog * ratio) + Just, ratio).PlayRate, 0.4266, 0.4267);
        Assert.InRange(Gait.Pick((JogToSprint * ratio) - Just, ratio).PlayRate, 1.2409, 1.2410);
        Assert.InRange(Gait.Pick((JogToSprint * ratio) + Just, ratio).PlayRate, 0.8058, 0.8059);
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
        // At every speed the longer leg plays the same clip more slowly, or a slower clip.
        for (var speed = 0.0; speed <= 12; speed += 0.01)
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
    public void AGlideIsNotASprint()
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
    public void ShownSpeedFallsToZeroWhenStatesStop()
    {
        var tracker = new GaitTracker();
        for (var i = 0; i <= 20; i++)
        {
            tracker.Observe(i * 50L, i * 0.4, 0);
        }

        Assert.True(tracker.Shown(1000) > 6);
        Assert.True(tracker.Shown(1000 + GaitTracker.StallMs) > 6);
        Near(0, tracker.Shown(1000 + GaitTracker.StallMs + 1));
    }

    [Fact]
    public void ATrackerIgnoresARepeatedOrOlderTimestampAndCapsATeleport()
    {
        var tracker = new GaitTracker();
        tracker.Observe(100, 0, 0);
        tracker.Observe(100, 50, 0);
        tracker.Observe(50, 90, 0);
        Near(0, tracker.Shown(100));
        tracker.Observe(150, 1000, 0);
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
}
