using System.Globalization;
using Gametest.Logic.Things;

namespace Gametest.Rules;

/// <summary>How a crate is named on screen.</summary>
public static class CrateLook
{
    private const int GramsPerTenthKilogram = 100;
    private const int TenthsPerKilogram = 10;

    /// <summary>The label of a crate: "crate, 5.8 kg", kilograms to one decimal, rounded half up, in integers.</summary>
    /// <param name="measures">The crate's frozen measures.</param>
    /// <returns>The label.</returns>
    public static string Label(CrateMeasures measures)
    {
        ArgumentNullException.ThrowIfNull(measures);
        var tenths = (measures.WeightG + (GramsPerTenthKilogram / 2)) / GramsPerTenthKilogram;
        var whole = tenths / TenthsPerKilogram;
        var decimalPart = tenths % TenthsPerKilogram;
        return string.Create(CultureInfo.InvariantCulture, $"crate, {whole}.{decimalPart} kg");
    }
}
