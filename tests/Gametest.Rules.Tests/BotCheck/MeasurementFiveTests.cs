using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class MeasurementFiveTests
{
    private static readonly DateTimeOffset Frozen = new(2026, 12, 20, 20, 0, 20, TimeSpan.Zero);

    private static FencedRow Row(int server, long fence, double seconds) => new(server, fence, new DateTimeOffset(2026, 12, 20, 20, 0, 0, TimeSpan.Zero).AddSeconds(seconds));

    [Fact]
    public void OnlyTheWokenServersOldNumbersAfterTheReplacementCount()
    {
        FencedRow[] refused = [Row(1, 7, 28), Row(1, 7, 28.1), Row(2, 7, 28), Row(1, 40, 30), Row(1, 7, 22.9)];

        var five = MeasurementFive.Of(1, Frozen, 40, [], refused, []);

        Assert.Equal(2, five.Sent);
        Assert.Equal(0, five.Booked);
    }

    [Fact]
    public void ABookedRowOfTheWokenServerCounts()
    {
        var five = MeasurementFive.Of(1, Frozen, 40, [Row(1, 7, 28)], [], []);

        Assert.Equal(1, five.Booked);
        Assert.Equal(1, five.Sent);
    }

    [Fact]
    public void ARowBeforeTheReplacementDoesNotCount()
    {
        var five = MeasurementFive.Of(1, Frozen, 40, [Row(1, 7, 21)], [], []);

        Assert.Equal(0, five.Booked);
        Assert.Equal(0, five.Sent);
    }

    [Fact]
    public void ASaveTakenFromTheWokenServerCounts()
    {
        var five = MeasurementFive.Of(1, Frozen, 40, [], [], [Row(1, 7, 28)]);

        Assert.Equal(1, five.SavesTaken);
    }

    [Fact]
    public void AServerThatStoppedAndSentNothingStoppedFirst()
    {
        var five = MeasurementFive.Of(1, Frozen, 40, [], [], [], stopped: true);

        Assert.True(five.StoppedFirst);
        Assert.Equal(0, five.Sent);
    }

    [Fact]
    public void AServerThatSentNothingAndDidNotStopDidNotStopFirst()
    {
        var five = MeasurementFive.Of(1, Frozen, 40, [], [], [], stopped: false);

        Assert.False(five.StoppedFirst);
    }

    [Fact]
    public void StoppedFirstNeedsNothingSent()
    {
        var five = MeasurementFive.Of(1, Frozen, 40, [], [Row(1, 7, 28)], [], stopped: true);

        Assert.False(five.StoppedFirst);
        Assert.Equal(1, five.Sent);
    }
}
