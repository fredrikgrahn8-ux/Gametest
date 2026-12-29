using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// What a player does not want is thrown away for good, wherever it stands (design of 27 December 2026): it goes to a sink, and
// the charge in it goes along in the same booking. Nothing is gone before the ledger has booked it. A thing goes on the path of one
// put down (pending, Settle), and ore on that of ore put back in the silo (fetches, Cell.SiloRest.cs), with which it shares nothing else.
public sealed partial class Cell
{
    /// <summary>
    /// A member throws a thing it carries away for good, and its charge with it. Returns the booking to send, and the thing is
    /// pending until <see cref="Settle"/>; or why it is not thrown (<see cref="WhyNotThrown"/>). It is not asked where the member
    /// stands. Ignored for a player that is not a member, and one that is down.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="thing">The thing.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the refusal.</returns>
    public ThingAction TryThrowAway(int playerId, int thing, BookedBy by, uint turn)
    {
        Stays(playerId);
        if (!members.TryGetValue(playerId, out var member) || member.Condition.Body == BodyState.Downed)
        {
            return ThingAction.Ignored;
        }

        return WhyNotThrown(member, thing) is { } kept
            ? ThingAction.Refused(kept)
            : Moves(playerId, thing, ThingMove.Away, BoxBookings.ThrowAway(playerId, thing, ChargeOf(thing), by, turn));
    }

    /// <summary>
    /// A member throws ore it carries away for good: what was asked for, at most a slot's and what it has. Returns the booking to
    /// send, on its way until <see cref="SettleFetch"/>, or what to tell instead: something of the member's is on its way already, for
    /// two in one turn would have the same key, or the ledger has yet to say what one who joined holds; or it has no ore. Once it is
    /// booked the bag alone tells of it. Nothing for a press for no ore, a player that is not a member, and one that is down.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="ore">The ore.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Emptied? Told) TryThrowOreAway(int playerId, int ore, BookedBy by, uint turn)
    {
        Stays(playerId);
        if (ore < 1 || !members.TryGetValue(playerId, out var member) || member.Condition.Body == BodyState.Downed)
        {
            return default;
        }

        if (member.IsUnheard || IsBooking(playerId))
        {
            return (null, new((byte)EmptiedWhat.OneAtATime));
        }

        if (member.Ore < 1)
        {
            return (null, new((byte)EmptiedWhat.NotHere));
        }

        var gone = Math.Min(Math.Min(ore, Backpack.OreInOneSlot), member.Ore);
        var booking = BoxBookings.ThrowOreAway(playerId, gone, by, turn);
        fetches[booking.Key] = new(playerId, gone, 0, OreGoes.Away, siloHeld);
        return (booking, null);
    }

    // Why a thing is not thrown away; null when it may be. A cell that a lamp draws from, or has just drawn from, is not free: until
    // that is booked the ledger has more in it than is known here, and would refuse. What a player has only on loan, or for a job, is
    // to be kept from it here too, when there is such a thing.
    private ThingRefusal? WhyNotThrown(Member member, int thing) =>
        WhyNotOutOfTheBag(member, thing)
        ?? (LampOf(member) == thing || cellCharges.IsBusy(thing) ? ThingRefusal.NotFree : null);

    // A thing that is gone holds nothing.
    private void SettleAway(int thing, PendingThing move)
    {
        if (move.Move == ThingMove.Away)
        {
            cellCharges.Set(thing, 0);
        }
    }
}
