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

    /// <summary>The button in its heading that takes all that fits.</summary>
    public const string TakeAll = "Take all";

    /// <summary>What E does with a square of the bag.</summary>
    public const string PutInSilo = "put in the silo";

    /// <summary>What E does with a thing in the silo.</summary>
    public const string ToTheBag = "to the bag";

    /// <summary>Why it does not go over: there is no slot for it on the other side.</summary>
    public const string NoFreeSlot = "no free slot";

    /// <summary>The line under the bag where one lets go of what one does not want.</summary>
    public const string ThrowAway = "throw away";

    /// <summary>What is asked then.</summary>
    public const string ThrowAwayAsks = "Throw it away for good?";

    /// <summary>The button that says yes to what cannot be taken back.</summary>
    public const string Confirm = "Confirm";

    /// <summary>The button that says no.</summary>
    public const string Decline = "Decline";

    /// <summary>What the window asks that Ctrl and a click on a stack bring.</summary>
    public const string HowManyAsks = "How many?";

    /// <summary>The button that says that number.</summary>
    public const string Ok = "OK";

    /// <summary>The button that shuts that window.</summary>
    public const string Cancel = "Cancel";

    /// <summary>What a click does with what hangs at the pointer out of what stands beside the bag.</summary>
    public const string LayInBag = "lay it in the bag";

    /// <summary>The same with what is out of the bag.</summary>
    public const string LayInSilo = "lay it in the silo";

    /// <summary>What hangs at the pointer: "25 ore", "3 cell packs", "1 cell pack".</summary>
    /// <param name="slot">The square that it is of.</param>
    /// <param name="count">How much of it.</param>
    public static string AtThePointer(BagSlotHere slot, int count)
    {
        var part = (slot ?? throw new ArgumentNullException(nameof(slot))) with { Count = count };
        return slot.Recipe is null ? AllInSlot(part) : Text($"{count} ") + Lower(AllInSlot(part));
    }

    /// <summary>What it is asked how many of, with all that lie there: "of 550 ore", "of 5 cell packs".</summary>
    /// <param name="slot">The square.</param>
    public static string OfThese(BagSlotHere slot) => "of " + AtThePointer(slot, (slot ?? throw new ArgumentNullException(nameof(slot))).Count);

    /// <summary>"take 25 ore".</summary>
    public static string TakeOre(int ore) => "take " + LooseOre(ore);

    /// <summary>What lies in the open silo: "25 ore", "1 thing" or "25 ore, 1 thing".</summary>
    public static string LiesInside(int ore, int things) => Counted(Math.Max(0, ore), things, ", ");

    /// <summary>Why something does not go into the bag.</summary>
    /// <param name="why">What it lacks.</param>
    public static string WhyNoRoom(BackpackFit why) => why == BackpackFit.TooHeavy ? "too heavy" : NoFreeSlot;

    /// <summary>Why nothing of what stands beside the bag goes into it, in its heading where the button was: at most two reasons.</summary>
    /// <param name="stays">What stops it.</param>
    public static IReadOnlyList<string> WhyTheRestStays(RestStays stays) =>
    [
        .. new[] { (RestStays.TooHeavy, WhyNoRoom(BackpackFit.TooHeavy)), (RestStays.NoSlot, NoFreeSlot), (RestStays.Along, OnlyTwo) }.Where(r => stays.HasFlag(r.Item1)).Select(r => r.Item2).Take(2),
    ];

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

    /// <summary>All that lies in a square with its charge, as the title of its line: "Cassette, 7.00 kWh", "Cell packs, 2.50 kWh", "50 ore".</summary>
    public static string AllWithCharge(BagSlotHere slot) => ChargeOfAll(slot) is { } charge ? AllInSlot(slot) + ", " + charge : AllInSlot(slot);

    /// <summary>What is gone for good when a square is thrown away: "cassette, 10.00 kWh", "5 cell packs, 2.50 kWh", "50 ore".</summary>
    public static string WhatIsLost(BagSlotHere slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return (slot is { Recipe: not null, Count: > 1 } ? Text($"{slot.Count} ") : string.Empty) + Lower(AllWithCharge(slot));
    }

    /// <summary>"with this 26.0 kg": what the bag weighs once it is in it, rounded as its heading is.</summary>
    /// <param name="grams">The grams.</param>
    public static string WithThis(long grams) => "with this " + Rounded(grams);
}
