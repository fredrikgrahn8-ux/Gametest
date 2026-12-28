using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>The words of what stands open beside the bag, and of throwing away, after the owner's yes of 27 December 2026.</summary>
public static partial class GuiWords
{
    private const int WhPerHundredthKilowattHour = 10;

    /// <summary>What E does at the open silo.</summary>
    public const string OpenSilo = "Open the silo";

    /// <summary>The heading of the open silo beside the bag.</summary>
    public const string TheSilo = "The silo";

    /// <summary>What E does with a square of the bag.</summary>
    public const string PutInSilo = "put in the silo";

    /// <summary>What E does with a thing in the silo.</summary>
    public const string ToTheBag = "to the bag";

    /// <summary>Why it does not go over: there is no square for it on the other side.</summary>
    public const string NoFreeSquare = "no free square";

    /// <summary>The line under the bag where one lets go of what one does not want.</summary>
    public const string ThrowAway = "throw away";

    /// <summary>What is asked then.</summary>
    public const string ThrowAwayAsks = "Throw it away for good?";

    /// <summary>What E answers.</summary>
    public const string Yes = "yes";

    /// <summary>"take 25 ore".</summary>
    public static string TakeOre(int ore) => "take " + LooseOre(ore);

    /// <summary>What lies in the open silo: "25 ore", "1 thing" or "25 ore, 1 thing".</summary>
    public static string LiesInside(int ore, int things) => Counted(Math.Max(0, ore), things, ", ");

    /// <summary>Why something does not go into the bag.</summary>
    /// <param name="why">What it lacks.</param>
    public static string WhyNoRoom(BackpackFit why) => why == BackpackFit.TooHeavy ? "too heavy" : NoFreeSquare;

    /// <summary>All that lies in a square, which goes together: "Cassette", "Cell packs" for a pile, "50 ore".</summary>
    public static string AllInSlot(BagSlotHere slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return slot.Recipe is null ? LooseOre(slot.Count) : Thing(CellThings.KindOf(slot.Recipe)) + (slot.Count > 1 ? "s" : string.Empty);
    }

    /// <summary>The charge of all that lies in a square: "2.50 kWh", or null for what holds none.</summary>
    public static string? ChargeOfAll(BagSlotHere slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var hundredths = (Math.Max(0, slot.AllWh) + (WhPerHundredthKilowattHour / 2)) / WhPerHundredthKilowattHour;
        return slot.Recipe is { } recipe && CellThings.IsCell(CellThings.KindOf(recipe)) ? Text($"{hundredths / 100}.{hundredths % 100:D2} kWh") : null;
    }

    /// <summary>What is gone for good when a square is thrown away: "cassette, 10.00 kWh", "5 cell packs, 2.50 kWh", "50 ore".</summary>
    public static string WhatIsLost(BagSlotHere slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return string.Join(", ", ((string?[])[(slot is { Recipe: not null, Count: > 1 } ? Text($"{slot.Count} ") : string.Empty) + Lower(AllInSlot(slot)), ChargeOfAll(slot)]).OfType<string>());
    }

    /// <summary>"with this 26.0 kg": what the bag weighs once it is in it, rounded as its heading is.</summary>
    /// <param name="grams">The grams.</param>
    public static string WithThis(long grams) => "with this " + Rounded(grams);

    // The silo has no room for one more: the words for the bag would send one to the wrong place.
    private static (string Title, IReadOnlyList<string> Facts, string? Why)? RefusedByBox(ThingRefusal refusal) =>
        refusal == ThingRefusal.NoSlot ? ("No free square in the silo", [], null) : null;
}
