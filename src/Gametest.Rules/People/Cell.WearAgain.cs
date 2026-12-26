using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// What one wore when all was closed is worn again (docs/superpowers/specs/2026-12-26-inventory-design.md, "A world that is
// kept"). The saved row says only where a thing was; what one has, the ledger says. So the places wait until it has said what a
// player carries now, and a thing it does not give is not worn. All of it is with the member, and gone when the member is.
public sealed partial class Cell
{
    /// <summary>
    /// How many turns, five seconds, one is kept from leaving for another cell server and from falling because it is not known
    /// yet what it wore. After them it goes on with its things in the backpack. What comes later still counts for as long as it is a
    /// member here; with a hand-over it is lost, for the next cell server asks for no saved row.
    /// </summary>
    public const uint WearWaitTurns = 5 * ServerTurnsPerSecond;

    /// <summary>A member's saved row has been asked for: until it comes it is not known what it wore (<see cref="WaitsToWear"/>).</summary>
    /// <param name="playerId">The player; one that is not a member is ignored.</param>
    /// <param name="turn">The turn it is asked for in. The cell's own is not known before its first <see cref="Tick"/>.</param>
    public void AwaitWorn(int playerId, uint turn)
    {
        if (members.TryGetValue(playerId, out var member))
        {
            member.WornAwaited = true;
            member.WearBy = turn + WearWaitTurns;
        }
    }

    /// <summary>
    /// A member's saved row has come. Where its things were is kept until the ledger's first answer to what was asked in the turn
    /// it came here or later (<see cref="TakeThings"/>), which puts on it those that it then carries. It takes no time and is no
    /// booking. A row whose places are not one for each thing says nothing.
    /// </summary>
    /// <param name="playerId">The player; one that is not a member is ignored.</param>
    /// <param name="saved">Its saved row; null when nothing is saved of it.</param>
    public void WearAgain(int playerId, HandOver? saved)
    {
        if (!members.TryGetValue(playerId, out var member))
        {
            return;
        }

        member.WornAwaited = false;
        member.ToWear = saved is { Carried: { } things, Places: { } places } && things.Length == places.Length
            ? [.. things.Zip(places).Where(w => w.First >= 1 && GearPlaces.IsPlace(w.Second)).Select(w => (w.First, (GearPlace)w.Second))]
            : [];
    }

    /// <summary>
    /// Whether it is not known yet what a member wore, or it has not been put on yet. A save of it now would write over what the
    /// saved row says of it.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>Whether it waits; false for one that is not a member.</returns>
    public bool WaitsToWear(int playerId) => members.TryGetValue(playerId, out var member) && member.WaitsToWear;

    // Puts on a member what it wore, once the ledger's answer to what was asked in askedTurn has said what it carries. The rest is
    // forgotten, for good. A thing that is on its way somewhere, and a place that something is in or on its way to, are left as
    // they are.
    private bool WearAgain(Member member, uint askedTurn)
    {
        if (member.WornAwaited || member.ToWear.Count == 0 || askedTurn < member.LedgerFrom)
        {
            return false;
        }

        var worn = false;
        foreach (var (thing, place) in member.ToWear)
        {
            var isFree = member.Carried.Contains(thing) && !pending.ContainsKey(thing) && member.Gear.PlaceOf(thing) == GearPlace.None;
            var isInTheWay = member.Gear.Moving is { } move && (move.Thing == thing || move.To == place);
            worn |= isFree && !isInTheWay && member.Gear.Set(thing, KindOf(thing), place);
        }

        member.ToWear = [];
        return worn;
    }

    private sealed partial class Member
    {
        // Whether its saved row has been asked for and has not come.
        public bool WornAwaited { get; set; }

        // The turn from which it no longer holds this member back.
        public uint WearBy { get; set; }

        // What it wore and where, until the ledger has said what it carries.
        public IReadOnlyList<(int Thing, GearPlace Place)> ToWear { get; set; } = [];

        public bool WaitsToWear => WornAwaited || ToWear.Count > 0;

        public bool IsHeldToWear(uint turn) => WaitsToWear && turn < WearBy;
    }
}
