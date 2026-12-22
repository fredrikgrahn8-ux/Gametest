namespace Gametest.Logic.Things;

/// <summary>
/// The seventeen places as a rule: their groups, what goes where and how long a move takes. These are the AI's first
/// figures of 20 December 2026, not the owner's; the owner changes them by playing.
/// </summary>
public static class GearPlaces
{
    /// <summary>The number of places.</summary>
    public const int Count = 17;

    /// <summary>Seconds to move a thing into or out of a hand place.</summary>
    public const int HandSeconds = 3;

    /// <summary>Seconds to move a thing into or out of any other place.</summary>
    public const int WornSeconds = 10;

    /// <summary>Seconds to swap a thing in the backpack with the one in a hand place (the figures table).</summary>
    public const int SwapSeconds = 4;

    /// <summary>The seventeen places, in value order.</summary>
    public static IReadOnlyList<GearPlace> All { get; } = Enumerable.Range(1, Count).Select(v => (GearPlace)v).ToArray();

    /// <summary>Whether a value is one of the seventeen places, 1 to 17.</summary>
    public static bool IsPlace(byte value) => value is >= 1 and <= Count;

    /// <summary>The group a place is in; none, or a value above 17, throws.</summary>
    public static GearGroup GroupOf(GearPlace place) => (byte)place switch
    {
        >= 1 and <= 8 => GearGroup.Armour,
        >= 9 and <= 12 => GearGroup.LayersAndCarriers,
        13 or 14 => GearGroup.Modules,
        >= 15 and <= 17 => GearGroup.Hands,
        _ => throw new ArgumentOutOfRangeException(nameof(place), place, "place is not one of the seventeen places."),
    };

    /// <summary>The places of a group, in value order.</summary>
    public static IReadOnlyList<GearPlace> In(GearGroup group) =>
        All.Where(p => GroupOf(p) == group).ToArray();

    /// <summary>The places a kind goes in: the tool and the torch the tool hand, the suit the chest plate, the rest none.</summary>
    public static IReadOnlyList<GearPlace> PlacesFor(ThingKind kind) => kind switch
    {
        ThingKind.Tool or ThingKind.Torch => [GearPlace.Tool],
        ThingKind.Suit => [GearPlace.ChestPlate],
        _ => [],
    };

    /// <summary>Whether a kind goes in a place.</summary>
    public static bool Goes(ThingKind kind, GearPlace place) => PlacesFor(kind).Contains(place);

    /// <summary>
    /// The seconds a move takes: <see cref="HandSeconds"/> when either end is a hand place, else
    /// <see cref="WornSeconds"/>. Both ends none throws.
    /// </summary>
    public static int MoveSeconds(GearPlace from, GearPlace to)
    {
        if (from == GearPlace.None && to == GearPlace.None)
        {
            throw new ArgumentException("A move needs a place at one end.", nameof(to));
        }

        return IsHand(from) || IsHand(to) ? HandSeconds : WornSeconds;
    }

    /// <summary>The seconds a move takes: <see cref="SwapSeconds"/> for a swap, else <see cref="MoveSeconds"/>.</summary>
    public static int SecondsOf(GearMove move) => move.IsSwap ? SwapSeconds : MoveSeconds(move.From, move.To);

    private static bool IsHand(GearPlace place) => place != GearPlace.None && GroupOf(place) == GearGroup.Hands;
}
