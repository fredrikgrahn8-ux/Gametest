using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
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

    /// <summary>Every booking of the world's start at the outpost, in order.</summary>
    /// <returns>The bookings.</returns>
    public static IReadOnlyList<BookRequest> AtStart() => [BuyersTreasury()];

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

    /// <summary>A sale at the counter: ore to the buyer and cells back, both or neither.</summary>
    /// <param name="player">The seller, 1 or more.</param>
    /// <param name="ore">The ore, 1 or more.</param>
    /// <param name="wh">What the buyer pays, in Wh, 1 or more.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn of the press.</param>
    /// <returns>The booking <c>sell-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Sell(int player, int ore, int wh, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(wh, 1);
        return new(Key($"sell-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Player(player), LedgerAccount.Actor(Buyer.Name), ore, "sold at the counter", LedgerAssets.Ore)
        {
            And = [new BookLeg(LedgerAccount.Actor(Buyer.Name), LedgerAccount.Player(player), wh, LedgerAssets.Cells)],
        };
    }

    private static string Key(FormattableString key) => key.ToString(CultureInfo.InvariantCulture);
}
