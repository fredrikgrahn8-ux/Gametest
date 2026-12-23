using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class WorkStepTests
{
    [Fact]
    public void TheCasingTakesFourHundredTurnsAtTenTurnsASecond() =>
        Assert.Equal(400, new WorkStep("break the casing", 40, 150, 40).Turns(10));

    [Fact]
    public void TheStrengthsAreOnlySoundAndVibration() =>
        Assert.Equal(new ChannelStrengths(0, 150, 40, 0), new WorkStep("break the casing", 40, 150, 40).Strengths);

    [Fact]
    public void ZeroSecondsThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkStep("a", 0, 1, 1));

    [Fact]
    public void ANegativeSoundThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkStep("a", 1, -1, 1));

    [Fact]
    public void ANegativeVibrationThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkStep("a", 1, 1, -1));

    [Fact]
    public void ZeroStrengthsAreAllowed()
    {
        var step = new WorkStep("a", 1, 0, 0);
        Assert.Equal(default, step.Strengths);
    }

    [Fact]
    public void AnEmptyNameThrows() =>
        Assert.Throws<ArgumentException>(() => new WorkStep("", 1, 1, 1));

    [Fact]
    public void ANullNameThrows() =>
        Assert.ThrowsAny<ArgumentException>(() => new WorkStep(null!, 1, 1, 1));

    [Fact]
    public void ZeroTurnsPerSecondThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkStep("a", 1, 1, 1).Turns(0));

    [Fact]
    public void OneTurnPerSecondIsAllowed() => Assert.Equal(7, new WorkStep("a", 7, 1, 1).Turns(1));
}
