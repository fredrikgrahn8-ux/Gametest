using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// How each other player's notice of the own player is shown, steadied: a new <see cref="Other.NoticesYou"/> shows
/// only when it comes in two of that player's world states in a row, so a one-turn change, such as the turn a player
/// stands still to its new cell server after a hand-over, never shows. The first value for a player shows at once, and
/// a player missing from the world states for <see cref="ForgetAfterMs"/> is forgotten. Not thread-safe.
/// </summary>
public sealed class PerceptionShown
{
    /// <summary>A player not in any world state for this many milliseconds is forgotten.</summary>
    public const long ForgetAfterMs = 1000;

    private readonly Dictionary<int, Entry> players = [];

    /// <summary>
    /// Takes a world state received at <paramref name="atMs"/> and returns what to show for each other in it.
    /// Forgets players last in a world state <see cref="ForgetAfterMs"/> or more before.
    /// </summary>
    public IReadOnlyDictionary<int, Perception> Take(WorldState world, long atMs)
    {
        ArgumentNullException.ThrowIfNull(world);
        foreach (var gone in players.Where(p => atMs - p.Value.SeenAtMs >= ForgetAfterMs).Select(p => p.Key).ToList())
        {
            players.Remove(gone);
        }

        var shown = new Dictionary<int, Perception>();
        foreach (var other in world.Others)
        {
            var value = (Perception)other.NoticesYou;
            if (!players.TryGetValue(other.PlayerId, out var entry))
            {
                entry = new Entry(value);
                players[other.PlayerId] = entry;
            }
            else if (value == entry.Shown)
            {
                entry.Pending = null;
            }
            else if (value == entry.Pending)
            {
                entry.Shown = value;
                entry.Pending = null;
            }
            else
            {
                entry.Pending = value;
            }

            entry.SeenAtMs = atMs;
            shown[other.PlayerId] = entry.Shown;
        }

        return shown;
    }

    /// <summary>
    /// Marks the known players among <paramref name="playerIds"/> as still there at <paramref name="atMs"/> without
    /// counting a value for them, so an other that is still shown but sent rarely (once a second when far) is not
    /// forgotten between its world states. Unknown players are ignored.
    /// </summary>
    public void Keep(IEnumerable<int> playerIds, long atMs)
    {
        ArgumentNullException.ThrowIfNull(playerIds);
        foreach (var id in playerIds)
        {
            if (players.TryGetValue(id, out var entry))
            {
                entry.SeenAtMs = atMs;
            }
        }
    }

    /// <summary>What is shown for <paramref name="playerId"/>; null for a player not known or forgotten.</summary>
    public Perception? Of(int playerId) => players.TryGetValue(playerId, out var entry) ? entry.Shown : null;

    private sealed class Entry(Perception shown)
    {
        public Perception Shown { get; set; } = shown;

        public Perception? Pending { get; set; }

        public long SeenAtMs { get; set; }
    }
}
