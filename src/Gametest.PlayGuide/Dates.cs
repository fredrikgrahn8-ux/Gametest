using System.Globalization;

namespace Gametest.PlayGuide;

/// <summary>Dates written out in full.</summary>
public static class Dates
{
    private static readonly string[] Months =
    [
        "januari", "februari", "mars", "april", "maj", "juni", "juli", "augusti", "september", "oktober", "november", "december",
    ];

    /// <summary>A day in Swedish.</summary>
    /// <param name="day">The day.</param>
    /// <returns>"23 december 2026".</returns>
    public static string Swedish(DateOnly day) => $"{day.Day} {Months[day.Month - 1]} {day.Year}";

    /// <summary>A day in English.</summary>
    /// <param name="day">The day.</param>
    /// <returns>"23 December 2026".</returns>
    public static string English(DateOnly day) => day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}
