using System.Text.Json.Nodes;
using Gametest.PlayGuide;

namespace Gametest.Rules.Tests.PlayGuide;

public class PlayRulesTests
{
    // The places of the sample's lines in the first start.
    private const int Work = 1;
    private const int AskOne = 2;
    private const int HandOver = 3;
    private const int Look = 4;
    private const int AskTwo = 5;
    private const int Close = 6;

    [Fact]
    public void TheSampleBreaksNoRule() => Assert.Empty(PlayRules.Check(PlaySample.With(), PlaySample.Files));

    [Fact]
    public void ASentenceIsAskedExactlyOnce()
    {
        Broken("sentence 2 is asked 0 times", t => t.Steps().RemoveAt(AskTwo));
        Broken("sentence 1 is asked 2 times", t => t.Steps().Add(Line("""{ "ask": 1 }""")));
        Broken("sentence 4 is asked, but there are 3", t => t.Steps().Add(Line("""{ "ask": 4 }""")));
    }

    [Fact]
    public void ASentenceIsAskedAfterWhatItAsksAboutIsSeen()
    {
        Broken("sentence 1 is asked before its last step", t => Move(t.Steps(), AskOne, Work));
        Broken("sentence 2 is asked, but no step before it in the start shows it", t => t.Steps()[Look]!["shows"] = new JsonArray());
    }

    [Fact]
    public void AStartHasAPresetThatExists()
    {
        Broken("the preset no-such is not in cluster/presets", t => t["starts"]![0]!["preset"] = "no-such");
        Broken("uses the game's windows, but has no preset", t => t["starts"]![0]!.AsObject().Remove("preset"));
    }

    [Fact]
    public void AStartRunsItsPlayLineOnceInPowerShell() =>
        Broken("runs its play line 0 times in PowerShell", changeShared: s => s["way-in"]![0]!.AsObject().Remove("run"));

    [Fact]
    public void EveryKeyIsInTheInputMap()
    {
        Broken("[Z] is not in the client's input map", t => t.Steps()[Look]!["do"] = "tryck [Z].");
        Broken("[F9] is not in the client's input map", t => t.Steps()[Look]!["do"] = "tryck [F9].");
        Broken("[F] is not a key for server", t => t.Steps().Insert(Look, Line("""{ "in": "server", "do": "tryck [F]." }""")));
    }

    [Fact]
    public void CtrlCIsForTheServerOnly()
    {
        Broken("[Ctrl+C] is not a key for powershell", t => t.Steps().Add(Line("""{ "in": "powershell", "do": "tryck [Ctrl+C]." }""")));
        Assert.Empty(PlayRules.Check(
            PlaySample.With(t => t.Steps().Add(Line("""{ "in": "server", "do": "tryck [Ctrl+C]." }"""))), PlaySample.Files));
    }

    [Fact]
    public void AKeyIsPressedOnlyInTheWindowWithTheControls()
    {
        Broken("presses [F] in second, but first has the controls", t => t.Steps()[Work]!["in"] = "second");
        Broken("presses [Q] in second, but no window of the game has the controls", t =>
        {
            t.Steps().Insert(Look, Line("""{ "in": "server", "do": "läs." }"""));
            t.Steps()[Look + 1]!["do"] = "tryck [Q].";
        });
        Assert.Empty(PlayRules.Check(PlaySample.With(t =>
        {
            t.Steps().Insert(Look, Line("""{ "in": "server", "do": "läs." }"""));
            t.Steps()[Look + 1]!["do"] = "tryck [Q].";
            t.Steps()[Look + 1]!["click"] = true;
        }), PlaySample.Files));
    }

    [Fact]
    public void AHandOverSaysWhereTheControlsGo()
    {
        Broken("presses [F1], but does not say which window gets the controls", changeShared: s => s["hand-over"]![0]!.AsObject().Remove("to"));
        Broken("gives the controls away, but presses no [F1]", t => t.Steps()[Look]!["to"] = "first");
    }

    [Fact]
    public void AKeyLeftHeldNeedsARuleInTheGame()
    {
        Broken("[F] stays held in first, which has no longer the controls", t => t["holdsOn"] = new JsonArray());
        Broken("src/no-such.cs is not in the repository", t => t["holdsOn"]![0]!["rule"] = "src/no-such.cs");
    }

