using System.Collections.Immutable;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen and since when, so that a showing counts only once it has been long enough to read.</summary>
public sealed class Showings
{
    /// <summary>How long a thing must be shown to count: the first figure, of 22 December 2026.</summary>
    public const long CountsFromMs = 1500;

    private readonly ImmutableDictionary<string, long> since;

    private Showings(ImmutableDictionary<string, long> since) => this.since = since;

    /// <summary>Nothing on the screen.</summary>
    public static Showings None { get; } = new(ImmutableDictionary.Create<string, long>(StringComparer.Ordinal));

    /// <summary>
    /// The screen changes to these items. What has gone is learned once more if it was there for
    /// <see cref="CountsFromMs"/> or longer without a break.
    /// </summary>
    /// <param name="items">The items shown now.</param>
    /// <param name="nowMs">The time in milliseconds, on any clock that only goes forward.</param>
    /// <param name="learned">What is learned so far.</param>
    /// <returns>What is on the screen now, and what is learned.</returns>
    public (Showings Showings, Learned Learned) Next(IReadOnlyList<GuiItem> items, long nowMs, Learned learned)
    {
        var kinds = items.Select(i => i.Learns).Where(k => k.Length > 0).ToHashSet(StringComparer.Ordinal);
        foreach (var (kind, start) in since)
        {
            if (!kinds.Contains(kind) && nowMs - start >= CountsFromMs)
            {
                learned = learned.With(kind);
            }
        }

        return (new Showings(kinds.ToImmutableDictionary(k => k, k => since.GetValueOrDefault(k, nowMs), StringComparer.Ordinal)), learned);
    }
}
