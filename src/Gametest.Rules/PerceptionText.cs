using Gametest.Logic;
using Gametest.Rules.Gui;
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
            Perception.NotNoticed => $"{GuiWords.NameFirst(place)} does not notice you",
            Perception.Heard => $"{GuiWords.NameFirst(place)} hears you",
            Perception.Seen => $"{GuiWords.NameFirst(place)} sees you",
            _ => "",
        };
    }

    /// <summary>
    /// "Lock on Player 2: 37 % · suit 60", the own lock in whole percent on the other at preset place
    /// <paramref name="place"/>, and that other's suit; an empty string for place 0 (not known).
    /// </summary>
    public static string LockLine(byte yourLock, byte place, byte suit) =>
        place == 0 ? "" : $"Lock on {GuiWords.NameOf(place)}: {yourLock} % · suit {suit}";

    /// <summary>
    /// The own condition at the bottom left: "Suit 60", and for a body that is not healthy "Suit 0 · damaged" or
    /// "Suit 0 · downed"; <paramref name="body"/> is a <see cref="BodyState"/> as a byte, and an unknown one shows
    /// only the suit.
    /// </summary>
    public static string SuitLine(byte suit, byte body) => (BodyState)body switch
    {
        BodyState.Damaged => $"Suit {suit} · damaged",
        BodyState.Downed => $"Suit {suit} · downed",
        _ => $"Suit {suit}",
    };

    /// <summary>"Hit: -40", the flash for a hit on the own player of this damage, and in a fight "Hit"; an empty string for no damage.</summary>
    /// <param name="damage">What it took of the suit.</param>
    /// <param name="inFight">Whether the world has a fight, where no figure of a hit is shown.</param>
    public static string HitLine(byte damage, bool inFight = false) => damage == 0 ? "" : inFight ? "Hit" : $"Hit: -{damage}";

    /// <summary>
    /// The helmet's warning of a lock on the own player: "Someone is locking you" for a simple helmet (byte 0), and
    /// "Locked from the west, 60 m, 34 %" for a sensor helmet (byte 1), where the direction is
    /// <see cref="Helmet.Compass"/> of the locker's offset (<paramref name="dxCm"/>, <paramref name="dzCm"/>, the
    /// locker minus the own player) and the distance is the straight-line distance rounded to the nearest whole metre,
    /// a half metre up. An empty string for a <paramref name="warnPercent"/> of 0 (no warning) or an unknown helmet byte.
    /// </summary>
    public static string WarningLine(byte helmet, byte warnPercent, int dxCm, int dzCm)
    {
        if (warnPercent == 0)
        {
            return "";
        }

        switch ((HelmetKind)helmet)
        {
            case HelmetKind.Simple:
                return "Someone is locking you";
            case HelmetKind.Sensor:
                var cm = Math.Sqrt(((double)dxCm * dxCm) + ((double)dzCm * dzCm));
                var metres = (long)Math.Round(cm / 100.0, MidpointRounding.AwayFromZero);
                return $"Locked from the {Helmet.Compass(dxCm, dzCm)}, {metres} m, {warnPercent} %";
            default:
                return "";
        }
    }

    /// <summary>
    /// The warning for the screen: of <paramref name="others"/>, the one whose lock on the own player is strongest
    /// (the highest <see cref="Other.WarnPercent"/>), and of those the lowest place, then the lowest id; its
    /// <see cref="WarningLine"/> from the own state <paramref name="own"/> to that other's state. Empty when none warns.
    /// </summary>
    public static string Warning(byte helmet, State own, IEnumerable<Other> others)
    {
        ArgumentNullException.ThrowIfNull(others);
        var chosen = others
            .Where(o => o.WarnPercent > 0)
            .OrderByDescending(o => o.WarnPercent)
            .ThenBy(o => o.Place)
            .ThenBy(o => o.PlayerId)
            .FirstOrDefault();
        return chosen is null
            ? ""
            : WarningLine(helmet, chosen.WarnPercent, chosen.State.XCm - own.XCm, chosen.State.ZCm - own.ZCm);
    }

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
