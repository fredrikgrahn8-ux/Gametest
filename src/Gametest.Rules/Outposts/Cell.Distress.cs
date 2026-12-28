using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The distress signal in the cell (docs/superpowers/specs/2026-12-24-distress-signal-design.md). One who is down calls, or lies
// out its time, and wakes in the outpost; what it carried lies in a backpack where it fell. The fall is one booking, and nobody
// wakes before the ledger has booked it. Whose turn it is to wake is worked out from two turns that go with the player, to
// another cell server and into its save; waking itself is a change of place on the server that has the player, and the hand-over
// that every player goes by takes it to the outpost's.
public sealed partial class Cell
{
    private const uint HelpTurns = DistressSignal.HelpSeconds * ServerTurnsPerSecond;
    private const uint AloneTurns = DistressSignal.AloneSeconds * ServerTurnsPerSecond;

    private readonly KnownBackpacks backpacks = new();

    // The falls on their way to the ledger, by key.
    private readonly Dictionary<string, (int PlayerId, LyingBackpack Left)> falls = [];

    // Who has woken since they were last told of.
    private readonly List<int> woken = [];

    /// <summary>
    /// Whether one who is down can call for help and wakes in the outpost (<see cref="DistressSignal"/>); only in a world with
    /// the <see cref="Outpost"/>. The cell server sets it from the preset's <c>"distress"</c>; false by default, and then the
    /// downed stay down, as before.
    /// </summary>
    public bool Distress { get; init; }

    /// <summary>Whether this world has the signal: <see cref="Distress"/> and the outpost to wake in.</summary>
    public bool HasDistress => Distress && Outpost;

    /// <summary>A member calls for help. Only the first call since it fell counts.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>Whether it counts; false for one that is not down, or not a member, and in a world without the signal.</returns>
    public bool CallForHelp(int playerId)
    {
        Stays(playerId);
        if (!HasDistress || !LiesDown(playerId, out var member) || member.CalledAt is not null)
        {
            return false;
        }

        member.CalledAt = Turn;
        return true;
    }

    /// <summary>
    /// The falls of a turn: the clock of each member that is down, and for each whose time is up the booking of its backpack, on
    /// its way until <see cref="SettleDistress"/>. It is reckoned on what the ledger has said since the player came to this cell,
    /// and waits while anything of the player's is on its way there, or it is not known yet what it wore. One with nothing on it wakes at once, and leaves nothing.
    /// None in a world without the signal.
    /// </summary>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The bookings to send.</returns>
    public IReadOnlyList<BookRequest> Falls(BookedBy by, uint turn)
    {
        List<BookRequest> booked = [];
        if (!HasDistress)
        {
            return booked;
        }

        foreach (var playerId in members.Keys.Where(id => LiesDown(id, out _)).ToList())
        {
            var member = members[playerId];
            member.DownedAt ??= turn;
            if (turn < WakesAt(member) || !(member.LedgerAt >= member.LedgerFrom) || HasPendingThings(playerId) || member.IsHeldToWear(turn))
            {
                continue;
            }

            if (Falls(playerId, member, by, turn) is { } booking)
            {
                booked.Add(booking);
            }
            else
            {
                Wake(playerId, member);
            }
        }

        return booked;
    }

    // What a member leaves where it lies; null when it has nothing on it. What it wears stays on it.
    private BookRequest? Falls(int playerId, Member member, BookedBy by, uint turn)
    {
        int[] things = [.. member.Carried.Where(id => id >= 1 && !IsWorn(member.Gear, id)).Take(BackpackBookings.MostThings)];
        if ((things.Length == 0 && member.Ore == 0) || !Backpacks.HasOne(playerId) || backpacks.NextOf(playerId) is not { } next)
        {
            return null;
        }

        var left = new LyingBackpack(next.Id, member.State.XCm, member.State.ZCm, member.Ore, things, 0);
        var booking = BackpackBookings.Leave(next.Id, next.Made, (left.XCm, left.ZCm), left.Ore, things, by, turn);
        falls[booking.Key] = (playerId, left);
        return booking;
    }

    /// <summary>
    /// The ledger's answer to a fall or an emptying (<see cref="TryEmpty"/>). Booked, or a Duplicate of a
    /// <paramref name="resent"/> key, puts the backpack where the player fell and wakes the player, if it is here; or what was
    /// taken out on the player who took it. Anything else moves nothing: the ledger's next answer to what each holds says what
    /// there is to book. Two known limits are in the design: a Duplicate may be of another booking that made the same backpack,
    /// and a booking that a full outbox dropped is never answered.
    /// </summary>
    /// <param name="key">The booking's key.</param>
    /// <param name="outcome">The ledger's answer.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="resent">Whether the booking was sent more than once.</param>
    /// <returns>Whether it was one of this cell's on its way.</returns>
    public bool SettleDistress(string key, BookOutcome outcome, uint turn, bool resent = false)
    {
        ArgumentNullException.ThrowIfNull(key);
        var isBooked = outcome == BookOutcome.Booked || (outcome == BookOutcome.Duplicate && resent);
        if (falls.Remove(key, out var fall))
        {
            SettleFall(fall.PlayerId, fall.Left, isBooked, turn);
            return true;
        }

        if (emptyings.Remove(key, out var emptying))
        {
            SettleEmptying(emptying, isBooked, turn);
            return true;
        }

        return false;
    }

