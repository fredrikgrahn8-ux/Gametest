using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

/// <summary>
/// What of the client no test can run: that it asks the rules where the rules decide. The tests read its text, so they are red
/// where a line is lost, also in a join of two branches that builds.
/// </summary>
public partial class ClientWiringTests
{
    private static IReadOnlyList<string> Beside => ["MatchGui.cs", "Match.Sound.cs", "Match.Distress.cs", "Match.Heard.cs"];

    private static string Match { get; } = ClientProject.RepoFile("client", "Match.cs");

    private static string[] MatchFiles { get; } = [Match, .. Beside.Select(f => ClientProject.RepoFile("client", f))];

    // A key that is touched between two long frames is known by its event alone, and only the events of these actions are taken.
    [Fact]
    public void EveryKeyThatIsTappedIsTakenFromItsEvent()
    {
        var list = TapActions().Match(Match);
        Assert.True(list.Success, "client/Match.cs no longer lists its taps the way this test reads it: change the test with it");
        var taken = Words().Matches(list.Groups[1].Value).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        var asked = MatchFiles.SelectMany(f => Tapped().Matches(f)).Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal).ToArray();

        Assert.Contains("stroll", asked);
        Assert.All(asked, a => Assert.Contains(a, taken));
    }

    [Fact]
    public void TheStateThatIsSentIsThePacesOwn()
    {
        Assert.Contains("connection?.Send(pace.Tell(", Match, StringComparison.Ordinal);
        Assert.All(MatchFiles, f => Assert.DoesNotContain("PlayerState.Of(", f, StringComparison.Ordinal));
        Assert.Contains("pace.Look(new(Plays, Tapped(\"stroll\"), keys.IsDown(\"creep\"), keys.IsDown(\"run\"), downed), (long)now)", Match, StringComparison.Ordinal);
    }

    // The own body, the own steps and the screen; the other players' come with what the server tells of them (PersonDeeds).
    [Fact]
    public void TheEyeTheEarAndTheScreenAreToldOfTheWalk()
    {
        Assert.Contains("Strolls = pace.Strolls, CarriedG = carriedG", Match, StringComparison.Ordinal);
        Assert.Contains("Strolls = pace.Strolls,", ClientProject.RepoFile("client", "Match.Sound.cs"), StringComparison.Ordinal);
        Assert.Contains("Pace = pace.Shown,", ClientProject.RepoFile("client", "MatchGui.cs"), StringComparison.Ordinal);
        Assert.Contains("body.Go(now.Goes);", ClientProject.RepoFile("client", "PersonFigure.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("body.ShownSpeed =", ClientProject.RepoFile("client", "PersonFigure.cs"), StringComparison.Ordinal);
    }

    // A backpack lay there as a plain yellow box for a second, for its form was first asked for when somebody had fallen.
    [Fact]
    public void TheBackpacksFormIsAskedForAtTheStartAndAnAwaitedThingIsShownAsTheRulesSay()
    {
        var things = ClientProject.RepoFile("client", "LandThings.cs");

        Assert.Contains("foreach (var recipe in new[] { Backpacks.Recipe, ", things, StringComparison.Ordinal);
        Assert.Contains("Show(box, AwaitedThing.ShowsBox(recipe, ", things, StringComparison.Ordinal);
    }

    // One who falls or wakes is told of it by several messages, and the screen shows them as one change.
    [Fact]
    public void TheScreenIsToldOfTheFallAndOfTheWakingBeforeItIsMade()
    {
        var gui = ClientProject.RepoFile("client", "MatchGui.cs");
        Assert.InRange(gui.IndexOf("heardSounds.Lies(downed || distress.IsDown, (long)now);", StringComparison.Ordinal), 1, gui.IndexOf("sees = SeesNow(now);", StringComparison.Ordinal));
        Assert.Contains("WakesFrom = says.WakesFrom(downed, (long)now),", gui, StringComparison.Ordinal);
    }

    // The comrade at the silo read of the alarm and heard none, and work went on sounding when the line was lost. What is told is told
    // each frame, and from where the messages are taken: a time that is never set makes all the work silent, for good.
    [Fact]
    public void TheEarIsToldOfTheSiloOfTheAlarmThatIsHeardAndOfTheLine()
    {
        var sound = ClientProject.RepoFile("client", "Match.Sound.cs");
        string[] told =
        [
            "Work = SoundWork(xCm, zCm),",
            "return SiloSounds.Of(new SiloTold",
            "IsUp = connection?.IsUp ?? false,",
            "SilentMs = (long)(now - Math.Min(now, lastWorldAtMs)),",
            "Place = welcome!.Silo ? SoundPlaceOf(Silo.XCm, Silo.ZCm, xCm, zCm) : null,",
            "Job = job,",
            "JobAgeMs = (long)(now - Math.Min(now, jobAtMs)),",
            "AlarmFrom = heardSounds.AlarmNow((long)now) is { } alarm ? SoundRoughly(alarm.BearingCentiDegrees, alarm.DistanceMetres) : null,",
        ];

        Assert.All(told, t => Assert.Contains(t, sound, StringComparison.Ordinal));
        Assert.Matches(WorldIsHeardOf(), Match);
        Assert.Matches(JobIsTaken(), Match);
        Assert.Contains("OnHeard(heard);", Match, StringComparison.Ordinal);
        Assert.Contains("heardSounds.Take(heard, (long)Time.GetTicksMsec());", ClientProject.RepoFile("client", "Match.Heard.cs"), StringComparison.Ordinal);
    }

    // The master's volume comes after its limiter: a slider that went to 6 dB took all of it over the ceiling, and was kept into the match.
    [Fact]
    public void NoVolumeGoesPastTheLimiter()
    {
        var settings = ClientProject.RepoFile("client", "Audio", "SoundSettings.cs");
        var bench = ClientProject.RepoFile("client", "Audio", "SoundBench.cs");

        Assert.Contains("AllDb = VolumeSlider.Kept(kept.GetValue(Section, \"all_db\", 0.0).AsDouble());", settings, StringComparison.Ordinal);
        Assert.Contains("WindDb = VolumeSlider.Kept(kept.GetValue(Section, \"wind_db\", 0.0).AsDouble());", settings, StringComparison.Ordinal);
        Assert.Contains("NewSlider(VolumeSlider.SilentDb, VolumeSlider.FullDb, 1, SoundSettings.AllDb)", bench, StringComparison.Ordinal);
        Assert.Contains("NewSlider(VolumeSlider.SilentDb, VolumeSlider.FullDb, 1, SoundSettings.WindDb)", bench, StringComparison.Ordinal);
    }

    // Whether the Welcome is there in the very first step is up to the clock, and the figures' first steps are not even: a drawing came out in one of two ways.
    [Fact]
    public void ADrawnTimelineAsksTheNetworkFromTheSecondStepOn()
    {
        Assert.Matches(AsksFromTheSecondStep(), Match);
        Assert.Single(MatchFiles.SelectMany(f => Polls().Matches(f)));
    }

    // The frame of one who aims goes by the camera and the players as they stand when the picture is drawn: asked for before them it trails a picture behind.
    [Fact]
    public void TheAimsFrameFollowsWhenTheCameraAndThePlayersHaveTheirPlaces()
    {
        string[] order = ["        PlaceCamera();\n        buoys.", "node.Place(OnGround(state.XCm", "land?.Follow([own", "        FollowTarget();"];
        var places = order.Select(o => Match.ReplaceLineEndings("\n").IndexOf(o, StringComparison.Ordinal)).ToArray();

        Assert.All(places, p => Assert.True(p > 0, "client/Match.cs no longer places the camera, the players and the frame the way this test reads it: change the test with it"));
        Assert.Equal(places.Order(), places);
        Assert.Single(MatchFiles, f => f.Contains("screen.Follow(", StringComparison.Ordinal));
        Assert.Contains("private void FollowTarget()", ClientProject.RepoFile("client", "MatchGui.cs"), StringComparison.Ordinal);
    }

    // Both with the time beside them, in the same braces and in the same case.
    [GeneratedRegex(@"if \(message is Positions positions\)\s*\{[^{}]*\blastWorldAtMs = Time\.GetTicksMsec\(\);")]
    private static partial Regex WorldIsHeardOf();

    [GeneratedRegex(@"\bjob = jobNow;(?:(?!break;)[\s\S])*?\bjobAtMs = Time\.GetTicksMsec\(\);")]
    private static partial Regex JobIsTaken();

    [GeneratedRegex(@"if \(timeline is null \|\| Engine\.GetProcessFrames\(\) > 0\)\s*\{\s*connection\?\.Poll\(\);\s*\}")]
    private static partial Regex AsksFromTheSecondStep();

    [GeneratedRegex(@"\bconnection\??\.Poll\(\)")]
    private static partial Regex Polls();

    [GeneratedRegex(@"TapActions =\s*\[(.*?)\];", RegexOptions.Singleline)]
    private static partial Regex TapActions();

    [GeneratedRegex(@"""(\w+)""")]
    private static partial Regex Words();

    [GeneratedRegex(@"\bTapped\(""(\w+)""\)")]
    private static partial Regex Tapped();
}
