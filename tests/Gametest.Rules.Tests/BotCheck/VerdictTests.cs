using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class VerdictTests
{
    private static readonly LedgerCounts Holding = LedgerOf(40, 50, 10, 7);
    private static readonly Counts Zero = new(0, 0, 0);
    private static readonly Figures Good = new(HandOvers: 40, CellMoves: 3, BotsConnected: 30, BotsStarted: 30, HistoryRows: 500, Cheaters: 1, CheaterPutBacks: 130, HonestPutBacks: 0, CheaterSeconds: 60, HandOversCarrying: 10);

    [Fact]
    public void ZeroCountsAndNoFloorsIsGreenWithNoFloorsYet()
    {
        var lines = Verdict.Lines(Zero, Good, null, Holding);

        Assert.True(Verdict.IsGreen(Zero, Good, null, Holding));
        Assert.Contains("no floors yet", lines[1], StringComparison.Ordinal);
        Assert.Equal("bot check: green", lines[^1]);
    }

    [Fact]
    public void ATwiceIsRedAndSaysHowMany()
    {
        var counts = new Counts(2, 0, 0);

        var lines = Verdict.Lines(counts, Good, null, Holding);

        Assert.False(Verdict.IsGreen(counts, Good, null, Holding));
        Assert.StartsWith("bot check: red: ", lines[^1], StringComparison.Ordinal);
        Assert.Contains("twice 2", lines[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void EveryNonZeroCountIsAReasonOfItsOwn()
    {
        var counts = new Counts(0, 3, 1);

        Assert.Equal("bot check: red: nowhere 3; stale writes 1", Verdict.Lines(counts, Good, null, Holding)[^1]);
    }

    [Fact]
    public void UnderAFloorIsRedAndNamesTheFloor()
    {
        var floors = new Floors(HandOversAtLeast: 50, CellMovesAtLeast: 1);

        var lines = Verdict.Lines(Zero, Good, floors, Holding);

        Assert.False(Verdict.IsGreen(Zero, Good, floors, Holding));
        Assert.Equal("bot check: red: hand-overs 40, under the floor handOversAtLeast 50", lines[^1]);
        Assert.DoesNotContain("no floors yet", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public void AtTheFloorsIsGreen()
    {
        var floors = new Floors(HandOversAtLeast: 40, CellMovesAtLeast: 3);

        Assert.True(Verdict.IsGreen(Zero, Good, floors, Holding));
        Assert.Equal("bot check: green", Verdict.Lines(Zero, Good, floors, Holding)[^1]);
    }

    [Fact]
    public void ABotThatNeverConnectedIsRed()
    {
        var figures = Good with { BotsConnected = 29 };

        var lines = Verdict.Lines(Zero, figures, null, Holding);

        Assert.False(Verdict.IsGreen(Zero, figures, null, Holding));
        Assert.Contains("bots 29/30", lines[1], StringComparison.Ordinal);
        Assert.Equal("bot check: red: 1 of 30 bots never connected", lines[^1]);
    }

    [Fact]
    public void NoBotStartedIsRed()
    {
        var figures = Good with { BotsConnected = 0, BotsStarted = 0 };

        Assert.False(Verdict.IsGreen(Zero, figures, null, Holding));
        Assert.Equal("bot check: red: no bot started", Verdict.Lines(Zero, figures, null, Holding)[^1]);
    }

    [Fact]
    public void AnEmptyHistoryIsRed()
    {
        var figures = Good with { HistoryRows = 0 };

        Assert.False(Verdict.IsGreen(Zero, figures, null, Holding));
        Assert.Equal("bot check: red: the ownership history is empty", Verdict.Lines(Zero, figures, null, Holding)[^1]);
    }

    [Fact]
    public void SeveralReasonsAreJoinedBySemicolons()
    {
        var figures = Good with { HistoryRows = 0, CellMoves = 0 };

        var line = Verdict.Lines(new Counts(1, 0, 0), figures, new Floors(0, 1), Holding)[^1];

        Assert.Equal("bot check: red: twice 1; the ownership history is empty; cell moves 0, under the floor cellMovesAtLeast 1", line);
    }

    [Fact]
    public void TheFirstTwoLinesAreExact()
    {
        var lines = Verdict.Lines(new Counts(1, 2, 3), Good, new Floors(1, 1), Holding);

        Assert.Equal(10, lines.Count);
        Assert.Equal("bot check: twice 1, nowhere 2, stale writes 3", lines[0]);
        Assert.Equal("bot check: hand-overs 40, cell moves 3, bots 30/30", lines[1]);
        Assert.Equal("bot check: hand-overs 40, cell moves 3, bots 30/30, no floors yet", Verdict.Lines(Zero, Good, null, Holding)[1]);
    }

    [Fact]
    public void ACheaterNeverPutBackIsRed()
    {
        var figures = Good with { CheaterPutBacks = 0 };

        Assert.False(Verdict.IsGreen(Zero, figures, null, Holding));
        Assert.Equal("bot check: red: the cheater was never put back", Verdict.Lines(Zero, figures, null, Holding)[^1]);
    }

    [Fact]
    public void ACheaterPutBackLessThanTwiceASecondIsRed()
    {
        var enough = Good with { CheaterSeconds = 60, CheaterPutBacks = 120 };
        var tooFew = Good with { CheaterSeconds = 60, CheaterPutBacks = 119 };

        Assert.True(Verdict.IsGreen(Zero, enough, null, Holding));
        Assert.False(Verdict.IsGreen(Zero, tooFew, null, Holding));
        Assert.Equal(
            "bot check: red: the cheater was put back 119 times in 60 s, fewer than 120; honest bots put back 3 times, more than 2",
            Verdict.Lines(Zero, tooFew with { HonestPutBacks = 3 }, null, Holding)[^1]);
    }

    [Fact]
    public void TheCheatersSecondsAreTheirConnectedTimeInWholeSeconds()
    {
        var at = new DateTimeOffset(2026, 12, 19, 4, 0, 0, TimeSpan.Zero);
        BotRecord[] records =
        [
            new(1, at, at.AddSeconds(59.9), 1, 0, Cheater: true),
            new(2, at, at.AddSeconds(30.5), 1, 0, Cheater: true),
            new(3, at, at.AddSeconds(60), 1, 0),
            new(0, at, at.AddSeconds(-1), 0, 0, Cheater: true),
        ];

        Assert.Equal(90, Figures.CheaterSecondsOf(records));
    }

    [Fact]
    public void ARunWithNoCheaterIsRed()
    {
        var figures = Good with { Cheaters = 0, CheaterPutBacks = 0 };

        Assert.Equal("bot check: red: no cheating bot ran", Verdict.Lines(Zero, figures, null, Holding)[^1]);
    }

    [Fact]
    public void HonestBotsMayBePutBackUpToTheLimitButNoMore()
    {
        var atLimit = Good with { HonestPutBacks = Verdict.HonestPutBacksAtMost };
        var over = Good with { HonestPutBacks = Verdict.HonestPutBacksAtMost + 1 };

        Assert.True(Verdict.IsGreen(Zero, atLimit, null, Holding));
        Assert.False(Verdict.IsGreen(Zero, over, null, Holding));
        Assert.Contains("honest bots put back 3 times, more than 2", Verdict.Lines(Zero, over, null, Holding)[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void ThePutBackLineSaysWhoWasPutBack()
    {
        Assert.Equal("bot check: put-backs: cheaters 130 of 1 in 60 s, honest 0", Verdict.Lines(Zero, Good, null, Holding)[2]);
    }

    [Fact]
    public void FloorsFileMissingIsNull()
    {
        Assert.Null(Verdict.ParseFloors(null));
    }

    [Fact]
    public void FloorsFileIsRead()
    {
        Assert.Equal(new Floors(12, 2), Verdict.ParseFloors("""{ "handOversAtLeast": 12, "cellMovesAtLeast": 2 }"""));
    }

    [Fact]
    public void FloorsFileWithoutTheLedgerKeyHasNoLedgerFloor()
    {
        var floors = Verdict.ParseFloors("""{ "handOversAtLeast": 12, "cellMovesAtLeast": 2 }""");

        Assert.Equal(0, floors!.LedgerTransfersAtLeast);
    }

    [Fact]
    public void FloorsFileReadsTheLedgerKey()
    {
        var floors = Verdict.ParseFloors("""{ "handOversAtLeast": 12, "cellMovesAtLeast": 2, "ledgerTransfersAtLeast": 200 }""");

        Assert.Equal(new Floors(12, 2, 200), floors);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("\"many\"")]
    [InlineData("2.5")]
    public void FloorsFileWithABadLedgerKeyThrowsNamingIt(string value)
    {
        var e = Assert.Throws<InvalidDataException>(() => Verdict.ParseFloors("{ \"handOversAtLeast\": 1, \"cellMovesAtLeast\": 1, \"ledgerTransfersAtLeast\": " + value + " }"));

        Assert.Contains("ledgerTransfersAtLeast", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LedgerTransfersUnderTheFloorIsRed()
    {
        var floors = new Floors(40, 3, 200);
        var ledger = LedgerOf(40, 50, 10, 199);

        Assert.False(Verdict.IsGreen(Zero, Good, floors, ledger));
        Assert.Equal("bot check: red: ledger transfers 199, under the floor ledgerTransfersAtLeast 200", Verdict.Lines(Zero, Good, floors, ledger)[^1]);
    }

    [Fact]
    public void LedgerTransfersAtTheFloorIsGreen()
    {
        var floors = new Floors(40, 3, 200);

        Assert.True(Verdict.IsGreen(Zero, Good, floors, LedgerOf(40, 50, 10, 200)));
    }

    [Theory]
    [InlineData("not json", "not valid JSON")]
    [InlineData("""{ "cellMovesAtLeast": 2 }""", "handOversAtLeast")]
    [InlineData("""{ "handOversAtLeast": 2 }""", "cellMovesAtLeast")]
    [InlineData("""{ "handOversAtLeast": "many", "cellMovesAtLeast": 2 }""", "handOversAtLeast")]
    [InlineData("""{ "handOversAtLeast": 2, "cellMovesAtLeast": -1 }""", "cellMovesAtLeast")]
    [InlineData("""[1, 2]""", "not an object")]
    public void FloorsFileMalformedThrowsNamingTheProblem(string json, string named)
    {
        var e = Assert.Throws<InvalidDataException>(() => Verdict.ParseFloors(json));

        Assert.Contains(named, e.Message, StringComparison.Ordinal);
    }

    // A ledger of a crate run: 15 crates made, 8 picked up, 4 given, 6 put down, each in one place.
    private static LedgerCounts LedgerOf(long exists, long sourced, long sunk, long transfers, int oneSided = 0, int balancesDiffer = 0, int outOfBounds = 0) =>
        new(new Gametest.Logic.Ledger.LedgerSum(exists, sourced, sunk, transfers), oneSided, balancesDiffer, outOfBounds, 2, 3)
        {
            ThingsMade = 15,
            ThingsPickedUp = 8,
            ThingsGiven = 4,
            ThingsPutDown = 6,
        };

    [Fact]
    public void ALedgerThatRefusedNoDuplicatesIsRed()
    {
        var ledger = Holding with { Duplicates = 0 };

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: ledger duplicates refused 0", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void ALedgerThatRefusedDuplicatesStaysGreen()
    {
        var ledger = Holding with { Duplicates = 1 };

        Assert.True(Verdict.IsGreen(Zero, Good, null, ledger));
    }

    [Fact]
    public void BalancesOutOfBoundsMakeItRedWithTheirCount()
    {
        var ledger = LedgerOf(40, 50, 10, 7, outOfBounds: 2);

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Contains("bot check: red: ledger balances out of bounds 2", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void FewerDealsOfAnyKindThanARunInTownWantsIsRed()
    {
        var floors = new Floors(1, 1) { DealsAtLeast = Floors.InTown(2) };
        LedgerCounts With(int sales, int deposits, int withdrawals) => Holding with
        {
            DealsBooked = sales + deposits + withdrawals,
            DealsOfKind = new Dictionary<string, int> { ["sell-"] = sales, ["deposit-"] = deposits, ["withdraw-"] = withdrawals },
        };

        Assert.True(Verdict.IsGreen(Zero, Good, floors, With(2, 2, 2)));
        Assert.EndsWith("deals sell booked 0, fewer than 2", Verdict.Lines(Zero, Good, floors, With(0, 6, 6))[^1], StringComparison.Ordinal);
        Assert.EndsWith("deals deposit booked 1, fewer than 2", Verdict.Lines(Zero, Good, floors, With(5, 1, 6))[^1], StringComparison.Ordinal);
        Assert.EndsWith("deals withdraw booked 1, fewer than 2", Verdict.Lines(Zero, Good, floors, With(5, 6, 1))[^1], StringComparison.Ordinal);
        Assert.False(Verdict.IsGreen(Zero, Good, floors, Holding));
    }

    [Fact]
    public void FewerBackpacksLeftOrEmptiedThanARunWithFallsWantsIsRed()
    {
        var floors = new Floors(1, 1) { BackpacksAtLeast = 2 };
        LedgerCounts With(int falls, int emptyings) => Holding with { Backpacks = (falls, emptyings) };

        Assert.True(Verdict.IsGreen(Zero, Good, floors, With(2, 2)));
        Assert.Contains("bot check: distress: 2 backpacks left, 3 times emptied", Verdict.Lines(Zero, Good, floors, With(2, 3)));
        Assert.EndsWith("backpacks left 1 and emptied 2, fewer than 2", Verdict.Lines(Zero, Good, floors, With(1, 2))[^1], StringComparison.Ordinal);
        Assert.EndsWith("backpacks left 2 and emptied 0, fewer than 2", Verdict.Lines(Zero, Good, floors, With(2, 0))[^1], StringComparison.Ordinal);
        Assert.DoesNotContain(Verdict.Lines(Zero, Good, null, Holding), l => l.Contains("distress", StringComparison.Ordinal));
    }

    // The bots ask for no deal that the ledger should refuse, so one refused is a fault, in every form.
    [Fact]
    public void ARefusedDealIsRed()
    {
        Assert.False(Verdict.IsGreen(Zero, Good, null, Holding with { DealsRefused = 1 }));
        Assert.EndsWith("deals refused 1", Verdict.Lines(Zero, Good, null, Holding with { DealsRefused = 1 })[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void ALedgerThatHoldsPrintsItsTwoLinesAndIsGreen()
    {
        var ledger = LedgerOf(40, 50, 10, 7);

        var lines = Verdict.Lines(Zero, Good, null, ledger);

        Assert.True(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal(10, lines.Count);
        Assert.Equal("bot check: ledger: transfers 7, duplicates refused 2, refused 3", lines[3]);
        Assert.Equal("bot check: ledger: exists 40 = sourced 50 - sunk 10, holds", lines[4]);
        Assert.Equal("bot check: green", lines[9]);
    }

    [Fact]
    public void ASumThatIsOffIsRed()
    {
        var ledger = LedgerOf(41, 50, 10, 7);

        var lines = Verdict.Lines(Zero, Good, null, ledger);

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: ledger: exists 41 = sourced 50 - sunk 10, off", lines[4]);
        Assert.Equal("bot check: red: ledger sum off", lines[9]);
    }

    [Fact]
    public void OneSidedTransfersAreRedAndSayHowMany()
    {
        var ledger = LedgerOf(40, 50, 10, 7, oneSided: 2);

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: ledger one-sided transfers 2", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void NothingBookedIsRed()
    {
        var ledger = LedgerOf(0, 0, 0, 0) with { ThingsMade = 0, ThingsPickedUp = 0, ThingsGiven = 0, ThingsPutDown = 0 };

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: ledger empty", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void BalancesThatDifferAreRedAndSayHowMany()
    {
        var ledger = LedgerOf(40, 50, 10, 7, balancesDiffer: 3);

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: ledger balances differ 3", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void TheThingsLineFollowsTheTwoLedgerLines()
    {
        var lines = Verdict.Lines(Zero, Good, null, Holding);

        Assert.Equal("bot check: things: crates 15, picked up 8, given 4, put down 6", lines[5]);
    }

    [Fact]
    public void TheLinesOfBatch19AreUnchanged()
    {
        var lines = Verdict.Lines(Zero, Good, null, Holding);

        Assert.Equal(
            [
                "bot check: twice 0, nowhere 0, stale writes 0",
                "bot check: hand-overs 40, cell moves 3, bots 30/30, no floors yet",
                "bot check: put-backs: cheaters 130 of 1 in 60 s, honest 0",
                "bot check: ledger: transfers 7, duplicates refused 2, refused 3",
                "bot check: ledger: exists 40 = sourced 50 - sunk 10, holds",
            ],
            lines.Take(5));
    }

    [Fact]
    public void AThingInTwoPlacesIsRed()
    {
        var ledger = Holding with { ThingHolders = new Dictionary<string, int> { ["crate-1"] = 2, ["crate-2"] = 1, ["crate-3"] = 3 } };

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: things in two places 2", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void AThingNowhereIsRed()
    {
        var ledger = Holding with { ThingsNowhere = 1 };

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: things nowhere 1", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    // No bot throws anything away, and one that is there is in no other count.
    [Fact]
    public void AThingThrownAwayIsRed()
    {
        var ledger = Holding with { ThingsThrownAway = 1 };

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: things thrown away 1", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void AThingAstrayIsRed()
    {
        var figures = Good with { ThingsAstray = 3 };

        Assert.False(Verdict.IsGreen(Zero, figures, null, Holding));
        Assert.Equal("bot check: red: things astray 3", Verdict.Lines(Zero, figures, null, Holding)[^1]);
    }

    [Fact]
    public void NoCrateMadeIsRed()
    {
        var ledger = Holding with { ThingsMade = 0, ThingsPickedUp = 1 };

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: no crate made", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void NoCratePickedUpIsRed()
    {
        var ledger = Holding with { ThingsPickedUp = 0 };

        var lines = Verdict.Lines(Zero, Good, null, ledger);

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: things: crates 15, picked up 0, given 4, put down 6", lines[5]);
        Assert.Equal("bot check: red: no crate picked up", lines[^1]);
    }

    [Fact]
    public void CellsBookedButNoCrateIsRedForBoth()
    {
        var ledger = Holding with { ThingsMade = 0, ThingsPickedUp = 0, ThingsGiven = 0, ThingsPutDown = 0 };

        Assert.Equal("bot check: red: no crate made; no crate picked up", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    [Fact]
    public void TheChargeLineFollowsTheThingsLine()
    {
        var ledger = Holding with { ThingsCharged = 2, ChargeWh = 11000 };

        var lines = Verdict.Lines(Zero, Good, null, ledger);

        Assert.Equal("bot check: things: crates 15, picked up 8, given 4, put down 6", lines[5]);
        Assert.Equal("bot check: cells: things charged 2, holding 11000 Wh, in things never made 0", lines[6]);
        Assert.Equal("bot check: green", lines[9]);
    }

    [Fact]
    public void ChargeInAThingNeverMadeIsRed()
    {
        var ledger = Holding with { ThingsCharged = 2, ChargeWh = 11000, ChargeInNothing = 1 };

        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
        Assert.Equal("bot check: red: charge in things never made 1", Verdict.Lines(Zero, Good, null, ledger)[^1]);
    }

    private static readonly LedgerCounts Burning = Holding with { ChargedWh = 1020, BurnedWh = 30, BurnLumps = 3, ThingsBurned = 2, ThingsRunDown = 1, HeldWh = 990, ThingsCharged = 2, ChargeWh = 990 };

    [Fact]
    public void TheBurnedLineFollowsTheCellsLine()
    {
        var lines = Verdict.Lines(Zero, Good, null, Burning);

        Assert.StartsWith("bot check: cells: ", lines[6], StringComparison.Ordinal);
        Assert.Equal("bot check: burned: 30 Wh in 3 lumps from 2 things, 1 run down; charged 1020 - burned 30 = held 990 Wh, holds", lines[7]);
        Assert.Equal("bot check: green", lines[9]);
        Assert.True(Verdict.IsGreen(Zero, Good, null, Burning));
    }

    [Fact]
    public void ABurnThatDoesNotAddUpIsRedAndSaysOff()
    {
        var ledger = Burning with { HeldWh = 995 };

        var lines = Verdict.Lines(Zero, Good, null, ledger);

        Assert.EndsWith("= held 995 Wh, off", lines[7], StringComparison.Ordinal);
        Assert.Equal("bot check: red: burned off", lines[9]);
        Assert.False(Verdict.IsGreen(Zero, Good, null, ledger));
    }

    [Fact]
    public void ChargeWithNothingBurnedIsRed()
    {
        var ledger = Holding with { ChargedWh = 1020, HeldWh = 1020 };

        var lines = Verdict.Lines(Zero, Good, null, ledger);

        Assert.Equal("bot check: burned: 0 Wh in 0 lumps from 0 things, 0 run down; charged 1020 - burned 0 = held 1020 Wh, holds", lines[7]);
        Assert.Equal("bot check: red: nothing burned", lines[9]);
    }

    [Fact]
    public void NoChargeAndNoBurnIsNotRedForIt()
    {
        var lines = Verdict.Lines(Zero, Good, null, Holding);

        Assert.Equal("bot check: burned: 0 Wh in 0 lumps from 0 things, 0 run down; charged 0 - burned 0 = held 0 Wh, holds", lines[7]);
        Assert.Equal("bot check: green", lines[9]);
    }

    [Fact]
    public void TheSavedLineFollowsTheBurnedLine()
    {
        var lines = Verdict.Lines(Zero, Good, null, Burning, new SavedCounts(30, 2));

        Assert.StartsWith("bot check: burned: ", lines[7], StringComparison.Ordinal);
        Assert.Equal("bot check: saved: 30 of 30 players, by 2 cell servers", lines[8]);
        Assert.Equal("bot check: measurement 4: 10 of 40 hand-overs carried crates", lines[9]);
        Assert.Equal("bot check: green", lines[10]);
        Assert.True(Verdict.IsGreen(Zero, Good, null, Burning, new SavedCounts(30, 2)));
    }

    [Fact]
    public void FewerSavedThanConnectedIsRed()
    {
        var saved = new SavedCounts(28, 2);

        var lines = Verdict.Lines(Zero, Good, null, Burning, saved);

        Assert.Equal("bot check: saved: 28 of 30 players, by 2 cell servers", lines[8]);
        Assert.Equal("bot check: measurement 4: 10 of 40 hand-overs carried crates", lines[9]);
        Assert.Equal("bot check: red: saved 28 of 30 players", lines[10]);
        Assert.False(Verdict.IsGreen(Zero, Good, null, Burning, saved));
    }

    [Fact]
    public void MoreSavedThanConnectedIsNotRed()
    {
        var saved = new SavedCounts(31, 3);

        Assert.True(Verdict.IsGreen(Zero, Good, null, Burning, saved));
        Assert.Equal("bot check: green", Verdict.Lines(Zero, Good, null, Burning, saved)[^1]);
    }

    [Fact]
    public void WithoutSavedCountsThereIsNoSavedLine()
    {
        var lines = Verdict.Lines(Zero, Good, null, Burning);

        Assert.DoesNotContain(lines, l => l.Contains("saved", StringComparison.Ordinal));
        Assert.Equal(10, lines.Count);
    }

    private static MeasurementSix SixOf(int[] lostMs, int before = 1, int after = 1, int lost = 0, int notTold = 0) =>
        new("killed", 2, lostMs.Length, lostMs, before, after, lost, notTold);

    private static readonly MeasurementSix Slow = SixOf([3080, 3400]);

    [Fact]
    public void TheMeasurementSixLineFollowsTheSavedLine()
    {
        var lines = Verdict.Lines(Zero, Good, null, Burning, new SavedCounts(30, 2), Slow);

        var at = lines.ToList().FindIndex(l => l.StartsWith("bot check: saved:", StringComparison.Ordinal));
        Assert.Equal(
            "bot check: measurement 6: cell server 2 killed; 2 bots on it lost median 3.1 s, longest 3.4 s; carried 1 things before, 1 after, 0 lost",
            lines[at + 1]);
        Assert.Equal("bot check: green", lines[^1]);
    }

    [Fact]
    public void TheMeasurementSixLineShowsTheFloor()
    {
        var floors = new Floors(1, 1, 0, 5);

        var lines = Verdict.Lines(Zero, Good, floors, Burning, new SavedCounts(30, 2), Slow);

        Assert.Contains(
            "bot check: measurement 6: cell server 2 killed; 2 bots on it lost median 3.1 s, longest 3.4 s (at most 5 s); carried 1 things before, 1 after, 0 lost",
            lines);
    }

    [Fact]
    public void TheMeasurementSixLineFollowsTheBurnedLineWithoutSaved()
    {
        var lines = Verdict.Lines(Zero, Good, null, Burning, null, Slow);

        var at = lines.ToList().FindIndex(l => l.StartsWith("bot check: burned:", StringComparison.Ordinal));
        Assert.StartsWith("bot check: measurement 6:", lines[at + 1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(5000, true)]
    [InlineData(5001, false)]
    public void TheFloorOnSecondsLostIsInclusive(int longest, bool green)
    {
        var floors = new Floors(1, 1, 0, 5);
        var six = SixOf([longest]);

        Assert.Equal(green, Verdict.IsGreen(Zero, Good, floors, Burning, null, six));
        if (!green)
        {
            Assert.Contains("measurement 6: 5.1 s lost, over the floor secondsLostAtMost 5", Verdict.Lines(Zero, Good, floors, Burning, null, six)[^1], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WithoutAFloorNoLossOfTimeIsGreen()
    {
        Assert.True(Verdict.IsGreen(Zero, Good, new Floors(1, 1), Burning, null, SixOf([6200])));
        Assert.True(Verdict.IsGreen(Zero, Good, null, Burning, null, SixOf([6200])));
    }

    [Fact]
    public void ThingsLostIsRed()
    {
        Assert.Equal(
            "bot check: red: measurement 6: 2 carried things lost",
            Verdict.Lines(Zero, Good, null, Burning, null, SixOf([3000], lost: 2))[^1]);
    }

    [Fact]
    public void BotsNotToldIsRed()
    {
        Assert.Equal(
            "bot check: red: measurement 6: 1 of 2 bots not told what they carry",
            Verdict.Lines(Zero, Good, null, Burning, null, SixOf([3000, 3100], notTold: 1))[^1]);
    }

    [Fact]
    public void NoBotOnTheKilledServerIsRed()
    {
        var six = SixOf([]);

        var lines = Verdict.Lines(Zero, Good, null, Burning, null, six);

        Assert.Contains("bot check: measurement 6: cell server 2 killed; no bot was on it", lines);
        Assert.Equal("bot check: red: measurement 6: no bot on the killed cell server", lines[^1]);
    }

    [Fact]
    public void NoFaultPrintsItsLineAndIsNeverRed()
    {
        var lines = Verdict.Lines(Zero, Good, new Floors(1, 1, 0, 5), Burning, null, MeasurementSix.None);

        Assert.Contains("bot check: measurement 6: no cell server was killed", lines);
        Assert.Equal("bot check: green", lines[^1]);
    }

    [Fact]
    public void WithoutMeasurementSixThereIsNoLine()
    {
        Assert.DoesNotContain(Verdict.Lines(Zero, Good, null, Burning), l => l.Contains("measurement 6", StringComparison.Ordinal));
    }

    [Fact]
    public void FloorsFileReadsSecondsLostAtMost()
    {
        var floors = Verdict.ParseFloors("""{ "handOversAtLeast": 12, "cellMovesAtLeast": 2, "ledgerTransfersAtLeast": 200, "secondsLostAtMost": 5 }""");

        Assert.Equal(new Floors(12, 2, 200, 5), floors);
        Assert.Null(Verdict.ParseFloors("""{ "handOversAtLeast": 12, "cellMovesAtLeast": 2 }""")!.SecondsLostAtMost);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("4.5")]
    [InlineData("\"5\"")]
    public void FloorsFileWithABadSecondsLostThrows(string value)
    {
        var e = Assert.Throws<InvalidDataException>(() => Verdict.ParseFloors("{ \"handOversAtLeast\": 1, \"cellMovesAtLeast\": 1, \"secondsLostAtMost\": " + value + " }"));

        Assert.Equal("The floors have no secondsLostAtMost that is a whole number of at least 1.", e.Message);
    }

    private static readonly Figures Carrying = Good with { HandOvers = 20, HandOversCarrying = 6 };

    [Fact]
    public void MeasurementFiveIsGreenWhenEverythingWasRefused()
    {
        var lines = Verdict.Lines(Zero, Carrying, null, Holding, null, null, new MeasurementFive(1, 3, 0, 0));

        Assert.Contains(
            "bot check: measurement 5: cell server 1 frozen; woken after it was replaced, it sent 3 bookings, 0 booked; 0 saves taken",
            lines);
        Assert.Equal("bot check: green", lines[^1]);
        Assert.True(Verdict.IsGreen(Zero, Carrying, null, Holding, null, null, new MeasurementFive(1, 3, 0, 0)));
    }

    [Theory]
    [InlineData(1, 3, 1, 0, "stale bookings 1")]
    [InlineData(1, 3, 0, 1, "stale saves 1")]
    [InlineData(1, 0, 0, 0, "measurement 5: the woken server sent nothing, so the fence was not put to the test")]
    public void AWokenServerThatBookedSavedOrSentNothingIsRed(int server, int sent, int booked, int saves, string reason)
    {
        var five = new MeasurementFive(server, sent, booked, saves);

        Assert.False(Verdict.IsGreen(Zero, Carrying, null, Holding, null, null, five));
        Assert.Equal("bot check: red: " + reason, Verdict.Lines(Zero, Carrying, null, Holding, null, null, five)[^1]);
    }

    [Fact]
    public void AServerThatStoppedFirstAndSentNothingIsGreen()
    {
        var five = new MeasurementFive(1, 0, 0, 0) { StoppedFirst = true };

        var lines = Verdict.Lines(Zero, Carrying, null, Holding, null, null, five);

        Assert.Contains(
            "bot check: measurement 5: cell server 1 frozen; woken after it was replaced, it stopped on the world's verdict before it sent a booking; 0 booked; 0 saves taken",
            lines);
        Assert.DoesNotContain(lines, l => l.Contains("sent nothing", StringComparison.Ordinal));
        Assert.Equal("bot check: green", lines[^1]);
        Assert.True(Verdict.IsGreen(Zero, Carrying, null, Holding, null, null, five));
    }

    [Fact]
    public void AServerThatSentNothingAndDidNotStopIsRed()
    {
        var five = new MeasurementFive(1, 0, 0, 0) { StoppedFirst = false };

        var lines = Verdict.Lines(Zero, Carrying, null, Holding, null, null, five);

        Assert.Contains(
            "bot check: measurement 5: cell server 1 frozen; woken after it was replaced, it sent 0 bookings, 0 booked; 0 saves taken",
            lines);
        Assert.Equal("bot check: red: measurement 5: the woken server sent nothing, so the fence was not put to the test", lines[^1]);
        Assert.False(Verdict.IsGreen(Zero, Carrying, null, Holding, null, null, five));
    }

    [Fact]
    public void StoppedFirstNeedsNothingSent()
    {
        FencedRow[] refused = [new(1, 7, new DateTimeOffset(2026, 12, 20, 20, 0, 28, TimeSpan.Zero))];
        var five = MeasurementFive.Of(1, new DateTimeOffset(2026, 12, 20, 20, 0, 20, TimeSpan.Zero), 40, [], refused, [], stopped: true);

        var lines = Verdict.Lines(Zero, Carrying, null, Holding, null, null, five);

        Assert.False(five.StoppedFirst);
        Assert.Contains(
            "bot check: measurement 5: cell server 1 frozen; woken after it was replaced, it sent 1 bookings, 0 booked; 0 saves taken",
            lines);
        Assert.Equal("bot check: green", lines[^1]);
    }

    [Fact]
    public void AStaleBookingIsRedEvenWhenItStopped()
    {
        FencedRow[] booked = [new(1, 7, new DateTimeOffset(2026, 12, 20, 20, 0, 28, TimeSpan.Zero))];
        var five = MeasurementFive.Of(1, new DateTimeOffset(2026, 12, 20, 20, 0, 20, TimeSpan.Zero), 40, booked, [], [], stopped: true);

        Assert.False(five.StoppedFirst);
        Assert.False(Verdict.IsGreen(Zero, Carrying, null, Holding, null, null, five));
        Assert.Equal("bot check: red: stale bookings 1", Verdict.Lines(Zero, Carrying, null, Holding, null, null, five)[^1]);
    }

    [Fact]
    public void WithoutMeasurementFiveThereIsNoLineAndNoReason()
    {
        var lines = Verdict.Lines(Zero, Carrying, null, Holding);

        Assert.DoesNotContain(lines, l => l.Contains("measurement 5", StringComparison.Ordinal));
        Assert.Equal("bot check: green", lines[^1]);
    }

    [Fact]
    public void MeasurementFourCountsTheHandOversWithCrates()
    {
        var lines = Verdict.Lines(Zero, Carrying, null, Burning);

        Assert.Contains("bot check: measurement 4: 6 of 20 hand-overs carried crates", lines);
        Assert.Equal("bot check: green", lines[^1]);
    }

    [Fact]
    public void NoHandOverCarryingACrateIsRedOnlyWhenCratesWerePickedUp()
    {
        var none = Carrying with { HandOversCarrying = 0 };

        Assert.Equal("bot check: red: no hand-over carried a crate", Verdict.Lines(Zero, none, null, Holding)[^1]);
        Assert.DoesNotContain("no hand-over carried a crate", Verdict.Lines(Zero, none, null, Holding with { ThingsPickedUp = 0 })[^1], StringComparison.Ordinal);
    }
}