    private void SettleFall(int playerId, LyingBackpack left, bool isBooked, uint turn)
    {
        var isHere = members.TryGetValue(playerId, out var member);
        if (!isBooked)
        {
            if (isHere)
            {
                member!.LedgerFrom = turn;
            }

            return;
        }

        backpacks.Leave(left, turn);
        groundChanged = true;
        foreach (var thing in left.Things)
        {
            changedAt[thing] = turn;
        }

        if (isHere)
        {
            member!.Lose(left.Ore, left.Things, turn);
            Wake(playerId, member);
        }
    }

    /// <summary>
    /// Who has woken since the last call, each once, with what it is to be told in this order: that it is up, and the way to its
    /// backpack; the put-back to where it stands now, before anything else that is told of the new place; and what it has on it.
    /// It is told here, by the cell that woke it: the next one knows the way only when the ledger has spoken, and until then its
    /// player would stand in the outpost and read that help is on its way.
    /// </summary>
    /// <returns>Each player's three messages.</returns>
    public IReadOnlyList<(int PlayerId, DistressNow Up, PutBack Place, BackpackNow Backpack)> WokenToTell()
    {
        List<(int PlayerId, DistressNow Up, PutBack Place, BackpackNow Backpack)> told = [];
        foreach (var playerId in woken)
        {
            if (members.TryGetValue(playerId, out var member))
            {
                var up = member.DistressTold = DistressOf(playerId, member);
                told.Add((playerId, up, new PutBack(member.LastTurn ?? 0, member.State), BackpackOf(playerId)!));
            }
        }

        woken.Clear();
        return told;
    }

    // Up again in the outpost, whole, and judged from there. It holds a mark on nobody: that was let go when it was downed.
    private void Wake(int playerId, Member member)
    {
        member.Wake(DistressSignal.WakesAt(playerId));
        woken.Add(playerId);
        Decide(playerId, member);
    }

    // The turn a member that is down wakes in: some time after its call, and after its fall when it does not call. One who has
    // just come here down is not in a turn of falls yet.
    private uint WakesAt(Member member) =>
        Math.Min((member.DownedAt ?? Turn) + AloneTurns, member.CalledAt is { } called ? called + HelpTurns : uint.MaxValue);

    // Whoever is down where one gets up again waits for that and cannot be harmed: nobody marks it, keeps a lock on it or shoots
    // at it, so that it is not in the way of those who can. A member, a bridge and a shadow all say how their body is.
    private bool IsOutOfAim(Other other) => GetsUpHere && (BodyState)other.Body == BodyState.Downed;

    // Whether a player is a member that is down, in a world where one gets up again: it does nothing but wait.
    private bool LiesDown(int playerId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Member? member)
    {
        member = null;
        return GetsUpHere && members.TryGetValue(playerId, out member) && member.Condition.Body == BodyState.Downed;
    }

    // Whether a thing is worn on the body: it stays on one who falls. What is in the hands does not.
    private static bool IsWorn(Gear gear, int thingId) => PlaceIn(gear, thingId) is var place and not GearPlace.None && GearPlaces.GroupOf(place) != GearGroup.Hands;

    // What lies near enough to be seen: the things that can be picked up, and the backpacks, which cannot.
    private IEnumerable<(int Id, int XCm, int ZCm, CrateRecipe Recipe)> LyingAbout =>
        groundThings.Concat(backpacks.Lying.Select(b => (b.Id, b.XCm, b.ZCm, Backpacks.Recipe)));

    // The ledger's answer to where the things are, for the backpacks; and that it has spoken of every member since it came.
    private void TakeBackpacks(ThingsReply reply, uint askedTurn)
    {
        if (!HasDistress || reply.Holdings is null)
        {
            return;
        }

        groundChanged |= backpacks.Take(reply, askedTurn, id => falls.Values.Any(f => f.Left.Id == id) || emptyings.Values.Any(e => e.Backpack == id));
        foreach (var member in members.Values)
        {
            member.LedgerAt = askedTurn;
        }
    }

    private sealed partial class Member
    {
        /// <summary>The turn it was first seen down in; null while it is up, but in a trial it stays until all are whole.</summary>
        public uint? DownedAt { get; set; }

        /// <summary>The turn it called for help in; null when it has not.</summary>
        public uint? CalledAt { get; set; }

        /// <summary>The turn the last ledger answer that this cell took was asked in; null before the first since it came.</summary>
        public uint? LedgerAt { get; set; }

        /// <summary>Only an answer asked in this turn or later says what it has: the turn after it came here, or the one its fall was refused in.</summary>
        public uint LedgerFrom { get; set; }

        /// <summary>Since when it is down, and has called, as another server or its save told.</summary>
        public void SetFall(HandOver from) => (DownedAt, CalledAt) = (from.DownedAt == 0 ? null : from.DownedAt, from.CalledAt == 0 ? null : from.CalledAt);

        /// <summary>What was on it lies in a backpack now.</summary>
        public void Lose(int ore, IReadOnlyList<int> things, uint turn)
        {
            foreach (var thing in things)
            {
                Carried.Remove(thing);
                Gear.Forget(thing);
            }

            Ore = Math.Max(0, Ore - ore);
            HoldingsAt = turn;
        }

        /// <summary>It stands whole in another place, having gone nowhere: the client's turns go on.</summary>
        public void Wake((int XCm, int ZCm) at)
        {
            State = new State(at.XCm, at.ZCm, DistressSignal.HeadingCentiDegrees);
            Previous = null;
            Condition = Condition.Fresh;
            (DownedAt, CalledAt) = (null, null);
            ForgetAll();
            ShutBeside();
        }
    }
}
