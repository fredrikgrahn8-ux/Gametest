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

    private readonly SortedDictionary<int, Member> members = [];
    private readonly SortedDictionary<int, (Other[] Players, uint Turn)> shadows = [];

    // Players expected to be taken up from their next state, after their cells came here from a fallen server.
    private readonly HashSet<int> expected = [];

    // Released players, still shown at their last state until a neighbour's shadows name them, so no one sees a gap.
    // Turn is the tick it was released at, which its lifetime counts from; LastTurn is the client's last turn;
    // HandedOver is the state the player was handed over with.
    private readonly SortedDictionary<int, (State State, uint Turn, uint? LastTurn, State HandedOver)> bridges = [];

    /// <summary>The turn of the last tick.</summary>
    public uint Turn { get; private set; }

    /// <summary>Each own player and its latest state, by id.</summary>
    public IReadOnlyList<(int PlayerId, State State)> Members => [.. members.Select(m => (m.Key, m.Value.State))];

    /// <summary>Adds a new player at the place the world module gave it.</summary>
    public Welcome Join(int playerId, State place, string serverCommit)
    {
        Add(playerId, new Member(place, null));
        return new Welcome(playerId, Turn, place, serverCommit);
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
    /// a member with this state and turn, and no one is welcomed. Other unknown players are ignored.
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

            Add(playerId, new Member(message.State, message.Turn));
            return UpdateResult.TakenUp;
        }

        if (member.LastTurn is { } last && message.Turn < last)
        {
            return UpdateResult.Ignored;
        }

        member.LastTurn = message.Turn;
        member.State = message.State;
        return UpdateResult.Updated;
    }

    /// <summary>Removes a player, or forgets an expected one, and returns the leave message for each remaining player.</summary>
    public IReadOnlyList<(int PlayerId, PlayerLeft Message)> Leave(int playerId)
    {
        expected.Remove(playerId);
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
    /// neighbour's shadows list it, or for <see cref="BridgeLifetimeTurns"/> turns.
    /// </summary>
    public HandOver? Release(int playerId)
    {
        if (!members.Remove(playerId, out var member))
        {
            return null;
        }

        bridges[playerId] = (member.State, Turn, member.LastTurn, member.State);
        return new HandOver(playerId, member.State, member.LastTurn);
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

    /// <summary>Takes over a player from another cell server, with the state and last turn it had there.</summary>
    public void Adopt(HandOver handOver)
    {
        ArgumentNullException.ThrowIfNull(handOver);
        Add(handOver.PlayerId, new Member(handOver.State, handOver.LastTurn));
    }

    /// <summary>
    /// Replaces the shadows from <paramref name="fromServer"/>, received at <paramref name="turn"/>. A shadow ends
    /// the player's bridge, unless the bridge has moved since the hand-over and the shadow still shows the state
    /// the player was handed over with: the new owner has not yet had a newer state, and the bridge has.
    /// </summary>
    public void SetShadows(int fromServer, Other[] players, uint turn)
    {
        ArgumentNullException.ThrowIfNull(players);
        shadows[fromServer] = ([.. players], turn);
        foreach (var player in players)
        {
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
            bridges[player.PlayerId] = (player.State, Turn, null, player.State);
        }
    }

    /// <summary>
    /// Sets the turn the host gives, drops shadows more than <see cref="ShadowLifetimeTurns"/> turns old and bridges
    /// more than <see cref="BridgeLifetimeTurns"/> turns old, and returns, for each own player, the other own
    /// players, the bridges and the live shadows. Each id is listed once: an own player before a bridge, a bridge
    /// before a shadow.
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

        Other[] seen =
        [
            .. members.Select(m => new Other(m.Key, m.Value.State)),
            .. bridges.Select(b => new Other(b.Key, b.Value.State)),
            .. shadows.Values.SelectMany(s => s.Players),
        ];
        seen = [.. seen.DistinctBy(o => o.PlayerId)];
        return [.. members.Keys.Select(id => (id, new WorldState(turn, [.. seen.Where(o => o.PlayerId != id)])))];
    }

    private void Add(int playerId, Member member)
    {
        if (!members.TryAdd(playerId, member))
        {
            throw new InvalidOperationException($"Player {playerId} is already in the cell.");
        }

        bridges.Remove(playerId);
        expected.Remove(playerId);
    }

    private sealed class Member(State state, uint? lastTurn)
    {
        public State State { get; set; } = state;

        public uint? LastTurn { get; set; } = lastTurn;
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
