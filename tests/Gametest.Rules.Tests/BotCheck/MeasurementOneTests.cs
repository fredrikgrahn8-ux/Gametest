using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck;

public class MeasurementOneTests
{
    private const string Expected = "measurement 1: 300 bots on cell server 1, turn median 3.1 ms, p99 7.4 ms, longest 12.0 ms (a turn is 100 ms); longest GC pause 4.2 ms; per client down 11.3 kB/s (ceiling 30), up 1.6 kB/s (ceiling 4)";

    private static ServerFigures Figures(int server) => new(server, 50, 300, 100, 200, 300, 400, 11300, 1600, 7, 4000, 3100, 7400, 12000, 4200);

    private static Dictionary<int, ServerFigures> Latest(params int[] servers) => servers.ToDictionary(s => s, Figures);

    private static IReadOnlyList<string> Lines(double factor) => BotMeasures.MeasurementOne(
        Latest(1),
        new Dictionary<int, int> { [1] = 300 },
        (long)(11300 * factor * 300 * 10),
        (long)(1600 * factor * 300 * 10),
        TimeSpan.FromSeconds(3000));

    [Fact]
    public void MeasurementOneLineHasTheOwnersForm()
    {
        var old = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("sv-SE");
        try
        {
            var lines = Lines(1.0);
            Assert.Equal([Expected], lines);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = old;
        }
    }

    [Fact]
    public void MeasurementOnePicksTheServerWithMostBots()
    {
        var lines = BotMeasures.MeasurementOne(
            Latest(1, 2),
            new Dictionary<int, int> { [1] = 100, [2] = 200 },
            0,
            0,
            TimeSpan.Zero);
        Assert.Single(lines);
        Assert.StartsWith("measurement 1: 200 bots on cell server 2, ", lines[0], StringComparison.Ordinal);
    }

    [Fact]
    public void BotsOwnCountLineOnlyWhenItDiffersByMoreThanTenPercent()
    {
        Assert.Single(Lines(1.09));
        Assert.Single(Lines(0.91));
        var above = Lines(1.11);
        Assert.Equal(2, above.Count);
        Assert.Equal("measurement 1, the bots' own count: per client down 12.5 kB/s, up 1.8 kB/s", above[1]);
        var below = Lines(0.89);
        Assert.Equal(2, below.Count);
        Assert.Equal("measurement 1, the bots' own count: per client down 10.1 kB/s, up 1.4 kB/s", below[1]);
    }

    [Fact]
    public void NoFiguresGivesTheNoFiguresLine()
    {
        var lines = BotMeasures.MeasurementOne(new Dictionary<int, ServerFigures>(), new Dictionary<int, int> { [1] = 5 }, 100, 100, TimeSpan.FromSeconds(1));
        Assert.Equal(["measurement 1: no figures from the cell servers"], lines);
    }

    [Fact]
    public void WithoutServerCountsTheBusiestServerInTheFiguresStandsIn()
    {
        var lines = BotMeasures.MeasurementOne(Latest(3), new Dictionary<int, int>(), 0, 0, TimeSpan.Zero);
        Assert.Equal([Expected.Replace("cell server 1", "cell server 3", StringComparison.Ordinal)], lines);
    }

    [Fact]
    public void ReceivedLineShowsTheMeanRateOverTheBots()
    {
        Assert.Equal(
            "measurement 1, received: each bot got 10.0 world states a second of 10",
            BotMeasures.ReceivedLine([(1000, TimeSpan.FromSeconds(100)), (900, TimeSpan.FromSeconds(90))]));
        Assert.Equal(
            "measurement 1, received: each bot got 0.3 world states a second of 10",
            BotMeasures.ReceivedLine([(3, TimeSpan.FromSeconds(10))]));
    }

    [Fact]
    public void BotsLostAreNotCountedOnTheirServer()
    {
        var measures = new BotMeasures();
        measures.OnServer(1, 1);
        measures.OnServer(2, 1);
        measures.OnServer(3, 2);
        measures.Lost(2);
        Assert.Equal(1, measures.BotsPerServer()[1]);
        Assert.Equal(1, measures.BotsPerServer()[2]);
    }
}
