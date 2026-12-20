using System.Globalization;
using Gametest.Logic.Ledger;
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
