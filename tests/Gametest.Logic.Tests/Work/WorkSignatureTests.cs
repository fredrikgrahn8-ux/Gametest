using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class WorkSignatureTests
{
    private static readonly WorkStep Casing = new("break the casing", 40, 150, 40);

    [Fact]
    public void WithoutAStepItIsTheFeet() =>
        Assert.Equal(new ChannelStrengths(20, 0, 0, 0), WorkSignature.With(new ChannelStrengths(20, 0, 0, 0), null));

    [Fact]
    public void AStepAddsItsSoundAndVibration() =>
        Assert.Equal(
            new ChannelStrengths(20, 150, 40, 0), WorkSignature.With(new ChannelStrengths(20, 0, 0, 0), Casing));

    [Fact]
    public void TheLargerOfFeetAndStepCountsAndHeatAndLightStay() =>
        Assert.Equal(
            new ChannelStrengths(35, 200, 40, 5), WorkSignature.With(new ChannelStrengths(35, 200, 30, 5), Casing));

    [Fact]
    public void TheFeetWinWhenLargerInVibrationAndSoundsStepWins() =>
        Assert.Equal(
            new ChannelStrengths(0, 150, 90, 0), WorkSignature.With(new ChannelStrengths(0, 100, 90, 0), Casing));

    [Fact]
    public void TheAlarmIsLouderThanTheStep()
    {
        var quiet = new WorkStep("bypass the lock", 30, 20, 5);
        var feet = new ChannelStrengths(35, 10, 3, 5);
        Assert.Equal(new ChannelStrengths(35, 1000, 5, 5), WorkSignature.With(feet, quiet, 1000));
        Assert.Equal(new ChannelStrengths(35, 20, 5, 5), WorkSignature.With(feet, quiet, 0));
        Assert.Equal(new ChannelStrengths(35, 1000, 3, 5), WorkSignature.With(feet, null, 1000));
        Assert.Equal(new ChannelStrengths(35, 20, 5, 5), WorkSignature.With(feet, quiet));
    }

    [Fact]
    public void ANegativeAlarmThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => WorkSignature.With(new ChannelStrengths(0, 0, 0, 0), Casing, -1));
}
