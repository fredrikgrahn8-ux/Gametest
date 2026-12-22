using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class MeasurementSixTests
{
    private static readonly DateTimeOffset Kill = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static Fall FallOf(double fromSeconds, int ms, int server, int[] before, int[] after, bool told) =>
        new(Kill + TimeSpan.FromSeconds(fromSeconds), ms, server, before, after, told);

    private static BotRecord Bot(int player, params Fall[] falls) =>
        new(player, Kill - TimeSpan.FromMinutes(1), Kill + TimeSpan.FromMinutes(1), 0) { Falls = falls };

    [Fact]
    public void OnlyTheKillsFallsOnTheKilledServerCount()
    {
        var bots = new[]
        {
            Bot(1, FallOf(-0.1, 3080, 2, [3], [3], true)),
            Bot(2, FallOf(-0.05, 3400, 2, [], [], false)),
            Bot(3, FallOf(-14, 3000, 1, [], [], false)),
            Bot(4, FallOf(1.5, 2000, 2, [], [], false)),
        };

        var six = MeasurementSix.Of(bots, "killed", 2, Kill);

        Assert.Equal(2, six.BotsOnIt);
        Assert.Equal([3080, 3400], six.LostMs);
        Assert.Equal(3080, six.MedianMs);
        Assert.Equal(3400, six.LongestMs);
        Assert.Equal(1, six.CarriedBefore);
        Assert.Equal(1, six.CarriedAfter);
        Assert.Equal(0, six.ThingsLost);
        Assert.Equal(0, six.NotTold);
        Assert.Equal("killed", six.Fault);
        Assert.Equal(2, six.Server);
    }

    [Fact]
    public void AThingNotCarriedAfterIsLost()
    {
        var six = MeasurementSix.Of([Bot(1, FallOf(0, 3000, 2, [3, 5], [3], true))], "killed", 2, Kill);

        Assert.Equal(1, six.ThingsLost);
        Assert.Equal(2, six.CarriedBefore);
        Assert.Equal(1, six.CarriedAfter);
    }

    [Fact]
    public void ABotThatCarriedAndWasNotToldCounts()
    {
        var six = MeasurementSix.Of(
            [Bot(1, FallOf(0, 3000, 2, [3], [3], false)), Bot(2, FallOf(0, 3000, 2, [], [], false))], "killed", 2, Kill);

        Assert.Equal(1, six.NotTold);
    }

    [Fact]
    public void OnlyTheFirstFallOfABotCounts()
    {
        var six = MeasurementSix.Of(
            [Bot(1, FallOf(-0.2, 3000, 2, [], [], true), FallOf(0.3, 9000, 2, [], [], true))], "frozen", 2, Kill);

        Assert.Equal([3000], six.LostMs);
    }

    [Fact]
    public void AFallExactlyAtTheWindowEdgeCounts()
    {
        var six = MeasurementSix.Of(
            [Bot(1, FallOf(1, 3000, 2, [], [], true)), Bot(2, FallOf(-1, 3100, 2, [], [], true)), Bot(3, FallOf(1.001, 3200, 2, [], [], true))],
            "killed", 2, Kill);

        Assert.Equal(2, six.BotsOnIt);
    }

    [Theory]
    [InlineData(3080, "3.1")]
    [InlineData(3400, "3.4")]
    [InlineData(5000, "5.0")]
    [InlineData(5001, "5.1")]
    [InlineData(999, "1.0")]
    [InlineData(0, "0.0")]
    public void TenthsRoundUp(int ms, string expected) => Assert.Equal(expected, MeasurementSix.Tenths(ms));

    [Fact]
    public void NoFallsIsNoBots()
    {
        var six = MeasurementSix.Of([Bot(1)], "killed", 2, Kill);

        Assert.Equal(0, six.BotsOnIt);
        Assert.Equal(0, six.LongestMs);
        Assert.Equal(0, six.MedianMs);
    }

    [Fact]
    public void MedianIsNearestRank()
    {
        var bots = Enumerable.Range(1, 4).Select(i => Bot(i, FallOf(0, i * 1000, 2, [], [], true))).ToArray();

        Assert.Equal(2000, MeasurementSix.Of(bots, "killed", 2, Kill).MedianMs);
    }

    [Fact]
    public void NoneHasNoFault()
    {
        Assert.Equal(string.Empty, MeasurementSix.None.Fault);
    }
}
