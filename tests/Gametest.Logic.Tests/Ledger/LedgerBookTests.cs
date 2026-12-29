using Gametest.Logic.Ledger;

namespace Gametest.Logic.Tests.Ledger;

public class LedgerBookTests
{
    private static Transfer T(string key, string from, string to, long amount) => new(key, from, to, amount, "test");

    [Fact]
    public void AnEmptyBookHoldsAtZero()
    {
        var sum = new LedgerBook().Sum();
        Assert.Equal(new LedgerSum(0, 0, 0, 0), sum);
        Assert.True(sum.Holds);
    }

    [Fact]
    public void AGrantThenUpkeepLeavesFiveAndHolds()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(T("g1", "source:trial-grant", "player:1", 10)));
        Assert.Equal(BookOutcome.Booked, book.Book(T("u1", "player:1", "sink:trial-upkeep", 5)));
        var sum = book.Sum();
        Assert.Equal(new LedgerSum(5, 10, 5, 2), sum);
        Assert.True(sum.Holds);
        Assert.Equal(5, book.BalanceOf("player:1"));
        Assert.Equal(-10, book.BalanceOf("source:trial-grant"));
        Assert.Equal(5, book.BalanceOf("sink:trial-upkeep"));
    }

    [Fact]
    public void ABookedTransferIsExactlyTwoEntriesSummingToZero()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        Assert.Equal(2, book.Entries.Count);
        Assert.Equal(("g1", "source:trial-grant", -10L), book.Entries[0]);
        Assert.Equal(("g1", "player:1", 10L), book.Entries[1]);
    }

    [Fact]
    public void TheSameKeyAgainIsADuplicateAndChangesNothing()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        var before = book.Sum();
        Assert.Equal(BookOutcome.Duplicate, book.Book(T("g1", "source:trial-grant", "player:1", 10)));
        Assert.Equal(before, book.Sum());
        Assert.Equal(2, book.Entries.Count);
        Assert.Equal(10, book.BalanceOf("player:1"));
    }

    [Fact]
    public void ADuplicateKeyWithOtherFieldsIsStillADuplicate()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        Assert.Equal(BookOutcome.Duplicate, book.Book(T("g1", "source:trial-grant", "player:2", 3)));
        Assert.Equal(0, book.BalanceOf("player:2"));
    }

    [Fact]
    public void AHolderWithThreePayingFiveLacksAndNothingChanges()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 3));
        var before = book.Sum();
        Assert.Equal(BookOutcome.Lacking, book.Book(T("u1", "player:1", "sink:trial-upkeep", 5)));
        Assert.Equal(before, book.Sum());
        Assert.Equal(2, book.Entries.Count);
        Assert.Equal(3, book.BalanceOf("player:1"));
        Assert.Equal(0, book.BalanceOf("sink:trial-upkeep"));
    }

    [Fact]
    public void AHolderMayPayExactlyAllOfItsBalance()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 5));
        Assert.Equal(BookOutcome.Booked, book.Book(T("u1", "player:1", "sink:trial-upkeep", 5)));
        Assert.Equal(0, book.BalanceOf("player:1"));
    }

    [Fact]
    public void AKeyRefusedForLackingMayBeBookedLater()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Lacking, book.Book(T("p1", "player:1", "player:2", 1)));
        book.Book(T("g1", "source:trial-grant", "player:1", 1));
        Assert.Equal(BookOutcome.Booked, book.Book(T("p1", "player:1", "player:2", 1)));
    }

    [Fact]
    public void AnUnnamedSourceIsRefusedAndNothingChanges()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.UnknownAccount, book.Book(T("g1", "source:free-money", "player:1", 10)));
        Assert.Empty(book.Entries);
        Assert.Equal(new LedgerSum(0, 0, 0, 0), book.Sum());
    }

    [Fact]
    public void AnInvalidTransferIsRefusedAndNothingChanges()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Invalid, book.Book(T("g1", "source:trial-grant", "player:1", 0)));
        Assert.Empty(book.Entries);
        Assert.Equal(0, book.Sum().Transfers);
    }

    [Fact]
    public void AHolderPaysAnotherHolderWithoutChangingTheTotals()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        Assert.Equal(BookOutcome.Booked, book.Book(T("h1", "player:1", "player:2", 4)));
        var sum = book.Sum();
        Assert.Equal(new LedgerSum(10, 10, 0, 2), sum);
        Assert.True(sum.Holds);
        Assert.Equal(6, book.BalanceOf("player:1"));
        Assert.Equal(4, book.BalanceOf("player:2"));
    }

    [Fact]
    public void ASourceMayPayASinkDirectly()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(T("s1", "source:trial-grant", "sink:trial-upkeep", 7)));
        var sum = book.Sum();
        Assert.Equal(new LedgerSum(0, 7, 7, 1), sum);
        Assert.True(sum.Holds);
    }

    [Fact]
    public void TheSumHoldsAfterAMixOfBookedAndRefusedTransfers()
    {
        var book = new LedgerBook();
        for (var p = 1; p <= 5; p++)
        {
            book.Book(T($"g{p}", "source:trial-grant", LedgerAccount.Player(p), 10));
        }

        for (var p = 1; p <= 5; p++)
        {
            book.Book(T($"h{p}", LedgerAccount.Player(p), LedgerAccount.Player((p % 5) + 1), p));
            book.Book(T($"u{p}", LedgerAccount.Player(p), "sink:trial-upkeep", 8));
            book.Book(T($"bad{p}", "source:free-money", LedgerAccount.Player(p), 1));
            book.Book(T($"g{p}", "source:trial-grant", LedgerAccount.Player(p), 10));
        }

        var sum = book.Sum();
        Assert.True(sum.Holds);
        Assert.Equal(50, sum.Sourced);
        Assert.Equal(sum.Exists, sum.Sourced - sum.Sunk);
        Assert.Equal(0, book.Entries.Sum(e => e.Amount));
        Assert.All(book.Entries.GroupBy(e => e.Key), g => Assert.Equal(2, g.Count()));
    }

    [Fact]
    public void ASumThatDoesNotAddUpDoesNotHold()
    {
        // A holds-check that only looks at the book's own totals cannot see a planted entry; the sum shows it.
        var sum = new LedgerSum(Exists: 11, Sourced: 10, Sunk: 0, Transfers: 1);
        Assert.False(sum.Holds);
    }

    private const string Crate = "crate-1";

    private static Transfer Move(string key, string from, string to, string asset = Crate) => new(key, from, to, 1, "thing", asset);

    private static LedgerBook Placed(int xCm = 120, int zCm = -340)
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(Move("place-crate-1", "source:world-placed", "ground"), xCm, zCm));
        return book;
    }

    [Fact]
    public void APlacedCrateLiesOnTheGroundWhereItWasPut()
    {
        var book = Placed();

        Assert.Equal(1, book.BalanceOf("ground", Crate));
        Assert.Equal(-1, book.BalanceOf("source:world-placed", Crate));
        Assert.Equal([new ThingHolding(Crate, "ground", 120, -340)], book.Things());
    }

    [Fact]
    public void ACrateTakenByTwoPlayersGoesToTheFirstAndTheSecondLacks()
    {
        var book = Placed();

        Assert.Equal(BookOutcome.Booked, book.Book(Move("pick-1-1-10", "ground", "player:1")));
        Assert.Equal(BookOutcome.Lacking, book.Book(Move("pick-1-2-10", "ground", "player:2")));

        Assert.Equal(1, book.BalanceOf("player:1", Crate));
        Assert.Equal(0, book.BalanceOf("player:2", Crate));
        Assert.Equal(0, book.BalanceOf("ground", Crate));
        Assert.Equal([new ThingHolding(Crate, "player:1", 0, 0)], book.Things());
    }

    [Fact]
    public void ACrateGoesFromTheGroundToAPlayerAndBackToANewPlace()
    {
        var book = Placed();

        Assert.Equal(BookOutcome.Booked, book.Book(Move("pick-1-1-10", "ground", "player:1")));
        Assert.Equal(BookOutcome.Booked, book.Book(Move("drop-1-1-20", "player:1", "ground"), 500, 600));
        Assert.Equal([new ThingHolding(Crate, "ground", 500, 600)], book.Things());
        Assert.Equal(BookOutcome.Booked, book.Book(Move("pick-1-2-30", "ground", "player:2")));

        Assert.Equal([new ThingHolding(Crate, "player:2", 0, 0)], book.Things());
        Assert.Equal(0, book.BalanceOf("player:1", Crate));
        Assert.True(book.Sum(Crate).Holds);
        Assert.Equal(new LedgerSum(1, 1, 0, 4), book.Sum(Crate));
    }

    [Fact]
    public void APlayerHandsACrateToAnother()
    {
        var book = Placed();
        book.Book(Move("pick-1-1-10", "ground", "player:1"));

        Assert.Equal(BookOutcome.Booked, book.Book(Move("give-1-1-2-20", "player:1", "player:2")));
        Assert.Equal(BookOutcome.Lacking, book.Book(Move("give-1-1-3-21", "player:1", "player:3")));

        Assert.Equal([new ThingHolding(Crate, "player:2", 0, 0)], book.Things());
    }

    [Fact]
    public void APlayerHoldingACrateNeverGetsASecondOfIt()
    {
        var book = Placed();
        book.Book(Move("pick-1-1-10", "ground", "player:1"));

        Assert.Equal(BookOutcome.Duplicate, book.Book(Move("again", "source:world-placed", "player:1")));
        Assert.Equal(1, book.BalanceOf("player:1", Crate));
        Assert.Equal(new LedgerSum(1, 1, 0, 2), book.Sum(Crate));
    }

    [Fact]
    public void TheGroundNeverHoldsTwoOfOneCrate()
    {
        var book = Placed();

        Assert.Equal(BookOutcome.Duplicate, book.Book(Move("place-again", "source:world-placed", "ground"), 9, 9));

        Assert.Equal(1, book.BalanceOf("ground", Crate));
        Assert.Equal([new ThingHolding(Crate, "ground", 120, -340)], book.Things());
    }

    [Fact]
    public void ADuplicateKeyWinsOverEveryOtherRefusal()
    {
        var book = Placed();

        Assert.Equal(BookOutcome.Duplicate, book.Book(Move("place-crate-1", "source:world-placed", "ground")));
        Assert.Equal(BookOutcome.Duplicate, book.Book(Move("place-crate-1", "player:5", "player:6")));
        Assert.Equal(1, book.BalanceOf("ground", Crate));
    }

    [Fact]
    public void ACrateIsKeptApartFromCellsAndFromOtherCrates()
    {
        var book = Placed();
        Assert.Equal(BookOutcome.Booked, book.Book(Move("place-crate-2", "source:world-placed", "ground", "crate-2"), 7, 8));
        book.Book(T("g1", "source:trial-grant", "player:1", 10));

        Assert.Equal(BookOutcome.Booked, book.Book(Move("pick-1-1-10", "ground", "player:1")));
        Assert.Equal(BookOutcome.Booked, book.Book(Move("pick-2-1-11", "ground", "player:1", "crate-2")));

        Assert.Equal(10, book.BalanceOf("player:1"));
        Assert.Equal(10, book.BalanceOf("player:1", "cells"));
        Assert.Equal(1, book.BalanceOf("player:1", Crate));
        Assert.Equal(1, book.BalanceOf("player:1", "crate-2"));
        Assert.Equal([new ThingHolding(Crate, "player:1", 0, 0), new ThingHolding("crate-2", "player:1", 0, 0)], book.Things());
    }

    [Fact]
    public void TheCellsSumIsUnchangedByThings()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        book.Book(T("u1", "player:1", "sink:trial-upkeep", 4));
        var before = book.Sum();

        book.Book(Move("place-crate-1", "source:world-placed", "ground"), 1, 2);
        book.Book(Move("pick-1-1-10", "ground", "player:1"));
        book.Book(Move("give-1-1-2-11", "player:1", "player:2"));
        book.Book(Move("burn", "player:2", "sink:trial-upkeep"));

        Assert.Equal(before, book.Sum());
        Assert.Equal(before, book.Sum("cells"));
        Assert.Equal(new LedgerSum(6, 10, 4, 2), before);
        Assert.Equal(new LedgerSum(0, 1, 1, 4), book.Sum(Crate));
        Assert.True(book.Sum(Crate).Holds);
        Assert.Empty(book.Things());
    }

    [Fact]
    public void AnAssetNeverBookedSumsToZero() => Assert.Equal(new LedgerSum(0, 0, 0, 0), Placed().Sum("crate-9"));

    [Fact]
    public void ThingsAreListedInAssetOrderAndOnlyWhileHeld()
    {
        var book = new LedgerBook();
        book.Book(Move("place-crate-10", "source:world-placed", "ground", "crate-10"), 3, 4);
        book.Book(Move("place-crate-2", "source:world-placed", "player:4", "crate-2"));
        book.Book(Move("place-crate-1", "source:world-placed", "ground"), 1, 2);

        Assert.Equal(
            [new ThingHolding(Crate, "ground", 1, 2), new ThingHolding("crate-10", "ground", 3, 4), new ThingHolding("crate-2", "player:4", 0, 0)],
            book.Things());
    }

    // Else a cell server that comes back with an older save would give it to who had it: what no answer names stays as it was.
    [Fact]
    public void WhatIsThrownAwayIsListedAsGone()
    {
        var book = new LedgerBook();
        book.Book(Move("place-crate-1", "source:world-placed", "player:4", "crate-1"));
        book.Book(Move("place-crate-2", "source:world-placed", "player:4", "crate-2"));
        book.Book(Move("place-crate-3", "source:world-placed", "player:4", "crate-3"));

        Assert.Equal(BookOutcome.Booked, book.Book(Move("throw-1", "player:4", "sink:thrown-away", "crate-1"), 5, 6));
        Assert.Equal(BookOutcome.Booked, book.Book(Move("lose-2", "player:4", "sink:lost", "crate-2")));

        Assert.Equal([new ThingHolding("crate-1", "sink:thrown-away", 0, 0), new ThingHolding("crate-3", "player:4", 0, 0)], book.Things());
        Assert.Equal(new LedgerSum(0, 1, 1, 2), book.Sum("crate-1"));
        Assert.Equal(BookOutcome.Lacking, book.Book(Move("again", "player:4", "player:5", "crate-1")));
        Assert.Equal(BookOutcome.Invalid, book.Book(Move("back", "sink:thrown-away", "player:4", "crate-1")));
    }

    [Fact]
    public void APlaceIsKeptOnlyForTheGround()
    {
        var book = new LedgerBook();
        book.Book(Move("place-crate-1", "source:world-placed", "player:1"), 50, 60);

        Assert.Equal([new ThingHolding(Crate, "player:1", 0, 0)], book.Things());
        book.Book(Move("drop", "player:1", "ground"));
        Assert.Equal([new ThingHolding(Crate, "ground", 0, 0)], book.Things());
    }

    [Fact]
    public void ARefusedBookingLeavesThePlaceAlone()
    {
        var book = Placed();

        Assert.Equal(BookOutcome.Lacking, book.Book(Move("drop", "player:1", "ground"), 900, 900));

        Assert.Equal([new ThingHolding(Crate, "ground", 120, -340)], book.Things());
    }

    [Fact]
    public void AHolderWithCellsMayReceiveMoreCells()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));

        Assert.Equal(BookOutcome.Booked, book.Book(T("g2", "source:trial-grant", "player:1", 10)));
        Assert.Equal(20, book.BalanceOf("player:1"));
    }

    [Fact]
    public void AThingMadeStraightIntoASinkIsStillMadeOnlyOnce()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(Move("a", "source:world-placed", "sink:trial-upkeep")));

        Assert.Equal(BookOutcome.Duplicate, book.Book(Move("b", "source:world-placed", "sink:trial-upkeep")));
        Assert.Equal(1, book.BalanceOf("sink:trial-upkeep", Crate));
        Assert.Equal(new LedgerSum(0, 1, 1, 1), book.Sum(Crate));
    }

    [Fact]
    public void CellsMayComeFromASourceAgainAndAgain()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));

        Assert.Equal(BookOutcome.Booked, book.Book(T("g2", "source:trial-grant", "player:2", 10)));
        Assert.Equal(new LedgerSum(20, 20, 0, 2), book.Sum());
    }

    [Fact]
    public void ADifferentThingMayBeMadeBesideAMadeOne()
    {
        var book = Placed();

        Assert.Equal(BookOutcome.Booked, book.Book(Move("place-crate-2", "source:world-placed", "player:1", "crate-2")));
        Assert.Equal(1, book.BalanceOf("player:1", "crate-2"));
    }

    [Fact]
    public void ASecondMakingUnderAnotherKeyToAnotherHolderIsADuplicate()
    {
        var book = Placed();

        Assert.Equal(BookOutcome.Duplicate, book.Book(Move("copy", "source:world-placed", "player:1"), 7, 7));

        Assert.Equal([new ThingHolding(Crate, "ground", 120, -340)], book.Things());
        Assert.Equal(0, book.BalanceOf("player:1", Crate));
        Assert.Equal(new LedgerSum(1, 1, 0, 1), book.Sum(Crate));
        Assert.Equal(2, book.Entries.Count);
    }

    [Fact]
    public void AThingTakenOffTheGroundMayNotBeMadeAgain()
    {
        var book = Placed();
        book.Book(Move("pick-1-1-10", "ground", "player:1"));

        Assert.Equal(BookOutcome.Duplicate, book.Book(Move("copy", "source:world-placed", "ground"), 7, 7));
        Assert.Equal([new ThingHolding(Crate, "player:1", 0, 0)], book.Things());
    }

    [Fact]
    public void AChargedThingHoldsItsCellsAsMoney()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(T("charge-3", "source:world-charged", "thing:3", 10_000)));
        Assert.Equal(10_000, book.BalanceOf("thing:3"));
        var sum = book.Sum();
        Assert.Equal(new LedgerSum(10_000, 10_000, 0, 1), sum);
        Assert.True(sum.Holds);
        Assert.Equal(BookOutcome.Duplicate, book.Book(T("charge-3", "source:world-charged", "thing:3", 10_000)));
        Assert.Equal(sum, book.Sum());
    }

    [Fact]
    public void AThingAccountNeverGoesBelowZeroAndGivesToAPlayer()
    {
        var book = new LedgerBook();
        book.Book(T("charge-3", "source:world-charged", "thing:3", 10_000));
        Assert.Equal(BookOutcome.Lacking, book.Book(T("draw-1", "thing:3", "player:1", 10_001)));
        Assert.Equal(BookOutcome.Booked, book.Book(T("draw-2", "thing:3", "player:1", 2750)));
        Assert.Equal(7250, book.BalanceOf("thing:3"));
        Assert.Equal(2750, book.BalanceOf("player:1"));
        Assert.Equal(10_000, book.Sum().Exists);
    }

    [Fact]
    public void AThingAccountIsNotAThingAndTheChargeLeavesACratesSumAlone()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(Move("place-crate-3", "source:world-placed", "ground", "crate-3")));
        var before = book.Sum("crate-3");
        book.Book(T("charge-3", "source:world-charged", "thing:3", 10_000));
        Assert.Equal(before, book.Sum("crate-3"));
        Assert.DoesNotContain(book.Things(), t => t.Owner.StartsWith("thing:", StringComparison.Ordinal));
        Assert.Equal(10_000, book.Sum().Exists);
    }

    private static Transfer Charged(int thing, long wh) => new($"charge-{thing}", "source:world-charged", $"thing:{thing}", wh, "charged");

    private static Transfer Burn(string key, int thing, long wh) => new(key, $"thing:{thing}", "sink:burned", wh, "burned");

    [Fact]
    public void BurningChargeMovesItToTheSinkAndTheSumHolds()
    {
        var book = new LedgerBook();
        book.Book(Charged(3, 30));

        Assert.Equal(BookOutcome.Booked, book.Book(Burn("b1", 3, 12)));

        Assert.Equal(18, book.BalanceOf("thing:3"));
        var sum = book.Sum();
        Assert.Equal(18, sum.Exists);
        Assert.Equal(30, sum.Sourced);
        Assert.Equal(12, sum.Sunk);
        Assert.True(sum.Holds);
    }

    [Fact]
    public void BurningMoreThanTheChargeLacksAndLeavesTheBalance()
    {
        var book = new LedgerBook();
        book.Book(Charged(3, 30));
        book.Book(Burn("b1", 3, 12));

        Assert.Equal(BookOutcome.Lacking, book.Book(Burn("b2", 3, 19)));
        Assert.Equal(18, book.BalanceOf("thing:3"));
        Assert.Equal(BookOutcome.Booked, book.Book(Burn("b3", 3, 18)));
        Assert.Equal(0, book.BalanceOf("thing:3"));
        Assert.True(book.Sum().Holds);
    }

    [Fact]
    public void ABurnWithTheSameKeyIsDuplicateAndMovesNothing()
    {
        var book = new LedgerBook();
        book.Book(Charged(3, 30));
        book.Book(Burn("b1", 3, 12));
        var before = book.Sum();

        Assert.Equal(BookOutcome.Duplicate, book.Book(Burn("b1", 3, 12)));
        Assert.Equal(before, book.Sum());
    }

    [Fact]
    public void TheThingsAnswerCarriesEachThingsCharge()
    {
        var book = new LedgerBook();
        book.Book(Move("place-crate-3", "source:world-placed", "ground", "crate-3"), 5, 6);
        book.Book(Move("place-crate-4", "source:world-placed", "ground", "crate-4"), 7, 8);
        book.Book(Charged(3, 30));

        Assert.Equal(
            [new ThingHolding("crate-3", "ground", 5, 6, 30), new ThingHolding("crate-4", "ground", 7, 8, 0)],
            book.Things());

        book.Book(Burn("b1", 3, 12));

        Assert.Equal(18, book.Things()[0].ChargeWh);
        Assert.Equal(2, book.Things().Count);
    }

    private static LedgerBook FilledSilo()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(new("fill", "source:world-ore", "thing:1000000", 1000, "fill", LedgerAssets.Ore)));
        return book;
    }

    [Fact]
    public void TheSiloHoldsItsOreAndLosesItToTheSink()
    {
        var book = FilledSilo();
        Assert.Equal(BookOutcome.Booked, book.Book(new("lose", "thing:1000000", "sink:lost", 100, "lost", LedgerAssets.Ore)));
        Assert.Equal(900, book.BalanceOf("thing:1000000", "ore"));
        Assert.Equal(new LedgerSum(900, 1000, 100, 2), book.Sum("ore"));
        Assert.Equal(new LedgerSum(0, 0, 0, 0), book.Sum());
        Assert.Empty(book.Things());
    }

    [Fact]
    public void TheSiloCannotLoseMoreThanItHolds()
    {
        var book = FilledSilo();
        Assert.Equal(BookOutcome.Lacking, book.Book(new("lose", "thing:1000000", "sink:lost", 1001, "lost", LedgerAssets.Ore)));
        Assert.Equal(1000, book.BalanceOf("thing:1000000", "ore"));
        Assert.Equal(new LedgerSum(1000, 1000, 0, 1), book.Sum("ore"));
    }

    [Fact]
    public void TheFillIsBookedOnce()
    {
        var book = FilledSilo();
        Assert.Equal(BookOutcome.Duplicate, book.Book(new("fill", "source:world-ore", "thing:1000000", 1000, "fill", LedgerAssets.Ore)));
        Assert.Equal(1000, book.BalanceOf("thing:1000000", "ore"));
    }
}
