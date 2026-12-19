using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class GaitTests
{
    private const double Tolerance = 1e-9;

    private static void Near(double expected, double actual) => Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

    [Theory]
    [InlineData(0)]
    [InlineData(0.19)]
    public void StandingIsIdle(double speed)
    {
        var pick = Gait.Pick(speed);
        Assert.Equal("Idle_Loop", pick.ClipA);
        Assert.Equal("Idle_Loop", pick.ClipB);
        Near(0, pick.Blend);
        Near(1, pick.PlayRate);
    }

    [Theory]
    [InlineData("Walk_Loop", Gait.WalkSpeed)]
    [InlineData("Jog_Fwd_Loop", Gait.JogSpeed)]
    [InlineData("Sprint_Loop", Gait.SprintSpeed)]
    public void AtAClipsNaturalSpeedItPlaysAloneAtRateOne(string clip, double speed)
    {
        var pick = Gait.Pick(speed);
        Assert.Equal(clip, pick.ClipA);
        Assert.Equal(clip, pick.ClipB);
        Near(0, pick.Blend);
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
    public void BetweenTwoClipsTheBlendIsLinearInSpeed()
    {
        var mid = Gait.Pick((Gait.WalkSpeed + Gait.JogSpeed) / 2);
        Assert.Equal("Walk_Loop", mid.ClipA);
        Assert.Equal("Jog_Fwd_Loop", mid.ClipB);
        Near(0.5, mid.Blend);

        var quarter = Gait.Pick(Gait.JogSpeed + (0.25 * (Gait.SprintSpeed - Gait.JogSpeed)));
        Assert.Equal("Jog_Fwd_Loop", quarter.ClipA);
        Assert.Equal("Sprint_Loop", quarter.ClipB);
        Near(0.25, quarter.Blend);
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(0.5)]
    [InlineData(0.975)]
    public void BelowWalkSpeedWalkPlaysAloneSlower(double speed)
    {
        var pick = Gait.Pick(speed);
        Assert.Equal("Walk_Loop", pick.ClipA);
        Assert.Equal("Walk_Loop", pick.ClipB);
        Near(0, pick.Blend);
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
                Assert.InRange(pick.Blend, 0, 1);
            }
        }
    }

    [Fact]
    public void ALongerLegPlaysSlower()
    {
        var normal = Gait.Pick(0.9);
        var tall = Gait.Pick(0.9, 1.2);
        Assert.Equal(normal.ClipA, tall.ClipA);
        Near(normal.PlayRate / 1.2, tall.PlayRate);

        var normalSprint = Gait.Pick(10);
        var tallSprint = Gait.Pick(10, 1.2);
        Assert.Equal("Sprint_Loop", normalSprint.ClipA);
        Assert.Equal("Sprint_Loop", tallSprint.ClipA);
        Near(normalSprint.PlayRate / 1.2, tallSprint.PlayRate);

        // Inside a blend the rate stays one and the longer leg shows as more of the slower clip.
        Assert.True(Gait.Pick(5, 1.2).Blend < Gait.Pick(5).Blend);
    }

    [Fact]
    public void AGlideIsNotASprint()
    {
        var pick = Gait.Pick(100);
        Assert.Equal("Sprint_Loop", pick.ClipA);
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
