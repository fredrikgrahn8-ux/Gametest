using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Gui;

/// <summary>What stands beside the open bag, what goes over between the two, and the question before anything is thrown away.</summary>
public static partial class GuiNow
{
    /// <summary>What lies in a square of the bag or beside it, or null.</summary>
    /// <param name="state">What the client knows.</param>
    /// <param name="spot">The square, by <see cref="Spots"/>.</param>
    internal static BagSlotHere? LiesAt(GuiState state, int spot) =>
        state.BagOpen ? SlotsOf(state).Concat(state.Beside?.Slots ?? []).FirstOrDefault(s => s.Index == spot) : null;

    /// <summary>Whether a square goes over to the other side now, as a whole or in part.</summary>
    /// <param name="state">What the client knows.</param>
    /// <param name="slot">The square.</param>
    internal static bool MayCross(GuiState state, BagSlotHere slot) => MostOver(state, slot) > 0;

    /// <summary>How much of a square may go over to the other side now: of ore, or of the things of a pile. Nothing of what is on its way to the hand or on, and while nothing is open beside the bag.</summary>
    /// <param name="state">What the client knows.</param>
    /// <param name="slot">The square, of the bag or beside it.</param>
    public static int MostOver(GuiState state, BagSlotHere slot)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(slot);
        return state.Beside is { } beside && !IsOnItsWay(state, SlotsOf(state), slot) ? CrossingOf(state, beside, slot).Goes : 0;
    }

    /// <summary>
    /// Whether a square can be thrown away: it is the bag's own, not on its way to the hand or on, and more lies there than the cell that
    /// the lamp draws from.
    /// </summary>
    /// <param name="state">What the client knows.</param>
    /// <param name="slot">The square.</param>
    internal static bool MayThrow(GuiState state, BagSlotHere slot) => Spots.IsInBag(slot.Index) && !(slot is { FeedsLamp: true, Count: 1 }) && !IsOnItsWay(state, SlotsOf(state), slot);

    // The heading, which has no key: B shuts both. In it stands the button that takes all that fits, which has none either, or why nothing of it
    // goes. An item for each filled square, as in the bag.
    private static IEnumerable<GuiItem> OfBox(BesideHere beside, BagSlotHere? chosen) =>
    [
        new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.TheSilo, GuiWords.WhyTheRestStays(beside.Stays), null, null) { IsBeside = true },
        .. beside.TakesAll ? [new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.TakeAll, [], null, null) { IsBeside = true, Slot = Spots.TakeAll }] : Array.Empty<GuiItem>(),
        .. beside.Slots.Select(s => OfSquare(s, chosen) with { IsBeside = true }),
    ];

    private static GuiItem OfSquare(BagSlotHere slot, BagSlotHere? chosen) =>
        new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.InSlot(slot), Said(GuiWords.HowMany(slot)), null, null) { Slot = slot.Index, Chosen = slot.Index == chosen?.Index };

    // Where it goes that nobody wants, for as long as something is held that can go there.
    private static IEnumerable<GuiItem> OfThrowing(GuiState state) =>
        state.HeldSlot is { } held && LiesAt(state, held) is { } slot && MayThrow(state, slot)
            ? [new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.ThrowAway, [], null, null) { Slot = Spots.Throw }]
            : [];

    // The question says what is gone for good, and has its two buttons after it. It names no key: only a click answers it.
    private static IEnumerable<GuiItem> OfQuestion(BagSlotHere slot) =>
    [
        new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.ThrowAwayAsks, [GuiWords.WhatIsLost(slot)], null, null) { Does = GuiDo.ThrowAway },
        new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.Confirm, [], null, null) { Slot = Spots.Confirm },
        new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.Decline, [], null, null) { Slot = Spots.Decline },
    ];

    // With something beside the bag E carries over, and puts nothing in the hand or on. A pile and a square of ore go whole. The
    // charge stands with the name, so that there are two facts and no more. What the bag weighs then is said of what goes, and not of
    // what stays.
    private static (GuiItem Item, long? ThenG) OfCrossing(GuiState state, BesideHere beside, BagSlotHere slot, long weighsG)
    {
        var (goes, fact) = CrossingOf(state, beside, slot);
        var isOut = Spots.IsInBag(slot.Index);
        var then = goes < 1 ? (long?)null : weighsG + (isOut ? -WeighsG(slot, goes) : WeighsG(slot, goes));
        var weight = then is not { } grams ? null : isOut ? GuiWords.WithoutThis(grams) : GuiWords.WithThis(grams);
        return (new(GuiKind.Bag, GuiPlace.Bag, goes < 1 ? string.Empty : DoKey, GuiWords.AllWithCharge(slot), Said(fact, weight), null, null) { Does = goes < 1 ? GuiDo.None : GuiDo.Cross }, then);
    }

    private static long WeighsG(BagSlotHere slot, int count) => slot.Recipe is { } recipe ? count * (long)Packed.Of(recipe).WeightG : Backpack.WeightG([], count);

    // How much of a square goes over by the rules that the server asks (Cell.Beside.cs), and what is said of it: what E does, or
    // why nothing goes. Into the silo anything goes that has a square, whatever it weighs.
    private static (int Goes, string Fact) CrossingOf(GuiState state, BesideHere beside, BagSlotHere slot)
    {
        if (Spots.IsInBag(slot.Index))
        {
            var ore = beside.Slots.Where(s => s.Recipe is null).Sum(s => s.Count);
            List<Packed> there = [.. beside.Slots.Where(s => s.Recipe is not null).SelectMany(s => Enumerable.Repeat(Packed.Of(s.Recipe!), s.Count))];
            var goesIn = slot.Recipe is { } thing
                ? HowMany(there, Packed.Of(thing), slot.Count, all => Backpack.SlotsUsed(all, 0) < Silo.Squares)
                : Math.Clamp(Silo.Ore - ore, 0, slot.Count);
            return (goesIn, goesIn > 0 ? GuiWords.PutInSilo : GuiWords.NoFreeSlot);
        }

        List<Packed> inBag = [.. Loose(state).Select(Packed.Of)];
        if (slot.Recipe is not { } recipe)
        {
            var fits = Math.Min(slot.Count, Backpack.RoomForOre(inBag, state.Ore));
            return (fits, fits > 0 ? GuiWords.TakeOre(fits) : GuiWords.WhyNoRoom(NoMoreOre(state)));
        }

        // That enough goes along comes before the room, as the server asks.
        var along = Math.Min(slot.Count, slot.GoAlong ?? slot.Count);
        var why = along < 1 ? GuiWords.OnlyTwo : GuiWords.WhyNoRoom(Backpack.Fits(inBag, Packed.Of(recipe), state.Ore));
        var goes = HowMany(inBag, Packed.Of(recipe), along, all => Backpack.WeightG(all, state.Ore) <= Backpack.MaxWeightG && Backpack.SlotsUsed(all, state.Ore) <= Backpack.Slots);
        return (goes, goes > 0 ? GuiWords.ToTheBag : why);
    }

    // How many of a pile go in beside what is there, one by one.
    private static int HowMany(List<Packed> there, Packed thing, int count, Func<IReadOnlyList<Packed>, bool> holds)
    {
        var goes = 0;
        while (goes < count && holds([.. there, .. Enumerable.Repeat(thing, goes + 1)]))
        {
            goes++;
        }

        return goes;
    }
}
