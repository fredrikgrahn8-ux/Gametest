using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>What a client is to do after a <see cref="WorldState"/>: show these others, remove these ids.</summary>
public sealed record RosterChange(IReadOnlyList<Other> Show, IReadOnlyList<int> Remove)
{
    public static RosterChange None { get; } = new([], []);
}

/// <summary>
/// Keeps the client's picture of the other players straight when unreliable world states and reliable
/// departures arrive in any order. Player ids are never reused, so a departed id is never shown again.
/// </summary>
public sealed class Roster(int ownId)
{
    private readonly HashSet<int> _present = [];
    private readonly HashSet<int> _departed = [];
    private uint? _lastTurn;

    /// <summary>
    /// Takes a world state, or a later snapshot of the same turn (a further chunk of it), and says what to show and
    /// remove; a world state of an older turn changes nothing.
    /// </summary>
    public RosterChange Apply(WorldState world)
    {
        if (_lastTurn is { } last && world.Turn < last)
        {
            return RosterChange.None;
        }

        _lastTurn = world.Turn;
        var show = world.Others
            .Where(o => o.PlayerId != ownId && !_departed.Contains(o.PlayerId))
            .ToList();
        var listed = show.Select(o => o.PlayerId).ToHashSet();
        var remove = _present.Where(id => !listed.Contains(id)).ToList();
        _present.ExceptWith(remove);
        _present.UnionWith(listed);
        return new RosterChange(show, remove);
    }

    /// <summary>Records a departure; true when the player was shown and so has to be removed.</summary>
    public bool Leave(int playerId)
    {
        _departed.Add(playerId);
        return _present.Remove(playerId);
    }
}
