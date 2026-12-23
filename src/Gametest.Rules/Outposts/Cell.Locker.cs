using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The lockers in the cell. What lies in them is the ledger's, as everything on the ground is; a thing goes in or out by a
// booking of its own, on the same path as one picked up or put down (pending, Settle).
public sealed partial class Cell
{
    // The things in lockers, each with the player whose locker it is, as this cell knows the ledger.
    private readonly SortedDictionary<int, int> inLockers = [];

    /// <summary>
    /// A member asks to move a thing out of its own locker, or one it carries into it. Returns the booking to send, and the
    /// thing is pending until <see cref="Settle"/>; or the refusal: the locker is out of reach; the thing is not free
    /// (pending) or not yours; and out of the locker, as many things as go along are carried or on their way
    /// (<see cref="Locker.MostAlong"/>), or it is too heavy or too big. Ignored for a player that is not a member, one that
    /// is downed, and in a world without the outpost.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="thingId">The thing.</param>
    /// <param name="takeOut">Whether it goes out of the locker (true) or into it.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the refusal.</returns>
    public ThingAction TryMoveLocker(int playerId, int thingId, bool takeOut, uint turn)
    {
        if (!ActsAtOutpost(playerId, out var member))
        {
            return ThingAction.Ignored;
        }

        if (!Gametest.Logic.Outposts.Outpost.InReach(OutpostPlace.Locker, member.State.XCm, member.State.ZCm))
        {
            return ThingAction.Refused(ThingRefusal.OutOfReach);
        }

        if (pending.ContainsKey(thingId))
        {
            return ThingAction.Refused(ThingRefusal.NotFree);
        }

        var refusal = takeOut ? RefusesOut(playerId, member, thingId) : thingId < 1 ? ThingRefusal.NotYours : CarriedOne(member, thingId);
        if (refusal is { } refused)
        {
            return ThingAction.Refused(refused);
        }

        var booking = takeOut ? OutpostBookings.TakeFromLocker(thingId, playerId, turn) : OutpostBookings.PutInLocker(thingId, playerId, turn);
        pending[thingId] = new PendingThing(booking.Key, takeOut ? ThingMove.FromLocker : ThingMove.ToLocker, playerId, playerId, 0, 0);
        return new ThingAction(booking, ThingRefusal.None);
    }

    /// <summary>What lies in a player's locker, as this cell knows the ledger, by id.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The ids.</returns>
    public IReadOnlyList<int> InLockerOf(int playerId) => [.. inLockers.Where(l => l.Value == playerId).Select(l => l.Key)];

    /// <summary>
    /// The lockers as they are to be told: to each member in town its own, when it came into town or what lies in it
    /// changed. Nothing before the ledger has told where the things are, nor in a world without the outpost.
    /// </summary>
    /// <returns>Each such member's message.</returns>
    public IReadOnlyList<(int PlayerId, LockerNow Message)> LockersToTell()
    {
        List<(int PlayerId, LockerNow Message)> told = [];
        foreach (var (playerId, member) in members)
        {
            int[]? now = thingsTaken && InTown(member.State) ? [.. InLockerOf(playerId)] : null;
            if (now is not null && (member.LockerTold is not { } last || !last.SequenceEqual(now)))
            {
                told.Add((playerId, new LockerNow([.. now.Select(id => new ThingSeen(id, 0, 0, CrateRecipeWire.Of(recipes[id])))])));
            }

            member.LockerTold = now;
        }

        return told;
    }

    // Why a thing does not come out of a member's locker; null when it may.
    private ThingRefusal? RefusesOut(int playerId, Member member, int thingId)
    {
        if (!inLockers.TryGetValue(thingId, out var whose) || whose != playerId)
        {
            return ThingRefusal.NotYours;
        }

        var coming = pending.Values.Count(p => p.Gains && p.Receiver == playerId);
        return member.Carried.Count + coming >= Locker.MostAlong ? ThingRefusal.EnoughAlong : FitFor(playerId, recipes[thingId]);
    }

    // A thing whose recipe this cell knows: one of the preset's, or in a world with the outpost one from a locker or the vault, whose
    // recipe is told from its id and kept from then on.
    private bool Knows(int thingId)
    {
        if (recipes.ContainsKey(thingId))
        {
            return true;
        }

        if (!Outpost || (Locker.RecipeOf(thingId) ?? Bank.RecipeOf(thingId)) is not { } recipe)
        {
            return false;
        }

        recipes[thingId] = recipe;
        return true;
    }

    // The ledger's answer to where the things are: each it names lies in the locker it names, or in none.
    private void TakeLockers(SortedDictionary<int, ThingOwner> ledger)
    {
        foreach (var (id, owner) in ledger)
        {
            if (LedgerAccount.TryParse(owner.Owner, out var account) && account.Kind == AccountKind.Locker)
            {
                inLockers[id] = int.Parse(account.Name, System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                inLockers.Remove(id);
            }
        }
    }

    // A booked move's side at the locker.
    private void SettleLocker(int thingId, PendingThing move)
    {
        if (move.Move == ThingMove.ToLocker)
        {
            inLockers[thingId] = move.Actor;
        }
        else if (move.Move == ThingMove.FromLocker)
        {
            inLockers.Remove(thingId);
        }
    }
}
