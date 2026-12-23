using System.Globalization;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words on screen for the backpack and for a refused action; integer arithmetic throughout.</summary>
public static class BackpackText
{
    private const int GramsPerTenthKilogram = 100;
    private const int TenthsPerKilogram = 10;
    private const int GramsPerKilogram = 1000;
    private const int MillilitresPerLitre = 1000;
    private const int WhPerHundredthKilowattHour = 10;

    /// <summary>
    /// The HUD line "backpack 5.8 of 30 kg, 53 of 65 l": the carried weight in kilograms to one decimal and the
    /// volume in litres, both rounded half up, against the backpack's limits. Empty when nothing is carried.
    /// </summary>
    /// <param name="carried">What the backpack holds, from the newest <see cref="BackpackNow"/>.</param>
    /// <param name="ore">The ore in it, which weighs and fills with the rest (<see cref="Gametest.Logic.Outposts.Ore"/>).</param>
    /// <returns>The line, or an empty string.</returns>
    public static string Line(IReadOnlyList<CrateMeasures> carried, int ore = 0)
    {
        ArgumentNullException.ThrowIfNull(carried);
        if (carried.Count == 0 && ore == 0)
        {
            return "";
        }

        long grams = Gametest.Logic.Outposts.Ore.WeightG(ore);
        long millilitres = Gametest.Logic.Outposts.Ore.VolumeMl(ore);
        foreach (var c in carried)
        {
            grams += c.WeightG;
            millilitres += c.VolumeMl;
        }

        var tenths = (grams + (GramsPerTenthKilogram / 2)) / GramsPerTenthKilogram;
        var litres = (millilitres + (MillilitresPerLitre / 2)) / MillilitresPerLitre;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"backpack {tenths / TenthsPerKilogram}.{tenths % TenthsPerKilogram} of {Backpack.MaxWeightG / GramsPerKilogram} kg, {litres} of {Backpack.MaxVolumeMl / MillilitresPerLitre} l");
    }

    /// <summary>
    /// The HUD line "cells: cassette 7.25 of 10 kWh, cell pack 0.50 of 1 kWh": each carried cell in carried order with
    /// its charge in kilowatt-hours to two decimals, rounded half up in integers, against its capacity. Crates are left
    /// out; a negative, missing or short list reads 0. Empty when no cell is carried.
    /// </summary>
    /// <param name="carried">The recipes carried, in order.</param>
    /// <param name="chargesWh">The charge of each in watt-hours, parallel to <paramref name="carried"/>; may be null or short.</param>
    /// <returns>The line, or an empty string.</returns>
    /// <exception cref="ArgumentException">A carried recipe is null.</exception>
    public static string Charges(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<int>? chargesWh)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var parts = new List<string>();
        for (var i = 0; i < carried.Count; i++)
        {
            var recipe = carried[i] ?? throw new ArgumentException("a carried recipe is null.", nameof(carried));
            var kind = CellThings.KindOf(recipe);
            if (!CellThings.IsCell(kind))
            {
                continue;
            }

            var wh = chargesWh is not null && i < chargesWh.Count ? Math.Max(0, chargesWh[i]) : 0;
            var hundredths = ((long)wh + (WhPerHundredthKilowattHour / 2)) / WhPerHundredthKilowattHour;
            parts.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{CrateLook.Name(kind)} {hundredths / 100}.{hundredths % 100:D2} of {CellThings.CapacityWh(kind) / CellThings.WhPerCell} kWh"));
        }

        return parts.Count == 0 ? "" : "cells: " + string.Join(", ", parts);
    }

    /// <summary>
    /// The HUD line for the lamp, empty when it is not wanted: "lamp: on, 3600 W from cell pack, 30 Wh left" when the
    /// server names a carried cell, "lamp: lighting" when it names none but a carried cell has charge, "lamp: out, the
    /// cells are empty" when cells are carried and none has charge, "lamp: out, no cell carried" when none is. A
    /// missing charge reads 0; a lamp id that is not a carried cell counts as none named.
    /// </summary>
    /// <param name="wanted">Whether the player wants the lamp on.</param>
    /// <param name="lampThingId">The carried cell the lamp draws from now, from the newest <see cref="BackpackNow"/>; 0 for none.</param>
    /// <param name="carried">What the backpack holds, in order, with each recipe.</param>
    /// <param name="chargesWh">The charge of each in watt-hours, parallel to <paramref name="carried"/>; may be null or short.</param>
    /// <returns>The line, or an empty string.</returns>
    /// <exception cref="ArgumentException">A carried recipe is null.</exception>
    public static string Lamp(bool wanted, int lampThingId, IReadOnlyList<(int Id, CrateRecipe Recipe)> carried, IReadOnlyList<int>? chargesWh)
    {
        ArgumentNullException.ThrowIfNull(carried);
        if (!wanted)
        {
            return "";
        }

        var cells = 0;
        var charged = false;
        for (var i = 0; i < carried.Count; i++)
        {
            var recipe = carried[i].Recipe ?? throw new ArgumentException("a carried recipe is null.", nameof(carried));
            var kind = CellThings.KindOf(recipe);
            var wh = chargesWh is not null && i < chargesWh.Count ? Math.Max(0, chargesWh[i]) : 0;
            if (!CellThings.IsCell(kind))
            {
                continue;
            }

            cells++;
            charged |= wh >= 1;
            if (lampThingId != 0 && carried[i].Id == lampThingId)
            {
                return string.Create(CultureInfo.InvariantCulture, $"lamp: on, {Gametest.Logic.Things.Lamp.DrawW} W from {CrateLook.Name(kind)}, {wh} Wh left");
            }
        }

        if (cells == 0)
        {
            return "lamp: out, no cell carried";
        }

        return charged ? "lamp: lighting" : "lamp: out, the cells are empty";
    }

    /// <summary>The words for a refusal code; empty for none and for a code nobody knows.</summary>
    /// <param name="refusal">A <see cref="ThingRefusal"/> as sent in a <see cref="BackpackNow"/>.</param>
    /// <returns>The words.</returns>
    public static string Refusal(byte refusal) => (ThingRefusal)refusal switch
    {
        ThingRefusal.OutOfReach => "out of reach",
        ThingRefusal.TooHeavy => "too heavy",
        ThingRefusal.TooBig => "too big",
        ThingRefusal.NotYours => "not yours",
        ThingRefusal.NotFree => "someone else has it",
        ThingRefusal.NoOneToGive => "no one to give to",
        ThingRefusal.DoesNotGoThere => "it does not go there",
        ThingRefusal.PlaceTaken => "that place is taken",
        ThingRefusal.Busy => "busy with another",
        ThingRefusal.NothingGoesThere => "nothing to put there",
        ThingRefusal.NotInHand => "not in hand",
        ThingRefusal.NoSuchAbility => "no such ability",
        ThingRefusal.EnoughAlong => "two things go with you: put one back first",
        ThingRefusal.NothingSealed => "you carry no sealed cell: only a full one is taken",
        ThingRefusal.TooFewCells => "not that many cells on your account",
        ThingRefusal.NoCasing => "the vault has no such cell left",
        _ => "",
    };
}
