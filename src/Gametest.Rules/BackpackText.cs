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

    /// <summary>
    /// The HUD line "backpack 5.8 of 30 kg, 53 of 65 l": the carried weight in kilograms to one decimal and the
    /// volume in litres, both rounded half up, against the backpack's limits. Empty when nothing is carried.
    /// </summary>
    /// <param name="carried">What the backpack holds, from the newest <see cref="BackpackNow"/>.</param>
    /// <returns>The line, or an empty string.</returns>
    public static string Line(IReadOnlyList<CrateMeasures> carried)
    {
        ArgumentNullException.ThrowIfNull(carried);
        if (carried.Count == 0)
        {
            return "";
        }

        long grams = 0;
        long millilitres = 0;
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
        _ => "",
    };
}
