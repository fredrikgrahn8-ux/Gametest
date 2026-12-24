using System.Buffers;
using System.Text;
using System.Text.RegularExpressions;

namespace Gametest.PlayGuide;

/// <summary>
/// The marks in a play test's texts, so that a machine can tell a key from a word:
/// <c>[F]</c> a key, <c>{chosen}</c> words on a screen, as they stand there, <c>`x`</c> a thing typed, <c>*x*</c> a word
/// with weight, <c>[text](https://…)</c> a link, and <c>@Vänster</c> and <c>@Höger</c> the two windows.
/// </summary>
public static partial class Markup
{
    private static readonly SearchValues<char> Openers = SearchValues.Create("[]{}`*@");

    /// <summary>The text as HTML.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>The HTML; everything outside the marks is escaped.</returns>
    public static string Html(string text) => Write(text, m => m switch
    {
        { Url: { } url } => $"<a href=\"{Escape(url)}\">{Escape(m.Text)}</a>",
        { Kind: Kind.Key } => $"<kbd>{Escape(m.Text)}</kbd>",
        { Kind: Kind.Words } => $"<q>{Escape(m.Text)}</q>",
        { Kind: Kind.Code } => $"<code>{Escape(m.Text)}</code>",
        { Kind: Kind.Strong } => $"<b>{Escape(m.Text)}</b>",
        { Kind: Kind.Side } => Side(m.Text == "Vänster"),
        _ => Seconds().Replace(Escape(m.Text), "&#160;"),
    });

    /// <summary>The text as GitHub's Markdown.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>The Markdown.</returns>
    public static string Markdown(string text) => Write(text, m => m switch
    {
        { Url: { } url } => $"[{m.Text}]({url})",
        { Kind: Kind.Key or Kind.Strong } => $"**{m.Text}**",
        { Kind: Kind.Words } => $"\"{m.Text}\"",
        { Kind: Kind.Code } => $"`{m.Text}`",
        _ => m.Text,
    });

    /// <summary>The keys in the text, in order.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>Such as "F", "F1".</returns>
    public static IReadOnlyList<string> Keys(string? text) => Of(text, Kind.Key);

    /// <summary>The words on a screen in the text, in order.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>Such as "chosen".</returns>
    public static IReadOnlyList<string> Words(string? text) => Of(text, Kind.Words);

    /// <summary>The numbers in the text outside keys and quoted words, in order: seconds, minutes and counts.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>Such as "15".</returns>
    public static IReadOnlyList<string> Numbers(string? text) =>
    [
        .. Of(text, Kind.Plain).Concat(Of(text, Kind.Strong))
            .SelectMany(t => Digits().Matches(Thousands().Replace(t, string.Empty))).Select(m => m.Value),
    ];

    /// <summary>The things typed in the text, in order.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>Such as "kill-cell-server.sh 126 1".</returns>
    public static IReadOnlyList<string> Typed(string? text) => Of(text, Kind.Code);

    /// <summary>A mark that was opened and not closed, or closed and not opened.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>The mark; null when every one is whole.</returns>
    public static char? Loose(string? text)
    {
        var plain = string.Concat(Of(text, Kind.Plain));
        var at = plain.AsSpan().IndexOfAny(Openers);
        return at < 0 ? null : plain[at];
    }

    /// <summary>A window of the test match, in its colour.</summary>
    /// <param name="first">Whether it is the first.</param>
    /// <returns>The HTML.</returns>
    public static string Side(bool first) =>
        first ? "<span class=\"v\">Vänster</span>" : "<span class=\"h\">Höger</span>";

    /// <summary>A plain text as HTML, also inside an attribute.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with &amp;, &lt;, &gt; and " escaped; line breaks kept in attributes.</returns>
    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new StringBuilder(text)
            .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;")
            .Replace("\n", "&#10;").ToString();
    }

    private enum Kind
    {
        Plain,
        Key,
        Words,
        Code,
        Strong,
        Side,
    }

    private readonly record struct Mark(Kind Kind, string Text, string? Url = null);

    private static string Write(string text, Func<Mark, string> write) => string.Concat(Read(text).Select(write));

    private static List<string> Of(string? text, Kind kind) =>
        text is null ? [] : [.. Read(text).Where(m => m.Kind == kind && m.Url is null).Select(m => m.Text)];

    private static IEnumerable<Mark> Read(string text)
    {
        var from = 0;
        foreach (Match match in Marks().Matches(text))
        {
            if (match.Index > from)
            {
                yield return new Mark(Kind.Plain, text[from..match.Index]);
            }

            from = match.Index + match.Length;
            yield return OfMatch(match);
        }

        if (from < text.Length)
        {
            yield return new Mark(Kind.Plain, text[from..]);
        }
    }

    private static Mark OfMatch(Match match)
    {
        var groups = match.Groups;
        if (groups["link"].Success)
        {
            return new Mark(Kind.Plain, groups["link"].Value, groups["url"].Value);
        }

        foreach (var kind in Enum.GetValues<Kind>().Skip(1))
        {
            if (groups[kind.ToString()].Success)
            {
                return new Mark(kind, groups[kind.ToString()].Value);
            }
        }

        return new Mark(Kind.Plain, match.Value);
    }

    [GeneratedRegex(
        @"\[(?<link>[^\]]+)\]\((?<url>https://[^)\s]+)\)|\[(?<Key>[^\]]+)\]|\{(?<Words>[^}]+)\}|`(?<Code>[^`]+)`|\*(?<Strong>[^*]+)\*|@(?<Side>Vänster|Höger)")]
    private static partial Regex Marks();

    // The space between a number and its unit: they stay on one line.
    [GeneratedRegex("(?<=[0-9]) (?=(s|min)\\b)")]
    private static partial Regex Seconds();

    // The space in "1 000".
    [GeneratedRegex("(?<=[0-9])[ \u00a0](?=[0-9]{3}(?![0-9]))")]
    private static partial Regex Thousands();

    [GeneratedRegex("[0-9]+")]
    private static partial Regex Digits();
}
