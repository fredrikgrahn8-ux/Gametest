using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Ledger;

/// <summary>The bookings of the outpost: what lies there at the world's start, and what changes hands.</summary>
public static class OutpostBookings
{
    /// <summary>The source of an actor's booked starting capital at the world's start (concept 8.5).</summary>
    public const string WorldCapital = "source:world-capital";

    /// <summary>The buyer's treasury, once: every cell server sends it, the first is booked, the rest are Duplicate.</summary>
    /// <returns>The booking <c>capital-buyer</c>.</returns>
    public static BookRequest BuyersTreasury() =>
        new("capital-buyer", WorldCapital, LedgerAccount.Actor(Buyer.Name), Buyer.TreasuryWh, "starting capital", LedgerAssets.Cells);

    /// <summary>The source of what a new player starts with, things and charge: a source with no end until there are accounts (concept 16.12).</summary>
    public const string StartingKit = "source:starting-kit";

    /// <summary>The source of an order's paper, written once.</summary>
    public const string WorldWritten = "source:world-written";

    /// <summary>The sink a filled order's paper goes to.</summary>
    public const string Filled = "sink:filled";

    /// <summary>
    /// The foundry's order hung up, once: its paper to the board, and with it the pay the foundry sets aside for all of it.
    /// </summary>
    /// <returns>The bookings <c>pay-order-1</c> and <c>hang-order-1</c>, in that order.</returns>
    public static IReadOnlyList<BookRequest> HangUpOrder() =>
    [
        new(Key($"pay-order-{FoundryOrder.Id}"), WorldCapital, LedgerAccount.Order(FoundryOrder.Id), FoundryOrder.PayWh, "set aside by the foundry", LedgerAssets.Cells),
        new(Key($"hang-order-{FoundryOrder.Id}"), WorldWritten, LedgerAccount.Order(FoundryOrder.Id), 1, "hung up on the board", LedgerAssets.Paper(FoundryOrder.Id)),
    ];

    /// <summary>Every booking of the world's start at the outpost, in order.</summary>
    /// <returns>The bookings.</returns>
    public static IReadOnlyList<BookRequest> AtStart() =>
    [
        BuyersTreasury(),
        .. HangUpOrder(),
        .. Bank.Casings.Select(c => new BookRequest(Key($"casing-{c.Id}"), ThingBookings.WorldPlaced, LedgerAccount.Vault, 1, "lies in the vault", LedgerAssets.Crate(c.Id))),
    ];

    /// <summary>A player hands a sealed cell in: its casing to the vault and its charge to the player's account, both or neither.</summary>
    /// <param name="thing">The cell.</param>
    /// <param name="wh">Its charge in Wh, 1 or more.</param>
    /// <param name="player">The player.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>deposit-&lt;thing&gt;-&lt;player&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Deposit(int thing, int wh, int player, uint turn) =>
        new(Key($"deposit-{thing}-{player}-{turn}"), LedgerAccount.Player(player), LedgerAccount.Vault, 1, "handed in at the bank", LedgerAssets.Crate(thing))
        {
            And = [new BookLeg(LedgerAccount.Thing(thing), LedgerAccount.Player(player), wh, LedgerAssets.Cells)],
        };

    /// <summary>A player takes a cell out: a casing from the vault, sealed with charge from the player's account, both or neither.</summary>
    /// <param name="thing">The casing.</param>
    /// <param name="wh">What it holds when full, in Wh, 1 or more.</param>
    /// <param name="player">The player.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>withdraw-&lt;thing&gt;-&lt;player&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Withdraw(int thing, int wh, int player, uint turn) =>
        new(Key($"withdraw-{thing}-{player}-{turn}"), LedgerAccount.Vault, LedgerAccount.Player(player), 1, "handed out at the bank", LedgerAssets.Crate(thing))
        {
            And = [new BookLeg(LedgerAccount.Player(player), LedgerAccount.Thing(thing), wh, LedgerAssets.Cells)],
        };