    [Fact]
    public void OnePersonDoesNotGoElsewhereWithAKeyHeld() =>
        Broken("[F] is still held in first when the step is in server", t =>
            t.Steps().Insert(AskOne, Line("""{ "in": "server", "do": "läs." }""")));

    [Fact]
    public void AKeyThatGoesDownIsLetGoInWords()
    {
        Broken("holds [F] and does not let it go", t => t.Steps()[Work]!.AsObject().Remove("holds"));
        Broken("[F] is down from the step before", t => t.Steps().Insert(AskOne, Line("""{ "in": "first", "do": "läs." }""")));
    }

    [Fact]
    public void WhatIsNotTriedWhereItIsPlayedIsSaidAndComesFirst()
    {
        Broken("start 1 is not tried on Windows, and nothing says what is untried", t => t.AsObject().Remove("untried"));
        Broken("the untried \"kill\" is not used in the first start", t => t["untried"]![0]!["id"] = "kill");
        Broken("every start is tried on Windows, but \"untried\" is still there", t => t["starts"]![0]!["tried"]![0]!["system"] = "Windows");
        Broken("start 2 is not tried on Windows, but comes after one that is", t =>
        {
            t["starts"]![0]!["tried"]![0]!["system"] = "Windows";
            t["starts"]![1]!["tried"]![0]!["system"] = "Linux";
        });
    }

    [Theory]
    [InlineData("when", "I hold [E] for 10 s", "the keys")]
    [InlineData("when", "I hold [F] for 11 s", "the numbers")]
    [InlineData("then", "it says {gone}", "the quoted words")]
    public void KeysNumbersAndQuotedWordsAreTheSameInBothLanguages(string part, string english, string what) =>
        Broken($"sentence 1, {part}: {what} differ", t => t["sentences"]![0]![part]!["en"] = english);

    [Fact]
    public void AStartOfTheGameBeginsWithATable() =>
        Broken("begins with no table of what happens", t => t["starts"]![0]!.AsObject().Remove("overview"));

    [Fact]
    public void ACountdownIsWarnedOf()
    {
        Broken("presses [2], which answers a countdown, without \"ready\"", t => t.Steps()[Look]!["do"] = "tryck [2].");
        Broken("the table has 1 countdowns, and the steps warn of 0", t => t.Steps()[Work]!.AsObject().Remove("ready"));
        Broken("[H] answers no countdown", t => t.Steps()[Work]!["ready"]!["press"] = "H");
    }

    [Fact]
    public void AStartOfTheGameEndsWithHowToClose() =>
        Broken("does not end with the shared steps \"close\"", t => t.Steps().RemoveAt(Close));

    [Fact]
    public void AStepNamesOneWindowAndSaysWhatToDo()
    {
        Broken("names no window", t => t.Steps()[Look]!.AsObject().Remove("in"));
        Broken("says nothing to do", t => t.Steps()[Look]!.AsObject().Remove("do"));
    }

    [Fact]
    public void AMarkIsClosed() => Broken("a loose { in \"läs {done.\"", t => t.Steps()[Look]!["do"] = "läs {done.");

    [Fact]
    public void ASentenceFileIsNamedAsTheCheckReadsIt()
    {
        Broken("\"sentences/Silo.feature\" is not sentences/<name>.feature", t => t["sentenceFiles"]![0] = "sentences/Silo.feature");
        Broken("names no sentence file", t => t["sentenceFiles"] = new JsonArray());
        Broken("the new file sentences/x.feature is not among the sentence files", t =>
            t["before"]!["steps"]!.AsArray().Add(Line("""{ "in": "github", "file": { "name": "sentences/x.feature", "text": "Feature: X\n" } }""")));
        Broken("the new file sentences/silo-work.feature does not begin with \"Feature:\"", t =>
            t["before"]!["steps"]!.AsArray().Add(Line("""{ "in": "github", "file": { "name": "sentences/silo-work.feature", "text": "Hej" } }""")));
    }

    private static JsonNode Line(string json) => JsonNode.Parse(json)!;

    private static void Move(JsonArray steps, int from, int to)
    {
        var step = steps[from];
        steps.RemoveAt(from);
        steps.Insert(to, step);
    }

    private static void Broken(string words, Action<JsonNode>? change = null, Action<JsonNode>? changeShared = null)
    {
        var problems = PlayRules.Check(PlaySample.With(change, changeShared), PlaySample.Files);
        Assert.Contains(problems, p => p.Contains(words, StringComparison.Ordinal));
    }
}
