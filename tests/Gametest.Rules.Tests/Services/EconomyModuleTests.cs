using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Services.Economy;

namespace Gametest.Rules.Tests.Services;

public class EconomyModuleTests
{
    private static BookRequest Grant(string key, long amount = 10) => new(key, "source:trial-grant", "player:1", amount, "grant");

    private static async Task<BookReply> BookAsync(EconomyModule module, BookRequest request) =>
        Codec.DecodeInternal<BookReply>((await module.AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(request), CancellationToken.None))!);

    [Fact]
    public async Task ABookRequestAnswersTheOutcomeUnderItsKey()
    {
        var module = new EconomyModule(new MemoryLedgerStore());

        Assert.Equal(new BookReply("a", (byte)BookOutcome.Booked), await BookAsync(module, Grant("a")));
        Assert.Equal(new BookReply("a", (byte)BookOutcome.Duplicate), await BookAsync(module, Grant("a")));
        Assert.Equal(new BookReply("b", (byte)BookOutcome.UnknownAccount), await BookAsync(module, new BookRequest("b", "source:free-money", "player:1", 1, "")));
        Assert.Equal(new BookReply("c", (byte)BookOutcome.Lacking), await BookAsync(module, new BookRequest("c", "player:1", "sink:trial-upkeep", 11, "")));
    }

    [Fact]
    public async Task AGarbagePayloadAnswersNothing()
    {
        var module = new EconomyModule(new MemoryLedgerStore());

        Assert.Null(await module.AnswerLedgerAsync(Subjects.EconomyBook, [1, 2, 3], CancellationToken.None));
        Assert.Null(await module.AnswerLedgerAsync(Subjects.EconomySum, [1, 2, 3], CancellationToken.None));
        Assert.Null(await module.AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(new BookRequest("", "a", "b", 1, "")), CancellationToken.None));
        Assert.Null(await module.AnswerLedgerAsync("service.economy.other", Codec.EncodeInternal(Grant("a")), CancellationToken.None));
    }

    [Fact]
    public async Task ALedgerSumRequestAnswersTheSum()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        await BookAsync(module, Grant("a"));
        await BookAsync(module, new BookRequest("b", "player:1", "sink:trial-upkeep", 4, ""));

        var reply = Codec.DecodeInternal<LedgerSumReply>((await module.AnswerLedgerAsync(Subjects.EconomySum, Codec.EncodeInternal(new LedgerSumRequest()), CancellationToken.None))!);

        Assert.Equal(new LedgerSumReply(6, 10, 4, 2), reply);
    }

    [Fact]
    public async Task TheMemoryStoreBooksOnceWhenTheSameKeyArrivesTogether()
    {
        var store = new MemoryLedgerStore();

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            Task.Run(() => store.BookAsync(new Transfer("k", "source:trial-grant", "player:1", 5, ""), CancellationToken.None))));

        Assert.Single(outcomes, o => o == BookOutcome.Booked);
        Assert.Equal(19, outcomes.Count(o => o == BookOutcome.Duplicate));
        Assert.True((await store.SumAsync(CancellationToken.None)).Holds);
    }

    private static BookRequest Thing(string key, string from, string to, int xCm = 0, int zCm = 0) => new(key, from, to, 1, "thing", "crate-1", xCm, zCm);

    private static async Task<ThingsReply> ThingsAsync(EconomyModule module) =>
        Codec.DecodeInternal<ThingsReply>((await module.AnswerLedgerAsync(Subjects.EconomyThings, Codec.EncodeInternal(new ThingsRequest()), CancellationToken.None))!);

    [Fact]
    public void TheThingsSubjectIsTheEconomys() => Assert.Equal("service.economy.things", Subjects.EconomyThings);

    [Fact]
    public async Task AThingsRequestAnswersWhoHoldsEachThingAndWhereItLies()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        Assert.Empty((await ThingsAsync(module)).Things);

        Assert.Equal(new BookReply("place-crate-1", (byte)BookOutcome.Booked), await BookAsync(module, Thing("place-crate-1", "source:world-placed", "ground", 250, -75)));
        Assert.Equal(new BookReply("place-crate-2", (byte)BookOutcome.Booked), await BookAsync(module, Thing("place-crate-2", "source:world-placed", "ground", 9, 9) with { Asset = "crate-2" }));
        Assert.Equal(new BookReply("pick-2-4-1", (byte)BookOutcome.Booked), await BookAsync(module, Thing("pick-2-4-1", "ground", "player:4") with { Asset = "crate-2" }));

        Assert.Equal([new ThingOwner("crate-1", "ground", 250, -75, 0), new ThingOwner("crate-2", "player:4", 0, 0, 0)], (await ThingsAsync(module)).Things);
    }

    [Fact]
    public async Task ASecondPlayerTakingTheSameCrateLacksAndTheFirstKeepsIt()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        await BookAsync(module, Thing("place-crate-1", "source:world-placed", "ground", 1, 2));

        Assert.Equal(new BookReply("pick-1-1-9", (byte)BookOutcome.Booked), await BookAsync(module, Thing("pick-1-1-9", "ground", "player:1")));
        Assert.Equal(new BookReply("pick-1-2-9", (byte)BookOutcome.Lacking), await BookAsync(module, Thing("pick-1-2-9", "ground", "player:2")));

        Assert.Equal([new ThingOwner("crate-1", "player:1", 0, 0, 0)], (await ThingsAsync(module)).Things);
    }

    [Fact]
    public async Task ThingsLeaveTheCellsSumAlone()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        await BookAsync(module, Grant("a"));
        await BookAsync(module, Thing("place-crate-1", "source:world-placed", "ground"));
        await BookAsync(module, Thing("pick-1-1-9", "ground", "player:1"));

        var reply = Codec.DecodeInternal<LedgerSumReply>((await module.AnswerLedgerAsync(Subjects.EconomySum, Codec.EncodeInternal(new LedgerSumRequest()), CancellationToken.None))!);

        Assert.Equal(new LedgerSumReply(10, 10, 0, 1), reply);
    }

    [Fact]
    public async Task AGarbageThingsRequestAnswersNothing() =>
        Assert.Null(await new EconomyModule(new MemoryLedgerStore()).AnswerLedgerAsync(Subjects.EconomyThings, [1, 2, 3], CancellationToken.None));

    [Fact]
    public async Task TheMemoryStoreKeepsThePlaceAndTheSumPerAsset()
    {
        var store = new MemoryLedgerStore();

        Assert.Equal(BookOutcome.Booked, await store.BookAsync(new Transfer("place-crate-1", "source:world-placed", "ground", 1, "", "crate-1"), 30, 40, CancellationToken.None));
        Assert.Equal([new ThingHolding("crate-1", "ground", 30, 40)], await store.ThingsAsync(CancellationToken.None));
        Assert.Equal(BookOutcome.Booked, await store.BookAsync(new Transfer("pick", "ground", "player:1", 1, "", "crate-1"), CancellationToken.None));
        Assert.Equal(BookOutcome.Booked, await store.BookAsync(new Transfer("drop", "player:1", "ground", 1, "", "crate-1"), -5, 6, CancellationToken.None));

        Assert.Equal([new ThingHolding("crate-1", "ground", -5, 6)], await store.ThingsAsync(CancellationToken.None));
        Assert.Equal(new LedgerSum(1, 1, 0, 3), await store.SumAsync("crate-1", CancellationToken.None));
        Assert.Equal(new LedgerSum(0, 0, 0, 0), await store.SumAsync(CancellationToken.None));
    }

    [Fact]
    public async Task TheThingsAnswerCarriesTheChargeLeftAfterABurn()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        await BookAsync(module, Thing("place-crate-18", "source:world-placed", "ground", 1, 2) with { Asset = "crate-18" });
        await BookAsync(module, ThingBookings.Charge(18, 20));
        await BookAsync(module, ThingBookings.Burn(18, 5, 1, 1, 10));

        Assert.Equal([new ThingOwner("crate-18", "ground", 1, 2, 15)], (await ThingsAsync(module)).Things);
    }

    [Fact]
    public void AThingOwnerWithoutKeyFourDecodesWithNoCharge()
    {
        var old = MessagePack.MessagePackSerializer.Serialize(new object[] { "crate-1", "ground", 1, 2 });

        var owner = MessagePack.MessagePackSerializer.Deserialize<ThingOwner>(old);

        Assert.Null(owner.ChargeWh);
    }
    private static PartitionMap MapOf(ServerFence fence) => new(1, [], 1, [fence]);

    private static EconomyModule Fenced(ServerFence fence, TextWriter? log = null)
    {
        var module = new EconomyModule(new MemoryLedgerStore(), log);
        module.Fences.Take(MapOf(fence));
        return module;
    }

    [Fact]
    public async Task ABookingFromAReplacedInstanceIsFenced()
    {
        var store = new MemoryLedgerStore();
        var module = new EconomyModule(store);
        module.Fences.Take(MapOf(new ServerFence(1, 5, 5, true)));

        Assert.Equal(new BookReply("a", (byte)BookOutcome.Fenced), await BookAsync(module, Grant("a") with { Server = 1, Fence = 5 }));
        Assert.Equal(0, (await store.SumAsync(CancellationToken.None)).Transfers);
    }

    [Fact]
    public async Task ABookingFromTheRunningInstanceIsBooked()
    {
        var module = Fenced(new ServerFence(1, 5, 9, false));

        Assert.Equal(new BookReply("a", (byte)BookOutcome.Booked), await BookAsync(module, Grant("a") with { Server = 1, Fence = 5 }));
    }

    [Fact]
    public async Task ABookingFromNoServerIsNotFenced()
    {
        var module = Fenced(new ServerFence(1, 5, 5, true));

        Assert.Equal(new BookReply("a", (byte)BookOutcome.Booked), await BookAsync(module, Grant("a")));
    }

    [Fact]
    public async Task AFencedBookingIsLoggedOncePerServerAndNumber()
    {
        using var log = new StringWriter();
        var module = Fenced(new ServerFence(1, 12, 12, true), log);

        await BookAsync(module, Grant("a") with { Server = 1, Fence = 5 });
        await BookAsync(module, Grant("b") with { Server = 1, Fence = 5 });
        await BookAsync(module, Grant("c") with { Server = 1, Fence = 6 });

        Assert.Equal(
            ["ledger: refused a booking of cell server 1: fencing number 5 is old", "ledger: refused a booking of cell server 1: fencing number 6 is old"],
            log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task AFencedBookingIsNotBookedEvenWithAFreshKey()
    {
        var module = Fenced(new ServerFence(1, 5, 5, true));
        Assert.Equal(new BookReply("a", (byte)BookOutcome.Fenced), await BookAsync(module, Grant("a") with { Server = 1, Fence = 5 }));

        module.Fences.Take(MapOf(new ServerFence(1, 12, 12, false)));

        Assert.Equal(new BookReply("a", (byte)BookOutcome.Booked), await BookAsync(module, Grant("a") with { Server = 1, Fence = 12 }));
    }

    [Fact]
    public async Task ASaleIsBookedWithBothItsLegsAndTheHoldingsAreToldWhenAskedFor()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        await BookAsync(module, new BookRequest("fill", "source:world-ore", "player:1", 100, "x", "ore"));
        await BookAsync(module, Gametest.Rules.Ledger.OutpostBookings.BuyersTreasury());
        var sale = Gametest.Rules.Ledger.OutpostBookings.Sell(1, 100, 6_000, 0, new BookedBy(1, 7), 90);

        Assert.Equal(new BookReply("sell-1-1-7-90", (byte)BookOutcome.Booked), await BookAsync(module, sale));

        Assert.Null((await ThingsAsync(module)).Holdings);
        var told = Codec.DecodeInternal<ThingsReply>((await module.AnswerLedgerAsync(Subjects.EconomyThings, Codec.EncodeInternal(new ThingsRequest(true)), CancellationToken.None))!);
        Assert.Equal([new HoldingNow("actor:buyer", "cells", 14_000), new HoldingNow("actor:buyer", "ore", 100), new HoldingNow("player:1", "cells", 6_000)], told.Holdings!);
    }

    [Fact]
    public async Task ASaleReckonedOnAnOldStoreIsNotBooked()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        await BookAsync(module, new BookRequest("fill", "source:world-ore", "player:1", 100, "x", "ore"));
        await BookAsync(module, Gametest.Rules.Ledger.OutpostBookings.BuyersTreasury());

        var old = Gametest.Rules.Ledger.OutpostBookings.Sell(1, 100, 6_000, 100, new BookedBy(1, 7), 90);

        Assert.Equal(new BookReply("sell-1-1-7-90", (byte)BookOutcome.Changed), await BookAsync(module, old));
    }
}
