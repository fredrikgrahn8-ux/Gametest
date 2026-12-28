using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

namespace Gametest.Services.Tests;

/// <summary>What the host alone decides of a thing that leaves a bag: who may put it on the ground, and which way a press to throw it away goes.</summary>
public class CellHostHandToHandTests
{
    private static readonly State Near = OneCellServer.AtLocker with { ZCm = OneCellServer.AtLocker.ZCm + 100 };

    // No key puts down any more; whoever still sends it is told that it does nothing. To give goes on everywhere, until the trade is there.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyABotsWorldPutsDown(bool isBots)
    {
        var ledger = new MemoryLedgerStore();
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await using var server = new OneCellServer(new MemorySaveStore(), ledger, handToHand: isBots);
        server.Join(OneCellServer.AtLocker);
        server.Join(Near, 2);
        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => b.Carried.Length == 2) && server.Told<BackpackNow>(2).Count > 0);

        server.Send(new PutDown(tool));
        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => isBots ? b.Carried.Length == 1 : b.Refusal != 0));
        server.Send(new GiveThing(suit, 2));
        await server.UntilAsync(() => server.Told<BackpackNow>(2).Any(b => b.Carried.Any(t => t.Id == suit)));

        var owners = (await ledger.ThingsAsync(CancellationToken.None)).ToDictionary(t => t.Asset, t => t.Owner);
        Assert.Equal((isBots ? LedgerAccount.Ground : LedgerAccount.Player(1), LedgerAccount.Player(2)), (owners[LedgerAssets.Crate(tool)], owners[LedgerAssets.Crate(suit)]));
        Assert.Equal(isBots ? 1 : 0, server.All<BookRequest>(Subjects.EconomyBook).Select(b => b.Key).Count(k => k.StartsWith("drop-", StringComparison.Ordinal)));
        Assert.Equal(isBots ? [] : [(byte)ThingRefusal.NotFree], server.Told<BackpackNow>().Select(b => b.Refusal).Where(r => r != 0).Distinct());
    }

    // A thing goes one way and ore the other, and both are booked. In a player's world, and in the town as anywhere.
    [Fact]
    public async Task AThrowIsBookedAndToldAndLogged()
    {
        var ledger = new MemoryLedgerStore();
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await using var server = new OneCellServer(new MemorySaveStore(), ledger);
        server.Join(OneCellServer.AtLocker);
        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => b.Carried.Length == 2));

        server.Send(new ThrowAway(tool));
        await server.UntilAsync(() => server.Told<BackpackNow>()[^1].Carried is [{ } left] && left.Id == suit);
        server.Send(new ThrowAway(tool));
        await server.UntilAsync(() => server.Told<BackpackNow>()[^1].Refusal == (byte)ThingRefusal.NotYours);
        server.Send(new ThrowAway(0, 50));
        await server.UntilAsync(() => server.Told<Emptied>().Count > 0);
        Assert.Equal(new Emptied((byte)EmptiedWhat.NotHere), Assert.Single(server.Told<Emptied>()));

        var start = OutpostBookings.StartOre(1, 60);
        Assert.Equal(BookOutcome.Booked, await ledger.BookAsync(new(start.Key, start.From, start.To, start.Amount, start.Reason, start.Asset), CancellationToken.None));
        await server.TellThingsUntilAsync(() => server.Told<BackpackNow>()[^1].Ore == 60);
        server.Send(new ThrowAway(0, 50));
        await server.UntilAsync(() => server.Told<BackpackNow>()[^1].Ore == 10);

        Assert.Single(server.Told<Emptied>());
        Assert.Contains("ore: player 1 threw 50 ore away for good", server.Log);
        Assert.Contains(await ledger.ThingsAsync(CancellationToken.None), t => t.Asset == LedgerAssets.Crate(tool) && t.Owner == BoxBookings.ThrownAway);
        Assert.Contains(await ledger.HoldingsAsync(CancellationToken.None), h => h is { Asset: LedgerAssets.Ore, Amount: 10 } && h.Account == LedgerAccount.Player(1));
    }
}
