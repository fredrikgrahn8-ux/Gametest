using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The authoritative world state of one cell server's players, and read copies (shadows) of its neighbours'
/// players near the border, without a network. Not thread-safe: the cell server calls it from one loop.
/// </summary>
public sealed class Cell
{
    /// <summary>
    /// A neighbour's shadows are dropped when they are more than this many turns older than the tick. A live
    /// neighbour sends its list every turn, an empty one too, so a shadow that has left goes at once by replacement;
    /// this only ends the last shadows of a neighbour that has gone silent. They are held, standing still, while the
    /// registry waits to replace it (<see cref="Registry.ReplaceAfter"/>, 3 s, from its last report, which can be one
    /// report interval, 1 s, older than its last shadows), and the cell server drops them when the map says it was
    /// replaced (<see cref="DropShadowsOf"/>). 5 s leaves a second for the news to come; the bound remains for a
    /// silent server the registry never replaces, such as one that never registered or a world module that is gone.
    /// </summary>
    public const uint ShadowLifetimeTurns = 50;

    /// <summary>
    /// A neighbour whose last shadows are more than this many turns older than the turn is silent, and no player is
    /// handed to it (<see cref="Leavers"/>). A live neighbour sends its shadows every turn, an empty list too, so its
    /// shadows are normally 0 or 1 turn old. A neighbour that pauses for longer, such as for garbage collection, only
    /// delays a hand-over: the player stays a member here, owned and reported.
    /// </summary>
    public const uint SilentAfterTurns = 3;

    /// <summary>A released player's bridge ends after this many turns.</summary>
    public const uint BridgeLifetimeTurns = 5;

    /// <summary>
    /// A shadow's movement is taken from its speed over at least this many turns, a second: a shadow comes once a
    /// server turn, holding the client's latest state, and the client counts 15 turns a second to the server's 10, so
    /// over one turn a walking body seems to move one or two client turns' way, and could seem to run. Until a second
    /// of a shadow has come it is still, or, for a player handed over from here, as it moved when it was released.
    /// </summary>
    public const uint ShadowSpeedSpanTurns = 10;

    private const int ServerTurnsPerSecond = 1000 / TurnClock.TurnMilliseconds;

    private readonly SortedDictionary<int, Member> members = [];
    private readonly SortedDictionary<int, (Other[] Players, uint Turn)> shadows = [];

    // How each shadowed player moves, by id, from the shadows' states as they came.
    private readonly Dictionary<int, ShadowTrack> tracks = [];

    // Each marking member's lock, by the marker's id: the target's id and the quality in tenths of a percent.
    private readonly SortedDictionary<int, (int Target, int Quality)> locks = [];

    // Players expected to be taken up from their next state, after their cells came here from a fallen server.
    private readonly HashSet<int> expected = [];

    // Released players, still shown at their last state until a neighbour's shadows name them, so no one sees a gap.
    // Turn is the tick it was released at, which its lifetime counts from; LastTurn is the client's last turn;
    // HandedOver is the state the player was handed over with; Place is the player's preset place number, 0 unknown;
    // Movement is how it moved when it was released, which a lock on it, and its first shadow here, go on with;
    // Helmet is its helmet, which a lock on it climbs by.
    private readonly SortedDictionary<int, (State State, uint Turn, uint? LastTurn, State HandedOver, byte Place, Movement Movement, HelmetKind Helmet)> bridges = [];

    /// <summary>The turn of the last tick.</summary>
    public uint Turn { get; private set; }

    /// <summary>Each own player and its latest state, by id.</summary>
    public IReadOnlyList<(int PlayerId, State State)> Members => [.. members.Select(m => (m.Key, m.Value.State))];

    /// <summary>
    /// Each own player as a read copy for a neighbour: its latest state, its place number, its helmet, and the lock it
    /// holds, if any, as it stands after the last tick: the target's id and the quality in tenths.
    /// </summary>
    public IReadOnlyList<Other> Copies => [.. members.Select(m => Copy(m.Key, m.Value))];

