using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The authoritative world state of one area, without a network. Not thread-safe: the cell server
/// calls it from one loop.
/// </summary>
public sealed class Cell(Preset preset)
{
    private readonly SortedDictionary<int, Member> members = [];

    /// <summary>The number of turns the cell has run.</summary>
    public uint Turn { get; private set; }

    /// <summary>Adds a player at the lowest join index no present player holds.</summary>
    public Welcome Join(int playerId, string serverCommit)
    {
        if (members.ContainsKey(playerId))
        {
            throw new InvalidOperationException($"Player {playerId} is already in the cell.");
        }

        var taken = members.Values.Select(m => m.JoinIndex).ToHashSet();
        var index = 0;
        while (taken.Contains(index))
        {
            index++;
        }

        var place = preset.PlaceFor(index);
        members[playerId] = new Member(index, place);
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

    /// <summary>Advances the turn and returns, for each player, the others' latest state.</summary>
    public IReadOnlyList<(int PlayerId, WorldState Message)> Tick()
    {
        Turn++;
        return
        [
            .. members.Keys.Select(id => (id, new WorldState(
                Turn,
                [.. members.Where(m => m.Key != id).Select(m => new Other(m.Key, m.Value.State))])))
        ];
    }

    private sealed class Member(int joinIndex, State state)
    {
        public int JoinIndex { get; } = joinIndex;

        public State State { get; set; } = state;

        public uint? LastTurn { get; set; }
    }
}
