using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck;

public class BotMeasuresTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static readonly State S = new(100, 200, 0);
    private static readonly State S2 = new(150, 200, 0);

    private static DateTimeOffset Ms(int ms) => T0 + TimeSpan.FromMilliseconds(ms);

    private static WorldState Ws(params Other[] others) => new(1, others);

    private static void Receive(BotMeasures measures, int player, params int[] ms)
    {
        foreach (var m in ms)
        {
            measures.Received(player, Ws(), Ms(m));
        }
    }

    [Fact]
    public void HandOverGapIsTheLongestGapWithinASecondOfIt()
    {
        var measures = new BotMeasures();
        measures.HandOver(1, Ms(300));
        Receive(measures, 1, 0, 100, 200, 450, 550, 650);

        Assert.Equal([TimeSpan.FromMilliseconds(250)], measures.HandOverGaps());
    }

    [Fact]
    public void GapsOutsideTheWindowAreNotTheHandOvers()
    {
        var measures = new BotMeasures();
        measures.HandOver(1, Ms(1500));
        Receive(measures, 1, 0, 3000);

        Assert.Empty(measures.HandOverGaps());
        Assert.Equal([TimeSpan.FromMilliseconds(3000)], measures.FallGaps());
    }

    [Fact]
    public void AFrozenServerGivesAFallGap()
    {
        var measures = new BotMeasures();
        Receive(measures, 1, 0, 100, 9100);

        Assert.Equal([TimeSpan.FromMilliseconds(9000)], measures.FallGaps());
    }

    [Fact]
    public void AFallStillOpenAtTheEndIsCounted()
    {
        var measures = new BotMeasures();
        Receive(measures, 1, 0, 100);
        measures.Finish(Ms(5100));
        measures.Finish(Ms(9000));

        Assert.Equal([TimeSpan.FromMilliseconds(5000)], measures.FallGaps());

        var shortRun = new BotMeasures();
        Receive(shortRun, 1, 0, 100);
        shortRun.Finish(Ms(900));

        Assert.Empty(shortRun.FallGaps());
    }

    [Fact]
    public void AGapOfExactlyOneSecondIsNotAFallGap()
    {
        var measures = new BotMeasures();
        Receive(measures, 1, 0, 1000);

        Assert.Empty(measures.FallGaps());
    }

    [Fact]
    public void ASightingAcrossTheBorderIsTimedFromTheLatestMatchingSend()
    {
        var measures = new BotMeasures();
        measures.Sent(2, S, Ms(0));
        measures.Sent(2, S2, Ms(100));
        measures.Sent(2, S, Ms(200));
        measures.OnServer(1, 1);
        measures.OnServer(2, 2);
        measures.Received(1, Ws(new Other(2, S)), Ms(330));

        Assert.Equal([TimeSpan.FromMilliseconds(130)], measures.AcrossSightings());
        Assert.Empty(measures.SameServerSightings());
    }

    [Fact]
    public void SightingsOnTheSameServerAreKeptApart()
    {
        var measures = new BotMeasures();
        measures.Sent(2, S, Ms(0));
        measures.Sent(2, S2, Ms(100));
        measures.Sent(2, S, Ms(200));
        measures.OnServer(1, 1);
        measures.OnServer(2, 1);
        measures.Received(1, Ws(new Other(2, S)), Ms(330));

        Assert.Equal([TimeSpan.FromMilliseconds(130)], measures.SameServerSightings());
        Assert.Empty(measures.AcrossSightings());
    }

    [Fact]
    public void ASightingIsNotCountedWhenAServerIsUnknown()
    {
        var measures = new BotMeasures();
        measures.Sent(2, S, Ms(0));
        measures.OnServer(1, 1);
        measures.Received(1, Ws(new Other(2, S)), Ms(100));

        Assert.Empty(measures.AcrossSightings());
        Assert.Empty(measures.SameServerSightings());
    }

    [Fact]
    public void ASightingIsDedupedPerSenderAndCountedAgainOnceTheSendIsForgotten()
    {
        var measures = new BotMeasures();
        measures.OnServer(1, 1);
        measures.OnServer(2, 2);
        measures.OnServer(3, 2);
        measures.Sent(2, S, Ms(0));
        measures.Received(1, Ws(new Other(2, S)), Ms(100));
        measures.Received(1, Ws(new Other(2, S)), Ms(200));
        Assert.Equal([TimeSpan.FromMilliseconds(100)], measures.AcrossSightings());

        // Another sender's later send does not prune this sender's sightings.
        measures.Sent(3, S, Ms(6000));
        measures.Received(1, Ws(new Other(2, S)), Ms(6100));
        Assert.Single(measures.AcrossSightings());

        // The sender's own later send, past the memory, forgets the old sighting; the same state seen again counts.
        measures.Sent(2, S, Ms(6000));
        measures.Received(1, Ws(new Other(2, S)), Ms(6100));
        measures.Received(1, Ws(new Other(2, S)), Ms(6200));
        Assert.Equal([TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100)], measures.AcrossSightings());
    }

    [Fact]
    public void ASightingIsNotCountedWhenTheSendIsTooOld()
    {
        var measures = new BotMeasures();
        measures.Sent(2, S, Ms(0));
        measures.OnServer(1, 1);
        measures.OnServer(2, 2);
        measures.Received(1, Ws(new Other(2, S)), Ms(6000));

        Assert.Empty(measures.AcrossSightings());
        Assert.Empty(measures.SameServerSightings());
    }

    [Fact]
    public void ASightingIsNotCountedWhenTheStateWasNeverSent()
    {
        var measures = new BotMeasures();
        measures.Sent(2, S2, Ms(0));
        measures.OnServer(1, 1);
        measures.OnServer(2, 2);
        measures.Received(1, Ws(new Other(2, S)), Ms(100));

        Assert.Empty(measures.AcrossSightings());
    }

    [Fact]
    public void TheSameSendSeenAgainIsNotASecondSighting()
    {
        var measures = new BotMeasures();
        measures.Sent(2, S, Ms(0));
        measures.OnServer(1, 1);
        measures.OnServer(2, 2);
        measures.Received(1, Ws(new Other(2, S)), Ms(100));
        measures.Received(1, Ws(new Other(2, S)), Ms(150));

        Assert.Equal([TimeSpan.FromMilliseconds(100)], measures.AcrossSightings());
    }

    [Fact]
    public void LinesGiveTheFigures()
    {
        var measures = new BotMeasures();

        // Three hand-over gaps: 100, 200 and 300 ms, for players 11, 12 and 13.
        for (var i = 1; i <= 3; i++)
        {
            measures.HandOver(10 + i, Ms(50));
            Receive(measures, 10 + i, 0, i * 100);
        }

        // One fall gap of 9000 ms.
        Receive(measures, 5, 0, 9000);

        // Twenty sightings across the border, 10 to 200 ms; every send 500 ms after the last.
        measures.OnServer(3, 1);
        measures.OnServer(4, 2);
        for (var k = 1; k <= 20; k++)
        {
            var state = new State(k, 0, 0);
            measures.Sent(4, state, Ms(500 * k));
            measures.Received(3, Ws(new Other(4, state)), Ms((500 * k) + (10 * k)));
        }

        // One sighting on the same server: 50 ms.
        measures.OnServer(6, 1);
        measures.OnServer(7, 1);
        measures.Sent(7, S, Ms(0));
        measures.Received(6, Ws(new Other(7, S)), Ms(50));

        Assert.Equal(
            [
                "measurement 4, hand-over: 3 hand-overs; longest gap in world states: median 200 ms, 95th percentile 300 ms, longest 300 ms",
                "measurement 6, from a fall to playable: 1 gaps over 1 s; median 9000 ms, longest 9000 ms",
                "measurement 7, shadows: across the border 20 sightings, median 100 ms, 95th percentile 190 ms; on the same server 1 sightings, median 50 ms, 95th percentile 50 ms",
            ],
            measures.Lines());
    }

    [Fact]
    public void LinesOfAnEmptyRunSayNone()
    {
        Assert.Equal(
            [
                "measurement 4, hand-over: no hand-overs",
                "measurement 6, from a fall to playable: no bot went more than 1 s without world states",
                "measurement 7, shadows: across the border no sightings; on the same server no sightings",
            ],
            new BotMeasures().Lines());
    }

    [Fact]
    public void ServersAreKnownOnlyOnceABotIsToldItsServer()
    {
        var measures = new BotMeasures();
        Receive(measures, 1, 0, 100);
        Assert.False(measures.KnowsServers);

        measures.OnServer(1, 2);
        Assert.True(measures.KnowsServers);
    }
}
