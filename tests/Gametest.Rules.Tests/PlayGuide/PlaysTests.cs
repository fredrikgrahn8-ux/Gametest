using Gametest.PlayGuide;

namespace Gametest.Rules.Tests.PlayGuide;

/// <summary>Every play test in plays/: this is what makes a required check red when one cannot be followed or answered.</summary>
public class PlaysTests
{
    private static readonly string[] Answers = ["holds", "does not hold: …", "not played"];

    public static TheoryData<int> Plays => [.. PlaySample.Files.Numbers()];

    [Fact]
    public void ThereArePlayTests() => Assert.NotEmpty(PlaySample.Files.Numbers());

    [Theory]
    [MemberData(nameof(Plays))]
    public void ItBreaksNoRule(int pull) => Assert.Empty(PlayRules.Check(PlaySample.Files.Read(pull), PlaySample.Files));

    [Theory]
    [MemberData(nameof(Plays))]
    public void ItsSectionIsKeptBesideItAndTheCheckCanReadIt(int pull)
    {
        var test = PlaySample.Files.Read(pull);
        var section = Section.Markdown(test);

        SectionTests.IsReadByTheCheck(section, test.Sentences.Count);
        Assert.True(
            PlaySample.Files.Exists($"plays/{pull}.md") && PlaySample.Files.Text($"plays/{pull}.md") == section,
            $"plays/{pull}.md is not what plays/{pull}.json gives. Run: dotnet run --project src/Gametest.PlayGuide -- section {pull} > plays/{pull}.md");
    }

    [Theory]
    [MemberData(nameof(Plays))]
    public void ItsPageShowsEveryStepAndSentenceAndGivesTheReply(int pull)
    {
        var test = PlaySample.Files.Read(pull);
        using var browser = new StandInBrowser(Page.Html(test));

        var steps = test.Before.Steps.Concat(test.Starts.SelectMany(s => s.Steps)).Concat(test.WhenAllHold).Concat(test.WhenOneDoesNot).Count(s => s.Ask is null);
        Assert.Equal(steps, browser.Document.Descendants("input").Count(e => e.Attribute("type")!.Value == "checkbox"));
        var ids = browser.Document.Descendants().Select(e => e.Attribute("id")?.Value).OfType<string>().ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());

        for (var n = 1; n <= test.Sentences.Count; n++)
        {
            Assert.Contains($"{n}. not answered yet", browser.Reply, StringComparison.Ordinal);
            browser.Choose($"{"yxn"[n % 3]}-{n}");
        }

        Assert.DoesNotContain("not answered yet", browser.Reply, StringComparison.Ordinal);
        for (var n = 1; n <= test.Sentences.Count; n++)
        {
            Assert.Contains($"\n{n}. {Answers[n % 3]}", browser.Reply, StringComparison.Ordinal);
        }
    }
}
