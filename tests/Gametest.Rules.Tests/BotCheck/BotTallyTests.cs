using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck;

public class BotTallyTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static Welcome WelcomeAt(int player, int xCm) => new(player, 100, new State(xCm, 0, 0), "commit");

    /// <summary>A positions chunk as the cell server sends it; the first chunk of a turn carries the player's own condition.</summary>
    private static Positions Chunk(uint turn, params Moved[] moved) => new(turn, moved, new You(100, 0, 0));

    [Fact]
    public void ABotNeverWelcomedIsPlayerZeroAndSendsNothing()
    {
        var tally = new BotTally(3, WalkPattern.Crowd, T);

        Assert.Null(tally.Next(T + TimeSpan.FromSeconds(1)));
        tally.Leave(T + TimeSpan.FromSeconds(5));

        Assert.Equal(new BotRecord(0, T, T + TimeSpan.FromSeconds(5), 0), tally.Record(T + TimeSpan.FromSeconds(9)));
    }

    [Fact]
    public void APutBackMovesTheBotAndItWalksOnFromThere()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);
        Assert.Equal(0, tally.PutBacks);

        var back = new State(-9000, 500, 0);
        tally.Take(new PutBack(130, back), T + TimeSpan.FromSeconds(2));
        var first = tally.Next(T + TimeSpan.FromSeconds(2));
        var later = tally.Next(T + TimeSpan.FromSeconds(3));

        Assert.Equal(1, tally.PutBacks);
        Assert.Equal(BotWalk.At(WalkPattern.Crowd, 0, back, TimeSpan.Zero), first!.State);
        Assert.Equal(BotWalk.At(WalkPattern.Crowd, 0, back, TimeSpan.FromSeconds(1)), later!.State);
        Assert.True(later.Turn > first.Turn);
    }

    [Fact]
    public void ABackpackNowIsTakenAndTheLastCarriedIdsKept()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        Assert.Empty(tally.Carried);
        tally.Take(WelcomeAt(7, 0), T);
        var crate = new ThingSeen(4, 0, 0, CrateRecipeWire.Of(Gametest.Logic.Things.CrateRecipe.First));

        tally.Take(Codec.Decode(Codec.Encode(new BackpackNow([crate], 0))), T + TimeSpan.FromSeconds(1));
        Assert.Equal([4], tally.Carried);

        tally.Take(new BackpackNow([], 5), T + TimeSpan.FromSeconds(2));
        Assert.Empty(tally.Carried);
    }

    [Fact]
    public void ARecordLineWithoutPutBacksIsAnHonestOneWithNone()
    {
        var record = BotTally.ParseLine("""{"player":7,"welcomedAt":"2026-12-17T12:00:00.0000000Z","leftAt":"2026-12-17T12:01:00.0000000Z","handOvers":4}""");

        Assert.Equal(0, record.PutBacks);
        Assert.False(record.Cheater);
    }

    [Fact]
    public void ACheatingBotWalksThreeTimesItsPaceAndSaysSoInItsRecord()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T, cheats: true);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new PutBack(130, new State(0, 0, 0)), T);

        var step = tally.Next(T + TimeSpan.FromSeconds(1));

        Assert.True(tally.Cheats);
        Assert.Equal(BotWalk.At(WalkPattern.Crowd, 0, new State(0, 0, 0), TimeSpan.FromSeconds(3)), step!.State);
        Assert.Equal(new BotRecord(7, T, T + TimeSpan.FromSeconds(2), 0, 1, true), tally.Record(T + TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public void APutBackBeforeTheWelcomeIsNotCounted()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(new PutBack(130, new State(1, 2, 3)), T);

        Assert.Equal(0, tally.PutBacks);
        Assert.Null(tally.Next(T + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void AWelcomedBotWalksFromItsPlaceWithTurnsFromTheWelcome()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T + TimeSpan.FromSeconds(1));

        var first = tally.Next(T + TimeSpan.FromSeconds(1));
        var second = tally.Next(T + TimeSpan.FromSeconds(2));

        Assert.Equal(new PlayerState(100, BotWalk.At(WalkPattern.Crowd, 0, new State(0, 0, 0), TimeSpan.Zero)), first);
        Assert.Equal(new PlayerState(115, BotWalk.At(WalkPattern.Crowd, 0, new State(0, 0, 0), TimeSpan.FromSeconds(1))), second);
        Assert.Equal(-500, second!.State.XCm);
    }

    [Fact]
    public void TurnsAdvanceFifteenASecondOfTimeSinceTheWelcome()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);

        var turns = Enumerable.Range(0, 31).Select(i => tally.Next(T + TimeSpan.FromMilliseconds(100 * i))!.Turn).ToList();

        Assert.Equal(100u, turns[0]);
        Assert.Equal(115u, turns[10]);
        Assert.Equal(145u, turns[30]);
        Assert.All(turns.Zip(turns.Skip(1)), p => Assert.True(p.Second > p.First));
    }

    [Fact]
    public void TwoSendsInTheSameTurnStillGetIncreasingTurns()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);

        var first = tally.Next(T)!.Turn;
        var again = tally.Next(T + TimeSpan.FromMilliseconds(10))!.Turn;
        var before = tally.Next(T - TimeSpan.FromSeconds(1))!.Turn;
        var later = tally.Next(T + TimeSpan.FromMilliseconds(70))!.Turn;

        Assert.Equal([100u, 101u, 102u, 103u], [first, again, before, later]);
        Assert.Equal(116u, tally.Next(T + TimeSpan.FromMilliseconds(1100))!.Turn);
    }

    [Fact]
    public void ASecondWelcomeIsIgnored()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T + TimeSpan.FromSeconds(1));
        tally.Take(WelcomeAt(8, 900), T + TimeSpan.FromSeconds(2));
        tally.Leave(T + TimeSpan.FromSeconds(3));

        Assert.Equal(new BotRecord(7, T + TimeSpan.FromSeconds(1), T + TimeSpan.FromSeconds(3), 0), tally.Record(T));
    }

    [Fact]
    public void AHandOverIsAChangeOfCellServerNotARepeatedTestInfo()
    {
        var tally = new BotTally(0, WalkPattern.Cross, T);
        tally.Take(WelcomeAt(7, 0), T);
        foreach (var server in new[] { 1, 1, 2, 2, 1, 2 })
        {
            tally.Take(new TestInfo(server, []), T);
        }

        Assert.Equal(3, tally.Record(T).HandOvers);
    }

    private static BorderSegment[] Line(int xCm) => [new BorderSegment(xCm, -1000, xCm, 1000), new BorderSegment(xCm, 1000, xCm, 3000)];

    [Fact]
    public void AWalkingCrossingCountsOnce()
    {
        var tally = new BotTally(0, WalkPattern.Cross, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new TestInfo(2, Line(0)), T);
        tally.Take(new TestInfo(1, Line(0)), T);

        Assert.Equal(1, tally.Record(T).HandOvers);
    }

    [Fact]
    public void AServerChangeWithNewBordersIsNotAHandOver()
    {
        // A cell move, a drift, or a replacement and take-up: the line moved, the bot did not walk over it.
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new TestInfo(1, Line(0)), T);
        tally.Take(new TestInfo(2, Line(-2500)), T);
        tally.Take(new TestInfo(1, Line(0)), T);

        Assert.Equal(0, tally.Record(T).HandOvers);
    }

    [Fact]
    public void EqualBordersAreComparedByValueInAnyOrder()
    {
        var tally = new BotTally(0, WalkPattern.Cross, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new TestInfo(2, Line(0)), T);
        tally.Take(new TestInfo(1, [.. Line(0).Reverse()]), T);
        tally.Take(new TestInfo(2, Line(0)), T);

        Assert.Equal(2, tally.Record(T).HandOvers);
    }

    [Fact]
    public void ARunWithNoBotLostOrRefusedHasNoFailure()
    {
        var stayed = new BotTally(0, WalkPattern.Crowd, T);
        stayed.Take(WelcomeAt(7, 0), T);
        stayed.Leave(T + TimeSpan.FromSeconds(60));
        var neverWelcomed = new BotTally(1, WalkPattern.Crowd, T);
        neverWelcomed.Lose(T + TimeSpan.FromSeconds(5));

        Assert.Null(BotTally.FailureOf([stayed, neverWelcomed]));
    }

    [Fact]
    public void ABotLostAfterItsWelcomeOrRefusedIsAFailure()
    {
        var lost = new BotTally(0, WalkPattern.Crowd, T);
        lost.Take(WelcomeAt(7, 0), T);
        lost.Lose(T + TimeSpan.FromSeconds(2));
        var lostToo = new BotTally(1, WalkPattern.Crowd, T);
        lostToo.Take(WelcomeAt(8, 0), T);
        lostToo.Lose(T + TimeSpan.FromSeconds(3));
        lostToo.Leave(T + TimeSpan.FromSeconds(60));
        var refused = new BotTally(2, WalkPattern.Crowd, T);
        refused.Refuse(T);

        Assert.Equal("bots: 2 lost after their welcome, 1 refused", BotTally.FailureOf([lost, lostToo, refused]));
        Assert.Equal("bots: 0 lost after their welcome, 1 refused", BotTally.FailureOf([refused]));
        Assert.Equal(T + TimeSpan.FromSeconds(2), lost.Record(T + TimeSpan.FromSeconds(60)).LeftAt);
    }

    [Fact]
    public void ABotThatLeftAtTheEndIsNotLostAfterwards()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Leave(T + TimeSpan.FromSeconds(60));
        tally.Lose(T + TimeSpan.FromSeconds(61));

        Assert.Null(BotTally.FailureOf([tally]));
    }

    [Fact]
    public void AfterLeavingABotSendsNothingAndKeepsItsFirstLeavingTime()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Leave(T + TimeSpan.FromSeconds(4));
        tally.Leave(T + TimeSpan.FromSeconds(6));

        Assert.True(tally.Left);
        Assert.Null(tally.Next(T + TimeSpan.FromSeconds(5)));
        Assert.Equal(T + TimeSpan.FromSeconds(4), tally.Record(T + TimeSpan.FromSeconds(9)).LeftAt);
    }

    [Fact]
    public void ABotStillHereAtTheEndLeavesThen()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);

        Assert.False(tally.Left);
        Assert.Equal(T + TimeSpan.FromSeconds(9), tally.Record(T + TimeSpan.FromSeconds(9)).LeftAt);
    }

    [Fact]
    public void ARecordLineIsJsonWithUtcIsoTimes()
    {
        var record = new BotRecord(7, new DateTimeOffset(2026, 12, 17, 13, 0, 0, 500, TimeSpan.FromHours(1)), T + TimeSpan.FromSeconds(60), 4);

        Assert.Equal(
            """{"player":7,"welcomedAt":"2026-12-17T12:00:00.5000000Z","leftAt":"2026-12-17T12:01:00.0000000Z","handOvers":4,"handOversCarrying":0,"putBacks":0,"cheater":false,"carried":"-","pickUps":0,"gives":0,"putDowns":0,"refusals":0,"falls":[]}""",
            BotTally.ToLine(record));
    }

    [Fact]
    public void ARecordLineRoundTrips()
    {
        BotRecord[] records =
        [
            new(7, T + TimeSpan.FromTicks(1234567), T + TimeSpan.FromSeconds(60), 4),
            new(0, T, T + TimeSpan.FromSeconds(1), 0),
            new(8, T, T + TimeSpan.FromSeconds(2), 1, 5, true),
        ];

        foreach (var record in records)
        {
            var line = BotTally.ToLine(record);
            Assert.Equal(record, BotTally.ParseLine(line));
        }

        Assert.Contains("\"player\":0,", BotTally.ToLine(records[1]), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"player":7,"leftAt":"2026-12-17T12:01:00Z","handOvers":4}""")]
    [InlineData("""{"player":7,"welcomedAt":"yesterday","leftAt":"2026-12-17T12:01:00Z","handOvers":4}""")]
    public void AMalformedLineIsRefused(string line)
    {
        Assert.Throws<FormatException>(() => BotTally.ParseLine(line));
    }

    [Fact]
    public void PlayerIsZeroBeforeTheWelcome()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        Assert.Equal(0, tally.Player);

        tally.Take(WelcomeAt(7, 0), T);

        Assert.Equal(7, tally.Player);
    }

    [Fact]
    public void TakeFeedsTheMeasures()
    {
        var measures = new BotMeasures();
        var tally = new BotTally(0, WalkPattern.Cross, T, measures);
        var borders = new[] { new BorderSegment(0, -100, 0, 100) };
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new TestInfo(1, borders), T + TimeSpan.FromMilliseconds(10));
        tally.Take(Chunk(1), T + TimeSpan.FromMilliseconds(100));
        tally.Take(new TestInfo(2, borders), T + TimeSpan.FromMilliseconds(150));
        tally.Take(Chunk(2), T + TimeSpan.FromMilliseconds(300));

        Assert.Equal([TimeSpan.FromMilliseconds(200)], measures.HandOverGaps());

        // This bot is now on server 2, so a bot on server 1 that it sights is across the border.
        measures.OnServer(9, 1);
        measures.Sent(9, new State(1, 1, 0), T + TimeSpan.FromMilliseconds(400));
        tally.Take(Chunk(3, new Moved(9, new State(1, 1, 0))), T + TimeSpan.FromMilliseconds(450));

        Assert.Equal([TimeSpan.FromMilliseconds(50)], measures.AcrossSightings());
    }

    [Fact]
    public void NextRecordsTheSentState()
    {
        var measures = new BotMeasures();
        var sender = new BotTally(0, WalkPattern.Crowd, T, measures);
        var watcher = new BotTally(1, WalkPattern.Crowd, T, measures);
        sender.Take(WelcomeAt(7, 0), T);
        watcher.Take(WelcomeAt(8, 0), T);
        sender.Take(new TestInfo(1, []), T);
        watcher.Take(new TestInfo(2, []), T);

        var sent = sender.Next(T + TimeSpan.FromMilliseconds(100));
        watcher.Take(Chunk(1, new Moved(7, sent!.State)), T + TimeSpan.FromMilliseconds(170));

        Assert.Equal([TimeSpan.FromMilliseconds(70)], measures.AcrossSightings());
    }

    [Fact]
    public void BotTallyCountsTurnsNotChunks()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);

        tally.Take(Chunk(7, new Moved(8, new State(1, 0, 0))), T + TimeSpan.FromMilliseconds(100));
        tally.Take(new Positions(7, [new Moved(9, new State(2, 0, 0))]), T + TimeSpan.FromMilliseconds(101));
        tally.Take(Chunk(8, new Moved(8, new State(3, 0, 0)), new Moved(9, new State(4, 0, 0))), T + TimeSpan.FromMilliseconds(200));

        Assert.Equal(2, tally.WorldStates);
    }

    [Fact]
    public void ChunksBeforeTheWelcomeAreNotCounted()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(Chunk(7, new Moved(8, new State(1, 0, 0))), T);

        Assert.Equal(0, tally.WorldStates);
    }

    [Fact]
    public void BotTallyFeedsMeasuresTheOthersEachChunkMoved()
    {
        var measures = new BotMeasures();
        var tally = new BotTally(0, WalkPattern.Crowd, T, measures);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new TestInfo(1, []), T);
        measures.OnServer(8, 1);
        measures.OnServer(9, 2);
        measures.Sent(8, new State(1, 0, 0), T + TimeSpan.FromMilliseconds(10));
        measures.Sent(9, new State(2, 0, 0), T + TimeSpan.FromMilliseconds(10));

        // The rarely-values and the two chunks of one turn arrive apart; each other is sighted when its chunk comes.
        tally.Take(new Rarely(9, 2, 0, 100, 0), T + TimeSpan.FromMilliseconds(30));
        tally.Take(Chunk(5, new Moved(8, new State(1, 0, 0))), T + TimeSpan.FromMilliseconds(40));
        tally.Take(new Positions(5, [new Moved(9, new State(2, 0, 0))]), T + TimeSpan.FromMilliseconds(60));
        tally.Take(new PlayerLeft(9), T + TimeSpan.FromMilliseconds(70));
        tally.Take(new OutOfRange(8), T + TimeSpan.FromMilliseconds(70));
        tally.Take(new Effect(8, 0, false, 0), T + TimeSpan.FromMilliseconds(70));

        Assert.Equal([TimeSpan.FromMilliseconds(30)], measures.SameServerSightings());
        Assert.Equal([TimeSpan.FromMilliseconds(50)], measures.AcrossSightings());
        Assert.Equal(1, tally.WorldStates);
    }

    [Fact]
    public void ALateChunkOfAnOlderTurnIsNotAReceipt()
    {
        var measures = new BotMeasures();
        var tally = new BotTally(0, WalkPattern.Crowd, T, measures);
        tally.Take(WelcomeAt(7, 0), T);

        tally.Take(Chunk(5, new Moved(8, new State(1, 0, 0))), T + TimeSpan.FromMilliseconds(100));
        // Turn 4's chunk, late: news for the view (a new other), but not a world state received now, so it does not
        // split the fall from turn 5 to turn 6 in two.
        tally.Take(new Positions(4, [new Moved(9, new State(3, 0, 0))]), T + TimeSpan.FromMilliseconds(700));
        tally.Take(Chunk(6, new Moved(8, new State(2, 0, 0))), T + TimeSpan.FromMilliseconds(1300));
        measures.Finish(T + TimeSpan.FromMilliseconds(1400));

        Assert.Equal(2, tally.WorldStates);
        Assert.Equal([TimeSpan.FromMilliseconds(1200)], measures.FallGaps());
    }

    private static ServerFigures FiguresOf(int server, int turns, int sequence = 1) => new(server, turns, 10, 1000, 2000, 3000, 400, 20000, 2000, sequence, 100, 1000, 2000, 3000, 400);

    [Fact]
    public void TallyKeepsTheLatestFiguresPerServer()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);

        tally.Take(FiguresOf(1, 50, 1), T + TimeSpan.FromSeconds(5));
        tally.Take(FiguresOf(2, 50), T + TimeSpan.FromSeconds(6));
        tally.Take(FiguresOf(1, 49, 2), T + TimeSpan.FromSeconds(10));

        Assert.Equal(2, tally.LatestFigures.Count);
        Assert.Equal(FiguresOf(1, 49, 2), tally.LatestFigures[1]);
        Assert.Equal(FiguresOf(2, 50), tally.LatestFigures[2]);
    }

    [Fact]
    public void AnOlderWindowArrivingLateDoesNotReplaceANewerOne()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(FiguresOf(1, 50, 5), T);
        tally.Take(FiguresOf(1, 49, 4), T + TimeSpan.FromSeconds(1));

        Assert.Equal(FiguresOf(1, 50, 5), tally.LatestFigures[1]);
    }

    [Fact]
    public void FiguresBeforeTheWelcomeAreKeptToo()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);

        tally.Take(FiguresOf(3, 50), T);

        Assert.Equal(FiguresOf(3, 50), tally.LatestFigures[3]);
    }

    [Fact]
    public void TheTotalsSumEachBotsBytesAndTimeFromWelcomeToLeaving()
    {
        var first = new BotTally(0, WalkPattern.Crowd, T);
        first.Take(WelcomeAt(7, 0), T + TimeSpan.FromSeconds(1));
        first.CountBytes(5000, 400);
        first.Leave(T + TimeSpan.FromSeconds(11));
        var second = new BotTally(1, WalkPattern.Crowd, T);
        second.Take(WelcomeAt(8, 0), T + TimeSpan.FromSeconds(2));
        second.CountBytes(3000, 200);
        second.Leave(T + TimeSpan.FromSeconds(7));
        var never = new BotTally(2, WalkPattern.Crowd, T);
        never.CountBytes(10, 0);
        never.Refuse(T + TimeSpan.FromSeconds(1));

        var totals = BotTally.TotalOf([first, second, never]);

        Assert.Equal(TimeSpan.FromSeconds(10), first.Connected);
        Assert.Equal(TimeSpan.Zero, never.Connected);
        Assert.Equal(new BotTotals(8010, 600, TimeSpan.FromSeconds(15)), totals);
    }

    [Fact]
    public void ABotStillHereHasNoConnectedTimeYet()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);

        Assert.Equal(TimeSpan.Zero, tally.Connected);
    }

    private static ThingSeen Crate(int id) => new(id, 0, 0, CrateRecipeWire.Of(Gametest.Logic.Things.CrateRecipe.First));

    // With picture, the bot has had an empty things picture by 1 s; without, none ever came.
    private static BotTally CrateBot(int index, int player = 7, bool picture = true)
    {
        var tally = new BotTally(index, WalkPattern.Crowd, T, crates: true);
        tally.Take(WelcomeAt(player, 0), T);
        if (picture)
        {
            tally.Take(new ThingsNear(1, []), T + S(1));
        }

        return tally;
    }

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void ABotWithoutCratesNeverActs()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new BackpackNow([Crate(1)], 0), T + S(1));

        Assert.Empty(tally.Actions(T + S(2), 8));
        Assert.Empty(tally.Actions(T + S(6), 8));
        Assert.Empty(tally.Actions(T + S(45), 8));
    }

    [Fact]
    public void NothingIsSentBeforeTheWelcomeOrBeforeTwoSeconds()
    {
        var never = new BotTally(0, WalkPattern.Crowd, T, crates: true);
        Assert.Empty(never.Actions(T + S(50), 8));

        var tally = CrateBot(0);
        Assert.Empty(tally.Actions(T, 8));
        Assert.Empty(tally.Actions(T + S(1.99), 8));
    }

    [Fact]
    public void AnEvenBotPicksUpTheNearestCrateAtTwoSecondsOnlyOnce()
    {
        var tally = CrateBot(4);

        Assert.Equal([new PickUp(0)], tally.Actions(T + S(2), 8));
        Assert.Empty(tally.Actions(T + S(2.1), 8));
        Assert.Empty(tally.Actions(T + S(5), 8));
        Assert.Equal(1, tally.PickUps);
    }

    [Fact]
    public void AnOddBotPicksNothingUp()
    {
        var tally = CrateBot(3);

        Assert.Empty(tally.Actions(T + S(2), 8));
        Assert.Empty(tally.Actions(T + S(6), 8));
        Assert.Equal(0, tally.PickUps);
    }

    [Fact]
    public void ABotCarryingACrateGivesItToTheNextBotAtSixSecondsOnlyOnce()
    {
        var tally = CrateBot(0);
        tally.Actions(T + S(2), 8);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(2.2));

        Assert.Empty(tally.Actions(T + S(5.9), 8));
        Assert.Equal([new GiveThing(0, 8)], tally.Actions(T + S(6), 8));
        Assert.Empty(tally.Actions(T + S(7), 8));
        Assert.Equal(1, tally.Gives);
    }

    [Fact]
    public void ABotNotCarryingAtSixSecondsGivesNothingThenOrLater()
    {
        var tally = CrateBot(0);
        tally.Actions(T + S(2), 8);

        Assert.Empty(tally.Actions(T + S(6), 8));
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(6.5));
        Assert.Empty(tally.Actions(T + S(7), 8));
        Assert.Equal(0, tally.Gives);
    }

    [Fact]
    public void ABotGivesOnlyWhenItSeesTheNextBotWithinThreeMetres()
    {
        // Both stand still at x = 0 until the walk starts at 3 s, then walk the same way; the bot sends its place at 6 s first.
        var near = CrateBot(0);
        near.Actions(T + S(2), 8);
        near.Take(new BackpackNow([Crate(3)], 0), T + S(2.2));
        var at = near.Next(T + S(6))!.State;
        near.Take(Chunk(150, new Moved(8, at with { XCm = at.XCm + 300 })), T + S(6));
        Assert.Equal([new GiveThing(0, 8)], near.Actions(T + S(6), 8));

        var far = CrateBot(0);
        far.Actions(T + S(2), 8);
        far.Take(new BackpackNow([Crate(3)], 0), T + S(2.2));
        at = far.Next(T + S(6))!.State;
        far.Take(Chunk(150, new Moved(8, at with { XCm = at.XCm + 301 })), T + S(6));
        Assert.Empty(far.Actions(T + S(6), 8));
        Assert.Equal([3], far.Carried);
    }

    [Fact]
    public void ABotThatSeesOthersButNotTheNextBotStillGives()
    {
        var tally = CrateBot(0);
        tally.Actions(T + S(2), 8);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(2.2));
        tally.Take(Chunk(150, new Moved(9, new State(0, 0, 0))), T + S(5.5));

        Assert.Equal([new GiveThing(0, 8)], tally.Actions(T + S(6), 8));
    }

    [Fact]
    public void ABotWithoutANextBotGivesNothing()
    {
        var tally = CrateBot(28);
        tally.Actions(T + S(2), 0);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(2.2));

        Assert.Empty(tally.Actions(T + S(6), 0));
    }

    [Fact]
    public void AnyBotCarryingACratePutsItDownAtFortyFiveSecondsOnlyOnce()
    {
        var odd = CrateBot(1);
        odd.Take(new BackpackNow([Crate(5)], 0), T + S(7));
        Assert.Empty(odd.Actions(T + S(44.9), 0));
        Assert.Equal([new PutDown(0)], odd.Actions(T + S(45), 0));
        Assert.Empty(odd.Actions(T + S(50), 0));
        Assert.Equal(1, odd.PutDowns);

        var empty = CrateBot(1);
        Assert.Empty(empty.Actions(T + S(45), 0));
        empty.Take(new BackpackNow([Crate(5)], 0), T + S(46));
        Assert.Empty(empty.Actions(T + S(47), 0));
    }

    private static void WorldStateAt(BotTally tally, uint turn, double seconds) =>
        tally.Take(Chunk(turn, new Moved(9, new State(0, 0, 0))), T + S(seconds));

    [Fact]
    public void ACarrierInAFallPutsItsCrateDownOnce()
    {
        var tally = CrateBot(1);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(7));
        WorldStateAt(tally, 100, 20.0);

        Assert.Empty(tally.Actions(T + S(20.9), 0));
        Assert.Equal([new PutDown(0)], tally.Actions(T + S(21.0), 0));
        Assert.Empty(tally.Actions(T + S(22), 0));
        WorldStateAt(tally, 101, 28);
        WorldStateAt(tally, 102, 30);
        Assert.Empty(tally.Actions(T + S(30.9), 0));
        Assert.Equal([new PutDown(0)], tally.Actions(T + S(31), 0));
        Assert.Equal(2, tally.PutDowns);
    }

    [Fact]
    public void ABotCarryingNothingPutsNothingDownInAFall()
    {
        var tally = CrateBot(1);
        WorldStateAt(tally, 100, 20);

        Assert.Empty(tally.Actions(T + S(25), 0));
        Assert.Equal(0, tally.PutDowns);
    }

    [Fact]
    public void ALampBotPutsNothingDownInAFall()
    {
        var tally = SeeingBot(1, Seen(18, 0, Gametest.Logic.Things.CellThings.Pack));
        tally.Actions(T + S(2), 0);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(2.5));
        WorldStateAt(tally, 100, 20);

        Assert.Empty(tally.Actions(T + S(25), 0));
        Assert.Equal(0, tally.PutDowns);
    }

    [Fact]
    public void NoPutDownBeforeTheFirstWorldState()
    {
        var tally = CrateBot(1);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(7));

        Assert.Empty(tally.Actions(T + S(30), 0));
        Assert.Equal(0, tally.PutDowns);
    }

    [Fact]
    public void AHandOverWhileCarryingIsCounted()
    {
        var tally = new BotTally(0, WalkPattern.Cross, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new TestInfo(1, Line(0)), T);
        tally.Take(new TestInfo(2, Line(0)), T);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(1));
        tally.Take(new TestInfo(1, Line(0)), T + S(2));

        Assert.Equal(1, tally.HandOversCarrying);
        Assert.Equal(1, tally.Record(T).HandOversCarrying);
        Assert.Equal(2, tally.Record(T).HandOvers);
    }

    [Fact]
    public void TheRecordLineCarriesTheHandOversCarrying()
    {
        var record = new BotRecord(7, T, T + S(60), 6) { HandOversCarrying = 4 };

        Assert.Equal(4, BotTally.ParseLine(BotTally.ToLine(record)).HandOversCarrying);
        Assert.Equal(record, BotTally.ParseLine(BotTally.ToLine(record)));
        Assert.Contains("\"handOvers\":6,\"handOversCarrying\":4,", BotTally.ToLine(record));
        Assert.Equal(0, BotTally.ParseLine("""{"player":7,"welcomedAt":"2026-12-17T12:00:00Z","leftAt":"2026-12-17T12:01:00Z","handOvers":4}""").HandOversCarrying);
    }

    [Fact]
    public void ALateFirstCallSendsWhatIsDueInScheduleOrder()
    {
        var tally = CrateBot(2);
        tally.Take(new BackpackNow([Crate(1)], 0), T + S(1));

        Assert.Equal<IMessage>([new PickUp(0), new GiveThing(0, 8), new PutDown(0)], tally.Actions(T + S(50), 8));
    }

    [Fact]
    public void TheScheduleKeepsTheFirstWelcomesTime()
    {
        var tally = CrateBot(0);
        tally.Take(WelcomeAt(7, 0), T + S(10));

        Assert.Equal([new PickUp(0)], tally.Actions(T + S(2), 8));
    }

    [Fact]
    public void ACrateBotStandsStillForThreeSecondsThenWalks()
    {
        var tally = CrateBot(0);
        var start = new State(0, 0, 0);

        Assert.Equal(BotWalk.At(WalkPattern.Crowd, 0, start, TimeSpan.Zero), tally.Next(T + S(2.9))!.State);
        Assert.Equal(BotWalk.At(WalkPattern.Crowd, 0, start, S(1)), tally.Next(T + S(4))!.State);
        Assert.Equal(-500, tally.Next(T + S(4))!.State.XCm);
    }

    [Fact]
    public void RefusalsAreCountedAndTheCarriedListStillTaken()
    {
        var tally = CrateBot(0);
        tally.Take(new BackpackNow([Crate(2)], 0), T + S(1));
        tally.Take(new BackpackNow([Crate(2)], 6), T + S(2));
        tally.Take(new BackpackNow([], 0), T + S(3));
        tally.Take(new BackpackNow([Crate(4), Crate(9)], 5), T + S(4));

        Assert.Equal(2, tally.Refusals);
        Assert.Equal([4, 9], tally.Carried);
    }

    [Fact]
    public void TheRecordHasTheCarriedCratesAndTheCounts()
    {
        var tally = CrateBot(0);
        tally.Actions(T + S(2), 8);
        tally.Take(new BackpackNow([Crate(3), Crate(11)], 2), T + S(3));
        tally.Leave(T + S(60));

        var record = tally.Record(T + S(61));

        Assert.Equal([3, 11], record.Carried);
        Assert.Equal(new CrateCounts(1, 0, 0, 1), record.Crates);
        Assert.Contains("\"carried\":\"3,11\"", BotTally.ToLine(record), StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordLineWithCarriedCratesRoundTrips()
    {
        var record = new BotRecord(7, T, T + S(60), 4) { Carried = [3, 11], Crates = new CrateCounts(1, 1, 0, 2) };
        var none = new BotRecord(8, T, T + S(60), 2) { Crates = new CrateCounts(0, 0, 1, 0) };

        Assert.Equal(record, BotTally.ParseLine(BotTally.ToLine(record)));
        Assert.Equal(none, BotTally.ParseLine(BotTally.ToLine(none)));
        Assert.Contains("\"carried\":\"-\"", BotTally.ToLine(none), StringComparison.Ordinal);
        Assert.NotEqual(record, record with { Carried = [3] });
    }

    [Fact]
    public void AnOldRecordLineWithoutCarriedCarriesNothing()
    {
        var record = BotTally.ParseLine("""{"player":7,"welcomedAt":"2026-12-17T12:00:00.0000000Z","leftAt":"2026-12-17T12:01:00.0000000Z","handOvers":4,"putBacks":1,"cheater":false}""");

        Assert.Empty(record.Carried);
        Assert.Equal(CrateCounts.None, record.Crates);
    }

    [Theory]
    [InlineData("""{"player":7,"welcomedAt":"2026-12-17T12:00:00Z","leftAt":"2026-12-17T12:01:00Z","handOvers":4,"carried":"3,x"}""")]
    [InlineData("""{"player":7,"welcomedAt":"2026-12-17T12:00:00Z","leftAt":"2026-12-17T12:01:00Z","handOvers":4,"carried":""}""")]
    [InlineData("""{"player":7,"welcomedAt":"2026-12-17T12:00:00Z","leftAt":"2026-12-17T12:01:00Z","handOvers":4,"carried":3}""")]
    public void AMalformedCarriedIsRefused(string line)
    {
        Assert.Throws<FormatException>(() => BotTally.ParseLine(line));
    }

    private static ThingSeen Seen(int id, int xCm, Gametest.Logic.Things.CrateRecipe recipe) => new(id, xCm, 0, CrateRecipeWire.Of(recipe));

    private static BotTally SeeingBot(int index, params ThingSeen[] things)
    {
        var tally = CrateBot(index);
        tally.Take(new ThingsNear(1, things), T + S(1));
        return tally;
    }

    [Fact]
    public void AnyBotThatSeesAPackAtItsPlacePicksItUpAndKeepsTheLampOn()
    {
        foreach (var index in new[] { 0, 1, 2, 7 })
        {
            var tally = SeeingBot(index, Seen(4, 0, Gametest.Logic.Things.CrateRecipe.First), Seen(18, 0, Gametest.Logic.Things.CellThings.Pack));

            Assert.False(tally.Next(T + S(2.9))!.Lamp);
            Assert.Equal([new PickUp(18)], tally.Actions(T + S(2), 8));
            tally.Take(new BackpackNow([Crate(18)], 0), T + S(2.2));
            Assert.False(tally.Next(T + S(2.9))!.Lamp);
            Assert.True(tally.Next(T + S(3))!.Lamp);
            Assert.True(tally.Next(T + S(30))!.Lamp);
            Assert.Empty(tally.Actions(T + S(6), 8));
            Assert.Empty(tally.Actions(T + S(45), 8));
            Assert.Equal(1, tally.PickUps);
            Assert.Equal(0, tally.Gives);
            Assert.Equal(0, tally.PutDowns);
        }
    }

    [Fact]
    public void ACassetteCountsAsACellAndTheNearestIsChosen()
    {
        var tally = SeeingBot(1, Seen(19, 40, Gametest.Logic.Things.CellThings.Cassette), Seen(18, 30, Gametest.Logic.Things.CellThings.Pack));

        Assert.Equal([new PickUp(18)], tally.Actions(T + S(2), 8));
    }

    [Fact]
    public void AnEvenBotThatSeesOnlyCratesPicksTheNearestAndNeverLightsTheLamp()
    {
        var tally = SeeingBot(2, Seen(4, 0, Gametest.Logic.Things.CrateRecipe.First));

        Assert.Equal([new PickUp(0)], tally.Actions(T + S(2), 8));
        Assert.False(tally.Next(T + S(30))!.Lamp);
    }

    [Fact]
    public void AnOddBotThatSeesOnlyCratesSendsNothing()
    {
        var tally = SeeingBot(1, Seen(4, 0, Gametest.Logic.Things.CrateRecipe.First));

        Assert.Empty(tally.Actions(T + S(2), 8));
        Assert.False(tally.Next(T + S(30))!.Lamp);
    }

    [Fact]
    public void ACellBeyondTheOwnPlaceIsIgnored()
    {
        var tally = SeeingBot(1, Seen(18, CrateSchedule.CellAtPlaceCm + 1, Gametest.Logic.Things.CellThings.Pack));
        var even = SeeingBot(0, Seen(18, CrateSchedule.CellAtPlaceCm + 1, Gametest.Logic.Things.CellThings.Pack));

        Assert.Empty(tally.Actions(T + S(2), 8));
        Assert.Equal([new PickUp(0)], even.Actions(T + S(2), 8));
        Assert.False(tally.Next(T + S(30))!.Lamp);
    }

    [Fact]
    public void APackOnTheNeighbouringPlaceIsNotTakenForTheLamp()
    {
        var odd = SeeingBot(1, Seen(18, 100, Gametest.Logic.Things.CellThings.Pack));
        var even = SeeingBot(2, Seen(18, 100, Gametest.Logic.Things.CellThings.Pack));

        Assert.Empty(odd.Actions(T + S(2), 8));
        Assert.Equal([new PickUp(0)], even.Actions(T + S(2), 8));
        Assert.False(odd.Next(T + S(30))!.Lamp);
        Assert.False(even.Next(T + S(30))!.Lamp);
    }

    [Fact]
    public void WithNoThingsPictureTheOldBehaviourHolds()
    {
        Assert.Equal([new PickUp(0)], CrateBot(0, picture: false).Actions(T + S(3), 8));
        Assert.Empty(CrateBot(1, picture: false).Actions(T + S(3), 8));
        Assert.False(CrateBot(1, picture: false).Next(T + S(30))!.Lamp);
    }

    [Fact]
    public void AThingsPictureThatComesAfterThePickUpTimeIsWaitedFor()
    {
        var tally = CrateBot(1, picture: false);

        Assert.Empty(tally.Actions(T + S(2), 8));
        Assert.Empty(tally.Actions(T + S(2.4), 8));
        tally.Take(new ThingsNear(1, [Seen(18, 0, Gametest.Logic.Things.CellThings.Pack)]), T + S(2.5));
        Assert.Equal([new PickUp(18)], tally.Actions(T + S(2.5), 8));
        Assert.Empty(tally.Actions(T + S(2.6), 8));
        Assert.False(tally.Next(T + S(2.9))!.Lamp);
        Assert.True(tally.Next(T + S(3))!.Lamp);
        Assert.Equal(1, tally.PickUps);
    }

    [Fact]
    public void WithNoThingsPictureByTheWalkStartTheOldBehaviourHolds()
    {
        var even = CrateBot(0, picture: false);
        var odd = CrateBot(1, picture: false);

        Assert.Empty(even.Actions(T + S(2.9), 8));
        Assert.Equal([new PickUp(0)], even.Actions(T + CrateSchedule.WalkFrom, 8));
        Assert.Empty(odd.Actions(T + S(2.9), 8));
        Assert.Empty(odd.Actions(T + CrateSchedule.WalkFrom, 8));
        Assert.False(odd.Next(T + S(30))!.Lamp);
    }

    [Fact]
    public void AnEvenBotWithAPictureBeforeThePickUpTimeActsAtThePickUpTimeAsBefore()
    {
        var tally = SeeingBot(2, Seen(4, 0, Gametest.Logic.Things.CrateRecipe.First));

        Assert.Equal([new PickUp(0)], tally.Actions(T + CrateSchedule.PickUpAt, 8));
        Assert.Empty(tally.Actions(T + S(3), 8));
    }

    [Fact]
    public void NoBotWantsTheLampWithoutCrates()
    {
        var tally = new BotTally(1, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new ThingsNear(1, [Seen(18, 0, Gametest.Logic.Things.CellThings.Pack)]), T + S(1));

        Assert.Empty(tally.Actions(T + S(2), 8));
        Assert.False(tally.Next(T + S(30))!.Lamp);
    }

    [Fact]
    public void AnEvenBotStillGivesAndPutsDown()
    {
        var tally = CrateBot(0);
        tally.Actions(T + S(2), 8);
        tally.Take(new BackpackNow([Crate(3)], 0), T + S(2.2));

        Assert.Equal([new GiveThing(0, 8)], tally.Actions(T + S(6), 8));
        Assert.Equal([new PutDown(0)], tally.Actions(T + S(45), 8));
    }

    private static BotTally FallenTally()
    {
        var tally = new BotTally(0, WalkPattern.Crowd, T);
        tally.Take(WelcomeAt(7, 0), T);
        tally.Take(new TestInfo(2, []), T);
        var crate = new ThingSeen(3, 0, 0, CrateRecipeWire.Of(Gametest.Logic.Things.CrateRecipe.First));
        tally.Take(new BackpackNow([crate], 0), T + TimeSpan.FromSeconds(1));
        uint turn = 1;
        for (var ms = 0; ms <= 2000; ms += 100)
        {
            tally.Take(new Positions(turn++, [new Moved(9, new State(2, 0, 0))]), T + TimeSpan.FromMilliseconds(ms));
        }

        for (var ms = 5100; ms <= 10000; ms += 100)
        {
            if (ms == 6000)
            {
                tally.Take(new BackpackNow([crate], 0), T + TimeSpan.FromSeconds(6));
            }

            tally.Take(new Positions(turn++, [new Moved(9, new State(2, 0, 0))]), T + TimeSpan.FromMilliseconds(ms));
        }

        return tally;
    }

    [Fact]
    public void ATallyRecordsItsFall()
    {
        var record = FallenTally().Record(T + TimeSpan.FromSeconds(10));

        var fall = Assert.Single(record.Falls);
        Assert.Equal(new Fall(T + TimeSpan.FromSeconds(2), 3100, 2, [3], [3], true), fall);
    }

    [Fact]
    public void AFallRoundTripsThroughTheRecordLine()
    {
        var record = FallenTally().Record(T + TimeSpan.FromSeconds(10));

        var line = BotTally.ToLine(record);

        Assert.Contains("\"falls\":[{\"from\":", line, StringComparison.Ordinal);
        Assert.Equal(record, BotTally.ParseLine(line));
        Assert.Single(BotTally.ParseLine(line).Falls);
    }

    [Fact]
    public void AnOlderLineWithoutFallsHasNone()
    {
        var record = new BotRecord(7, T, T + TimeSpan.FromSeconds(5), 2, 1, false);
        var line = BotTally.ToLine(record);
        var older = line[..line.IndexOf(",\"falls\"", StringComparison.Ordinal)] + "}";

        var parsed = BotTally.ParseLine(older);

        Assert.Empty(parsed.Falls);
        Assert.Equal(record, parsed);
    }
}
