using System.Text.Json.Nodes;
using System.Xml.Linq;
using Gametest.PlayGuide;

namespace Gametest.Rules.Tests.PlayGuide;

public class PageTests
{
    private static readonly string Today = Dates.English(DateOnly.FromDateTime(DateTime.Now));

    [Fact]
    public void TheReplySaysWhatWasAnswered()
    {
        using var browser = new StandInBrowser(Page.Html(PlaySample.With()));

        browser.Answer(1, 'y');
        browser.Answer(2, 'x');
        browser.Note(2, "det stod still");
        Assert.Equal($"""
            Played {Today} on Windows (a machine), a trial (#7).
            1. holds
            2. does not hold: det stod still
            3. not answered yet
            The figures feel: … (10 s to answer)
            """, browser.Reply);
        Assert.Equal("Kvar att svara på: 3.", browser.Text("byId.left.textContent"));
        browser.Note(2, string.Empty);
        Assert.Equal("Kvar att svara på: 3. Skriv vad du såg vid mening 2.", browser.Text("byId.left.textContent"));
        browser.Note(2, "det stod still");

        browser.Answer(3, 'n');
        browser.Note(1, "efter två försök");
        browser.Write("feel", "lagom");
        Assert.Equal($"""
            Played {Today} on Windows (a machine), a trial (#7).
            1. holds (efter två försök)
            2. does not hold: det stod still
            3. not played
            The figures feel: lagom (10 s to answer)
            """, browser.Reply);
        Assert.Equal("Alla meningar har ett svar.", browser.Text("byId.left.textContent"));
    }

    [Fact]
    public void OneThingMoreHasItsOwnLineLast()
    {
        var test = PlaySample.With(t => t["also"] = new JsonObject { ["sv"] = "Kom orden {slow}?", ["en"] = "The word slow came" });
        using var browser = new StandInBrowser(Page.Html(test));

        browser.Answer(1, 'y');
        Assert.EndsWith("(10 s to answer)\nThe word slow came: …", browser.Reply, StringComparison.Ordinal);
        browser.Write("also", "ja, look 2");

        Assert.EndsWith("(10 s to answer)\nThe word slow came: ja, look 2", browser.Reply, StringComparison.Ordinal);
        Assert.EndsWith("(10 s to answer)\nThe word slow came: …", Section.ReplyForm(test, "x"), StringComparison.Ordinal);
        Assert.Contains("a loose {", Assert.Single(PlayRules.Check(PlaySample.With(t => t["also"] = new JsonObject { ["sv"] = "Kom {slow?", ["en"] = "x" }), PlaySample.Files)), StringComparison.Ordinal);
    }

    [Fact]
    public void TheReplyIsCopiedAsItStands()
    {
        using var browser = new StandInBrowser(Page.Html(PlaySample.With()));

        browser.Answer(1, 'y');
        browser.Press("Kopiera svaret");

        Assert.Equal(browser.Reply, browser.Text("copied[0]"));
    }

    [Fact]
    public void TicksAnswersAndTheDaySurviveAPause()
    {
        var page = Page.Html(PlaySample.With());
        using var before = new StandInBrowser(page);
        var tick = before.Text("elements.filter(e => e.type === 'checkbox')[1].id");
        before.Choose(tick);
        before.Answer(1, 'x');
        before.Note(1, "nej");

        using var after = new StandInBrowser(page, before.Store.Replace(Today, "2 January 2026", StringComparison.Ordinal));

        Assert.Equal("true", after.Text($"byId['{tick}'].checked"));
        Assert.StartsWith("Played 2 January 2026 on", after.Reply, StringComparison.Ordinal);
        Assert.Contains("1. does not hold: nej", after.Reply, StringComparison.Ordinal);
        Assert.StartsWith("1 av ", after.Text("byId.pos.textContent"), StringComparison.Ordinal);
    }

    [Fact]
    public void ATickStaysRightWhenAnotherStepIsMended()
    {
        using var before = new StandInBrowser(Page.Html(PlaySample.With()));
        var last = before.Text("elements.filter(e => e.type === 'checkbox').at(-1).id");
        before.Choose(last);

        using var after = new StandInBrowser(
            Page.Html(PlaySample.With(t => t.Steps().Insert(1, new JsonObject { ["in"] = "first", ["do"] = "ny." }))), before.Store);

        Assert.Equal(last, after.Text("elements.filter(e => e.checked).map(e => e.id).join()"));
    }

