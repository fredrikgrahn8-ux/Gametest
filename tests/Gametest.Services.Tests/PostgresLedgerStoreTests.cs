using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Ledger;
using Gametest.Services.Economy;

namespace Gametest.Services.Tests;

/// <summary>
/// The ledger in a real PostgreSQL. What a booking may do is tested on the book in memory (<see cref="LedgerBook"/>); here it is
/// that the database answers as the book does, and what only it can do wrong: two at once, a booking half done, a restart.
/// </summary>
public class PostgresLedgerStoreTests
{
    private static readonly BookedBy By = new(1, 10);

    private static readonly string TheSilo = LedgerAccount.Thing(Silo.ThingId);

    private static Transfer ToTransfer(BookRequest b) => new(b.Key, b.From, b.To, b.Amount, b.Reason, b.Asset)
    {
        And = [.. b.And.Select(l => new TransferLeg(l.From, l.To, l.Amount, l.Asset))],
        Expects = [.. b.Expects.Select(x => new ExpectedBalance(x.Account, x.Asset, x.Balance))],
    };

    // A world as it is at the start, with two players' lockers, and an evening in it: every kind of booking there is, those
    // that are refused among them.
    private static List<BookRequest> Evening() =>
    [
        ThingBookings.FillSilo(),
        .. OutpostBookings.AtStart(),
        .. OutpostBookings.StockLocker(1),
        .. OutpostBookings.StockLocker(2),
        OutpostBookings.TakeFromLocker(100_011, 1, 5),
        OutpostBookings.TakeFromLocker(100_011, 1, 6),
        ThingBookings.PutDown(100_011, 1, 7, -400, 900),
        ThingBookings.PickUp(100_011, 2, 8),
        ThingBookings.PickUp(100_011, 1, 9),
        ThingBookings.Give(100_011, 2, 1, 10),
        ThingBookings.PutDown(100_011, 1, 11, 70, -80),
        OutpostBookings.TakeOrder(1, By, 20),
        OutpostBookings.TakeOrder(2, By, 21),
        ThingBookings.LoseOre(3, 100),
        ThingBookings.LoseOre(3, 100),
        OldBookings.TakeOre(1, 450),
        OldBookings.TakeOre(2, 500),
        OldBookings.TakeOre(2, 400),
        OutpostBookings.Deliver(1, 100, FoundryOrder.PayWh, By, 30),
        OutpostBookings.Deliver(1, 100, FoundryOrder.PayWh, By, 31),
        OutpostBookings.Deliver(2, 100, FoundryOrder.PayWh - 8_000, By, 32, 1),
        OutpostBookings.Deliver(1, 100, FoundryOrder.PayWh - 16_000, By, 33, 2),
        OutpostBookings.Sell(2, 100, 6_000, 0, By, 40),
        OutpostBookings.Sell(2, 100, 6_000, 0, By, 41),
        OutpostBookings.Sell(2, 100, 1_000_000, 100, By, 42),
        OutpostBookings.Withdraw(Bank.Casings[0].Id, 1_000, 2, 50),
        OutpostBookings.Withdraw(Bank.Casings[0].Id, 1_000, 2, 51),
        ThingBookings.Burn(Bank.Casings[0].Id, 30, 1, 10, 55),
        OutpostBookings.Deposit(Bank.Casings[0].Id, 970, 2, 60),
        OutpostBookings.HangUpAgain(1, By, 70),
    ];

