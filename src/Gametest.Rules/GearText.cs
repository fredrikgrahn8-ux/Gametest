using System.Globalization;
using Gametest.Logic.Things;

namespace Gametest.Rules;

/// <summary>The words on screen for the seventeen places: the hands, what is worn, the backpack and a move.</summary>
public static class GearText
{
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The words of a place, such as "chest plate" or "suit module 1".</summary>
    /// <param name="place">One of the seventeen places.</param>
    /// <returns>The words.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The place is none or not one of the seventeen.</exception>
    public static string PlaceName(GearPlace place) => place switch
    {
        GearPlace.Helmet => "helmet",
        GearPlace.ShoulderGuards => "shoulder guards",
        GearPlace.ChestPlate => "chest plate",
        GearPlace.ArmGuards => "arm guards",
        GearPlace.Gloves => "gloves",
        GearPlace.LegGuards => "leg guards",
        GearPlace.Boots => "boots",
        GearPlace.Belt => "belt",
        GearPlace.Undersuit => "undersuit",
        GearPlace.Cloak => "cloak",
        GearPlace.Harness => "harness",
        GearPlace.Backpack => "backpack",
        GearPlace.SuitModule1 => "suit module 1",
        GearPlace.SuitModule2 => "suit module 2",
        GearPlace.MainWeapon => "main weapon",
        GearPlace.Sidearm => "sidearm",
        GearPlace.Tool => "tool",
        _ => throw new ArgumentOutOfRangeException(nameof(place), place, "place is not one of the seventeen places."),
    };

    /// <summary>
    /// The HUD line "hands: main weapon empty, sidearm empty, tool test tool"; empty when nothing is carried. A missing
    /// or short places list reads 0.
    /// </summary>
    /// <param name="carried">The recipes carried, in order.</param>
    /// <param name="places">The place of each, parallel to <paramref name="carried"/>; may be null or short.</param>
    /// <returns>The line, or an empty string.</returns>
    /// <exception cref="ArgumentException">A carried recipe is null.</exception>
    public static string Hands(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<byte>? places)
    {
        ArgumentNullException.ThrowIfNull(carried);
        if (carried.Count == 0)
        {
            return "";
        }

        var parts = new List<string>();
        foreach (var hand in GearPlaces.In(GearGroup.Hands))
        {
            var name = "empty";
            for (var i = 0; i < carried.Count; i++)
            {
                var recipe = Checked(carried, i);
                if (PlaceAt(places, i) == (byte)hand)
                {
                    name = CrateLook.Name(CellThings.KindOf(recipe));
                    break;
                }
            }

            parts.Add(PlaceName(hand) + " " + name);
        }

        return "hands: " + string.Join(", ", parts);
    }

    /// <summary>
    /// The HUD line "worn: chest plate test suit": each thing in a place outside the hands, in place order; empty when
    /// there is none.
    /// </summary>
    /// <param name="carried">The recipes carried, in order.</param>
    /// <param name="places">The place of each, parallel to <paramref name="carried"/>; may be null or short.</param>
    /// <returns>The line, or an empty string.</returns>
    /// <exception cref="ArgumentException">A carried recipe is null.</exception>
    public static string Worn(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<byte>? places)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var parts = new List<string>();
        foreach (var place in GearPlaces.All.Where(p => GearPlaces.GroupOf(p) != GearGroup.Hands))
        {
            for (var i = 0; i < carried.Count; i++)
            {
                var recipe = Checked(carried, i);
                if (PlaceAt(places, i) == (byte)place)
                {
                    parts.Add(PlaceName(place) + " " + CrateLook.Name(CellThings.KindOf(recipe)));
                }
            }
        }

