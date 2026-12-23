using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gametest.Rules.Gui;

/// <summary>
/// The owner's numbers for the screen, as they stand in <c>thresholds/gui.json</c>, and what they are measured over. The
/// open bag has none for how much it covers, since the player opened it; what lies beside it keeps the same numbers as
/// without it. A number that would stop nothing is refused.
/// </summary>
public sealed record GuiLimits
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>The things on the screen at once.</summary>
    public required int ThingsAtMost { get; init; }

    /// <summary>The words on a card the first times, and with Alt.</summary>
    public required int CardWordsFirstTimesAtMost { get; init; }

    /// <summary>The words on a card once it is known.</summary>
    public required int CardWordsKnownAtMost { get; init; }

    /// <summary>The share of the screen covered the first times.</summary>
    public required double CoveredFirstTimesAtMostPercent { get; init; }

    /// <summary>The share of the screen covered once things are known.</summary>
    public required double CoveredKnownAtMostPercent { get; init; }

    /// <summary>The share of the screen the resting marks take.</summary>
    public required double RestingMarksAtMostPercent { get; init; }

    /// <summary>The share of the screen covered while Alt is held.</summary>
    public required double CoveredWithAltAtMostPercent { get; init; }

    /// <summary>
    /// How much of a pixel must be hidden for it to count as covered: by words and keys, or by the darkening taking so
    /// much of its brightness, as the eye sees it (the picture's stored value, and not the amount of light).
    /// </summary>
    public required double CoveredCountsFromPercent { get; init; }

    /// <summary>What lies behind when it is asked how much is covered; where it is most, counts.</summary>
    public required IReadOnlyList<string> CoveredIsMeasuredOver { get; init; }

    /// <summary>What may cover the screen without being counted.</summary>
    public required IReadOnlyList<string> CoveredLeavesOut { get; init; }

    /// <summary>The height of the smallest text at 1920 x 1080.</summary>
    public required int TextAtLeastPixels { get; init; }

    /// <summary>The contrast of text against what is behind it, to 1.</summary>
    public required double ContrastAtLeast { get; init; }

    /// <summary>What lies behind when the contrast is asked for; where it is least, counts.</summary>
    public required IReadOnlyList<string> ContrastIsMeasuredOver { get; init; }

    /// <summary>The time to come and to go.</summary>
    public required double ComeAndGoAtMostSeconds { get; init; }

    /// <summary>How many times a thing is new.</summary>
    public required int FirstTimes { get; init; }

    /// <summary>The window sizes that are measured, as "1920x1080".</summary>
    public required IReadOnlyList<string> Windows { get; init; }

    /// <summary>The moments that are measured, by the names of <see cref="GuiStates"/>.</summary>
    public required IReadOnlyList<string> Moments { get; init; }

    /// <summary>Reads the numbers; every one must be there and make sense, and nothing else.</summary>
    /// <param name="json">The file's text.</param>
    /// <returns>The numbers.</returns>
    /// <exception cref="InvalidDataException">The text is not these numbers.</exception>
    public static GuiLimits Read(string json)
    {
        try
        {
            var limits = JsonSerializer.Deserialize<GuiLimits>(json, Options)
                ?? throw new InvalidDataException("The screen's limits are empty.");
            return limits.Senseless() is { } senseless ? throw new InvalidDataException($"The screen's limits do not make sense: {senseless}.") : limits;
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The screen's limits cannot be read: " + e.Message, e);
        }
    }

    // The first number that would let anything through, or nothing.
    private string? Senseless()
    {
        (string Name, double Value, double Least, double Most)[] numbers =
        [
            ("thingsAtMost", ThingsAtMost, 1, 5),
            ("cardWordsFirstTimesAtMost", CardWordsFirstTimesAtMost, 1, 60),
            ("cardWordsKnownAtMost", CardWordsKnownAtMost, 1, CardWordsFirstTimesAtMost),
            ("coveredFirstTimesAtMostPercent", CoveredFirstTimesAtMostPercent, 0.1, 30),
            ("coveredKnownAtMostPercent", CoveredKnownAtMostPercent, 0.1, 30),
            ("restingMarksAtMostPercent", RestingMarksAtMostPercent, 0.01, 2),
            ("coveredWithAltAtMostPercent", CoveredWithAltAtMostPercent, 0.1, 30),
            ("coveredCountsFromPercent", CoveredCountsFromPercent, 5, 35),
            ("textAtLeastPixels", TextAtLeastPixels, 14, 60),
            ("contrastAtLeast", ContrastAtLeast, 3, 21),
            ("comeAndGoAtMostSeconds", ComeAndGoAtMostSeconds, 0.01, 1),
            ("firstTimes", FirstTimes, 1, 20),
        ];
        foreach (var (name, value, least, most) in numbers)
        {
            if (!(value >= least && value <= most))
            {
                return string.Create(CultureInfo.InvariantCulture, $"{name} is {value}, and it is between {least} and {most}");
            }
        }

        (string Name, IReadOnlyList<string> List)[] lists =
            [("coveredIsMeasuredOver", CoveredIsMeasuredOver), ("contrastIsMeasuredOver", ContrastIsMeasuredOver), ("windows", Windows), ("moments", Moments)];
        return lists.Where(l => l.List.Count == 0).Select(l => l.Name + " is empty").FirstOrDefault();
    }
}