    // And four falls in it, the third before the first backpack is empty and the fourth in that one again, each with what the
    // book answers.
    private static List<(BookRequest Booking, BookOutcome Outcome)> Falls()
    {
        var (first, second) = (Backpacks.IdOf(2, 1), Backpacks.IdOf(2, 2));
        var fall = BackpackBookings.Leave(first, true, (300, -500), 200, [100_022], By, 80);
        return
        [
            (BackpackBookings.First(1), BookOutcome.Booked),
            (BackpackBookings.First(2), BookOutcome.Booked),
            (BackpackBookings.First(2), BookOutcome.Duplicate),
            (OutpostBookings.TakeFromLocker(100_022, 2, 75), BookOutcome.Booked),
            (BackpackBookings.Leave(first, true, (300, -500), 199, [100_022], By, 79), BookOutcome.Changed),
            (fall, BookOutcome.Booked),
            (fall, BookOutcome.Duplicate),
            (BackpackBookings.Leave(first, true, (300, -500), 0, [100_022], new BookedBy(2, 11), 81), BookOutcome.Lacking),
            (OutpostBookings.TakeFromLocker(100_023, 2, 85), BookOutcome.Booked),
            (BackpackBookings.Leave(second, false, (300, -500), 0, [100_023], By, 90), BookOutcome.Booked),
            (BackpackBookings.Take(first, 200, [100_022], 1, 100, [100_022], By, 95), BookOutcome.Booked),
            (BackpackBookings.Take(first, 200, [100_022], 2, 200, [100_022], By, 95), BookOutcome.Changed),
            (BackpackBookings.Take(first, 100, [], 2, 100, [], By, 96), BookOutcome.Booked),
            (ThingBookings.Give(first, 2, 1, 97), BookOutcome.Invalid),
            (BackpackBookings.Leave(first, true, (300, -500), 100, [], By, 97), BookOutcome.Booked),
            (BackpackBookings.Take(second, 0, [100_023], 2, 0, [100_023], By, 98), BookOutcome.Booked),
        ];
    }

    [PostgresFact]
    public async Task ItAnswersAWholeEveningAsTheBookInMemoryDoes()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        var book = new LedgerBook();
        List<BookOutcome> met = [];
        foreach (var booking in Evening().Concat(Falls().Select(f => f.Booking)))
        {
            var transfer = ToTransfer(booking);
            var expected = book.Book(transfer, 300, -500);
            met.Add(expected);

            Assert.Equal((booking.Key, expected), (booking.Key, await ledger.BookAsync(transfer, 300, -500, By, CancellationToken.None)));
            Assert.Equal(book.Holdings(), await ledger.HoldingsAsync(CancellationToken.None));
            Assert.Equal(book.Things(), await ledger.ThingsAsync(CancellationToken.None));

            // A place is kept for what lies on the ground, and for nothing that has been picked up.
            Assert.Equal(
                book.Things().Where(t => t.Owner == LedgerAccount.Ground).Select(t => t.Asset).Order(StringComparer.Ordinal),
                (await database.TextsAsync("SELECT asset FROM ledger_places")).Order(StringComparer.Ordinal));
            foreach (var asset in new[] { LedgerAssets.Cells, LedgerAssets.Ore, LedgerAssets.Crate(100_011), LedgerAssets.Crate(Backpacks.IdOf(2, 1)), LedgerAssets.Paper(FoundryOrder.Id) })
            {
                Assert.Equal(book.Sum(asset), await ledger.SumAsync(asset, CancellationToken.None));
            }
        }

