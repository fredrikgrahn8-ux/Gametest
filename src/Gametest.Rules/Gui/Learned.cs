using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace Gametest.Rules.Gui;

/// <summary>How many times one player has been shown each kind of thing. It never changes; each change makes a new one.</summary>
public sealed class Learned
{
    /// <summary>How many times a thing is new; the owner's <see cref="GuiLimits.FirstTimes"/>.</summary>
    public const int FirstTimes = 3;

    /// <summary>The highest count kept.</summary>
    public const int MostTimes = 999;

    private readonly ImmutableSortedDictionary<string, int> times;

    private Learned(ImmutableSortedDictionary<string, int> times) => this.times = times;

    /// <summary>Nothing learned yet.</summary>
    public static Learned Nothing { get; } = new(ImmutableSortedDictionary.Create<string, int>(StringComparer.Ordinal));

    /// <summary>Reads what <see cref="ToText"/> wrote. A text with anything else in it reads as nothing learned.</summary>
    /// <param name="text">The text, or null.</param>
    /// <returns>What is learned.</returns>
    public static Learned Read(string? text)
    {
        var read = Nothing.times.ToBuilder();
        foreach (var line in (text ?? string.Empty).ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var space = line.IndexOf(' ', StringComparison.Ordinal);
            if (space < 0
                || !int.TryParse(line.AsSpan(0, space), NumberStyles.None, CultureInfo.InvariantCulture, out var count)
                || count is < 1 or > MostTimes
                || string.IsNullOrWhiteSpace(line[space..])
                || !read.TryAdd(line[(space + 1)..], count))
            {
                return Nothing;
            }
        }

        return new Learned(read.ToImmutable());
    }

    /// <summary>One line for each kind: the count, a space and the kind.</summary>
    /// <returns>The text; empty for nothing learned.</returns>
    public string ToText()
    {
        var text = new StringBuilder();
        foreach (var (kind, count) in times)
        {
            text.Append(CultureInfo.InvariantCulture, $"{count} {kind}\n");
        }

        return text.ToString();
    }

    /// <summary>How many times a kind has been shown.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The count, 0 for never.</returns>
    public int Times(string kind) => times.GetValueOrDefault(kind);

    /// <summary>With one more showing of a kind.</summary>
    /// <param name="kind">The kind: one line, not blank.</param>
    /// <returns>What is learned then.</returns>
    /// <exception cref="ArgumentException">The kind is blank or has a line break.</exception>
    public Learned With(string kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        if (kind.ReplaceLineEndings("\n").Contains('\n', StringComparison.Ordinal))
        {
            throw new ArgumentException("a kind is one line", nameof(kind));
        }

        return new Learned(times.SetItem(kind, Math.Min(Times(kind) + 1, MostTimes)));
    }

    /// <summary>With one more showing of each kind that was on the screen and has gone.</summary>
    /// <param name="before">The items shown last.</param>
    /// <param name="now">The items shown now.</param>
    /// <returns>What is learned then; the same when nothing went away.</returns>
    public Learned After(IReadOnlyList<GuiItem> before, IReadOnlyList<GuiItem> now)
    {
        var gone = before.Select(i => i.Learns).Where(k => k.Length > 0).Except(now.Select(i => i.Learns));
        return gone.Aggregate(this, (learned, kind) => learned.With(kind));
    }
}
