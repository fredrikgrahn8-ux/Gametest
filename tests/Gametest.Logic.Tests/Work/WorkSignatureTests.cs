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
}