        // The evening has met them all, and the silo's ore was told of while there was any.
        Assert.Superset(new HashSet<BookOutcome> { BookOutcome.Booked, BookOutcome.Duplicate, BookOutcome.Lacking, BookOutcome.Changed }, met.ToHashSet());
        Assert.Equal(Falls().Select(f => f.Outcome), met.TakeLast(Falls().Count));
        Assert.Contains(new LedgerHolding(TheSilo, LedgerAssets.Ore, 50), book.Holdings());
        Assert.Contains(book.Things(), t => t is { Owner: LedgerAccount.Ground, XCm: 300, ZCm: -500 });
    }

    // The box and what is thrown away, side by side with the book in memory: a cassette with 7 250 Wh, a pack with none, and ore.
    [PostgresFact]
    public async Task WhatIsThrownAwayIsListedAsGone()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        var book = new LedgerBook();
        (BookRequest Booking, BookOutcome Outcome)[] evening =
        [
            (ThingBookings.FillSilo(), BookOutcome.Booked),
            (OldBookings.TakeOre(1, 500), BookOutcome.Booked),
            .. Enumerable.Range(16, 3).Select(id => (ThingBookings.Place(id, 0, 0) with { To = LedgerAccount.Player(1) }, BookOutcome.Booked)),
            (ThingBookings.Charge(17, 10_000), BookOutcome.Booked),
            (ThingBookings.Burn(17, 2_750, 1, 10, 5), BookOutcome.Booked),
            (BoxBookings.In(1, 16, By, 10), BookOutcome.Booked),
            (BoxBookings.In(1, 17, By, 11), BookOutcome.Booked),
            (BoxBookings.Out(2, 17, By, 12), BookOutcome.Booked),
            (BoxBookings.Out(1, 17, By, 12), BookOutcome.Lacking),
            (BoxBookings.OreIn(1, 50, 499, By, 13), BookOutcome.Changed),
            (BoxBookings.OreIn(1, 50, 500, By, 14), BookOutcome.Booked),
            (BoxBookings.ThrowAway(2, 17, 7_249, By, 15), BookOutcome.Changed),
            (BoxBookings.ThrowAway(1, 17, 7_250, By, 16), BookOutcome.Lacking),
            (BoxBookings.ThrowAway(2, 17, 7_250, By, 17), BookOutcome.Booked),
            (BoxBookings.ThrowAway(2, 17, 7_250, By, 17), BookOutcome.Duplicate),
            (BoxBookings.ThrowAway(1, 18, 0, By, 18), BookOutcome.Booked),
            (BoxBookings.ThrowOreAway(1, 50, By, 19), BookOutcome.Booked),
        ];
        foreach (var (booking, outcome) in evening)
        {
            var transfer = ToTransfer(booking);
            Assert.Equal((booking.Key, outcome), (booking.Key, book.Book(transfer)));
            Assert.Equal((booking.Key, outcome), (booking.Key, await ledger.BookAsync(transfer, 0, 0, By, CancellationToken.None)));
            Assert.Equal(book.Things(), await ledger.ThingsAsync(CancellationToken.None));
            Assert.Equal(book.Holdings(), await ledger.HoldingsAsync(CancellationToken.None));
            foreach (var asset in new[] { LedgerAssets.Cells, LedgerAssets.Ore, LedgerAssets.Crate(17) })
            {
                Assert.Equal(book.Sum(asset), await ledger.SumAsync(asset, CancellationToken.None));
            }
        }

        // Another sink's is not told of.
        await BookedAsync(ledger, ThingBookings.PickUp(16, 1, 20) with { From = TheSilo, To = ThingBookings.Lost });
        Assert.Equal(
            [new ThingHolding(LedgerAssets.Crate(17), BoxBookings.ThrownAway, 0, 0), new ThingHolding(LedgerAssets.Crate(18), BoxBookings.ThrownAway, 0, 0)],
            await ledger.ThingsAsync(CancellationToken.None));
        Assert.Equal(new LedgerSum(0, 10_000, 10_000, 3), await ledger.SumAsync(CancellationToken.None));
    }

    // Ore one way and cells the other: when the buyer cannot pay, the ore stays, and the key may be used when she can.
    [PostgresFact]
    public async Task WhenOneLegFailsNoLegIsBookedAndTheKeyIsFree()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        await BookedAsync(ledger, ThingBookings.FillSilo(), OldBookings.TakeOre(1, 500));
        var sale = ToTransfer(OutpostBookings.Sell(1, 100, 6_000, 0, By, 40));
        var before = await ledger.HoldingsAsync(CancellationToken.None);

        Assert.Equal(BookOutcome.Lacking, await ledger.BookAsync(sale, CancellationToken.None));

        Assert.Equal(before, await ledger.HoldingsAsync(CancellationToken.None));
        Assert.Empty(await database.TextsAsync($"SELECT transfer_key FROM ledger_entries WHERE transfer_key = '{sale.Key}' UNION ALL SELECT transfer_key FROM ledger_legs"));
        await BookedAsync(ledger, OutpostBookings.BuyersTreasury());
        Assert.Equal(BookOutcome.Booked, await ledger.BookAsync(sale, CancellationToken.None));
        Assert.Equal(BookOutcome.Duplicate, await ledger.BookAsync(sale, CancellationToken.None));
        Assert.Equal(4, (await database.TextsAsync($"SELECT account FROM ledger_entries WHERE transfer_key = '{sale.Key}'")).Count);
    }

    [PostgresFact]
    public async Task TheSameBookingSentByManyAtOnceIsBookedOnce()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        await BookedAsync(ledger, ThingBookings.FillSilo());
        var take = ToTransfer(OldBookings.TakeOre(1, 100));

        var outcomes = await AtOnceAsync(Enumerable.Repeat(take, 16), ledger);

        Assert.Equal((1, 15), (outcomes.Count(o => o == BookOutcome.Booked), outcomes.Count(o => o == BookOutcome.Duplicate)));
        Assert.Contains(new LedgerHolding(LedgerAccount.Player(1), LedgerAssets.Ore, 100), await ledger.HoldingsAsync(CancellationToken.None));
    }

    // Ten take 200 each of 1000 at the same moment: five get it, and never six.
    [PostgresFact]
    public async Task NoMoreIsTakenAtOnceThanThereIs()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        await BookedAsync(ledger, ThingBookings.FillSilo());

        var outcomes = await AtOnceAsync(Enumerable.Range(1, 10).Select(p => ToTransfer(OldBookings.TakeOre(p, 200))), ledger);

        Assert.Equal((5, 5), (outcomes.Count(o => o == BookOutcome.Booked), outcomes.Count(o => o == BookOutcome.Lacking)));
        var held = await ledger.HoldingsAsync(CancellationToken.None);
        Assert.Equal((5, 1_000L), (held.Count, held.Sum(h => h.Amount)));
        Assert.True((await ledger.SumAsync(LedgerAssets.Ore, CancellationToken.None)).Holds);
    }

    // Ten stand at the open silo and fetch at the same moment, each as much of the 25 as it has room for: one gets it.
    [PostgresFact]
    public async Task OfManyThatFetchTheRestAtOnceOneGetsIt()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        await BookedAsync(ledger, ThingBookings.FillSilo(), OldBookings.TakeOre(1, 475), OldBookings.TakeOre(2, 500));

        var outcomes = await AtOnceAsync(Enumerable.Range(1, 10).Select(p => ToTransfer(ThingBookings.FetchOre(p, 10, 25, By, 20))), ledger);

        Assert.Equal((1, 9), (outcomes.Count(o => o == BookOutcome.Booked), outcomes.Count(o => o == BookOutcome.Changed)));
        Assert.Contains(new LedgerHolding(LedgerAccount.Thing(1_000_000), LedgerAssets.Ore, 15), await ledger.HoldingsAsync(CancellationToken.None));
        Assert.True((await ledger.SumAsync(LedgerAssets.Ore, CancellationToken.None)).Holds);
    }

    // Two sales at one price, reckoned on the same store: one is booked, and the other hears that it has changed.
    [PostgresFact]
    public async Task OfTwoSalesReckonedOnTheSameStoreOnlyOneIsBooked()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        await BookedAsync(ledger, ThingBookings.FillSilo(), OutpostBookings.BuyersTreasury(), OldBookings.TakeOre(1, 500), OldBookings.TakeOre(2, 500));

        var outcomes = await AtOnceAsync([ToTransfer(OutpostBookings.Sell(1, 100, 6_000, 0, By, 40)), ToTransfer(OutpostBookings.Sell(2, 100, 6_000, 0, By, 40))], ledger);

        Assert.Equal([BookOutcome.Booked, BookOutcome.Changed], outcomes.Order());
    }

    // Sixteen stand at one backpack and press at the same moment, each for all of it: one gets it, and nothing is made or lost.
    [PostgresFact]
    public async Task OfManyThatEmptyABackpackAtOnceOneGetsIt()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        var backpack = Backpacks.IdOf(1, 1);
        await BookedAsync(
            ledger,
            [ThingBookings.FillSilo(), OldBookings.TakeOre(1, 500), BackpackBookings.First(1), .. OutpostBookings.StockLocker(1), OutpostBookings.TakeFromLocker(100_012, 1, 5), BackpackBookings.Leave(backpack, true, (1, 2), 500, [100_012], By, 10)]);

        var outcomes = await AtOnceAsync(Enumerable.Range(1, 16).Select(p => ToTransfer(BackpackBookings.Take(backpack, 500, [100_012], p, 500, [100_012], By, 20))), ledger);

        Assert.Equal((1, 15), (outcomes.Count(o => o == BookOutcome.Booked), outcomes.Count(o => o == BookOutcome.Changed)));
        var things = await ledger.ThingsAsync(CancellationToken.None);
        Assert.Contains(things, t => t.Asset == LedgerAssets.Crate(backpack) && t.Owner == LedgerAccount.Player(1));
        Assert.Contains(things, t => t.Asset == LedgerAssets.Crate(100_012) && t.Owner.StartsWith("player:", StringComparison.Ordinal));
        Assert.Contains(await ledger.HoldingsAsync(CancellationToken.None), h => h.Asset == LedgerAssets.Ore && h.Amount == 500 && h.Account.StartsWith("player:", StringComparison.Ordinal));
        Assert.Empty(await database.TextsAsync("SELECT asset FROM ledger_places"));
    }

    // The ledger does not answer, and the fall is sent again and again, by the server that saw it and by the one that took over.
    [PostgresFact]
    public async Task AFallSentManyTimesAtOnceIsBookedOnce()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        var backpack = Backpacks.IdOf(1, 1);
        await BookedAsync(ledger, ThingBookings.FillSilo(), OldBookings.TakeOre(1, 500), BackpackBookings.First(1));
        var fall = ToTransfer(BackpackBookings.Leave(backpack, true, (1, 2), 500, [], By, 10));
        var after = ToTransfer(BackpackBookings.Leave(backpack, true, (1, 2), 500, [], new BookedBy(2, 11), 40));

        var outcomes = await AtOnceAsync(Enumerable.Range(0, 16).Select(i => i % 2 == 0 ? fall : after), ledger);

        Assert.Single(outcomes, BookOutcome.Booked);
        Assert.Equal([new LedgerHolding(LedgerAccount.Thing(backpack), LedgerAssets.Ore, 500)], (await ledger.HoldingsAsync(CancellationToken.None)).Where(h => h.Asset == LedgerAssets.Ore && h.Account != TheSilo));
    }

    // One gives to the other while the other gives to the one: the rows are locked in one order, so none waits for ever.
    [PostgresFact]
    public async Task BookingsThatCrossDoNotLockEachOther()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        Transfer Cells(string key, int from, int to) => new(key, LedgerAccount.Player(from), LedgerAccount.Player(to), 1, "crosses");
        foreach (var player in new[] { 1, 2 })
        {
            Assert.Equal(BookOutcome.Booked, await ledger.BookAsync(new Transfer($"gift-{player}", "source:world-capital", LedgerAccount.Player(player), 1_000, "to begin with"), CancellationToken.None));
        }

        var outcomes = await AtOnceAsync(Enumerable.Range(0, 60).Select(i => i % 2 == 0 ? Cells($"cross-{i}", 1, 2) : Cells($"cross-{i}", 2, 1)), ledger);

        Assert.All(outcomes, o => Assert.Equal(BookOutcome.Booked, o));
        Assert.Equal([1_000L, 1_000L], (await ledger.HoldingsAsync(CancellationToken.None)).Select(h => h.Amount));
    }

    // The same for accounts that have no row yet: many meet new ones at the same moment, half of them from the other end.
    [PostgresFact]
    public async Task NewAccountsMetFromBothEndsDoNotLockEachOther()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        static Transfer Chain(int group, bool back)
        {
            string[] accounts = [.. Enumerable.Range((group * 10) + 1, 5).Select(LedgerAccount.Player)];
            accounts = back ? [.. accounts.Reverse()] : accounts;
            return new Transfer($"chain-{group}-{(back ? "back" : "there")}", accounts[0], accounts[1], 1, "none has any")
            {
                And = [.. Enumerable.Range(1, 3).Select(i => new TransferLeg(accounts[i], accounts[i + 1], 1, LedgerAssets.Cells))],
            };
        }

        var outcomes = await AtOnceAsync(Enumerable.Range(0, 400).Select(i => Chain(i / 2, i % 2 == 1)), ledger);

        Assert.All(outcomes, o => Assert.Equal(BookOutcome.Lacking, o));
    }

    // A thing is made once, under whatever key. So is the ore of the world here, where the book in memory would make more: the
    // silo is filled once, and nothing else makes ore.
    [PostgresFact]
    public async Task AThingIsMadeOnceAndTheWorldIsFilledOnce()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        await BookedAsync(ledger, ThingBookings.Place(7, 1, 2), ThingBookings.FillSilo());

        Assert.Equal(BookOutcome.Duplicate, await ledger.BookAsync(ToTransfer(ThingBookings.Place(7, 1, 2)) with { Key = "again" }, CancellationToken.None));
        Assert.Equal(BookOutcome.Duplicate, await ledger.BookAsync(ToTransfer(ThingBookings.FillSilo()) with { Key = "again" }, CancellationToken.None));
        Assert.Equal(Silo.Ore, (await ledger.SumAsync(LedgerAssets.Ore, CancellationToken.None)).Exists);
    }

    [PostgresFact]
    public async Task ARefusalIsWrittenDownWithWhoSentIt()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var ledger = await database.LedgerAsync();
        await ledger.BookAsync(ToTransfer(OldBookings.TakeOre(1, 100)), 0, 0, By, CancellationToken.None);
        await ledger.BookAsync(new Transfer(new string('k', 200), "player:1", "player:2", 1, "too long a key"), CancellationToken.None);
        await ledger.RefuseAsync(ToTransfer(ThingBookings.FillSilo()), BookOutcome.Fenced, new BookedBy(2, 7), CancellationToken.None);

        Assert.Equal(
            [$"{OldBookings.TakeOre(1, 100).Key} 4 ore 1 10", $"{new string('k', 96)} 2 cells 0 0", "fill-silo-ore 5 ore 2 7"],
            await database.TextsAsync("SELECT key || ' ' || outcome || ' ' || asset || ' ' || server || ' ' || fence FROM ledger_rejected ORDER BY id"));
        Assert.Empty(await ledger.HoldingsAsync(CancellationToken.None));
    }

    [PostgresFact]
    public async Task AServiceThatStartsAgainFindsEveryBooking()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var first = await database.LedgerAsync();
        Assert.Equal(0, first.KeptAtStart);
        await BookedAsync(first, ThingBookings.FillSilo(), OldBookings.TakeOre(1, 500), ThingBookings.Place(7, 11, -12));

        var second = await database.LedgerAsync();

        Assert.Equal(3, second.KeptAtStart);
        Assert.Equal(await first.HoldingsAsync(CancellationToken.None), await second.HoldingsAsync(CancellationToken.None));
        Assert.Equal([new ThingHolding(LedgerAssets.Crate(7), LedgerAccount.Ground, 0, 0, 0)], await second.ThingsAsync(CancellationToken.None));
        Assert.Equal(BookOutcome.Duplicate, await second.BookAsync(ToTransfer(OldBookings.TakeOre(1, 500)), CancellationToken.None));
    }

    private static async Task BookedAsync(PostgresLedgerStore ledger, params BookRequest[] bookings)
    {
        foreach (var booking in bookings)
        {
            Assert.Equal((booking.Key, BookOutcome.Booked), (booking.Key, await ledger.BookAsync(ToTransfer(booking), CancellationToken.None)));
        }
    }

    // All started before any is waited for. Sixteen are booked at once, each on a connection of its own, and the others follow.
    private static async Task<BookOutcome[]> AtOnceAsync(IEnumerable<Transfer> transfers, PostgresLedgerStore ledger)
    {
        var begin = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var all = transfers.Select(async t =>
        {
            await begin.Task;
            return await ledger.BookAsync(t, CancellationToken.None);
        }).ToList();
        begin.SetResult();
        return await Task.WhenAll(all);
    }
}
