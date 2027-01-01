using Gametest.Logic.Things;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Gui;

/// <summary>
/// Which names stand over heads and things with the quiet screen: only where they tell something. At arm's length one sees
/// who and what it is, and the card has the name of what is to be used.
/// </summary>
public static class NamesOver
{
    /// <summary>Nearer than this a player has no name over the head, in centimetres. The AI's first figure of 24 December 2026.</summary>
    public const int PlayerFromCm = 600;

    /// <summary>Whether a player has a name over the head. One who lies there or is leaving has it at arm's length too: how it is with them stands under it.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="playerId">The other player.</param>
    public static bool Player(ClientSees sees, int playerId)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return sees.Others.FirstOrDefault(o => o.Id == playerId) is not { } other || IsToldToLie(sees, other) || other.Leaves || Beyond(sees, other.XCm, other.ZCm, PlayerFromCm);
    }

    /// <summary>What stands over a player: the name, and how it is with one who lies there in a world where one can call for help, or whose body is about to go.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="playerId">The other player.</param>
    /// <param name="place">The player's place, 0 when it is not known.</param>
    public static string Of(ClientSees sees, int playerId, byte place)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var says = sees.Others.FirstOrDefault(o => o.Id == playerId) switch
        {
            { } other when IsToldToLie(sees, other) => GuiWords.LiesThere(other.Hands == HandsHold.Signal),
            { Leaves: true } => GuiWords.IsLeaving,
            _ => null,
        };
        return (place == 0 ? GuiWords.NameOf(place) : GuiWords.NameFirst(place)) + (says is null ? string.Empty : "\n" + says);
    }

    /// <summary>What the old screen has over a player: the number, which is all that it has of one, or who it is that keeps watch.</summary>
    /// <param name="playerId">The other player.</param>
    public static string OnTheOldScreen(int playerId) => playerId == Watch.Id ? GuiWords.NameOf(Watch.Place) : $"player {playerId}";

    // Only of one who is seen, as what they have in the hands is.
    private static bool IsToldToLie(ClientSees sees, OtherSeen other) => other is { LiesDown: true, Hands: not HandsHold.NotTold } && sees.Distress is { IsTold: true };

    /// <summary>Whether the silo has its name over it: until one is so near that the screen tells of its steps.</summary>
    /// <param name="sees">What the client knows.</param>
    public static bool Silo(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return !JobText.Shows(true, sees.XCm, sees.ZCm);
    }

    /// <summary>Whether a thing on the ground has its name over it: until it is in reach, where the card says what it is.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="xCm">Its east position in centimetres.</param>
    /// <param name="zCm">Its south position in centimetres.</param>
    public static bool Thing(ClientSees sees, int xCm, int zCm)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return Beyond(sees, xCm, zCm, Cell.PickUpReachCm);
    }

    private static bool Beyond(ClientSees sees, int xCm, int zCm, long cm)
    {
        var (dx, dz) = ((long)xCm - sees.XCm, (long)zCm - sees.ZCm);
        return (dx * dx) + (dz * dz) > cm * cm;
    }
}
