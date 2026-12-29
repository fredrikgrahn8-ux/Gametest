using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class LedgerCountsTests
{
    private static LedgerEntryRow E(string key, string account, long amount) => new(key, account, amount);

    private static LedgerTransferRow T(string key, string from, string to, long amount) => new(key, from, to, amount);

    private static LedgerBalanceRow B(string account, long balance) => new(account, balance);

    private static (LedgerEntryRow[] Entries, LedgerTransferRow[] Transfers, LedgerBalanceRow[] Balances) Fine() =>
    (
        [
            E("a", "source:trial-grant", -10), E("a", "player:1", 10),
            E("b", "player:1", -3), E("b", "player:2", 3),
            E("c", "player:2", -2), E("c", "sink:trial-upkeep", 2),
        ],
        [T("a", "source:trial-grant", "player:1", 10), T("b", "player:1", "player:2", 3), T("c", "player:2", "sink:trial-upkeep", 2)],
        [B("source:trial-grant", -10), B("player:1", 7), B("player:2", 1), B("sink:trial-upkeep", 2)]
    );

    [Fact]
    public void SumsAreByAccountKindAndExistsComesFromTheBalances()
    {
        var (entries, transfers, balances) = Fine();

        var counts = LedgerCounts.Count(entries, transfers, balances, 4, 5);

        Assert.Equal(8, counts.Sum.Exists);
        Assert.Equal(10, counts.Sum.Sourced);
        Assert.Equal(2, counts.Sum.Sunk);
        Assert.Equal(3, counts.Sum.Transfers);
        Assert.True(counts.Sum.Holds);
        Assert.Equal(0, counts.OneSided);
        Assert.Equal(0, counts.BalancesDiffer);
        Assert.Equal(4, counts.Duplicates);
        Assert.Equal(5, counts.Refused);
    }

    [Fact]
    public void ABalanceWrittenWrongIsReportedAndBreaksTheSum()
    {
        var (entries, transfers, _) = Fine();
        LedgerBalanceRow[] balances = [B("source:trial-grant", -10), B("player:1", 8), B("player:2", 1), B("sink:trial-upkeep", 2)];

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(1, counts.BalancesDiffer);
        Assert.False(counts.Sum.Holds);
        Assert.Equal(0, counts.OneSided);
    }

    [Fact]
    public void AnAccountInOnlyOneOfTheTwoIsReported()
    {
        var (entries, transfers, balances) = Fine();

        var missing = LedgerCounts.Count(entries, transfers, balances.Where(b => b.Account != "player:2").ToArray(), 0, 0);
        var extra = LedgerCounts.Count(entries, transfers, [.. balances, B("player:9", 4)], 0, 0);

        Assert.Equal(1, missing.BalancesDiffer);
        Assert.Equal(1, extra.BalancesDiffer);
    }

    [Fact]
    public void ATransferAmountThatDiffersFromItsEntriesIsReported()
    {
        var (entries, _, balances) = Fine();
        LedgerTransferRow[] transfers = [T("a", "source:trial-grant", "player:1", 11), T("b", "player:1", "player:2", 3), T("c", "player:2", "sink:trial-upkeep", 2)];

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(1, counts.BalancesDiffer);
        Assert.Equal(0, counts.OneSided);
    }

    [Fact]
    public void APlantedOneSidedTransferIsCounted()
    {
        LedgerEntryRow[] entries = [E("a", "source:trial-grant", -10), E("a", "player:1", 10), E("b", "player:1", 5)];
        LedgerTransferRow[] transfers = [T("a", "source:trial-grant", "player:1", 10), T("b", "player:2", "player:1", 5)];
        LedgerBalanceRow[] balances = [B("source:trial-grant", -10), B("player:1", 15)];

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(1, counts.OneSided);
        Assert.False(counts.Sum.Holds);
    }

    [Fact]
    public void ATransferWithNoEntriesOrThreeEntriesIsOneSided()
    {
        LedgerEntryRow[] entries = [E("b", "player:1", 1), E("b", "player:2", 1), E("b", "player:3", -2)];
        LedgerTransferRow[] transfers = [T("a", "player:1", "player:2", 1), T("b", "player:1", "player:2", 1)];

        var counts = LedgerCounts.Count(entries, transfers, [], 0, 0);

        Assert.Equal(2, counts.OneSided);
    }

    [Fact]
    public void AnEntryPairWithoutATransferRowIsNotOneSidedAndNotATransfer()
    {
        LedgerEntryRow[] entries = [E("x", "source:s", -1), E("x", "player:1", 1)];

        var counts = LedgerCounts.Count(entries, [], [B("source:s", -1), B("player:1", 1)], 0, 0);

        Assert.Equal(0, counts.Sum.Transfers);
        Assert.Equal(0, counts.OneSided);
    }

    [Fact]
    public void AHolderBelowZeroIsOutOfBounds()
    {
        var counts = LedgerCounts.Count([], [], [B("player:1", -1), B("player:2", 0)], 0, 0);

        Assert.Equal(1, counts.OutOfBounds);
    }

    [Fact]
    public void ASourceAboveZeroAndASinkBelowZeroAreOutOfBounds()
    {
        var counts = LedgerCounts.Count([], [], [B("source:s", 1), B("sink:k", -1), B("source:t", -5), B("sink:j", 5)], 0, 0);

        Assert.Equal(2, counts.OutOfBounds);
    }

    [Fact]
    public void ACorrectLedgerHasNothingOutOfBounds()
    {
        var (entries, transfers, balances) = Fine();

        Assert.Equal(0, LedgerCounts.Count(entries, transfers, balances, 0, 0).OutOfBounds);
    }

    [Fact]
    public void AnUnknownAccountMakesItsTransferOneSided()
    {
        LedgerEntryRow[] entries = [E("a", "bank:x", -1), E("a", "player:1", 1)];

        var counts = LedgerCounts.Count(entries, [T("a", "bank:x", "player:1", 1)], [B("bank:x", -1), B("player:1", 1)], 0, 0);

        Assert.Equal(1, counts.OneSided);
    }

    [Fact]
    public void NothingBookedIsEmpty()
    {
        var counts = LedgerCounts.Count([], [], [], 0, 0);

        Assert.Equal(0, counts.Sum.Transfers);
        Assert.True(counts.Sum.Holds);
    }

    private static (LedgerEntryRow[] Entries, LedgerTransferRow[] Transfers, LedgerBalanceRow[] Balances) WithThings()
    {
        var (entries, transfers, balances) = Fine();
        return (
            [
                .. entries,
                new("place-crate-1", "source:world-placed", -1, "crate-1"), new("place-crate-1", "ground", 1, "crate-1"),
                new("pick-1-1-5", "ground", -1, "crate-1"), new("pick-1-1-5", "player:1", 1, "crate-1"),
                new("place-crate-2", "source:world-placed", -1, "crate-2"), new("place-crate-2", "ground", 1, "crate-2"),
            ],
            [
                .. transfers,
                new("place-crate-1", "source:world-placed", "ground", 1, "crate-1"),
                new("pick-1-1-5", "ground", "player:1", 1, "crate-1"),
                new("place-crate-2", "source:world-placed", "ground", 1, "crate-2"),
            ],
            [
                .. balances,
                new("source:world-placed", -1, "crate-1"), new("ground", 0, "crate-1"), new("player:1", 1, "crate-1"),
                new("source:world-placed", -1, "crate-2"), new("ground", 1, "crate-2"),
            ]);
    }

    [Fact]
    public void ThingsDoNotTripTheChecksOrChangeTheCellsSum()
    {
        var (entries, transfers, balances) = WithThings();
        var (cellEntries, cellTransfers, cellBalances) = Fine();

        var counts = LedgerCounts.Count(entries, transfers, balances, 1, 2);

        Assert.Equal(LedgerCounts.Count(cellEntries, cellTransfers, cellBalances, 1, 2).Sum, counts.Sum);
        Assert.Equal(0, counts.OneSided);
        Assert.Equal(0, counts.BalancesDiffer);
        Assert.Equal(0, counts.OutOfBounds);
    }

    [Fact]
    public void EachThingCountsItsHolders()
    {
        var (entries, transfers, balances) = WithThings();

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(new Dictionary<string, int> { ["crate-1"] = 1, ["crate-2"] = 1 }, counts.ThingHolders);
    }

    [Fact]
    public void AThingInTwoPlacesOrNoneShowsInItsHolderCount()
    {
        LedgerBalanceRow[] balances = [B("player:1", 1, "crate-1"), B("ground", 1, "crate-1"), B("player:2", 0, "crate-2"), B("source:world-placed", -1, "crate-2")];

        var counts = LedgerCounts.Count([], [], balances, 0, 0);

        Assert.Equal(new Dictionary<string, int> { ["crate-1"] = 2, ["crate-2"] = 0 }, counts.ThingHolders);
    }

    [Fact]
    public void CellsHaveNoHolderCountAndAnEmptyLedgerHasNone()
    {
        var (entries, transfers, balances) = Fine();

        Assert.Empty(LedgerCounts.Count(entries, transfers, balances, 0, 0).ThingHolders);
        Assert.Empty(new LedgerCounts(new Gametest.Logic.Ledger.LedgerSum(0, 0, 0, 0), 0, 0, 0, 0, 0).ThingHolders);
    }

    [Fact]
    public void AThingBalanceWrittenWrongIsReportedPerAsset()
    {
        var (entries, transfers, balances) = WithThings();
        var wrong = balances.Select(b => b.Account == "player:1" && b.Asset == "crate-1" ? b with { Balance = 0 } : b).ToArray();

        Assert.Equal(1, LedgerCounts.Count(entries, transfers, wrong, 0, 0).BalancesDiffer);
    }

    [Fact]
    public void ACellsBalanceStoredUnderAThingIsReported()
    {
        var (entries, transfers, balances) = Fine();
        var moved = balances.Select(b => b.Account == "player:2" ? b with { Asset = "crate-1" } : b).ToArray();

        Assert.Equal(2, LedgerCounts.Count(entries, transfers, moved, 0, 0).BalancesDiffer);
    }

    [Fact]
    public void AThingTransferWhoseEntriesAreOfAnotherAssetIsOneSided()
    {
        LedgerEntryRow[] entries = [new("p", "source:world-placed", -1, "crate-1"), new("p", "ground", 1, "crate-2")];
        LedgerTransferRow[] transfers = [new("p", "source:world-placed", "ground", 1, "crate-1")];

        Assert.Equal(1, LedgerCounts.Count(entries, transfers, [], 0, 0).OneSided);
    }

    [Fact]
    public void AGroundBelowZeroIsOutOfBoundsAndThingsSourcedAndSunkAreNotCells()
    {
        LedgerEntryRow[] entries = [new("p", "source:world-placed", -1, "crate-1"), new("p", "sink:trial-upkeep", 1, "crate-1")];

        var counts = LedgerCounts.Count(entries, [new("p", "source:world-placed", "sink:trial-upkeep", 1, "crate-1")], [B("ground", -1, "crate-1")], 0, 0);

        Assert.Equal(1, counts.OutOfBounds);
        Assert.Equal(0, counts.Sum.Sourced);
        Assert.Equal(0, counts.Sum.Sunk);
        Assert.Equal(0, counts.Sum.Exists);
        Assert.Equal(0, counts.Sum.Transfers);
    }

    private static LedgerBalanceRow B(string account, long balance, string asset) => new(account, balance, asset);

    [Fact]
    public void ATransferRowOfAnotherAssetThanItsEntriesIsReported()
    {
        var (entries, transfers, balances) = Fine();
        var relabelled = transfers.Select(t => t.Key == "b" ? t with { Asset = "crate-1" } : t).ToArray();

        var counts = LedgerCounts.Count(entries, relabelled, balances, 0, 0);

        Assert.Equal(1, counts.BalancesDiffer);
        Assert.Equal(0, counts.OneSided);
    }

    [Fact]
    public void ACrateMadeAndPickedUpIsCountedAndInOnePlace()
    {
        var (entries, transfers, balances) = WithThings();

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(2, counts.ThingsMade);
        Assert.Equal(0, counts.ThingsInTwoPlaces);
        Assert.Equal(0, counts.ThingsNowhere);
        Assert.Equal(["player:1"], counts.ThingOwners["crate-1"]);
        Assert.Equal(["ground"], counts.ThingOwners["crate-2"]);
    }

    [Fact]
    public void AThingWithTwoHoldersIsInTwoPlaces()
    {
        LedgerBalanceRow[] balances = [B("player:2", 1, "crate-1"), B("ground", 1, "crate-1"), B("ground", 1, "crate-2")];

        var counts = LedgerCounts.Count([], [], balances, 0, 0);

        Assert.Equal(1, counts.ThingsInTwoPlaces);
        Assert.Equal(["ground", "player:2"], counts.ThingOwners["crate-1"]);
    }

    [Fact]
    public void AThingMadeButHeldByNoOneIsNowhere()
    {
        LedgerTransferRow[] transfers =
        [
            new("place-crate-1", "source:world-placed", "ground", 1, "crate-1"),
            new("place-crate-2", "source:world-placed", "ground", 1, "crate-2"),
        ];
        LedgerBalanceRow[] balances = [B("source:world-placed", -1, "crate-1"), B("ground", 0, "crate-1"), B("source:world-placed", -1, "crate-2"), B("ground", 1, "crate-2")];

        var counts = LedgerCounts.Count([], transfers, balances, 0, 0);

        Assert.Equal(2, counts.ThingsMade);
        Assert.Equal(1, counts.ThingsNowhere);
        Assert.Empty(counts.ThingOwners["crate-1"]);
    }

    // One thrown away for good and one that no booking of a player's accounts for: only the second is missed.
    [Fact]
    public void AThrownThingIsNotNowhere()
    {
        LedgerTransferRow[] transfers =
        [
            new("place-crate-1", "source:world-placed", "player:1", 1, "crate-1"),
            new("place-crate-2", "source:world-placed", "player:1", 1, "crate-2"),
            new("throw-1-1-1-1-9", "player:1", "sink:thrown-away", 1, "crate-1"),
        ];
        LedgerBalanceRow[] here = [B("source:world-placed", -1, "crate-1"), B("player:1", 0, "crate-1"), B("sink:thrown-away", 1, "crate-1"), B("source:world-placed", -1, "crate-2")];

        var counts = LedgerCounts.Count([], transfers, [.. here, B("player:1", 1, "crate-2")], 0, 0);
        Assert.Equal((2, 0, 0, 1), (counts.ThingsMade, counts.ThingsNowhere, counts.ThingsInTwoPlaces, counts.ThingsThrownAway));
        Assert.Equal((0, 1), (counts.ThingHolders["crate-1"], counts.ThingHolders["crate-2"]));
        Assert.Empty(counts.ThingOwners["crate-1"]);

        Assert.Equal(1, LedgerCounts.Count([], transfers, [.. here, B("player:1", 0, "crate-2"), B("sink:lost", 1, "crate-2")], 0, 0).ThingsNowhere);
        Assert.Equal(1, LedgerCounts.Count([], transfers, [.. here, B("player:1", 0, "crate-2"), B("sink:thrown-away", 0, "crate-2")], 0, 0).ThingsNowhere);
    }

    [Fact]
    public void PickedUpGivenAndPutDownAreTheBookedThingTransfersByKeyPrefix()
    {
        LedgerTransferRow[] transfers =
        [
            new("place-crate-1", "source:world-placed", "ground", 1, "crate-1"),
            new("pick-1-7-40", "ground", "player:7", 1, "crate-1"),
            new("give-1-7-8-120", "player:7", "player:8", 1, "crate-1"),
            new("drop-1-8-900", "player:8", "ground", 1, "crate-1"),
            new("pick-1-9-950", "ground", "player:9", 1, "crate-1"),
            new("place-crate-2", "source:world-placed", "ground", 1, "crate-2"),
            new("pick-2-3-41", "ground", "player:3", 1, "crate-2"),
            // A cells transfer whose key happens to start like a pick is not a thing moved.
            new("pick-cells", "player:1", "player:2", 3),
        ];
        // Entries without a transfer row are not booked.
        LedgerEntryRow[] entries = [new("give-2-3-4-99", "player:3", -1, "crate-2"), new("give-2-3-4-99", "player:4", 1, "crate-2")];

        var counts = LedgerCounts.Count(entries, transfers, [], 0, 0);

        Assert.Equal(3, counts.ThingsPickedUp);
        Assert.Equal(1, counts.ThingsGiven);
        Assert.Equal(1, counts.ThingsPutDown);
    }

    [Fact]
    public void AnEmptyLedgerHasNoThings()
    {
        var counts = LedgerCounts.Count([], [], [], 0, 0);

        Assert.Equal(0, counts.ThingsMade);
        Assert.Equal(0, counts.ThingsPickedUp);
        Assert.Equal(0, counts.ThingsInTwoPlaces);
        Assert.Equal(0, counts.ThingsNowhere);
        Assert.Empty(counts.ThingOwners);
    }

    private static (LedgerEntryRow[] Entries, LedgerTransferRow[] Transfers, LedgerBalanceRow[] Balances) Charged(bool placeSeventeen)
    {
        List<LedgerEntryRow> entries =
        [
            new("place-crate-16", "source:world-placed", -1, "crate-16"), new("place-crate-16", "ground", 1, "crate-16"),
            E("charge-thing-16", "source:world-charged", -1000), E("charge-thing-16", "thing:16", 1000),
            E("charge-thing-17", "source:world-charged", -10000), E("charge-thing-17", "thing:17", 10000),
        ];
        List<LedgerTransferRow> transfers =
        [
            new("place-crate-16", "source:world-placed", "ground", 1, "crate-16"),
            T("charge-thing-16", "source:world-charged", "thing:16", 1000),
            T("charge-thing-17", "source:world-charged", "thing:17", 10000),
        ];
        List<LedgerBalanceRow> balances =
        [
            B("source:world-placed", -1, "crate-16"), B("ground", 1, "crate-16"),
            B("source:world-charged", -11000), B("thing:16", 1000), B("thing:17", 10000),
        ];
        if (placeSeventeen)
        {
            entries.AddRange([new("place-crate-17", "source:world-placed", -1, "crate-17"), new("place-crate-17", "ground", 1, "crate-17")]);
            transfers.Add(new("place-crate-17", "source:world-placed", "ground", 1, "crate-17"));
            balances.AddRange([B("source:world-placed", -1, "crate-17"), B("ground", 1, "crate-17")]);
        }

        return ([.. entries], [.. transfers], [.. balances]);
    }

    [Fact]
    public void ChargeHeldInMadeThingsIsCountedAndTheSumHolds()
    {
        var (entries, transfers, balances) = Charged(true);

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(2, counts.ThingsCharged);
        Assert.Equal(11000, counts.ChargeWh);
        Assert.Equal(0, counts.ChargeInNothing);
        Assert.Equal(11000, counts.Sum.Exists);
        Assert.Equal(11000, counts.Sum.Sourced);
        Assert.True(counts.Sum.Holds);
        Assert.Equal(0, counts.OutOfBounds);
        Assert.Equal(0, counts.BalancesDiffer);
    }

    [Fact]
    public void ChargeInAThingNeverMadeIsCounted()
    {
        var (entries, transfers, balances) = Charged(false);

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(2, counts.ThingsCharged);
        Assert.Equal(1, counts.ChargeInNothing);
    }

    [Fact]
    public void AThingAtZeroIsNotCharged()
    {
        var counts = LedgerCounts.Count([], [], [B("thing:5", 0)], 0, 0);

        Assert.Equal(0, counts.ThingsCharged);
        Assert.Equal(0, counts.ChargeWh);
        Assert.Equal(0, counts.ChargeInNothing);
    }

    [Fact]
    public void AThingBelowZeroIsOutOfBoundsOnce()
    {
        var counts = LedgerCounts.Count([], [], [B("thing:5", -1)], 0, 0);

        Assert.Equal(1, counts.OutOfBounds);
        Assert.Equal(0, counts.ThingsCharged);
    }

    [Fact]
    public void AThingBalanceThatDiffersFromItsEntriesCounts()
    {
        var counts = LedgerCounts.Count([E("k", "source:world-charged", -5), E("k", "thing:5", 5)], [T("k", "source:world-charged", "thing:5", 5)], [B("source:world-charged", -5), B("thing:5", 6)], 0, 0);

        Assert.Equal(1, counts.BalancesDiffer);
    }

    private static (LedgerEntryRow[] Entries, LedgerTransferRow[] Transfers, LedgerBalanceRow[] Balances) Burned(long thing18, bool burn = true)
    {
        List<LedgerEntryRow> entries =
        [
            new("place-crate-18", "source:world-placed", -1, "crate-18"), new("place-crate-18", "ground", 1, "crate-18"),
            new("place-crate-19", "source:world-placed", -1, "crate-19"), new("place-crate-19", "ground", 1, "crate-19"),
            E("charge-thing-18", "source:world-charged", -1000), E("charge-thing-18", "thing:18", 1000),
            E("charge-thing-19", "source:world-charged", -20), E("charge-thing-19", "thing:19", 20),
        ];
        List<LedgerTransferRow> transfers =
        [
            new("place-crate-18", "source:world-placed", "ground", 1, "crate-18"),
            new("place-crate-19", "source:world-placed", "ground", 1, "crate-19"),
            T("charge-thing-18", "source:world-charged", "thing:18", 1000),
            T("charge-thing-19", "source:world-charged", "thing:19", 20),
        ];
        List<LedgerBalanceRow> balances =
        [
            B("source:world-placed", -1, "crate-18"), B("ground", 1, "crate-18"),
            B("source:world-placed", -1, "crate-19"), B("ground", 1, "crate-19"),
            B("source:world-charged", -1020),
        ];
        if (burn)
        {
            foreach (var (key, thing, wh) in new[] { ("burn-18-1-1-50", 18, 5), ("burn-18-1-1-100", 18, 5), ("burn-19-2-1-50", 19, 20) })
            {
                entries.AddRange([E(key, $"thing:{thing}", -wh), E(key, "sink:burned", wh)]);
                transfers.Add(T(key, $"thing:{thing}", "sink:burned", wh));
            }

            balances.AddRange([B("thing:18", thing18), B("thing:19", 0), B("sink:burned", 30)]);
        }
        else
        {
            balances.AddRange([B("thing:18", 1000), B("thing:19", 20)]);
        }

        return ([.. entries], [.. transfers], [.. balances]);
    }

    [Fact]
    public void BurnedCellsAreCountedAndTheIdentityHolds()
    {
        var (entries, transfers, balances) = Burned(990);

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(1020, counts.ChargedWh);
        Assert.Equal(30, counts.BurnedWh);
        Assert.Equal(3, counts.BurnLumps);
        Assert.Equal(2, counts.ThingsBurned);
        Assert.Equal(1, counts.ThingsRunDown);
        Assert.Equal(990, counts.HeldWh);
        Assert.True(counts.BurnHolds);
        Assert.Equal(990, counts.Sum.Exists);
        Assert.Equal(1020, counts.Sum.Sourced);
        Assert.Equal(30, counts.Sum.Sunk);
        Assert.True(counts.Sum.Holds);
        Assert.Equal(1, counts.ThingsCharged);
        Assert.Equal(0, counts.BalancesDiffer);
    }

    [Fact]
    public void ABalanceOfAThingThatDoesNotFallByWhatWasBurnedBreaksTheBurn()
    {
        var (entries, transfers, balances) = Burned(995);

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.False(counts.BurnHolds);
        Assert.Equal(995, counts.HeldWh);
        Assert.Equal(1, counts.BalancesDiffer);
    }

    [Fact]
    public void WithNoBurnRowsNothingIsBurned()
    {
        var (entries, transfers, balances) = Burned(1000, burn: false);

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(0, counts.BurnedWh);
        Assert.Equal(0, counts.BurnLumps);
        Assert.Equal(0, counts.ThingsBurned);
        Assert.Equal(0, counts.ThingsRunDown);
        Assert.Equal(1020, counts.ChargedWh);
        Assert.Equal(1020, counts.HeldWh);
        Assert.True(counts.BurnHolds);
    }

    [Fact]
    public void OreLeavesEveryLineAsItWas()
    {
        var (entries, transfers, balances) = Burned(990);
        var before = LedgerCounts.Count(entries, transfers, balances, 0, 0);
        LedgerEntryRow[] oreEntries =
        [
            new("fill-silo-ore", "source:world-ore", -1000, "ore"), new("fill-silo-ore", "thing:1000000", 1000, "ore"),
            new("lose-ore-1000000-3", "thing:1000000", -100, "ore"), new("lose-ore-1000000-3", "sink:lost", 100, "ore"),
        ];
        LedgerTransferRow[] oreTransfers =
        [
            new("fill-silo-ore", "source:world-ore", "thing:1000000", 1000, "ore"),
            new("lose-ore-1000000-3", "thing:1000000", "sink:lost", 100, "ore"),
        ];
        LedgerBalanceRow[] oreBalances = [B("source:world-ore", -1000, "ore"), B("thing:1000000", 900, "ore"), B("sink:lost", 100, "ore")];

        var after = LedgerCounts.Count([.. entries, .. oreEntries], [.. transfers, .. oreTransfers], [.. balances, .. oreBalances], 0, 0);

        Assert.Equal(before.Sum, after.Sum);
        Assert.Equal(before.OneSided, after.OneSided);
        Assert.Equal(before.BalancesDiffer, after.BalancesDiffer);
        Assert.Equal(before.OutOfBounds, after.OutOfBounds);
        Assert.Equal(before.ThingsMade, after.ThingsMade);
        Assert.Equal(before.ThingsNowhere, after.ThingsNowhere);
        Assert.Equal(before.ChargedWh, after.ChargedWh);
        Assert.Equal(before.BurnedWh, after.BurnedWh);
        Assert.Equal(before.HeldWh, after.HeldWh);
        Assert.Equal(before.ChargeInNothing, after.ChargeInNothing);
        Assert.Equal(0, after.BalancesDiffer);
        Assert.Equal(0, after.OneSided);
    }

    // A sale: ore one way, cells the other, under one key.
    private static (List<LedgerEntryRow> Entries, List<LedgerTransferRow> Transfers, List<LedgerBalanceRow> Balances) Sale() =>
    (
        [
            new("fill", "source:world-ore", -100, "ore"), new("fill", "player:1", 100, "ore"),
            new("capital", "source:world-capital", -50), new("capital", "actor:buyer", 50),
            new("sell", "player:1", -30, "ore"), new("sell", "actor:buyer", 30, "ore"),
            new("sell", "actor:buyer", -20), new("sell", "player:1", 20),
        ],
        [
            new("fill", "source:world-ore", "player:1", 100, "ore"), new("capital", "source:world-capital", "actor:buyer", 50),
            new("sell", "player:1", "actor:buyer", 30, "ore"), new("sell", "actor:buyer", "player:1", 20),
        ],
        [
            new("source:world-ore", -100, "ore"), new("source:world-capital", -50), new("player:1", 70, "ore"),
            new("actor:buyer", 30, "ore"), new("actor:buyer", 30), new("player:1", 20),
        ]);

    [Fact]
    public void ASaleOfTwoLegsIsWholeAndTheOreIsCountedApart()
    {
        var (entries, transfers, balances) = Sale();

        var counts = LedgerCounts.Count(entries, transfers, balances, 1, 0);

        Assert.Equal((0, 0, 0), (counts.OneSided, counts.BalancesDiffer, counts.OutOfBounds));
        Assert.Equal(new Gametest.Logic.Ledger.LedgerSum(50, 50, 0, 2), counts.Sum);
        Assert.Equal(new Gametest.Logic.Ledger.LedgerSum(100, 100, 0, 2), counts.Ore);
    }

    [Fact]
    public void ASaleWithOneLegMissingIsCaught()
    {
        var (entries, transfers, balances) = Sale();
        entries.RemoveRange(6, 2);

        var counts = LedgerCounts.Count(entries, transfers, balances, 1, 0);

        Assert.Equal(1, counts.OneSided);
        Assert.True(counts.BalancesDiffer > 0);
    }

    [Fact]
    public void OreThatNoSourceGaveIsCaught()
    {
        var (entries, transfers, balances) = Sale();
        balances[2] = new("player:1", 170, "ore");

        var counts = LedgerCounts.Count(entries, transfers, balances, 1, 0);

        Assert.False(counts.Ore.Holds);
        Assert.True(counts.Sum.Holds);
    }
}
