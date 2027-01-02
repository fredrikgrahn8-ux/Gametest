using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The open silo as a box beside the bag (design of 27 December 2026): whoever stands at it sees what lies there, puts in what it
// carries and takes out what anybody put there. What lies there is the ledger's, as in a locker (Cell.Locker.cs), and nothing is
// moved before the ledger has booked it. A thing goes by itself, on the path of one picked up or put down (pending, Settle); ore
// goes on the path of a fetch (fetches, Cell.SiloRest.cs), one booking of the silo's at a time.
public sealed partial class Cell
{
    // The things in the silo, as this cell knows the ledger. They are the ledger's also while the silo is another server's.
    private readonly SortedSet<int> inTheSilo = [];

    private bool SiloIsOpen => TakesOre && silo.Done;

    /// <summary>
    /// A member opens or shuts what stands beside its bag, or moves one thing between the two. A thing's booking is returned to be
    /// sent, and the thing is pending until <see cref="Settle"/>; or the refusal: out of reach, for a press to open too; out of the
    /// silo a thing is not free when it is pending, lies there no more or the ledger has yet to say what one who joined holds, and else
    /// it is asked what one picked up is (<see cref="TooManyAlong"/>, <see cref="FitFor"/>); into it goes nothing that is worn or in
    /// a hand, no backpack, and nothing when the silo's squares are full. It need not have been opened first. Ignored for a player
    /// that is not a member, one that is downed, a silo that is not open, and a press this cell does not know. Shutting it asks nothing, and is no sign
    /// that one who asked to log out stays.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="press">The press.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking, the refusal, or neither (<see cref="ThingAction.Ignored"/>) when there is nothing to book.</returns>
    public ThingAction TryBeside(int playerId, BesidePress press, BookedBy by, uint turn)
    {
        ArgumentNullException.ThrowIfNull(press);
        if ((BesideDo)press.Do == BesideDo.Close)
        {
            if (members.TryGetValue(playerId, out var shuts))
            {
                shuts.ShutBeside();
            }

            return ThingAction.Ignored;
        }

        Stays(playerId);
        if (!ActsAtOpenSilo(playerId, press, out var member))
        {
            return ThingAction.Ignored;
        }

        if (!Gametest.Logic.Work.Silo.InReach(member.State.XCm, member.State.ZCm))
        {
            return ThingAction.Refused(ThingRefusal.OutOfReach);
        }

        switch ((BesideDo)press.Do)
        {
            case BesideDo.Open:
                HasPutItsHandsTo(playerId, member, anew: member.Beside == BesideKind.None);
                (member.Beside, member.BesideAsked) = (BesideKind.Silo, true);
                return ThingAction.Ignored;
            case BesideDo.Out:
                return WhyNotOut(playerId, member, press.Thing) is { } stays
                    ? ThingAction.Refused(stays)
                    : Moves(playerId, press.Thing, ThingMove.FromBox, BoxBookings.Out(playerId, press.Thing, by, turn));
            case BesideDo.In:
                return WhyNotIn(member, press.Thing) is { } kept
                    ? ThingAction.Refused(kept)
                    : Moves(playerId, press.Thing, ThingMove.ToBox, BoxBookings.In(playerId, press.Thing, by, turn));
            default:
                return ThingAction.Ignored;
        }
    }

