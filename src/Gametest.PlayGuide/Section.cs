using System.Globalization;
using System.Text;

namespace Gametest.PlayGuide;

/// <summary>
/// The section "What the owner plays, and answers" of the pull request: what the check "owner plays" reads. The keys
/// are not in it: they are on the page, and nowhere else.
/// </summary>
public static class Section
{
    /// <summary>The section's heading, as the check wants it.</summary>
    public const string Heading = "## What the owner plays, and answers";

    /// <summary>Writes the section.</summary>
    /// <param name="test">The play test.</param>
    /// <returns>Markdown, from the heading on.</returns>
    public static string Markdown(PlayTest test)
    {
        ArgumentNullException.ThrowIfNull(test);
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"{Heading}\n\n{Markup.Markdown(test.English)}\n\n");
        text.Append(test.Played is { } a ? $"**Played and answered on {Dates.English(a.Date)}.** What follows stands as it was handed over.\n\n" : string.Empty);
        text.Append(PlayRules.Unrehearsed(test).Count > 0 ? "**A draft: nobody has rehearsed it.** It is not to be played yet, and its words and minutes may be wrong.\n\n" : string.Empty);
        text.Append(CultureInfo.InvariantCulture, $"Sentences: {string.Join(' ', test.SentenceFiles)}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"**Played from the guide**, in Swedish, with every key press in order: {test.Link ?? "the owner has the link in the conversation"}. It is made from `plays/{test.Pull}.json`, as this section is.\n\n");
        text.Append(Untried(test));
        text.Append(NewLooks(test));
        for (var i = 0; i < test.Starts.Count; i++)
        {
            var start = test.Starts[i];
            var line = PlayFiles.PlayLine(test.Pull, start.Preset, start.World);
            text.Append(CultureInfo.InvariantCulture, $"### Start {i + 1}: {(line.Length == 0 ? string.Empty : $"`{line}`, ")}{start.Title.En}\n\n");
            text.Append(CultureInfo.InvariantCulture, $"About {start.Minutes} min.{(PlayRules.IsRead(start) ? string.Empty : $" {Tried(test, start)}")}\n\n");
            foreach (var n in start.Steps.Where(s => s.Ask is not null).Select(s => s.Ask!.Value))
            {
                var s = test.Sentences[n - 1];
                text.Append(CultureInfo.InvariantCulture, $"{n}. {Markup.Markdown(s.Title.En)}\n   - Given {Markup.Markdown(s.Given.En)}\n   - When {Markup.Markdown(s.When.En)}\n   - Then {Markup.Markdown(s.Then.En)}\n");
            }

            text.Append('\n');
        }

        return text.Append(CultureInfo.InvariantCulture, $"**Reply form** (one comment, here; the guide fills it in):\n\n```\n{ReplyForm(test, "<machine>")}\n```\n").ToString();
    }

    /// <summary>The reply before anything is answered.</summary>
    /// <param name="test">The play test.</param>
    /// <param name="machine">The machine it is played on.</param>
    /// <returns>A line for the day and the machine, one for each sentence, and one each for the figures and the thing more where they are asked.</returns>
    public static string ReplyForm(PlayTest test, string machine)
    {
        ArgumentNullException.ThrowIfNull(test);
        var lines = Enumerable.Range(1, test.Sentences.Count).Select(n => $"{n}. holds / does not hold / not played: …");
        var feel = test.Feel is { } f ? $"\nThe figures feel: … ({f})" : string.Empty;
        var also = test.Also is { } a ? $"\n{a.En}: …" : string.Empty;
        return $"Played <date> on {machine}, {test.Who}.\n{string.Join('\n', lines)}{feel}{also}";
    }

    /// <summary>Holds a pull request's text against the section.</summary>
    /// <param name="test">The play test.</param>
    /// <param name="text">The pull request's whole text.</param>
    /// <returns>Where they part, in words; null when the section is there as it is made.</returns>
    public static string? Difference(PlayTest test, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var wanted = Lines(Markdown(test));
        var given = Lines(text);
        if (given.Count == 0)
        {
            return $"The text has no section \"{Heading}\".";
        }

        for (var i = 0; i < Math.Max(wanted.Count, given.Count); i++)
        {
            var (w, g) = (wanted.ElementAtOrDefault(i), given.ElementAtOrDefault(i));
            if (w != g)
            {
                return $"Line {i + 1} of the section differs.\n  the file gives: {w ?? "(nothing more)"}\n  the text has:   {g ?? "(nothing more)"}";
            }
        }

        return null;
    }

    // The section's lines, from its heading to the next of its level, without spaces at the ends and empty last lines.
    private static List<string> Lines(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd())
            .SkipWhile(l => l != Heading).ToList();
        var next = lines.Count == 0 ? -1 : lines.FindIndex(1, l => l.StartsWith("## ", StringComparison.Ordinal));
        var section = next < 0 ? lines : lines[..next];
        return section[..(section.FindLastIndex(l => l.Length > 0) + 1)];
    }

    private static string Untried(PlayTest test) => test.Untried is { Count: > 0 } untried
        ? $"**Not tried on {SystemName(test.System)} by anyone, and therefore played first:** {string.Join(", ", untried.Select(u => Markup.Markdown(u.What.En)))}.\n\n"
        : string.Empty;

    // What the owner reads of the locks before saying yes. An older play test has no such answer, and its section stays as it is.
    private static string NewLooks(PlayTest test)
    {
        if (test.NewLooks is not { } looks || test.Pull < PlayRules.LooksAskedFrom)
        {
            return string.Empty;
        }

        var lines = looks.Select(l => $"New in its look: {Markup.Markdown(l.What)}. {(l.LockedBy is { Length: > 0 } file ? $"Locked by `{file}`." : $"Not locked; asked again at {l.AskedAgainAt}.")}");
        return (looks.Count == 0 ? "New in its look: nothing." : string.Join('\n', lines)) + "\n\n";
    }

    private static string Tried(PlayTest test, Start start)
    {
        var tried = start.Tried is { Count: > 0 } trials
            ? "Tried on " + string.Join(", and on ", trials.Select(t =>
                $"{SystemName(t.System)} on {Dates.English(t.Date)} by the {t.By}")) + "."
            : "Not tried by anyone.";
        return PlayRules.IsTried(test, start) ? tried : $"{tried} Not tried on {SystemName(test.System)}.";
    }

    private static string SystemName(string system) => system == "telephone" ? "a telephone" : system;
}
