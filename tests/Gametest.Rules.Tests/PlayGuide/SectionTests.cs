using System.Text.RegularExpressions;
using Gametest.PlayGuide;

namespace Gametest.Rules.Tests.PlayGuide;

public partial class SectionTests
{
    /// <summary>What .github/workflows/owner-plays.yml counts, in its own words, over a section.</summary>
    internal static void IsReadByTheCheck(string section, int sentences)
    {
        var prose = Fence().Replace(section, string.Empty);
        Assert.StartsWith("## What the owner plays, and answers\n", section, StringComparison.Ordinal);
        Assert.Equal(sentences, Number().Count(prose));
        Assert.Equal(sentences, Given().Count(prose));
        Assert.Equal(sentences, When().Count(prose));
        Assert.Equal(sentences, Then().Count(prose));
        Assert.Equal(sentences, Form().Count(Fence().Match(section).Value));
        Assert.DoesNotMatch(Placeholder(), prose);
        Assert.Matches(Files(), prose);
    }

    [Fact]
    public void TheCheckCanReadIt() => IsReadByTheCheck(Section.Markdown(PlaySample.With()), 3);

    [Fact]
    public void ItHoldsASentenceInEnglishUnderItsStart()
    {
        var section = Section.Markdown(PlaySample.With());

        Assert.Contains("""
            ### Start 1: `play 7 -Preset silo-two`, Two hands

            About 5 min. Tried on Linux on 22 December 2026 by the AI. Not tried on Windows.

            1. The casing
               - Given both windows
               - When I hold **F** for 10 s
               - Then it says "done"
            """, section, StringComparison.Ordinal);
        Assert.Contains("**Not tried on Windows by anyone, and therefore played first:** handing over.", section, StringComparison.Ordinal);
        Assert.Contains("```\nPlayed <date> on <machine>, a trial (#7).\n1. holds / does not hold / not played: …\n", section, StringComparison.Ordinal);
    }

    [Fact]
    public void APullRequestsTextIsHeldAgainstIt()
    {
        var test = PlaySample.With();
        var section = Section.Markdown(test);

        Assert.Null(Section.Difference(test, $"Hello.\r\n\r\n{section.Replace("\n", "\r\n", StringComparison.Ordinal)}\r\n\r\n## What it does\r\n\r\nA thing.\r\n"));
        Assert.Contains("the text has:   2. Under", Section.Difference(test, section.Replace("2. Over", "2. Under", StringComparison.Ordinal))!, StringComparison.Ordinal);
        Assert.Contains("(nothing more)", Section.Difference(test, section + "\nMore.\n")!, StringComparison.Ordinal);
        Assert.Contains("no section", Section.Difference(test, "## What it does\n")!, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSectionSaysIt()
    {
        static string Said(string? newLooks, int pull = PlayRules.LooksAskedFrom) => Section.Markdown(PlaySample.Asked(newLooks, pull));

        const string two = """
            [ { "what": "The door of the {silo}", "lockedBy": "baselines/scenes/silo/silo.png" },
              { "what": "A new coat", "askedAgainAt": "G9" } ]
            """;
        Assert.Contains("\n\nNew in its look: nothing.\n\n", Said("[]"), StringComparison.Ordinal);
        Assert.Contains(
            "\n\nNew in its look: The door of the \"silo\". Locked by `baselines/scenes/silo/silo.png`.\n"
            + "New in its look: A new coat. Not locked; asked again at G9.\n\n",
            Said(two),
            StringComparison.Ordinal);
        IsReadByTheCheck(Said(two), 3);
        Assert.Equal(Said(null, PlayRules.LooksAskedFrom - 1), Said("[]", PlayRules.LooksAskedFrom - 1));
        Assert.DoesNotContain("New in its look", Said(null, PlayRules.LooksAskedFrom - 1), StringComparison.Ordinal);
    }

    [GeneratedRegex("^```.*?^```$", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Fence();

    [GeneratedRegex(@"^[0-9]+\. ", RegexOptions.Multiline)]
    private static partial Regex Number();

    [GeneratedRegex(@"^\s*(- )?Given ", RegexOptions.Multiline)]
    private static partial Regex Given();

    [GeneratedRegex(@"^\s*(- )?When ", RegexOptions.Multiline)]
    private static partial Regex When();

    [GeneratedRegex(@"^\s*(- )?Then ", RegexOptions.Multiline)]
    private static partial Regex Then();

    [GeneratedRegex("holds / does not hold")]
    private static partial Regex Form();

    [GeneratedRegex(@"^\s*([0-9]+\. |(- )?(Given|When|Then) ).*<[^>]+>", RegexOptions.Multiline)]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^Sentences:.*sentences/[a-z0-9-]+\.feature", RegexOptions.Multiline)]
    private static partial Regex Files();
}