        return parts.Count == 0 ? "" : "worn: " + string.Join(", ", parts);
    }

    /// <summary>
    /// The HUD line "in the backpack: test tool, crate": the things in no place, in carried order; "nothing" when all
    /// are placed; empty when nothing is carried.
    /// </summary>
    /// <param name="carried">The recipes carried, in order.</param>
    /// <param name="places">The place of each, parallel to <paramref name="carried"/>; may be null or short.</param>
    /// <returns>The line, or an empty string.</returns>
    /// <exception cref="ArgumentException">A carried recipe is null.</exception>
    public static string InBackpack(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<byte>? places)
    {
        ArgumentNullException.ThrowIfNull(carried);
        if (carried.Count == 0)
        {
            return "";
        }

        var parts = new List<string>();
        for (var i = 0; i < carried.Count; i++)
        {
            var recipe = Checked(carried, i);
            if (PlaceAt(places, i) == 0)
            {
                parts.Add(CrateLook.Name(CellThings.KindOf(recipe)));
            }
        }

        return "in the backpack: " + (parts.Count == 0 ? "nothing" : string.Join(", ", parts));
    }

    /// <summary>The HUD line of a move under way, such as "putting on the test suit: 10 s".</summary>
    /// <param name="recipe">The thing being moved.</param>
    /// <param name="from">Where it is now; none for the backpack.</param>
    /// <param name="to">Where it goes; none for the backpack.</param>
    /// <param name="secondsLeft">The seconds left.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentException">The recipe is null.</exception>
    public static string Moving(CrateRecipe recipe, GearPlace from, GearPlace to, int secondsLeft)
    {
        if (recipe is null)
        {
            throw new ArgumentException("the recipe is null.", nameof(recipe));
        }

        var name = CrateLook.Name(CellThings.KindOf(recipe));
        var words = to == GearPlace.None
            ? (IsHand(from) ? $"putting the {name} in the backpack" : $"taking off the {name}")
            : (IsHand(to) ? $"taking the {name} in hand" : $"putting on the {name}");
        return string.Create(CultureInfo.InvariantCulture, $"{words}: {secondsLeft} s");
    }

    /// <summary>The HUD line of a tool swap under way, such as "swapping the breaching tool for the cutting torch: 3 s".</summary>
    /// <param name="outgoing">The tool going to the backpack.</param>
    /// <param name="incoming">The tool coming to the hand.</param>
    /// <param name="secondsLeft">The seconds left.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentException">A recipe is null.</exception>
    public static string Swapping(CrateRecipe outgoing, CrateRecipe incoming, int secondsLeft)
    {
        if (outgoing is null || incoming is null)
        {
            throw new ArgumentException("a recipe is null.", outgoing is null ? nameof(outgoing) : nameof(incoming));
        }

        var from = CrateLook.Name(CellThings.KindOf(outgoing));
        var to = CrateLook.Name(CellThings.KindOf(incoming));
        return string.Create(CultureInfo.InvariantCulture, $"swapping the {from} for the {to}: {secondsLeft} s");
    }

    /// <summary>The whole seconds left of a move, rounded up and never below 0.</summary>
    /// <param name="turnsLeft">The turns the move still has, as the server counts them.</param>
    /// <param name="msSince">The milliseconds since that count was received.</param>
    /// <returns>The seconds.</returns>
    public static int SecondsLeft(int turnsLeft, long msSince)
    {
        var msLeft = ((long)turnsLeft * TurnClock.TurnMilliseconds) - msSince;
        return msLeft <= 0 ? 0 : (int)((msLeft + MillisecondsPerSecond - 1) / MillisecondsPerSecond);
    }

    private static bool IsHand(GearPlace place) => place != GearPlace.None && GearPlaces.GroupOf(place) == GearGroup.Hands;

    private static byte PlaceAt(IReadOnlyList<byte>? places, int index) =>
        places is not null && index < places.Count ? places[index] : (byte)0;

    private static CrateRecipe Checked(IReadOnlyList<CrateRecipe> carried, int index) =>
        carried[index] ?? throw new ArgumentException("a carried recipe is null.", nameof(carried));
}
