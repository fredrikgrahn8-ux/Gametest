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
        Broken("runs its play line, play 7 -Preset silo-two, 0 times in PowerShell", changeShared: s => s["way-in"]![0]!.AsObject().Remove("run"));

    // The preset of a world that is played on is in the file, for the rules, and is not typed: the world knows it.
    [Fact]
    public void AKeptWorldIsInThePlayLine()
    {
        Assert.Equal("play 151 -World prov -New -Preset outpost-sell", PlayFiles.PlayLine(151, "outpost-sell", new("prov", true)));
        Assert.Equal("play 151 -World prov", PlayFiles.PlayLine(151, "outpost-sell", new("prov")));
        Assert.Equal("play 151 -Preset outpost-sell", PlayFiles.PlayLine(151, "outpost-sell"));
        Assert.Equal(string.Empty, PlayFiles.PlayLine(151, null));
    }

    [Theory]
    [InlineData("""{ "name": "prov" }""", "play 7 -World prov", "play 7 -World prov -Preset silo-two")]
    [InlineData("""{ "name": "prov", "new": true }""", "play 7 -World prov -New -Preset silo-two", "play 7 -World prov -Preset silo-two")]
    [InlineData(null, "play 7 -Preset silo-two", "play 7 -World prov -Preset silo-two")]
    public void AStartWithAWorldRunsJustThatLine(string? world, string line, string typed)
    {
        void World(JsonNode test) => test["starts"]![0]!["world"] = world is null ? null : Line(world);

        var test = PlaySample.With(World);
        Assert.Empty(PlayRules.Check(test, PlaySample.Files));
        Assert.Contains(line, test.Starts[0].Steps.Select(s => s.Run));
        Assert.Contains($"### Start 1: `{line}`, Two hands", Section.Markdown(test), StringComparison.Ordinal);
        Broken($"runs its play line, {line}, 0 times in PowerShell", World, s => s["way-in"]![0]!["run"] = typed);
    }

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
    public void AStepSaysHowAKeyThatCanBeHeldEnds()
    {
        Broken("does not say how [F] ends", t => t.Steps()[Work]!.AsObject().Remove("holds"));
        Broken("does not say how [F] ends", t => t.Steps()[Look]!["do"] = "släpp inte, håll in [F].");
        Broken("does not say how [F] ends", t => t.Steps()[Work]!["up"] = new JsonArray("F"));
        Broken("does not say how [F] ends", t => t.Steps().Insert(AskOne, Line("""{ "in": "first", "do": "läs." }""")));
        Assert.Empty(PlayRules.Check(PlaySample.With(t => t.Steps().Insert(AskOne + 1, Line("""{ "in": "first", "do": "läs.", "holds": ["F"] }"""))), PlaySample.Files));
    }

    [Fact]
    public void WhatIsNotTriedWhereItIsPlayedIsSaidAndComesFirst()
    {
        Broken("start 1 is not tried on Windows, and nothing says what is untried", t => t.AsObject().Remove("untried"));
        Broken("the untried \"kill\" is not used in the first start", t => t["untried"]![0]!["id"] = "kill");
        Broken("every start is tried on Windows, but \"untried\" is still there", t => t["starts"]![0]!["tried"]![0]!["system"] = "Windows");
        Broken("start 1 has been rehearsed by nobody", t => t["starts"]![0]!.AsObject().Remove("tried"));
        Broken("start 2 is not tried on Windows, but comes after one that is", t =>
        {
            t["starts"]![1]!["steps"]![0]!["in"] = "page";
            t["starts"]![1]!["tried"] = t["starts"]![0]!["tried"]!.DeepClone();
            t["starts"]![0]!["tried"]![0]!["system"] = "Windows";
        });
    }

    [Fact]
    public void ADraftIsLetThroughUnrehearsedAndWarnsOfIt()
    {
        var draft = PlaySample.With(t =>
        {
            t["draft"] = true;
            t["starts"]![0]!.AsObject().Remove("tried");
        });

        Assert.Empty(PlayRules.Check(draft, PlaySample.Files));
        Assert.Contains("a draft: nobody has rehearsed start 1. Go through it before the owner plays", PlayRules.Warnings(draft, PlaySample.Files));
        Assert.Contains("Det här är ett utkast. Ingen har gått igenom det från början till slut än", Page.Html(draft), StringComparison.Ordinal);
        Assert.Contains("Ingen har provat den här starten.", Page.Html(draft), StringComparison.Ordinal);
        Assert.Contains("**A draft: nobody has rehearsed it.**", Section.Markdown(draft), StringComparison.Ordinal);
        Broken("every start has been rehearsed: take away \"draft\"", t => t["draft"] = true);
        Assert.DoesNotContain("ett utkast", Page.Html(PlaySample.With()), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("when", "I hold [E] for 10 s", "the keys")]
    [InlineData("when", "I hold [F] for 11 s", "the numbers")]
    [InlineData("when", "I hold [F] for 10 s `now`", "the typed lines")]
    [InlineData("then", "it says {gone}", "the quoted words")]
    public void KeysNumbersAndQuotedWordsAreTheSameInBothLanguages(string part, string english, string what) =>
        Broken($"sentence 1, {part}: {what} differ", t => t["sentences"]![0]![part]!["en"] = english);

    [Fact]
    public void AStartThatIsOnlyReadNeedsNoRehearsal() =>
        Assert.True(PlayRules.IsRead(PlaySample.With().Starts[1]) && PlaySample.With().Starts[1].Tried is null);

    [Fact]
    public void APlayedTestIsNotHeldToTodaysGame()
    {
        static void Old(JsonNode test)
        {
            test["starts"]![0]!["preset"] = "a-preset-that-is-gone";
            test["holdsOn"]![0]!["rule"] = "src/gone.cs";
            test.Steps()[Look]!["do"] = "tryck [Z].";
        }

        Assert.Equal(3, PlayRules.Check(PlaySample.With(Old), PlaySample.Files).Count);
        Assert.Empty(PlayRules.Check(
            PlaySample.With(t =>
            {
                Old(t);
                t["played"] = Line("""{ "date": "2026-12-23", "says": "alla håller." }""");
            }), PlaySample.Files));
    }

    [Fact]
    public void AStartOfTheGameBeginsWithATable() =>
        Broken("begins with no table of what happens", t => t["starts"]![0]!.AsObject().Remove("overview"));

    [Fact]
    public void ACountdownIsWarnedOf()
    {
        Broken("presses [2], which answers a countdown, without \"ready\"", t => t.Steps()[Look]!["do"] = "tryck [2].");
        Broken("the table has 1 countdowns, and the steps warn of 0", t => t.Steps()[Work]!.AsObject().Remove("ready"));
        Broken("[H] answers no countdown", t => t.Steps()[Work]!["ready"]!["press"] = "H");
        Broken("presses [1], which answers a countdown, without \"ready\"", t => t.Steps()[Look]!["do"] = "tryck [1].");
        Assert.Empty(PlayRules.Check(
            PlaySample.With(t =>
            {
                t.Steps()[Work]!["ready"]!["press"] = "1";
                t["starts"]![0]!["overview"]![0]!["you"] = "[1] vid 10 s";
            }), PlaySample.Files));
    }

    // In an open locker or bank the number keys are its rows, and with a weapon in hand they shoot.
    [Theory]
    [InlineData("rows")]
    [InlineData("shots")]
    public void NumberKeysThatAnswerNoCountdownAreSaidToBeSomethingElse(string numbers)
    {
        Assert.Empty(PlayRules.Check(
            PlaySample.With(t =>
            {
                t.Steps()[Look]!["do"] = "tryck [1], sedan [2].";
                t.Steps()[Look]!["numbers"] = numbers;
            }), PlaySample.Files));
        Broken("the table has 1 countdowns, and the steps warn of 0", t =>
        {
            t.Steps()[Work]!["numbers"] = numbers;
            t.Steps()[Work]!.AsObject().Remove("ready");
        });
    }

    // F4 is read by the client's code and stands in no input map.
    [Fact]
    public void TheKeysOfTheQuietScreenAreKnown()
    {
        Assert.Empty(PlayRules.Check(PlaySample.With(t => t.Steps()[Look]!["do"] = "tryck [Alt], [F3] och [F4]."), PlaySample.Files));
        var map = new InputMap(PlaySample.Files.Text("client/project.godot"));
        Assert.False(map.Has("F4"));
        Assert.True(new InputMap(string.Empty, "PhysicalKeycode: Key.F4 }").Has("F4"));
    }

    // N is read by the match itself and stands in no input map.
    [Fact]
    public void TheKeyOfTheWindowThatIsHeardIsKnown() =>
        Assert.Empty(PlayRules.Check(PlaySample.With(t => t.Steps()[Look]!["do"] = "tryck [N]."), PlaySample.Files));

    [Fact]
    public void AStartOfTheGameEndsWithHowToClose() =>
        Broken("does not end with the shared steps \"close\"", t => t.Steps().RemoveAt(Close));

    // Where the pointer is free there is no mouse to let go of, and Esc would do something else.
    [Fact]
    public void AStartMayEndWithTheCross()
    {
        Assert.Equal("cross", PlayRules.Cross);
        Assert.Empty(PlayRules.Check(PlaySample.With(t => t.Steps()[Close]!["use"] = PlayRules.Cross), PlaySample.Files));
        Broken("does not end with the shared steps \"close\", \"cross\" or \"close-alone\"", t => t.Steps()[Close]!["use"] = "way-in");
        Assert.All(["close", "cross"], name => Assert.Contains($"\"{name}\": [", ClientProject.RepoFile("plays", "shared.json"), StringComparison.Ordinal));
    }

    // "Start alone" gives one window, which has the keys all the time: it is neither left nor right, and there is no other to go to.
    [Fact]
    public void TheOnlyWindowHasTheControlsAllTheTime()
    {
        void Alone(JsonNode t)
        {
            t.Steps()[0] = Line("""{ "in": "powershell", "do": "kör.", "run": "$PLAY" }""");
            t.Steps()[Work]!["in"] = "alone";
            t.Steps()[Work]!["holds"] = new JsonArray();
            t.Steps()[Work]!["up"] = new JsonArray("F");
            t.Steps()[HandOver] = Line("""{ "in": "alone", "do": "tryck [Q] och [Enter]." }""");
            t.Steps()[Look]!["in"] = "alone";
            t.Steps()[Close]!["use"] = PlayRules.CloseAlone;
            t.AsObject().Remove("untried");
            t["starts"]![0]!["tried"]![0]!["system"] = "Windows";
        }

        void Shared(JsonNode s) => s[PlayRules.CloseAlone] = new JsonArray(Line("""{ "in": "alone", "do": "klicka på krysset." }"""));

        var test = PlaySample.With(Alone, Shared);
        Assert.Empty(PlayRules.Check(test, PlaySample.Files));
        Assert.Contains("<b>Spelet</b>: läs.", Page.Html(test), StringComparison.Ordinal);
        Broken("[Z] is not in the client's input map", t => { Alone(t); t.Steps()[Look]!["do"] = "tryck [Z]."; }, Shared);
        Broken("does not say how [F] ends", t => { Alone(t); t.Steps()[Work]!.AsObject().Remove("up"); }, Shared);
        Broken("uses the game's windows, but has no preset", t => { Alone(t); t["starts"]![0]!.AsObject().Remove("preset"); }, Shared);
        Broken("does not end with the shared steps \"close\", \"cross\" or \"close-alone\"", t => { Alone(t); t.Steps().RemoveAt(Close); }, Shared);
        Assert.Contains($"\"{PlayRules.CloseAlone}\": [", ClientProject.RepoFile("plays", "shared.json"), StringComparison.Ordinal);
    }

    [Fact]
    public void APictureIsADrawingInPlays()
    {
        Broken("the picture plays/no-such.svg is not in the repository", t => t.Steps()[Look]!["picture"] = "plays/no-such.svg");
        Broken("the picture cluster/fight.json is not plays/<name>.svg", t => t.Steps()[Look]!["picture"] = "cluster/fight.json");
        Broken("the picture plays/../x.svg is not plays/<name>.svg", t => t.Steps()[Look]!["picture"] = "plays/../x.svg");
    }

    [Fact]
    public void AStepNamesOneWindowAndSaysWhatToDo()
    {
        Broken("names no window", t => t.Steps()[Look]!.AsObject().Remove("in"));
        Broken("says nothing to do", t => t.Steps()[Look]!.AsObject().Remove("do"));
        Broken("says nothing to do", t => t.Steps()[Look]!["do"] = " ");
    }

    [Fact]
    public void WhatIsNotThereIsSaid()
    {
        Broken("a step shows sentence 70, but there are 3", t => t.Steps()[Look]!["shows"] = new JsonArray(2, 70));
        Broken("sentence 1, then: a text is empty", t => t["sentences"]![0]!["then"]!["en"] = "");
        Broken("$PLAYY is not known", t => t.Steps().Add(Line("""{ "in": "server", "do": "kör.", "run": "$PLAYY" }""")));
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

    [Fact]
    public void ANewFileIsFollowedByAWaitInTheChat()
    {
        static JsonNode File() => Line("""{ "in": "github", "file": { "name": "sentences/silo-work.feature", "text": "Feature: X\n" } }""");

        Broken("after the new file sentences/silo-work.feature the owner must write in the chat and wait", t => t["before"]!["steps"]!.AsArray().Add(File()));
        Broken("after the new file sentences/silo-work.feature the owner must write in the chat and wait", t =>
        {
            t["before"]!["steps"]!.AsArray().Add(File());
            t["before"]!["steps"]!.AsArray().Add(Line("""{ "in": "chat", "do": "skriv *klart*." }"""));
        });
        Assert.Empty(PlayRules.Check(
            PlaySample.With(t =>
            {
                t["before"]!["steps"]!.AsArray().Add(File());
                t["before"]!["steps"]!.AsArray().Add(Line("""{ "in": "chat", "waits": true }"""));
            }), PlaySample.Files));
    }

    [Fact]
    public void ASentenceFileThatIsNotThereIsAWarning()
    {
        Assert.Empty(PlayRules.Warnings(PlaySample.With(), PlaySample.Files));
        Assert.Contains("sentences/silo-wrok.feature is not in the repository", Assert.Single(
            PlayRules.Warnings(PlaySample.With(t => t["sentenceFiles"]![0] = "sentences/silo-wrok.feature"), PlaySample.Files)), StringComparison.Ordinal);
    }

    [Fact]
    public void APlayTestMustSayWhatIsNewInItsLook()
    {
        Refused("\"newLooks\" is not there", null);
        Refused("newLooks 1 does not say what is new", """[ { "what": " ", "askedAgainAt": "G9" } ]""");
        Refused("newLooks 1, \"a coat.\": \"what\" has a full stop at its end", """[ { "what": "a coat.", "askedAgainAt": "G9" } ]""");
        Refused("\"what\" has a line break", """[ { "what": "a coat\n## and more", "askedAgainAt": "G9" } ]""");
        Refused("\"what\" has a line break", """[ { "what": "a coat\rand more", "askedAgainAt": "G9" } ]""");
        Refused("a loose [ in \"a [door\"", """[ { "what": "a [door", "askedAgainAt": "G9" } ]""");
        Held(null, PlayRules.LooksAskedFrom - 1);
        Held("[]");
    }

    [Fact]
    public void ALockedLookNamesALockedFile()
    {
        Held("""[ { "what": "the silo", "lockedBy": "baselines/scenes/silo/silo.png" }, { "what": "the weapons", "lockedBy": "measures/weapons.tsv" } ]""");
        Refused("README.md is not below baselines/ or measures/", Locked("README.md"));
        Refused("measures/../README.md is not below baselines/ or measures/", Locked("measures/../README.md"));
        Refused("baselines/approvals.tsv locks no look: it is the list of what was approved", Locked("baselines/approvals.tsv"));
        Refused("the lock baselines/scenes/silo is no file in the repository. Name the file, not its folder. Either it is misspelt", Locked("baselines/scenes/silo"));
    }

    // Merged and not played: it stands in plays/ as it was, and nobody has answered it. When its lock is gone, nobody knows
    // any longer what locks the look, so it is red, and the words say the way out.
    [Fact]
    public void AMergedPlayTestThatIsNotPlayedIsToldTheWayOutWhenItsLockIsGone()
    {
        var problem = Assert.Single(PlayRules.Check(PlaySample.Asked(Locked("measures/no-such.tsv")), PlaySample.Files));

        Assert.Equal(
            "newLooks 1, \"the silo\": the lock measures/no-such.tsv is no file in the repository. Either it is misspelt, or it has been taken away: "
            + "then name the lock that took over, \"lockedBy\", or the step where it is asked again, \"askedAgainAt\"",
            problem);
    }

    // The owner may take an old lock away. A play test that has been played is a record, and is not turned red by it.
    [Fact]
    public void ARecordIsNotHeldToALockThatIsGone() => Assert.Empty(PlayRules.Check(
        PlaySample.Asked(Locked("measures/no-such.tsv"), change: t => t["played"] = Line("""{ "date": "2026-12-30", "says": "Bra." }""")),
        PlaySample.Files));

    [Fact]
    public void AWaitingLookNamesAStep()
    {
        Held("""[ { "what": "a coat", "askedAgainAt": "G9" } ]""");
        foreach (var step in new[] { "Z9", "G", "g9", "later" })
        {
            Refused($"newLooks 1, \"a coat\": {step} is not a step in docs/steps.md", $$"""[ { "what": "a coat", "askedAgainAt": "{{step}}" } ]""");
        }
    }

    [Fact]
    public void ALookIsLockedOrWaits()
    {
        const string words = "newLooks 1, \"a coat\": say either which locked file holds it, \"lockedBy\", or at which step it is asked again, \"askedAgainAt\"";
        Refused(words, """[ { "what": "a coat" } ]""");
        Refused(words, """[ { "what": "a coat", "lockedBy": "" } ]""");
        Refused(words, """[ { "what": "a coat", "lockedBy": "measures/weapons.tsv", "askedAgainAt": "G9" } ]""");
    }

    private static string Locked(string path) => $$"""[ { "what": "the silo", "lockedBy": "{{path}}" } ]""";

    private static void Held(string? newLooks, int pull = PlayRules.LooksAskedFrom) =>
        Assert.Empty(PlayRules.Check(PlaySample.Asked(newLooks, pull), PlaySample.Files));

    private static void Refused(string words, string? newLooks) =>
        Assert.Contains(words, Assert.Single(PlayRules.Check(PlaySample.Asked(newLooks), PlaySample.Files)), StringComparison.Ordinal);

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