    /// <summary>
    /// A member moves ore between its bag and the open silo. Out is a fetch (<see cref="TryFetchOre"/>) of as much as the press asks for. In goes what was asked
    /// for, at most a slot's, what the member has and what the silo has room for (<see cref="Gametest.Logic.Work.Silo.Ore"/>, which
    /// the ledger does not ask about). Returns the booking to send, on its way until <see cref="SettleFetch"/>, or what to tell
    /// instead, in this order: the silo is out of reach; something of the member's, or of the silo's ore, is on its way, or the
    /// ledger has yet to say what one who joined holds; the member has no ore, told as out of reach is; the silo is full by a count that must be old, as all ore came out of it. Nothing for
    /// a press that puts in no ore, a player that is not a member, one that is down, and a silo that is not open.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="press">The press.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Emptied? Told) TryBesideOre(int playerId, BesidePress press, BookedBy by, uint turn)
    {
        ArgumentNullException.ThrowIfNull(press);
        if (press is { Do: (byte)BesideDo.Out, Kind: (byte)BesideKind.Silo })
        {
            return TryFetchOre(playerId, by, turn, press.Ore);
        }

        Stays(playerId);
        if (press.Do != (byte)BesideDo.In || press.Ore < 1 || !ActsAtOpenSilo(playerId, press, out var member))
        {
            return default;
        }

        if (!Gametest.Logic.Work.Silo.InReach(member.State.XCm, member.State.ZCm))
        {
            return (null, new((byte)EmptiedWhat.NotHere));
        }

        if (member.IsUnheard || IsBooking(playerId) || SiloOreIsOnItsWay)
        {
            return (null, new((byte)EmptiedWhat.OneAtATime));
        }

        if (member.Ore < 1)
        {
            return (null, new((byte)EmptiedWhat.NotHere));
        }

        var ore = Math.Min(Math.Min(press.Ore, Backpack.OreInOneSlot), Math.Min(member.Ore, Gametest.Logic.Work.Silo.Ore - SiloOre));
        if (ore < 1)
        {
            return (null, new((byte)EmptiedWhat.OneAtATime));
        }

        var booking = BoxBookings.OreIn(playerId, ore, SiloOre, by, turn);
        fetches[booking.Key] = new(playerId, ore, SiloOre + ore, OreGoes.ToSilo, siloHeld);
        return (booking, null);
    }

    /// <summary>
    /// What lies beside the bag of each member that has opened it: when it opened it, when that has changed, and once a second. It
    /// shuts by itself for one who is downed or out of reach, and when the silo is open no more; who has it shut, by itself or by
    /// a press, is told so once. What lies there is told of no sooner than the ledger has said it.
    /// </summary>
    /// <param name="turn">The turn.</param>
    /// <returns>Each such member's message.</returns>
    public IReadOnlyList<(int PlayerId, BesideNow Message)> BesideToTell(uint turn)
    {
        List<(int PlayerId, BesideNow Message)> told = [];
        BesideNow? there = null;
        foreach (var (playerId, member) in members)
        {
            if (!SiloIsOpen || member.Condition.Body == BodyState.Downed || !Gametest.Logic.Work.Silo.InReach(member.State.XCm, member.State.ZCm))
            {
                member.ShutBeside();
            }

            if (member.Beside == BesideKind.None)
            {
                if (member.BesideTold is not null)
                {
                    told.Add((playerId, new BesideNow((byte)BesideKind.None, 0, [], 0, [])));
                    member.BesideTold = null;
                }

                continue;
            }

            if (!thingsTaken)
            {
                continue;
            }

            var now = there ??= SiloNow();
            if (member.BesideAsked || turn - member.BesideToldAt >= ServerTurnsPerSecond || !IsSame(now, member.BesideTold))
            {
                told.Add((playerId, now));
                (member.BesideTold, member.BesideToldAt, member.BesideAsked) = (now, turn, false);
            }
        }

        return told;
    }

    private static bool IsSame(BesideNow now, BesideNow? told) =>
        told is not null && now.Ore == told.Ore && now.Things.SequenceEqual(told.Things) && now.ChargesWh.SequenceEqual(told.ChargesWh);

    private BesideNow SiloNow() => new(
        (byte)BesideKind.Silo, 0, [.. inTheSilo.Select(id => new ThingSeen(id, 0, 0, CrateRecipeWire.Of(recipes[id])))], SiloOre, [.. inTheSilo.Select(ChargeOf)]);

    // Whether a press is one at the open silo by a member that is on its feet.
    private bool ActsAtOpenSilo(int playerId, BesidePress press, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Member? member)
    {
        member = null;
        return press.Kind == (byte)BesideKind.Silo && SiloIsOpen && members.TryGetValue(playerId, out member) && member.Condition.Body != BodyState.Downed;
    }