    /// <summary>
    /// Adds a new player at the place the world module gave it, with the place's number in the preset, counted from 1
    /// (0 when it is not known), and its helmet, which the welcome tells it.
    /// </summary>
    public Welcome Join(int playerId, State place, string serverCommit, byte placeNumber = 0, HelmetKind helmet = HelmetKind.Simple)
    {
        Add(playerId, new Member(place, null, placeNumber, helmet));
        return new Welcome(playerId, Turn, place, serverCommit, (byte)helmet);
    }

    /// <summary>
    /// Expects a player whose cells came to this server from a fallen one: its next state makes it a member
    /// (see <see cref="Update"/>). Expecting a member, or a player already expected, changes nothing.
    /// </summary>
    public void Expect(int playerId)
    {
        if (!members.ContainsKey(playerId))
        {
            expected.Add(playerId);
        }
    }

    /// <summary>
    /// Takes a player's state; older turns are ignored. An unknown player that is expected is taken up: it becomes
    /// a member with this state and turn, and no one is welcomed; it keeps the place number and the helmet its bridge
    /// had, if any (else 0 and simple).
    /// Other unknown players are ignored.
    /// </summary>
    public UpdateResult Update(int playerId, PlayerState message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!members.TryGetValue(playerId, out var member))
        {
            if (!expected.Remove(playerId))
            {
                return UpdateResult.Ignored;
            }

            var (place, helmet) = bridges.TryGetValue(playerId, out var bridge) ? (bridge.Place, bridge.Helmet) : ((byte)0, HelmetKind.Simple);
            Add(playerId, new Member(message.State, message.Turn, place, helmet));
            return UpdateResult.TakenUp;
        }

        if (member.LastTurn is { } last && message.Turn < last)
        {
            return UpdateResult.Ignored;
        }

