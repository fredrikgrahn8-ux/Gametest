using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gametest.Rules.Gui;

/// <summary>
/// The owner's numbers for the screen, as they stand in <c>thresholds/gui.json</c>. The open bag has none for how much it
/// covers, since the player opened it; what lies beside it keeps the same numbers as without it.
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

    /// <summary>The height of the smallest text at 1920 x 1080.</summary>
    public required int TextAtLeastPixels { get; init; }

    /// <summary>The contrast of text against what is behind it, to 1.</summary>
    public required double ContrastAtLeast { get; init; }

    /// <summary>The time to come and to go.</summary>
    public required double ComeAndGoAtMostSeconds { get; init; }

    /// <summary>How many times a thing is new.</summary>
    public required int FirstTimes { get; init; }

    /// <summary>Reads the numbers; every one must be there, and nothing else.</summary>
    /// <param name="json">The file's text.</param>
    /// <returns>The numbers.</returns>
    /// <exception cref="InvalidDataException">The text is not these numbers.</exception>
    public static GuiLimits Read(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<GuiLimits>(json, Options)
                ?? throw new InvalidDataException("The screen's limits are empty.");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The screen's limits cannot be read: " + e.Message, e);
        }
    }
}