    private ThingAction Moves(int playerId, int thingId, ThingMove move, BookRequest booking)
    {
        pending[thingId] = new PendingThing(booking.Key, move, playerId, playerId, 0, 0);
        return new ThingAction(booking, ThingRefusal.None);
    }

    // Why a thing does not come out of the silo; null when it may.
    private ThingRefusal? WhyNotOut(int playerId, Member member, int thingId) =>
        pending.ContainsKey(thingId) || member.IsUnheard || !inTheSilo.Contains(thingId) ? ThingRefusal.NotFree
        : TooManyAlong(playerId, thingId) ?? FitFor(playerId, recipes[thingId]);

    // Why a thing does not go into the silo; null when it may. What is on its way in has its square already.
    private ThingRefusal? WhyNotIn(Member member, int thingId)
    {
        if (Backpacks.Is(thingId))
        {
            return ThingRefusal.DoesNotGoThere;
        }

        if (WhyNotOutOfTheBag(member, thingId) is { } refusal)
        {
            return refusal;
        }

        var there = inTheSilo.Union(pending.Where(p => p.Value.Move == ThingMove.ToBox).Select(p => p.Key)).Append(thingId);
        return Backpack.SlotsUsed([.. there.Select(id => Packed.Of(recipes[id]))], 0) > Gametest.Logic.Work.Silo.Squares - 1 ? ThingRefusal.NoSlotBeside : null;
    }

    // Why a thing does not leave the bag, for the silo or for good; null when it may: it is not carried, it is on its way or of no
    // known kind, it is being put on or taken off, or it is worn or in a hand.
    private ThingRefusal? WhyNotOutOfTheBag(Member member, int thingId)
    {
        if ((thingId < 1 ? ThingRefusal.NotYours : CarriedOne(member, thingId)) is { } refusal)
        {
            return refusal;
        }

        if (!recipes.ContainsKey(thingId))
        {
            return ThingRefusal.NotFree;
        }

        return member.Gear.Moving is { } moving && (moving.Thing == thingId || moving.Out == thingId) ? ThingRefusal.Busy
            : PlaceIn(member.Gear, thingId) != GearPlace.None ? ThingRefusal.DoesNotGoThere
            : null;
    }

    // The ledger's answer to where the things are: each it names lies in the silo, or does not.
    private void TakeSilo(SortedDictionary<int, ThingOwner> ledger)
    {
        var box = LedgerAccount.Thing(Gametest.Logic.Work.Silo.ThingId);
        inTheSilo.RemoveWhere(id => ledger.TryGetValue(id, out var owner) && owner.Owner != box);
        inTheSilo.UnionWith(ledger.Where(l => l.Value.Owner == box).Select(l => l.Key));
    }

    // A booked move's side at the silo.
    private void SettleBeside(int thingId, PendingThing move)
    {
        if (move.Move == ThingMove.ToBox)
        {
            inTheSilo.Add(thingId);
        }
        else if (move.Move == ThingMove.FromBox)
        {
            inTheSilo.Remove(thingId);
        }
    }

    private sealed partial class Member
    {
        /// <summary>What it has open beside its bag.</summary>
        public BesideKind Beside { get; set; }

        /// <summary>Whether it has asked to open it since it was last told: it is told then, also what it knows.</summary>
        public bool BesideAsked { get; set; }

        /// <summary>What it was last told lies there; null when it was told nothing, or that it is shut.</summary>
        public BesideNow? BesideTold { get; set; }

        /// <summary>The turn it was told that in.</summary>
        public uint BesideToldAt { get; set; }

        /// <summary>It is shut, and is told so if it knows it as open.</summary>
        public void ShutBeside() => (Beside, BesideAsked) = (BesideKind.None, false);

        /// <summary>It is shut, and its window, which is gone or another, knows of nothing.</summary>
        public void ForgetBeside()
        {
            ShutBeside();
            BesideTold = null;
        }
    }
}