    /// <summary>A player takes the order: its paper from the board to the player, so that only one can.</summary>
    /// <param name="player">The taker, 1 or more.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn of the press.</param>
    /// <returns>The booking <c>take-order-1-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest TakeOrder(int player, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        return new(Key($"take-order-{FoundryOrder.Id}-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Order(FoundryOrder.Id), LedgerAccount.Player(player), 1, "taken", LedgerAssets.Paper(FoundryOrder.Id));
    }

    /// <summary>The order hung up again after a taker who is gone: its paper from the player back to the board.</summary>
    /// <param name="player">The taker, 1 or more.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>return-order-1-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest HangUpAgain(int player, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        return new(Key($"return-order-{FoundryOrder.Id}-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Player(player), LedgerAccount.Order(FoundryOrder.Id), 1, "its taker is gone", LedgerAssets.Paper(FoundryOrder.Id));
    }

    /// <summary>
    /// Ore is delivered on the order: to the foundry from the one who carries it, whoever that is, and its pay out of what
    /// was set aside to the order's taker; with the last of it the taker's paper is done with; all of it or none. There is pay for the ore wanted and for no more, so nothing is paid twice.
    /// It is booked only while the pay set aside is what the cell server reckoned on, so that the last delivery, and no
    /// other, takes the paper, and only while the taker has the paper, so that no one is paid for an order it has not.
    /// </summary>
    /// <param name="player">Who delivers, 1 or more.</param>
    /// <param name="ore">The ore, 1 or more.</param>
    /// <param name="payLeftWh">The pay set aside before it, in Wh, as the cell server knows it; it fills the order when it is just the pay for the ore.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn of the press.</param>
    /// <param name="taker">Who has the order and is paid; null for the one who delivers.</param>
    /// <returns>The booking <c>deliver-1-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Deliver(int player, int ore, long payLeftWh, BookedBy by, uint turn, int? taker = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(taker ?? 1, 1);
        var holder = LedgerAccount.Player(taker ?? player);
        BookLeg pay = new(LedgerAccount.Order(FoundryOrder.Id), holder, (long)ore * FoundryOrder.PriceWh, LedgerAssets.Cells);
        return new(Key($"deliver-{FoundryOrder.Id}-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Player(player), LedgerAccount.Actor(FoundryOrder.Foundry), ore, "delivered on the order", LedgerAssets.Ore)
        {
            And = payLeftWh == pay.Amount ? [pay, new BookLeg(holder, Filled, 1, LedgerAssets.Paper(FoundryOrder.Id))] : [pay],
            Expects = [new BookExpect(LedgerAccount.Order(FoundryOrder.Id), LedgerAssets.Cells, payLeftWh), new BookExpect(holder, LedgerAssets.Paper(FoundryOrder.Id), 1)],
        };
    }

    /// <summary>
    /// What lies in a player's locker when it joins, once: each thing of <see cref="Locker.StockOf"/> made in the locker,
    /// and a cell pack charged full. All of it comes from <see cref="StartingKit"/>, since a new player is anyone who
    /// connects without a key that is known: the ledger's sum of that source is what new players have brought in.
    /// </summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <returns>The bookings <c>stock-&lt;thing&gt;</c> and <c>charge-thing-&lt;thing&gt;</c>.</returns>
    public static IReadOnlyList<BookRequest> StockLocker(int player)
    {
        List<BookRequest> bookings = [];
        foreach (var (id, recipe) in Locker.StockOf(player))
        {
            bookings.Add(new(Key($"stock-{id}"), StartingKit, LedgerAccount.Locker(player), 1, "lies in the locker", LedgerAssets.Crate(id)));
            if (CellThings.CapacityWh(CellThings.KindOf(recipe)) is var wh and > 0)
            {
                bookings.Add(ThingBookings.Charge(id, wh) with { From = StartingKit, Reason = "starting kit" });
            }
        }

        return bookings;
    }

    /// <summary>A player puts a thing it carries into its locker.</summary>
    /// <param name="thing">The thing.</param>
    /// <param name="player">The player.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>lock-&lt;thing&gt;-&lt;player&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest PutInLocker(int thing, int player, uint turn) =>
        new(Key($"lock-{thing}-{player}-{turn}"), LedgerAccount.Player(player), LedgerAccount.Locker(player), 1, "put in the locker", LedgerAssets.Crate(thing));

    /// <summary>A player takes a thing out of its locker.</summary>
    /// <param name="thing">The thing.</param>
    /// <param name="player">The player.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>fetch-&lt;thing&gt;-&lt;player&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest TakeFromLocker(int thing, int player, uint turn) =>
        new(Key($"fetch-{thing}-{player}-{turn}"), LedgerAccount.Locker(player), LedgerAccount.Player(player), 1, "taken from the locker", LedgerAssets.Crate(thing));

    /// <summary>
    /// A trial's start: a player who joins is handed ore out of the silo, once, so that a step can be played without the
    /// silo's work before it.
    /// </summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <param name="ore">The ore, 1 or more.</param>
    /// <returns>The booking <c>start-ore-&lt;player&gt;</c>.</returns>
    public static BookRequest StartOre(int player, int ore)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        return new(Key($"start-ore-{player}"), LedgerAccount.Thing(Silo.ThingId), LedgerAccount.Player(player), ore, "handed out for the trial", LedgerAssets.Ore);
    }

    /// <summary>
    /// A sale at the counter: ore to the buyer and cells back, both or neither, and only while her store holds what the price
    /// was worked out from.
    /// </summary>
    /// <param name="player">The seller, 1 or more.</param>
    /// <param name="ore">The ore, 1 or more.</param>
    /// <param name="wh">What the buyer pays, in Wh, 1 or more.</param>
    /// <param name="storeOre">The ore in her store before it, as the cell server knows it.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn of the press.</param>
    /// <returns>The booking <c>sell-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Sell(int player, int ore, int wh, long storeOre, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(wh, 1);
        return new(Key($"sell-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Player(player), LedgerAccount.Actor(Buyer.Name), ore, "sold at the counter", LedgerAssets.Ore)
        {
            And = [new BookLeg(LedgerAccount.Actor(Buyer.Name), LedgerAccount.Player(player), wh, LedgerAssets.Cells)],
            Expects = [new BookExpect(LedgerAccount.Actor(Buyer.Name), LedgerAssets.Ore, storeOre)],
        };
    }

    private static string Key(FormattableString key) => key.ToString(CultureInfo.InvariantCulture);
}
