using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The authoritative world state of one cell server's players, and read copies (shadows) of its neighbours'
/// players near the border, without a network. Not thread-safe: the cell server calls it from one loop.
/// </summary>
public sealed class Cell
{
    /// <summary>A neighbour's shadows are dropped when they are more than this many turns older than the tick.</summary>
    public const uint ShadowLifetimeTurns = 5;

    private readonly SortedDictionary<int, Member> members = [];
    private readonly SortedDictionary<int, (Other[] Players, uint Turn)> shadows = [];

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

    /// <summary>Takes a player's state; unknown players and older turns are ignored.</summary>
    public void Update(int playerId, PlayerState message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!members.TryGetValue(playerId, out var member))
        {
            return;
        }

        if (member.LastTurn is { } last && message.Turn < last)
        {
            return;
        }

        member.LastTurn = message.Turn;
        member.State = message.State;
    }

    /// <summary>Removes a player and returns the leave message for each remaining player.</summary>
    public IReadOnlyList<(int PlayerId, PlayerLeft Message)> Leave(int playerId)
    {
        if (!members.Remove(playerId))
        {
            return [];
        }

        var message = new PlayerLeft(playerId);
        return [.. members.Keys.Select(id => (id, message))];
    }

    /// <summary>
    /// Removes a player that another cell server takes over, without telling anyone it left, and returns its
    /// whole state; null for an unknown player. The others keep seeing it at its last state (a bridge) until a
    /// neighbour's shadows list it, or for <see cref="ShadowLifetimeTurns"/> turns.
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
    /// Sets the turn the host gives, drops shadows more than <see cref="ShadowLifetimeTurns"/> turns old, and
    /// returns, for each own player, the other own players, the bridges and the live shadows. Each id is listed
    /// once: an own player before a bridge, a bridge before a shadow.
    /// </summary>
    public IReadOnlyList<(int PlayerId, WorldState Message)> Tick(uint turn)
    {
        Turn = turn;
        foreach (var server in shadows.Where(s => turn > s.Value.Turn && turn - s.Value.Turn > ShadowLifetimeTurns).Select(s => s.Key).ToList())
        {
            shadows.Remove(server);
        }

        foreach (var id in bridges.Where(b => turn > b.Value.Turn && turn - b.Value.Turn > ShadowLifetimeTurns).Select(b => b.Key).ToList())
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
    }

    private sealed class Member(State state, uint? lastTurn)
    {
        public State State { get; set; } = state;

        public uint? LastTurn { get; set; } = lastTurn;
    }
}
