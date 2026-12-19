using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class GaitClipHoldTests
{
    private const double Tolerance = 1e-9;

    private static void Near(double expected, double actual) =>
        Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

    [Fact]
    public void TheMarginIsTenPercent() => Near(1.1, GaitClipHold.Margin);

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.2)]
    public void HoveringAtTheWalkJogSwitchDoesNotFlicker(double ratio)
    {
        var hold = new GaitClipHold();
        var switchAt = Gait.WalkToJog * ratio;
        Assert.Equal(Gait.Walk, hold.Pick(switchAt * 0.9, ratio).Clip);
        foreach (var f in new[] { 1.01, 0.99, 1.05, 0.95, 1.09, 0.92 })
        {
            Assert.Equal(Gait.Walk, hold.Pick(switchAt * f, ratio).Clip);
        }

        Assert.Equal(Gait.Jog, hold.Pick(switchAt * 1.11, ratio).Clip);
        foreach (var f in new[] { 0.99, 1.01, 0.95, 1.05, 0.92 })
        {
            Assert.Equal(Gait.Jog, hold.Pick(switchAt * f, ratio).Clip);
        }

        Assert.Equal(Gait.Walk, hold.Pick(switchAt / 1.11, ratio).Clip);
    }

    [Fact]
    public void CrossingTheJogSprintSwitchByTenPercentSwitches()
    {
        var hold = new GaitClipHold();
        Assert.Equal(Gait.Jog, hold.Pick(5).Clip);
        Assert.Equal(Gait.Jog, hold.Pick((Gait.JogToSprint * GaitClipHold.Margin) - 1e-6).Clip);
        Assert.Equal(Gait.Sprint, hold.Pick((Gait.JogToSprint * GaitClipHold.Margin) + 1e-6).Clip);
        Assert.Equal(Gait.Sprint, hold.Pick((Gait.JogToSprint / GaitClipHold.Margin) + 1e-6).Clip);
        Assert.Equal(Gait.Jog, hold.Pick((Gait.JogToSprint / GaitClipHold.Margin) - 1e-6).Clip);
    }

    [Fact]
    public void ExactlyTenPercentPastASwitchSwitchesAndExactlyTenPercentShortHolds()
    {
        var hold = new GaitClipHold();
        hold.Pick(1);
        Assert.Equal(Gait.Jog, hold.Pick(Gait.WalkToJog * GaitClipHold.Margin).Clip);
        Assert.Equal(Gait.Jog, hold.Pick(Gait.WalkToJog / GaitClipHold.Margin).Clip);
        Assert.Equal(Gait.Sprint, hold.Pick(Gait.JogToSprint * GaitClipHold.Margin).Clip);
        Assert.Equal(Gait.Sprint, hold.Pick(Gait.JogToSprint / GaitClipHold.Margin).Clip);
    }

    [Fact]
    public void AHeldClipStillCarriesTheSpeed()
    {
        var hold = new GaitClipHold();
        hold.Pick(2);
        var held = hold.Pick(Gait.WalkToJog * 1.05, 1.0);
        Assert.Equal(Gait.Walk, held.Clip);
        Near(Gait.WalkToJog * 1.05 / Gait.WalkSpeed, held.PlayRate);
    }

    [Fact]
    public void AHeldSprintKeepsItsRateCap()
    {
        var hold = new GaitClipHold();
        hold.Pick(9);
        Near(Gait.MaxSprintRate, hold.Pick(50).PlayRate);
        Near(Gait.MaxSprintRate, Gait.Play(Gait.Sprint, 50).PlayRate);
    }

    [Fact]
    public void IdleIsImmediate()
    {
        var hold = new GaitClipHold();
        Assert.Equal(Gait.Sprint, hold.Pick(9).Clip);
        var stop = hold.Pick(Gait.IdleBelow - 0.01);
        Assert.Equal(Gait.Idle, stop.Clip);
        Near(1, stop.PlayRate);
        Assert.Equal(Gait.Walk, hold.Pick(Gait.IdleBelow).Clip);
        Assert.Equal(Gait.Idle, hold.Pick(0).Clip);
    }

    [Fact]
    public void FromIdleTheFreshPickPlays()
    {
        var hold = new GaitClipHold();
        Assert.Equal(Gait.Idle, hold.Pick(0).Clip);
        Assert.Equal(Gait.Jog, hold.Pick(Gait.WalkToJog * 1.01).Clip);
    }

    [Fact]
    public void AJumpPastTheBandSwitchesAtOnce()
    {
        var hold = new GaitClipHold();
        Assert.Equal(Gait.Walk, hold.Pick(1).Clip);
        Assert.Equal(Gait.Sprint, hold.Pick(9).Clip);
        Assert.Equal(Gait.Walk, hold.Pick(1).Clip);
    }

    [Fact]
    public void IdlePlayedOnPurposeIsIdle()
    {
        var idle = Gait.Play(Gait.Idle, 3);
        Assert.Equal(Gait.Idle, idle.Clip);
        Near(1, idle.PlayRate);
    }
}
