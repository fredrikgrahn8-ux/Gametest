using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Ledger;

/// <summary>
/// The bookings of a backpack left where its owner fell: it lies on the ground, and what is in it is on its own account. Each
/// is all or nothing, and reckoned on what the cell server knew to be there, so that nothing is made, lost or taken twice.
/// </summary>
public static class BackpackBookings
{
    /// <summary>The most things one booking moves in or out, beside the backpack itself and the ore: more than anyone can carry.</summary>
    public const int MostThings = Transfer.MaxBackpackLegs - 2;

    /// <summary>A player's first backpack, once, with its starting kit: the backpack alone, with nothing in it.</summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <returns>The booking <c>stock-&lt;backpack&gt;</c>.</returns>
    public static BookRequest First(int player)
    {
        var id = Backpacks.IdOf(player, 1);
        return new(Key($"stock-{id}"), OutpostBookings.StartingKit, LedgerAccount.Player(player), 1, "a backpack", LedgerAssets.Crate(id));
    }

    /// <summary>
    /// A player falls: one of its backpacks to the ground there, and in it all the player's ore and the things named. Only
    /// while the player has just that much ore.
    /// </summary>
    /// <param name="backpack">The backpack.</param>
    /// <param name="made">Whether it is there already, on its owner; if not, it is made from the starting kit in the same booking.</param>
    /// <param name="at">Where the player lies.</param>
    /// <param name="ore">All the ore it has, 0 or more.</param>
    /// <param name="things">What it carries and leaves; with no ore at least one.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking <c>fall-&lt;backpack&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Leave(int backpack, bool made, (int XCm, int ZCm) at, int ore, IReadOnlyList<int> things, BookedBy by, uint turn)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ore);
        ArgumentNullException.ThrowIfNull(things);
        ThrowIfEmpty(ore + things.Count);
        var player = LedgerAccount.Player(Owner(backpack));
        var inside = LedgerAccount.Thing(backpack);
        return new(Key($"fall-{backpack}-{by.Server}-{by.Fence}-{turn}"), made ? player : OutpostBookings.StartingKit, LedgerAccount.Ground, 1, "left where its owner fell", LedgerAssets.Crate(backpack), at.XCm, at.ZCm)
        {
            And = Moved(player, inside, ore, things),
            Expects = [new BookExpect(player, LedgerAssets.Ore, ore)],
        };
    }

    /// <summary>
    /// A player takes what it can carry out of a backpack, whoever it belongs to; when that is all of it, the backpack is its
    /// owner's again. Only while just what the cell server knows of lies in it: of two that take at the same moment one gets it, and
    /// the other hears that it has changed.
    /// </summary>
    /// <param name="backpack">The backpack.</param>
    /// <param name="ore">The ore that lies in it, 0 or more.</param>
    /// <param name="things">The things that lie in it.</param>
    /// <param name="player">Who takes, 1 or more.</param>
    /// <param name="takesOre">The ore it takes, 0 to <paramref name="ore"/>.</param>
    /// <param name="takes">The things it takes; with no ore at least one.</param>
    /// <param name="by">The cell server and its fencing number.</param>
    /// <param name="turn">The turn of the press.</param>
    /// <returns>The booking <c>empty-&lt;backpack&gt;-&lt;player&gt;-&lt;server&gt;-&lt;fence&gt;-&lt;turn&gt;</c>.</returns>
    public static BookRequest Take(int backpack, int ore, IReadOnlyList<int> things, int player, int takesOre, IReadOnlyList<int> takes, BookedBy by, uint turn)
    {
        ArgumentNullException.ThrowIfNull(things);
        ArgumentNullException.ThrowIfNull(takes);
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(takesOre);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(takesOre, ore);
        ThrowIfEmpty(takesOre + takes.Count);
        var inside = LedgerAccount.Thing(backpack);
        List<BookLeg> legs = [.. Moved(inside, LedgerAccount.Player(player), takesOre, takes)];
        if (takesOre == ore && things.All(takes.Contains))
        {
            legs.Add(new BookLeg(LedgerAccount.Ground, LedgerAccount.Player(Owner(backpack)), 1, LedgerAssets.Crate(backpack)));
        }

        var first = legs[0];
        return new(Key($"empty-{backpack}-{player}-{by.Server}-{by.Fence}-{turn}"), first.From, first.To, first.Amount, "taken from a backpack", first.Asset)
        {
            And = [.. legs.Skip(1)],
            Expects = [new BookExpect(inside, LedgerAssets.Ore, ore), .. things.Select(t => new BookExpect(inside, LedgerAssets.Crate(t), 1))],
        };
    }

    // The ore, when there is any, and then each thing.
    private static BookLeg[] Moved(string from, string to, int ore, IReadOnlyList<int> things)
    {
        BookLeg[] each = [.. things.Select(t => new BookLeg(from, to, 1, LedgerAssets.Crate(t)))];
        return ore > 0 ? [new BookLeg(from, to, ore, LedgerAssets.Ore), .. each] : each;
    }

    private static int Owner(int backpack) =>
        Backpacks.OwnerOf(backpack) is var owner and not 0 ? owner : throw new ArgumentOutOfRangeException(nameof(backpack), backpack, "Not a backpack.");

    private static void ThrowIfEmpty(int moved) => ArgumentOutOfRangeException.ThrowIfLessThan(moved, 1);

    private static string Key(FormattableString key) => key.ToString(CultureInfo.InvariantCulture);
}
