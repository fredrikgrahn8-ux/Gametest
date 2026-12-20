using System.Globalization;
using System.Text.RegularExpressions;
using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class GamepadTests
{
    private const double DeadZone = Gamepad.DeadZone;

    [Fact]
    public void EveryActionHasTheGamepadDeadZone()
    {
        foreach (var (action, events) in ClientProject.InputActions())
        {
            var match = Regex.Match(events, "\"deadzone\": ([0-9.]+),");
            Assert.True(match.Success, $"{action} has no dead zone");
            Assert.True(
                double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) is var zone && Math.Abs(zone - DeadZone) < 1e-9,
                $"{action}: dead zone {match.Groups[1].Value}, not {DeadZone}");
        }
    }

    [Fact]
    public void OnlyTheFocusedWindowHearsTheGamepad() =>
        Assert.Contains(
            "[input_devices]\n\njoypads/ignore_joypad_on_unfocused_application=true\n",
            ClientProject.RepoFile("client", "project.godot"),
            StringComparison.Ordinal);

    [Fact]
    public void APressedButtonTakesTheControls() => Assert.True(Gamepad.ButtonTakes(pressed: true));

    [Fact]
    public void ALetGoButtonTakesNothing() => Assert.False(Gamepad.ButtonTakes(pressed: false));

    [Theory]
    [InlineData(0)]
    [InlineData(0.05)]
    [InlineData(-0.19)]
    [InlineData(0.2)]
    [InlineData(-0.2)]
    public void AStickInsideTheDeadZoneTakesNothing(double value) => Assert.False(Gamepad.AxisTakes(value, DeadZone));

    [Theory]
    [InlineData(0.21)]
    [InlineData(-0.21)]
    [InlineData(1)]
    [InlineData(-1)]
    public void AStickBeyondTheDeadZoneTakesTheControls(double value) => Assert.True(Gamepad.AxisTakes(value, DeadZone));

    [Fact]
    public void AFullStickTurnsTheSpeedInOneSecond() => Assert.Equal(150, Gamepad.StickDegrees(1, 150, 1), 9);

    [Fact]
    public void AHalfStickToTheLeftTurnsHalfAsFarTheOtherWay() =>
        Assert.Equal(-1.25, Gamepad.StickDegrees(-0.5, 150, 1.0 / 60), 9);

    [Fact]
    public void AStickAtRestTurnsNothing() => Assert.Equal(0, Gamepad.StickDegrees(0, 150, 1.0 / 60), 9);

    [Fact]
    public void ThirtyFramesOfAFullStickTurnSeventyFiveDegrees()
    {
        var heading = 0.0;
        for (var frame = 0; frame < 30; frame++)
        {
            heading += Gamepad.StickDegrees(1, 150, 1.0 / 60);
        }

        Assert.Equal(75, heading, 9);
    }

    [Fact]
    public void WithoutARecentReleaseAStickBeyondTheDeadZoneTakes()
    {
        var guard = new StickGuard();
        Assert.True(guard.Takes(0, 3, 0.9, DeadZone));
    }

    [Fact]
    public void AHeldStickDoesNotTakeAfterARelease()
    {
        var guard = new StickGuard();
        guard.Release();
        Assert.False(guard.Takes(0, 3, 0.9, DeadZone));
        Assert.False(guard.Takes(0, 3, 0.95, DeadZone));
    }

    [Fact]
    public void AStickThatCameBackInsideTheDeadZoneTakesAgainWhenPushed()
    {
        var guard = new StickGuard();
        guard.Release();
        Assert.False(guard.Takes(0, 3, 0.9, DeadZone));
        Assert.False(guard.Takes(0, 3, 0.05, DeadZone));
        Assert.True(guard.Takes(0, 3, 0.9, DeadZone));
    }

    [Fact]
    public void RestingOneAxisDoesNotFreeAnother()
    {
        var guard = new StickGuard();
        guard.Release();
        Assert.False(guard.Takes(0, 2, 0.0, DeadZone));
        Assert.False(guard.Takes(0, 3, 0.9, DeadZone));
    }

    [Fact]
    public void RestingOneDeviceDoesNotFreeAnother()
    {
        var guard = new StickGuard();
        guard.Release();
        Assert.False(guard.Takes(0, 3, 0.0, DeadZone));
        Assert.False(guard.Takes(1, 3, 0.9, DeadZone));
    }

    [Fact]
    public void ASecondReleaseGuardsAgain()
    {
        var guard = new StickGuard();
        guard.Release();
        Assert.False(guard.Takes(0, 3, 0.0, DeadZone));
        Assert.True(guard.Takes(0, 3, 0.9, DeadZone));
        guard.Release();
        Assert.False(guard.Takes(0, 3, 0.9, DeadZone));
    }
}