    [Fact]
    public void AnAnswerFollowsItsSentenceAndAChangedOneIsUnanswered()
    {
        using var before = new StandInBrowser(Page.Html(PlaySample.With()));
        before.Answer(1, 'y');
        before.Answer(2, 'x');
        before.Note(2, "nej");
        before.Answer(3, 'y');

        // A sentence is put in first, and the third is changed: 1 and 2 are now 2 and 3.
        using var after = new StandInBrowser(Page.Html(PlaySample.With(t =>
        {
            var sentences = t["sentences"]!.AsArray();
            sentences[2]!["then"]!["sv"] = "det står {green} nu";
            var first = sentences[0]!.DeepClone();
            first["title"]!["sv"] = "Ny";
            sentences.Insert(0, first);
            t.Steps()[2]!["ask"] = 2;
            t.Steps()[5]!["ask"] = 3;
            t.Steps().Add(new JsonObject { ["ask"] = 1 });
            t["starts"]![1]!["steps"]![1]!["ask"] = 4;
        })), before.Store);

        Assert.Contains("1. not answered yet\n2. holds\n3. does not hold: nej\n4. not answered yet", after.Reply, StringComparison.Ordinal);
        Assert.Equal("false", after.Text("byId.news.hidden"));
        Assert.Contains("Sidan har ändrats sedan du var här. Nytt eller ändrat, och därför obesvarat: mening 1, 4.", after.Text("byId.news.textContent"), StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnchangedPageSaysNothingOfChange()
    {
        using var before = new StandInBrowser(Page.Html(PlaySample.With()));
        before.Answer(1, 'y');

        using var after = new StandInBrowser(Page.Html(PlaySample.With()), before.Store);

        Assert.Equal("true", after.Text("byId.news.hidden"));
    }

    [Fact]
    public void StartingOverIsAskedOnceAndTakesEverythingAway()
    {
        using var browser = new StandInBrowser(Page.Html(PlaySample.With()));
        browser.Answer(1, 'y');
        browser.Note(1, "ja");

        browser.Press("Börja om");
        Assert.Equal("false", browser.Text("byId.sure.hidden"));
        browser.Press("Nej, behåll");
        Assert.Equal("true", browser.Text("byId.sure.hidden"));
        Assert.Contains("1. holds (ja)", browser.Reply, StringComparison.Ordinal);

        browser.Press("Börja om");
        browser.Press("Ja, ta bort allt");
        Assert.Contains("1. not answered yet", browser.Reply, StringComparison.Ordinal);
        Assert.Equal("{\"speltest-7\":\"{}\"}", browser.Store);
        Assert.Equal("true", browser.Text("byId.sure.hidden"));
    }

    [Fact]
    public void ABrowserThatKeepsNothingSaysSoAndStillGivesTheReply()
    {
        using var browser = new StandInBrowser(Page.Html(PlaySample.With()), refuses: true);

        Assert.Contains("sparar inget", browser.Text("byId.keeps.textContent"), StringComparison.Ordinal);
        browser.Answer(1, 'y');
        browser.Press("Kopiera svaret");

        Assert.Contains("1. holds", browser.Reply, StringComparison.Ordinal);
        Assert.Equal("reply", browser.Text("selected"));
    }

    [Fact]
    public void WithoutItsScriptThePageIsWholeAndHasTheReplyForm()
    {
        using var browser = new StandInBrowser(Page.Html(PlaySample.With()));
        var page = browser.Document;

        var reply = Assert.Single(page.Descendants("textarea"));
        Assert.Contains("3. holds / does not hold / not played: …", reply.Value, StringComparison.Ordinal);
        Assert.Contains("play 7 -Preset silo-two", page.Descendants("code").Select(c => c.Value));
    }

    [Fact]
    public void AStepWarnsOfItsCountdownAndSaysWhatIfItWasMissed()
    {
        var step = Assert.Single(Spans(PlaySample.With(), "ready"));

        Assert.Equal(
            "Var beredd: ungefär 10 sekunder in i steget kommer en orange rad nere till höger i Vänster: answer: Cool the Cut. Tryck 2 direkt. Hann du inte: steget görs om.",
            step.Value);
        Assert.StartsWith("Vänster: läs det här först.Var beredd", step.Parent!.Value, StringComparison.Ordinal);
        Assert.EndsWith("Håll F. Håll tills det står done.", step.Parent!.Value, StringComparison.Ordinal);
    }

    // The quiet screen tells of a countdown in another place and form than the old one.
    [Fact]
    public void ACountdownCanSayWhereItComes() => Assert.Contains(
        "kommer ett kort nere i mitten i Vänster: answer",
        Assert.Single(Spans(PlaySample.With(t => t.Steps()[1]!["ready"]!["as"] = "ett kort nere i mitten"), "ready")).Value,
        StringComparison.Ordinal);

    [Fact]
    public void WhatNobodyHasTriedIsSaidAtTheStartAndAtTheStep()
    {
        var test = PlaySample.With(t => t.Steps()[1]!["looksWrong"] = "det blinkar.");

        using var browser = new StandInBrowser(Page.Html(test));
        var text = browser.Document.Root!.Value;

        Assert.Contains("Provad på Linux den 22 december 2026 av AI:n. Inte provad på Windows: där är du först.", text, StringComparison.Ordinal);
        Assert.Contains("Det här har ingen provat på Windows än, och därför kommer det först: att lämna över.", text, StringComparison.Ordinal);
        Assert.Equal(
            ["Ser konstigt ut men är rätt: det blinkar.", "Här provas det första gången på Windows: att lämna över."],
            Spans(test, "aside").Select(e => e.Value));
    }

    [Fact]
    public void WhatHasBeenAnsweredSaysSoOnThePageAndInTheSection()
    {
        var test = PlaySample.With(t => t["played"] = JsonNode.Parse("""{ "date": "2026-12-23", "says": "alla 3 håller." }"""));
        using var browser = new StandInBrowser(Page.Html(test));

        Assert.Contains("Spelad och besvarad den 23 december 2026: alla 3 håller.", browser.Document.Root!.Value, StringComparison.Ordinal);
        Assert.Contains("**Played and answered on 23 December 2026.**", Section.Markdown(test), StringComparison.Ordinal);
    }

    [Fact]
    public void ANewFileSaysThatItIsNotSavedYetAndWhatItIsCalled()
    {
        const string Text = "Feature: X\n\n  Scenario: Å & \"b\"\n";
        var test = PlaySample.With(t => t["before"]!["steps"]!.AsArray().Add(new JsonObject
        {
            ["in"] = "github",
            ["file"] = new JsonObject { ["name"] = "sentences/silo-work.feature", ["text"] = Text },
        }));

        using var browser = new StandInBrowser(Page.Html(test));

        var link = browser.Document.Descendants("a").Single(a => a.Value.StartsWith("en ny fil", StringComparison.Ordinal)).Attribute("href")!.Value;
        Assert.Contains("new/main/sentences?filename=silo-work.feature&value=", link, StringComparison.Ordinal);
        Assert.EndsWith(Uri.EscapeDataString(Text), link, StringComparison.Ordinal);
        Assert.Contains("Filen finns inte än", browser.Document.Root!.Value, StringComparison.Ordinal);
        Assert.Contains("två gånger", browser.Document.Root!.Value, StringComparison.Ordinal);
        browser.Press("Kopiera");
        Assert.Equal(Text, browser.Text("copied[0]"));

        using var refusing = new StandInBrowser(Page.Html(test), refuses: true);
        refusing.Press("Kopiera");
        Assert.Equal(Text, refusing.Text("elements.find(e => e.dataset.c && e.dataset.c.startsWith('Feature')).previousElementSibling.textContent"));
    }

    // The page is one file, so the drawing stands in it, and reads as XML with the rest.
    [Fact]
    public void APictureStandsUnderItsStep()
    {
        const string drawn = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 2 2"><title>Uppifrån</title></svg>""";
        var test = PlaySample.With();
        test = test with { Starts = [.. test.Starts.Select(s => s with { Steps = [.. s.Steps.Select(x => x.Do == "läs." ? x with { Picture = "plays/x.svg", Drawn = drawn } : x)] })] };

        using var browser = new StandInBrowser(Page.Html(test));
        var drawing = Assert.Single(browser.Document.Descendants(), e => e.Name.LocalName == "svg");
        Assert.Contains("läs.", drawing.Ancestors("li").Single().Value, StringComparison.Ordinal);
    }

    [Fact]
    public void WaitingForTheAiIsSaidInFull()
    {
        using var browser = new StandInBrowser(Page.Html(PlaySample.With(t =>
            t["before"]!["steps"]!.AsArray().Add(new JsonObject { ["in"] = "chat", ["waits"] = true }))));

        Assert.Contains(
            "Chatten: skriv klart och vänta på mitt svar innan du går vidare. Jag uppdaterar #7, och kontrollerna på GitHub ska bli gröna.",
            browser.Document.Root!.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void WhatIsWrittenInTheFileCannotBreakThePage()
    {
        using var browser = new StandInBrowser(Page.Html(PlaySample.With(t =>
        {
            t["intro"] = "<script>alert(1)</script> & så";
            t["who"] = "\"a\" <b>";
        })));

        Assert.Contains("on Windows (a machine), \"a\" <b>.", browser.Reply, StringComparison.Ordinal);
    }

    private static List<XElement> Spans(PlayTest test, string name)
    {
        using var browser = new StandInBrowser(Page.Html(test));
        return [.. browser.Document.Descendants("span").Where(s => s.Attribute("class")?.Value == name)];
    }
}
