using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Ledger;

/// <summary>
/// The bookings of the silo as a box, what is put in and taken out of it, and of what a player throws away for good. The keys
/// name who did it, the server, its fence and the turn, so that a booking sent again is booked once.
/// </summary>
public static class BoxBookings
{
    /// <summary>The sink that what is thrown away goes to, and never comes back from.</summary>
    public const string ThrownAway = LedgerAccount.ThrownAway;

    /// <summary>A player puts a thing it carries into the silo; its charge stays in it.</summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <param name="thing">The thing, 1 or more; the ledger refuses a backpack.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>box-in-&lt;thing&gt;-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest In(int player, int thing, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        return new(Key($"box-in-{thing}-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Player(player), TheSilo, 1, "put in the silo", LedgerAssets.Crate(thing));
    }

    /// <summary>A player takes a thing out of the silo, whoever put it there: of two that take at the same moment the ledger gives it to one.</summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <param name="thing">The thing, 1 or more.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>box-out-&lt;thing&gt;-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Out(int player, int thing, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        return new(Key($"box-out-{thing}-{player}-{by.Server}-{by.Fence}-{turn}"), TheSilo, LedgerAccount.Player(player), 1, "taken from the silo", LedgerAssets.Crate(thing));
    }

    /// <summary>
    /// A player puts ore back in the silo. Only while just what the cell server knows of lies there, as
    /// <see cref="ThingBookings.FetchOre"/>, so that what it reckons lies there afterwards is so; and that is in the key, as there.
    /// </summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <param name="ore">The ore put back, 1 or more.</param>
    /// <param name="inside">The ore that lies in the silo before it, 0 or more.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>stow-ore-&lt;silo&gt;-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;-&lt;inside&gt;</c>.</returns>
    public static BookRequest OreIn(int player, int ore, int inside, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(inside);
        return new(Key($"stow-ore-{Silo.ThingId}-{player}-{by.Server}-{by.Fence}-{turn}-{inside}"), LedgerAccount.Player(player), TheSilo, ore, "put back in the silo", LedgerAssets.Ore)
        {
            Expects = [new BookExpect(TheSilo, LedgerAssets.Ore, inside)],
        };
    }

    /// <summary>
    /// A player throws a thing it carries away for good, and with it the charge in it: both or neither, and only while just that
    /// charge is in it, so that none is left in a thing that is gone.
    /// </summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <param name="thing">The thing, 1 or more; the ledger refuses a backpack.</param>
    /// <param name="chargeWh">The charge in it in Wh, 0 for a thing with none.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>throw-&lt;thing&gt;-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest ThrowAway(int player, int thing, int chargeWh, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(chargeWh);
        var charge = LedgerAccount.Thing(thing);
        return new(Key($"throw-{thing}-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Player(player), ThrownAway, 1, "thrown away", LedgerAssets.Crate(thing))
        {
            And = chargeWh > 0 ? [new BookLeg(charge, ThrownAway, chargeWh, LedgerAssets.Cells)] : [],
            Expects = [new BookExpect(charge, LedgerAssets.Cells, chargeWh)],
        };
    }

    /// <summary>A player throws ore it carries away for good.</summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <param name="ore">The ore, 1 or more.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>throw-ore-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest ThrowOreAway(int player, int ore, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        return new(Key($"throw-ore-{player}-{by.Server}-{by.Fence}-{turn}"), LedgerAccount.Player(player), ThrownAway, ore, "thrown away", LedgerAssets.Ore);
    }

    private static string TheSilo => LedgerAccount.Thing(Silo.ThingId);

    private static string Key(FormattableString key) => key.ToString(CultureInfo.InvariantCulture);
}
