using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Ledger;

/// <summary>
/// The bookings that move a crate: one of its asset, from one holder to another. The keys name the thing, the players
/// and the turn, so a booking sent again is booked once, and the same action in another turn is a new one.
/// </summary>
public static class ThingBookings
{
    /// <summary>The source every crate comes from when the world places it.</summary>
    public const string WorldPlaced = "source:world-placed";

    /// <summary>The source every cell thing's starting charge comes from.</summary>
    public const string WorldCharged = "source:world-charged";

    /// <summary>The sink the lamp's burned charge goes to.</summary>
    public const string Burned = "sink:burned";

    /// <summary>The source the silo's ore comes from when the world fills it.</summary>
    public const string WorldOre = "source:world-ore";

    /// <summary>The sink the ore lost working fast goes to.</summary>
    public const string Lost = "sink:lost";

    /// <summary>Charges a cell thing once at the start: every cell server sends it, the first is booked, the rest are Duplicate.</summary>
    /// <param name="thing">The thing's id, 1 or more.</param>
    /// <param name="chargeWh">The charge in watt-hours (cells), 1 or more.</param>
    /// <returns>The booking <c>charge-thing-&lt;id&gt;</c>, of cells from the world to <c>thing:&lt;id&gt;</c>.</returns>
    public static BookRequest Charge(int thing, int chargeWh)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(thing, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(chargeWh, 1);
        return new(Key($"charge-thing-{thing}"), WorldCharged, LedgerAccount.Thing(thing), chargeWh, "world charged", LedgerAssets.Cells);
    }

    /// <summary>Burns charge: cells from a cell thing to the burned sink. Keyed by the server, its fence and the turn, so a resend is Duplicate.</summary>
    /// <param name="thing">The thing's id, 1 or more.</param>
    /// <param name="wh">The watt-hours burned, 1 or more.</param>
    /// <param name="server">The cell server's number, 0 or more.</param>
    /// <param name="fence">The server's fence.</param>
    /// <param name="turn">The turn of the burn.</param>
    /// <returns>The booking <c>burn-&lt;thing&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Burn(int thing, int wh, int server, long fence, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(thing, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(wh, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(server);
        return new(Key($"burn-{thing}-{server}-{fence}-{turn}"), LedgerAccount.Thing(thing), Burned, wh, "burned", LedgerAssets.Cells);
    }

    /// <summary>Fills the silo once: every cell server sends it, the first is booked, the rest are Duplicate.</summary>
    /// <returns>The booking <c>fill-silo-ore</c>, of <see cref="Silo.Ore"/> ore from the world to the silo.</returns>
    public static BookRequest FillSilo() =>
        new("fill-silo-ore", WorldOre, LedgerAccount.Thing(Silo.ThingId), Silo.Ore, "world filled", LedgerAssets.Ore);

    /// <summary>
    /// Loses ore working fast: ore from the silo to the lost sink. A silo's step is finished once, so the key names only the
    /// silo and the step: a server that does the step again, from a save made before it, books the same loss again.
    /// </summary>
    /// <param name="step">The step of the job, 1 to 4.</param>
    /// <param name="ore">The ore lost, 1 or more.</param>
    /// <returns>The booking <c>lose-ore-&lt;silo&gt;-&lt;step&gt;</c>.</returns>
    public static BookRequest LoseOre(int step, int ore)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(step, 4);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        return new(Key($"lose-ore-{Silo.ThingId}-{step}"), LedgerAccount.Thing(Silo.ThingId), Lost, ore, "lost working fast", LedgerAssets.Ore);
    }

    /// <summary>
    /// Takes ore aboard: ore from the silo to the player who lifted. The silo is lifted once, so the key names the silo and
    /// the player and nothing else: a cell server that takes over from one that fell at the lift books it again, and it is
    /// booked once. What the lift left is fetched under a key of its own (<see cref="FetchOre"/>).
    /// </summary>
    /// <param name="player">The player who lifted, 1 or more.</param>
    /// <param name="ore">The ore taken, 1 or more.</param>
    /// <returns>The booking <c>take-ore-&lt;silo&gt;-&lt;player&gt;</c>.</returns>
    public static BookRequest TakeOre(int player, int ore)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        return new(Key($"take-ore-{Silo.ThingId}-{player}"), LedgerAccount.Thing(Silo.ThingId), LedgerAccount.Player(player), ore, "lifted aboard", LedgerAssets.Ore);
    }

    /// <summary>
    /// Fetches ore that the lift left: from the open silo to whoever stands at it. Only while just what the cell server knows of
    /// lies there: of two that fetch at the same moment one gets it, and the other hears that it has changed. A player may fetch
    /// more than once, so the key names the server, its fence and the turn too.
    /// </summary>
    /// <param name="player">Who fetches, 1 or more.</param>
    /// <param name="ore">The ore fetched, 1 to <paramref name="inside"/>.</param>
    /// <param name="inside">The ore that lies in the silo.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn of the press.</param>
    /// <returns>The booking <c>fetch-ore-&lt;silo&gt;-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest FetchOre(int player, int ore, int inside, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ore, inside);
        var silo = LedgerAccount.Thing(Silo.ThingId);
        return new(Key($"fetch-ore-{Silo.ThingId}-{player}-{by.Server}-{by.Fence}-{turn}"), silo, LedgerAccount.Player(player), ore, "fetched from the silo", LedgerAssets.Ore)
        {
            Expects = [new BookExpect(silo, LedgerAssets.Ore, inside)],
        };
    }

    /// <summary>Places a crate on the ground, once: every cell server sends it, the first is booked, the rest are Duplicate.</summary>
    /// <param name="thing">The crate's id.</param>
    /// <param name="xCm">Where it lies.</param>
    /// <param name="zCm">Where it lies.</param>
    /// <returns>The booking <c>place-crate-&lt;id&gt;</c>.</returns>
    public static BookRequest Place(int thing, int xCm, int zCm) =>
        new(Key($"place-crate-{thing}"), WorldPlaced, LedgerAccount.Ground, 1, "world placed", LedgerAssets.Crate(thing), xCm, zCm);

    /// <summary>A player picks a crate up from the ground.</summary>
    /// <returns>The booking <c>pick-&lt;thing&gt;-&lt;player&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest PickUp(int thing, int player, uint turn) =>
        new(Key($"pick-{thing}-{player}-{turn}"), LedgerAccount.Ground, LedgerAccount.Player(player), 1, "pick up", LedgerAssets.Crate(thing));

    /// <summary>A player puts a crate down at <paramref name="xCm"/>, <paramref name="zCm"/>.</summary>
    /// <returns>The booking <c>drop-&lt;thing&gt;-&lt;player&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest PutDown(int thing, int player, uint turn, int xCm, int zCm) =>
        new(Key($"drop-{thing}-{player}-{turn}"), LedgerAccount.Player(player), LedgerAccount.Ground, 1, "put down", LedgerAssets.Crate(thing), xCm, zCm);

    /// <summary>A player hands a crate to another.</summary>
    /// <returns>The booking <c>give-&lt;thing&gt;-&lt;from&gt;-&lt;to&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Give(int thing, int from, int to, uint turn) =>
        new(Key($"give-{thing}-{from}-{to}-{turn}"), LedgerAccount.Player(from), LedgerAccount.Player(to), 1, "hand over", LedgerAssets.Crate(thing));

    private static string Key(FormattableString key) => key.ToString(CultureInfo.InvariantCulture);
}
