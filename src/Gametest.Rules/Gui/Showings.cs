using System.Collections.Immutable;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen and since when, so that a showing counts only once it has been long enough to read.</summary>
public sealed class Showings
{
    /// <summary>How long a thing must be shown to count: the first figure, of 22 December 2026.</summary>
    public const long CountsFromMs = 1500;

    /// <summary>How long Alt must be held for the player to have found what the words at the dots tell of. The AI's first figure of 24 December 2026.</summary>
    public const long AltCountsFromMs = 300;

    /// <summary>
    /// How long the words at the dots stand at most. Nothing takes their place on a long way, so they go by themselves,
    /// and come back at most once, where the dots do. The AI's first figure of 24 December 2026.
    /// </summary>
    public const long DotsSayMs = 12_000;

    private readonly ImmutableDictionary<string, long> since;

    // When Alt was pressed, while it is down; and whether the words at the dots have gone while the dots still stand there.
    private readonly long? altSince;
    private readonly bool dotsRest;

    private Showings(ImmutableDictionary<string, long> since, long? altSince = null, bool dotsRest = false) =>
        (this.since, this.altSince, this.dotsRest) = (since, altSince, dotsRest);

    /// <summary>Nothing on the screen.</summary>
    public static Showings None { get; } = new(ImmutableDictionary.Create<string, long>(StringComparer.Ordinal));

    /// <summary>The items as they are to be shown now: the dots without their words, once those have stood long enough.</summary>
    /// <param name="items">What the rules would show.</param>
    public IReadOnlyList<GuiItem> Rested(IReadOnlyList<GuiItem> items) => dotsRest
        ? [.. items.Select(i => i.Kind == GuiKind.Dots ? i with { Why = null, Learns = string.Empty } : i)]
        : items;

    /// <summary>
    /// The screen changes to these items. What has gone is learned once more if it was there for
    /// <see cref="CountsFromMs"/> or longer without a break.
    /// </summary>
    /// <param name="items">The items shown now.</param>
    /// <param name="nowMs">The time in milliseconds, on any clock that only goes forward.</param>
    /// <param name="learned">What is learned so far.</param>
    /// <param name="more">Whether Alt is held.</param>
    /// <returns>What is on the screen now, and what is learned.</returns>
    public (Showings Showings, Learned Learned) Next(IReadOnlyList<GuiItem> items, long nowMs, Learned learned, bool more = false)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(learned);
        var kinds = items.Select(i => i.Learns).Where(k => k.Length > 0).ToHashSet(StringComparer.Ordinal);
        foreach (var (kind, start) in since)
        {
            if (!kinds.Contains(kind) && nowMs - start >= CountsFromMs)
            {
                learned = learned.With(kind);
            }
        }

        // Who has held Alt knows what the words at the dots say, however often they have been read.
        long? alt = more ? altSince ?? nowMs : null;
        learned = nowMs - alt >= AltCountsFromMs ? learned.Known(GuiWords.DotsWhy) : learned;

        // They have stood long enough: that is a showing, and they rest until the dots have been away.
        var stoodLong = kinds.Contains(GuiWords.DotsWhy) && nowMs - since.GetValueOrDefault(GuiWords.DotsWhy, nowMs) >= DotsSayMs;
        learned = stoodLong ? learned.With(GuiWords.DotsWhy) : learned;
        var rests = stoodLong || (dotsRest && items.Any(i => i.Kind == GuiKind.Dots));
        return (new Showings(kinds.Where(k => !stoodLong || k != GuiWords.DotsWhy).ToImmutableDictionary(k => k, k => since.GetValueOrDefault(k, nowMs), StringComparer.Ordinal), alt, rests), learned);
    }
}