        member.Take(message.State, message.Turn);
        return UpdateResult.Updated;
    }

    /// <summary>Removes a player, or forgets an expected one, and returns the leave message for each remaining player.</summary>
    public IReadOnlyList<(int PlayerId, PlayerLeft Message)> Leave(int playerId)
    {
        expected.Remove(playerId);
        locks.Remove(playerId);
        if (!members.Remove(playerId))
        {
            return [];
        }

        var message = new PlayerLeft(playerId);
        return [.. members.Keys.Select(id => (id, message))];
    }

    /// <summary>
    /// The members that <paramref name="server"/> is to hand over at <paramref name="turn"/>, each with the cell
    /// server that owns its place by <paramref name="partition"/>, with the inertia band, in order. A member whose
    /// owner is silent (<see cref="Hears"/>) stays: a hand-over sent to a frozen server waits in its inbox, and if the
    /// server is replaced meanwhile the player is owned by no one, and stays so, as its route never switched. Kept
    /// here, it is still owned, and leaves once the owner is heard again or its cells have gone to another server.
    /// This narrows the loss and does not cure it: a hand-over already released, or held for an accepted report
    /// (through Stale verdicts too), when its target freezes is still sent and still lost the same way. The cure is
    /// for the gateway to re-home a hand-over in flight to a server it moves away from at a replacement.
    /// </summary>
    public IReadOnlyList<(int PlayerId, int Owner)> Leavers(Partition partition, int server, uint turn) =>
        [.. Outside(partition, server).Where(l => Hears(l.Owner, turn))];

    /// <summary>
    /// The members kept back at <paramref name="turn"/>: each stands in the cells of a silent server, by
    /// <paramref name="partition"/> with the inertia band, and is not handed over (<see cref="Leavers"/>).
    /// </summary>
    public IReadOnlyList<(int PlayerId, int Owner)> KeptBack(Partition partition, int server, uint turn) =>
        [.. Outside(partition, server).Where(l => !Hears(l.Owner, turn))];

    private IEnumerable<(int PlayerId, int Owner)> Outside(Partition partition, int server)
    {
        ArgumentNullException.ThrowIfNull(partition);
        return members
            .Select(m => (PlayerId: m.Key, Owner: partition.OwnerWithInertia(server, m.Value.State.XCm, m.Value.State.ZCm)))
            .Where(l => l.Owner != server);
    }

    /// <summary>
    /// Whether <paramref name="server"/>'s shadows have come within <see cref="SilentAfterTurns"/> turns of
    /// <paramref name="turn"/>.
    /// </summary>
    public bool Hears(int server, uint turn) =>
        shadows.TryGetValue(server, out var last) && (turn <= last.Turn || turn - last.Turn <= SilentAfterTurns);

    /// <summary>
    /// Removes a player that another cell server takes over, without telling anyone it left, and returns its
    /// whole state; null for an unknown player. The others keep seeing it at its last state (a bridge) until a
    /// neighbour's shadows list it, or for <see cref="BridgeLifetimeTurns"/> turns. Its lock, if it had one, is
    /// dropped: a lock does not go with a hand-over.
    /// </summary>
    public HandOver? Release(int playerId)
    {
        if (!members.Remove(playerId, out var member))
        {
            return null;
        }

        locks.Remove(playerId);

        bridges[playerId] = (member.State, Turn, member.LastTurn, member.State, member.Place, HowMoves(member), member.Helmet);
        return new HandOver(playerId, member.State, member.LastTurn, Place: member.Place, Helmet: (byte)member.Helmet);
    }

    /// <summary>
    /// Moves a released player's bridge to a state its client sent after the release, which the cell server also
    /// forwards to the new owner; older turns, and players without a bridge, are ignored. The bridge's lifetime
    /// still counts from the release.
    /// </summary>
    public void UpdateBridge(int playerId, PlayerState message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!bridges.TryGetValue(playerId, out var bridge) || (bridge.LastTurn is { } last && message.Turn < last))
        {
            return;
        }

        bridges[playerId] = bridge with { State = message.State, LastTurn = message.Turn };
    }

    /// <summary>
    /// Keeps a released player's bridge while its hand-over waits to be sent: its lifetime counts again from
    /// <paramref name="turn"/>. A player without a bridge is ignored.
    /// </summary>
    public void KeepBridge(int playerId, uint turn)
    {
        if (bridges.TryGetValue(playerId, out var bridge))
        {
            bridges[playerId] = bridge with { Turn = turn };
        }
    }

    /// <summary>
    /// A held hand-over as it stands when it is sent: with the bridge's latest state and client turn, which become
    /// the state the player was handed over with. Without a bridge it is returned unchanged.
    /// </summary>
    public HandOver Latest(HandOver handOver)
    {
        ArgumentNullException.ThrowIfNull(handOver);
        if (!bridges.TryGetValue(handOver.PlayerId, out var bridge))
        {
            return handOver;
        }

        bridges[handOver.PlayerId] = bridge with { HandedOver = bridge.State };
        return handOver with { State = bridge.State, LastTurn = bridge.LastTurn };
    }

    /// <summary>Takes over a player from another cell server, with the state, last turn, place number and helmet it had there.</summary>
    public void Adopt(HandOver handOver)
    {
        ArgumentNullException.ThrowIfNull(handOver);
        Add(handOver.PlayerId, new Member(handOver.State, handOver.LastTurn, handOver.Place, (HelmetKind)handOver.Helmet));
    }

    /// <summary>
    /// Replaces the shadows from <paramref name="fromServer"/>, received at <paramref name="turn"/>. A shadow ends
    /// the player's bridge, unless the bridge has moved since the hand-over and the shadow still shows the state
    /// the player was handed over with: the new owner has not yet had a newer state, and the bridge has. Each
    /// shadow's state is also taken for its movement (<see cref="ShadowSpeedSpanTurns"/>); a second copy of a player
    /// in the same turn is not.
    /// </summary>
    public void SetShadows(int fromServer, Other[] players, uint turn)
    {
        ArgumentNullException.ThrowIfNull(players);
        shadows[fromServer] = ([.. players], turn);
        foreach (var player in players)
        {
            if (!tracks.TryGetValue(player.PlayerId, out var track))
            {
                // A player handed over from here goes on as it moved, not still, while its first second of shadows comes.
                track = new ShadowTrack(bridges.TryGetValue(player.PlayerId, out var released) ? released.Movement : Movement.Still);
                tracks[player.PlayerId] = track;
            }

            track.Take(player.State, turn);
            if (bridges.TryGetValue(player.PlayerId, out var bridge)
                && bridge.State != bridge.HandedOver
                && player.State == bridge.HandedOver)
            {
                continue;
            }

            bridges.Remove(player.PlayerId);
        }
    }

    /// <summary>
    /// Drops the shadows from a server that was replaced. Each of its players that is not a member here stays at
    /// its last state as a bridge for <see cref="BridgeLifetimeTurns"/> turns, so a player whose cells came here is
    /// not gone for a turn before its next state takes it up; a player that left meanwhile goes then.
    /// </summary>
    public void DropShadowsOf(int server)
    {
        if (!shadows.Remove(server, out var dropped))
        {
            return;
        }

        foreach (var player in dropped.Players.Where(p => !members.ContainsKey(p.PlayerId) && !bridges.ContainsKey(p.PlayerId)))
        {
            bridges[player.PlayerId] = (player.State, Turn, null, player.State, player.Place, tracks[player.PlayerId].Movement, (HelmetKind)player.Helmet);
        }
    }

    /// <summary>
    /// Sets the turn the host gives, drops shadows more than <see cref="ShadowLifetimeTurns"/> turns old and bridges
    /// more than <see cref="BridgeLifetimeTurns"/> turns old, steps each lock once at the target's helmet's rate
    /// (<see cref="SensorLock.Step(int, Movement, int, HelmetKind)"/>), and returns, for each own player, the other own
    /// players, the bridges and the live shadows. Each id is listed once: an own player before a bridge, a bridge
    /// before a shadow. Each other carries its place number, how it takes in the receiver: by the receiver's movement
    /// (<see cref="MovementOf"/>) and the distance between them (<see cref="Signature.Perceive"/>), when the receiver
    /// has marked it, that it is marked and the receiver's lock in whole percent, and, when it holds a lock on the
    /// receiver that has reached the receiver's helmet's threshold (<see cref="Helmet.Warns"/>), that lock in whole
    /// percent as the warning. A shadow's lock is as its own cell last sent it.
    /// A lock whose target is gone or beyond <see cref="SensorLock.MarkRangeCm"/> is dropped for good.
    /// </summary>
    public IReadOnlyList<(int PlayerId, WorldState Message)> Tick(uint turn)
    {
        Turn = turn;
        foreach (var server in shadows.Where(s => turn > s.Value.Turn && turn - s.Value.Turn > ShadowLifetimeTurns).Select(s => s.Key).ToList())
        {
            shadows.Remove(server);
        }

        foreach (var id in bridges.Where(b => turn > b.Value.Turn && turn - b.Value.Turn > BridgeLifetimeTurns).Select(b => b.Key).ToList())
        {
            bridges.Remove(id);
        }

        var shadowed = shadows.Values.SelectMany(s => s.Players).Select(p => p.PlayerId).ToHashSet();
        foreach (var id in tracks.Keys.Where(id => !shadowed.Contains(id)).ToList())
        {
            tracks.Remove(id);
        }

        StepLocks(Seen());

        // Seen again after the step, so an own locker's lock on a receiver is the one just stepped.
        var seen = Seen();
        return [.. members.Select(m => (m.Key, new WorldState(turn, [.. Perceived(m.Key, m.Value, seen)])))];
    }

    /// <summary>
    /// Marks, for a member, the nearest other within <see cref="SensorLock.MarkRangeCm"/>: an own player, a bridge or
    /// a shadow, the lowest id when two are as near, and starts a lock on it at 0. Returns the target's id; null, and
    /// nothing changes, for a member that already has a lock, a player that is not a member, or no one within range.
    /// </summary>
    public int? Mark(int markerId)
    {
        if (!members.TryGetValue(markerId, out var marker) || locks.ContainsKey(markerId))
        {
            return null;
        }

        var inRange = Seen()
            .Where(o => o.PlayerId != markerId)
            .Select(o => (o.PlayerId, Distance: DistanceCm(marker.State, o.State)))
            .Where(o => SensorLock.InMarkRange(o.Distance))
            .ToList();
        if (inRange.Count == 0)
        {
            return null;
        }

        var target = inRange.MinBy(o => (o.Distance, o.PlayerId)).PlayerId;
        locks[markerId] = (target, 0);
        return target;
    }

    /// <summary>Lets go of a player's mark: its lock is gone at once. Returns whether there was one.</summary>
    public bool ClearMark(int markerId) => locks.Remove(markerId);

    /// <summary>
    /// How a member moves, from its speed between its last two states: a member with one state is still, and so is
    /// one that jumped (<see cref="Signature.MovementFromSpeed"/>).
    /// </summary>
    public Movement MovementOf(int playerId) =>
        members.TryGetValue(playerId, out var member) ? HowMoves(member) : throw new KeyNotFoundException($"Player {playerId} is not in the cell.");

    /// <summary>
    /// The speed in centimetres per second, rounded, of a body that went from <paramref name="from"/> to
    /// <paramref name="to"/> in <paramref name="turns"/> client turns (more than 0), at
    /// <see cref="Protocol.Protocol.ClientTurnsPerSecond"/>. A speed past <see cref="int.MaxValue"/> is
    /// <see cref="int.MaxValue"/>.
    /// </summary>
    public static int SpeedCmPerSecond(State from, State to, uint turns) =>
        Speed(from, to, turns, Protocol.Protocol.ClientTurnsPerSecond);

    private static int Speed(State from, State to, uint turns, int turnsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfZero(turns);
        var speed = Math.Round(Distance(from, to) * turnsPerSecond / turns);
        return speed >= int.MaxValue ? int.MaxValue : (int)speed;
    }

    /// <summary>The distance on the ground plane in centimetres, rounded; past <see cref="int.MaxValue"/> it is <see cref="int.MaxValue"/>.</summary>
    public static int DistanceCm(State a, State b)
    {
        var distance = Math.Round(Distance(a, b));
        return distance >= int.MaxValue ? int.MaxValue : (int)distance;
    }

    private static double Distance(State a, State b)
    {
        double dx = (long)a.XCm - b.XCm;
        double dz = (long)a.ZCm - b.ZCm;
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    private static Movement HowMoves(Member member) =>
        member.Previous is { } previous && member.LastTurn is { } last
            ? Signature.MovementFromSpeed(SpeedCmPerSecond(previous.State, member.State, last - previous.Turn))
            : Movement.Still;

    private IEnumerable<Other> Perceived(int playerId, Member receiver, Other[] seen)
    {
        var movement = HowMoves(receiver);
        var held = locks.TryGetValue(playerId, out var mark) ? mark : ((int Target, int Quality)?)null;
        return seen
            .Where(o => o.PlayerId != playerId)
            .Select(o => o with
            {
                NoticesYou = (byte)Signature.Perceive(movement, DistanceCm(receiver.State, o.State)),
                YourLock = o.PlayerId == held?.Target ? (byte)(held.Value.Quality / 10) : (byte)0,
                Marked = o.PlayerId == held?.Target,
                WarnPercent = o.LockTarget == playerId && Helmet.Warns(receiver.Helmet, o.LockQuality) ? (byte)(o.LockQuality / 10) : (byte)0,
                Helmet = 0,
                LockTarget = 0,
                LockQuality = 0,
            });
    }

    private Other Copy(int playerId, Member member)
    {
        var (target, quality) = locks.TryGetValue(playerId, out var held) ? held : (0, 0);
        return new Other(playerId, member.State, Place: member.Place, Helmet: (byte)member.Helmet, LockTarget: target, LockQuality: quality);
    }

    // The other own players, the bridges and the shadows, each id once: an own player before a bridge, a bridge
    // before a shadow.
    private Other[] Seen()
    {
        Other[] seen =
        [
            .. Copies,
            .. bridges.Select(b => new Other(b.Key, b.Value.State, Place: b.Value.Place, Helmet: (byte)b.Value.Helmet)),
            .. shadows.Values.SelectMany(s => s.Players),
        ];
        return [.. seen.DistinctBy(o => o.PlayerId)];
    }

    // Steps each lock once against its target as seen now; drops one whose target is gone or out of range. Every
    // marker is a member: a lock goes when its marker leaves or is released.
    private void StepLocks(Other[] seen)
    {
        var byId = seen.ToDictionary(o => o.PlayerId);
        foreach (var (markerId, (targetId, quality)) in locks.ToList())
        {
            if (!byId.TryGetValue(targetId, out var target))
            {
                locks.Remove(markerId);
                continue;
            }

            var distance = DistanceCm(members[markerId].State, target.State);
            if (!SensorLock.InMarkRange(distance))
            {
                locks.Remove(markerId);
                continue;
            }

            locks[markerId] = (targetId, SensorLock.Step(quality, MovementOfOther(targetId), distance, (HelmetKind)target.Helmet));
        }
    }

    // How another player moves: a member by its client turns, a bridge as it moved when released, a shadow by its track.
    private Movement MovementOfOther(int playerId) =>
        members.TryGetValue(playerId, out var member) ? HowMoves(member)
        : bridges.TryGetValue(playerId, out var bridge) ? bridge.Movement
        : tracks[playerId].Movement;

    private void Add(int playerId, Member member)
    {
        if (!members.TryAdd(playerId, member))
        {
            throw new InvalidOperationException($"Player {playerId} is already in the cell.");
        }

        bridges.Remove(playerId);
        expected.Remove(playerId);
    }

    /// <summary>A shadowed player's states as they came, a server turn each, and the movement they show.</summary>
    private sealed class ShadowTrack(Movement movement)
    {
        // The states from the newest that is at least ShadowSpeedSpanTurns old up to the latest, oldest first.
        private readonly List<(State State, uint Turn)> samples = [];

        /// <summary>How it moves; until a second of it has come, the movement it started with.</summary>
        public Movement Movement { get; private set; } = movement;

        /// <summary>Takes a state that came at a server turn; one at the same turn as the last, or older, is ignored.</summary>
        public void Take(State state, uint turn)
        {
            if (samples.Count > 0 && turn <= samples[^1].Turn)
            {
                return;
            }

            samples.Add((state, turn));
            while (samples.Count > 1 && turn - samples[1].Turn >= ShadowSpeedSpanTurns)
            {
                samples.RemoveAt(0);
            }

            var (oldest, since) = samples[0];
            if (turn - since >= ShadowSpeedSpanTurns)
            {
                Movement = Signature.MovementFromSpeed(Speed(oldest, state, turn - since, ServerTurnsPerSecond));
            }
        }
    }

    private sealed class Member(State state, uint? lastTurn, byte place, HelmetKind helmet)
    {
        public State State { get; private set; } = state;

        public uint? LastTurn { get; private set; } = lastTurn;

        /// <summary>The preset place number, counted from 1; 0 when it is not known.</summary>
        public byte Place { get; } = place;

        /// <summary>The helmet the player wears.</summary>
        public HelmetKind Helmet { get; } = helmet;

        /// <summary>The state before <see cref="State"/>, from an earlier client turn; null until there is one.</summary>
        public (State State, uint Turn)? Previous { get; private set; }

        /// <summary>
        /// Takes a state at a client turn no older than <see cref="LastTurn"/>. The current state becomes the previous
        /// one when the turn is newer; a state again at the same turn only replaces the current one.
        /// </summary>
        public void Take(State state, uint turn)
        {
            if (LastTurn is { } last && turn > last)
            {
                Previous = (State, last);
            }

            LastTurn = turn;
            State = state;
        }
    }
}

/// <summary>What <see cref="Cell.Update"/> made of a player's state.</summary>
public enum UpdateResult
{
    /// <summary>A member's state was taken.</summary>
    Updated,

    /// <summary>An older turn, or a player that is neither a member nor expected.</summary>
    Ignored,

    /// <summary>An expected player became a member with this state.</summary>
    TakenUp,
}
