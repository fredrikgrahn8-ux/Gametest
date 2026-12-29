using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The bank's desk in the cell. A cell handed in or out is one booking of two legs, on the same path as a thing picked up or
// put down (pending, Settle); the vault is the ledger's, as the ground is.
public sealed partial class Cell
{
    // The casings in the vault, as this cell knows the ledger.
    private readonly SortedSet<int> vault = [];

    /// <summary>
    /// A member asks something of the bank (<see cref="BankAsk"/>). Returns the booking to send, and the thing is pending
    /// until <see cref="Settle"/>; or the refusal: the desk is out of reach; a deal of this member is on its way (busy); on
    /// a deposit, no carried pack or cassette has its full charge (one in a lit lamp has not); on a withdrawal, the account has fewer cells than it
    /// holds, the vault has no such casing, or it is too heavy or has no slot. Ignored for a player that is not a member, one
    /// that is downed, a byte that asks nothing, and a world without the outpost.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="ask">What it asks, as a byte.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the refusal.</returns>
    public ThingAction TryBank(int playerId, byte ask, uint turn)
    {
        if (!Enum.IsDefined((BankAsk)ask) || !ActsAtOutpost(playerId, out var member))
        {
            return ThingAction.Ignored;
        }

        if (!Gametest.Logic.Outposts.Outpost.InReach(OutpostPlace.Bank, member.State.XCm, member.State.ZCm))
        {
            return ThingAction.Refused(ThingRefusal.OutOfReach);
        }

        if (HoldingsOnTheirWay(playerId))
        {
            return ThingAction.Refused(ThingRefusal.Busy);
        }

        return (BankAsk)ask == BankAsk.Deposit
            ? Deposit(playerId, member, turn)
            : Withdraw(playerId, member, (BankAsk)ask == BankAsk.Cassette ? ThingKind.Cassette : ThingKind.Pack, turn);
    }

    private ThingAction Deposit(int playerId, Member member, uint turn)
    {
        var sealedCell = member.Carried.FirstOrDefault(id => IsSealed(member, id));
        if (sealedCell == 0)
        {
            return ThingAction.Refused(ThingRefusal.NothingSealed);
        }

        return AtDesk(ThingMove.Deposit, playerId, sealedCell, OutpostBookings.Deposit(sealedCell, CellThings.CapacityWh(KindOf(sealedCell)), playerId, turn));
    }

    private ThingAction Withdraw(int playerId, Member member, ThingKind kind, uint turn)
    {
        var wh = CellThings.CapacityWh(kind);
        if (member.CellsWh < wh)
        {
            return ThingAction.Refused(ThingRefusal.TooFewCells);
        }

        var casing = vault.FirstOrDefault(id => KindOf(id) == kind && !pending.ContainsKey(id));
        if (casing == 0)
        {
            return ThingAction.Refused(ThingRefusal.NoCasing);
        }

        return FitFor(playerId, recipes[casing]) is { } full
            ? ThingAction.Refused(full)
            : AtDesk(ThingMove.Withdraw, playerId, casing, OutpostBookings.Withdraw(casing, wh, playerId, turn));
    }

    private ThingAction AtDesk(ThingMove move, int playerId, int thing, BookRequest booking)
    {
        pending[thing] = new PendingThing(booking.Key, move, playerId, playerId, 0, 0);
        return new ThingAction(booking, ThingRefusal.None);
    }

    // A pack or a cassette with its full charge, not on its way and in no lit lamp: its seal is whole. What is drawn from a
    // cell is off its charge at once, booked or not.
    private bool IsSealed(Member member, int thingId) =>
        thingId >= 1 && !pending.ContainsKey(thingId) && CellThings.IsCell(KindOf(thingId))
        && ChargeOf(thingId) == CellThings.CapacityWh(KindOf(thingId)) && LampOf(member) != thingId;

    // Whether a carried thing is on its way out of the bag, over the bank's desk or anywhere else: no lamp draws from it then.
    private bool IsOnItsWayOut(int thingId) => pending.TryGetValue(thingId, out var move) && move.Gives;

    // The ledger's answer to where the things are: each it names lies in the vault or does not.
    private void TakeVault(SortedDictionary<int, ThingOwner> ledger)
    {
        foreach (var (id, owner) in ledger)
        {
            if (owner.Owner == LedgerAccount.Vault)
            {
                vault.Add(id);
            }
            else
            {
                vault.Remove(id);
            }
        }
    }

    // A booked move's side at the bank: the casing in or out of the vault, its charge gone or whole, and the account.
    private void SettleBank(int thingId, PendingThing move)
    {
        if (!move.AtBank)
        {
            return;
        }

        var wh = CellThings.CapacityWh(KindOf(thingId));
        var deposit = move.Move == ThingMove.Deposit;
        if (deposit)
        {
            vault.Add(thingId);
        }
        else
        {
            vault.Remove(thingId);
        }

        cellCharges.Set(thingId, deposit ? 0 : wh);
        if (members.TryGetValue(move.Actor, out var member))
        {
            member.CellsWh = Math.Max(0, member.CellsWh + (deposit ? wh : -wh));
            member.HoldingsAt = Turn;
        }
    }
}
