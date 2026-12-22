namespace Gametest.Logic.Things;

/// <summary>Where a tool is, for the words that tell the player. The values are fixed.</summary>
public enum ToolWhere : byte
{
    /// <summary>None of the kind is carried.</summary>
    NotPacked = 0,

    /// <summary>One is in the backpack.</summary>
    Packed = 1,

    /// <summary>One is on its way to the hand.</summary>
    ComingToHand = 2,

    /// <summary>One is in the tool hand.</summary>
    InHand = 3,
}

/// <summary>Finds where a tool of a kind is among what a member carries.</summary>
public static class ToolPacking
{
    /// <summary>
    /// <see cref="ToolWhere.InHand"/> when a carried thing of the kind is in the tool hand, else
    /// <see cref="ToolWhere.ComingToHand"/> when that kind is the one coming to the hand, else
    /// <see cref="ToolWhere.Packed"/> when one is in no place, else <see cref="ToolWhere.NotPacked"/>.
    /// </summary>
    public static ToolWhere Where(ThingKind tool, IReadOnlyList<(ThingKind Kind, GearPlace Place)> carried, ThingKind? comingToHand)
    {
        ArgumentNullException.ThrowIfNull(carried);
        if (carried.Any(c => c.Kind == tool && c.Place == GearPlace.Tool))
        {
            return ToolWhere.InHand;
        }

        if (comingToHand == tool)
        {
            return ToolWhere.ComingToHand;
        }

        return carried.Any(c => c.Kind == tool && c.Place == GearPlace.None) ? ToolWhere.Packed : ToolWhere.NotPacked;
    }
}
