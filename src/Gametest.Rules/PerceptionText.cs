using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words at the top of the match's screen about how another player takes in the own player.</summary>
public static class PerceptionText
{
    /// <summary>
    /// "Player 2 hears you" and the like, for the other at preset place <paramref name="place"/>; an empty string
    /// for place 0 (not known) or a perception byte that is not a <see cref="Perception"/>.
    /// </summary>
    public static string PerceptionLine(byte noticesYou, byte place)
    {
        if (place == 0)
        {
            return "";
        }

        return (Perception)noticesYou switch
        {
            Perception.NotNoticed => $"Player {place} does not notice you",
            Perception.Heard => $"Player {place} hears you",
            Perception.Seen => $"Player {place} sees you",
            _ => "",
        };
    }

    /// <summary>
    /// "Lock on Player 2: 37 %", the own lock in whole percent on the other at preset place <paramref name="place"/>;
    /// an empty string for place 0 (not known).
    /// </summary>
    public static string LockLine(byte yourLock, byte place) =>
        place == 0 ? "" : $"Lock on Player {place}: {yourLock} %";

    /// <summary>
    /// The line for the screen: of <paramref name="others"/> with a known place and something in
    /// <paramref name="shown"/>, the one that notices most, and of those the lowest place; empty when there is none.
    /// </summary>
    public static string Line(IReadOnlyDictionary<int, Perception> shown, IEnumerable<Other> others)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(others);
        var chosen = others
            .Where(o => o.Place != 0 && shown.ContainsKey(o.PlayerId))
            .Select(o => (o.Place, Perception: shown[o.PlayerId]))
            .OrderByDescending(o => o.Perception)
            .ThenBy(o => o.Place)
            .FirstOrDefault();
        return chosen.Place == 0 ? "" : PerceptionLine((byte)chosen.Perception, chosen.Place);
    }
}
