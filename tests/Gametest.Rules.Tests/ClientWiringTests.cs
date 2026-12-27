using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

/// <summary>
/// What of the client no test can run: that it asks the rules where the rules decide. The tests read its text, so they are red
/// where a line is lost, also in a join of two branches that builds.
/// </summary>
public partial class ClientWiringTests
{
    private static IReadOnlyList<string> Beside => ["MatchGui.cs", "Match.Sound.cs", "Match.Distress.cs", "Match.Heard.cs", "Match.Solids.cs"];

    private static string Match { get; } = ClientProject.RepoFile("client", "Match.cs");

    private static string OnScreen { get; } = ClientProject.RepoFile("client", "MatchGui.cs").ReplaceLineEndings("\n");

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
        Assert.Contains("pace.Look(new(Plays, Tapped(\"stroll\"), keys.IsDown(\"creep\"), keys.IsDown(\"run\"), downed, WayAsked()), (long)now)", Match, StringComparison.Ordinal);
    }

    // Nobody else is shown yet at the Welcome, so who was there is known only by looking on from it.
    [Fact]
    public void TheFirstWindowLooksForTheSecondFromItsWelcomeOn()
    {
        Assert.Contains("secondJoin = new SecondWindowJoin(w.PlayerId);", Match, StringComparison.Ordinal);
        Assert.Contains("secondJoin?.Look(others.Keys, (long)Time.GetTicksMsec()) == true", Match, StringComparison.Ordinal);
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

    // The own body goes the way it really moves, and another's the way its places do, both told from where they face; the figure that has turned to its aim takes that turn out.
    [Fact]
    public void TheLegsAreToldWhichWayOneGoes()
    {
        Assert.Contains("own.ShownWay = ownShownBearing - headingDegrees;", Match, StringComparison.Ordinal);
        Assert.Contains("node.ShownWay = gait.Way;", Match, StringComparison.Ordinal);
        Assert.Contains("gait.Observe((long)now, node.Position.X, node.Position.Z, state.HeadingCentiDegrees / 100.0);", Match, StringComparison.Ordinal);
        Assert.Contains("Way = player.ShownWay,", ClientProject.RepoFile("client", "LandPeople.cs"), StringComparison.Ordinal);
        Assert.Contains("(now, around) = (does with { Way = does.Way + Mathf.RadToDeg(turned) }, surroundings);", ClientProject.RepoFile("client", "PersonFigure.cs"), StringComparison.Ordinal);
    }

    // The coat is told that one stands, and the hips how the weapon has the chest turned.
    [Fact]
    public void TheCoatAndTheHipsAreToldWhatTheyNeed()
    {
        Assert.Contains("Body is { StandsStill: true } ? 1 : 0", ClientProject.RepoFile("client", "SuitCloth.cs"), StringComparison.Ordinal);
        Assert.Contains("new SuitCloth { Name = nameof(SuitCloth), Body = body,", ClientProject.RepoFile("client", "WornSuit.cs"), StringComparison.Ordinal);
        Assert.Contains("body.ChestTurned = ", ClientProject.RepoFile("client", "WeaponHands.cs"), StringComparison.Ordinal);
        Assert.Contains("ArePlain = land is not { IsShown: true },", ClientProject.RepoFile("client", "Match.Sound.cs"), StringComparison.Ordinal);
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

    // The key at the open silo asks by the silo's own number, and the hands reach as for a backpack.
    [Fact]
    public void WhatIsLeftInTheSiloIsAskedForAsABackpackIs()
    {
        var gui = ClientProject.RepoFile("client", "MatchGui.cs").ReplaceLineEndings("\n");
        Assert.Contains("            case GuiDo.FetchOre:\n                AskFor(Silo.ThingId);\n                stoops.Asked((long)Time.GetTicksMsec());\n", gui, StringComparison.Ordinal);
        Assert.Contains("connection?.SendReliable(ThingPick.Take(id));", gui, StringComparison.Ordinal);
    }

    // Before the camera has the motion and before a click takes the mouse, which stays captured with the bag open.
    [Fact]
    public void InTheOpenBagTheMouseIsThePointersAndNotTheCameras()
    {
        string[] order =
        [
            "            case InputEventMouseMotion motion when PointsInBag:\n",
            "                PointInBag(motion.Relative);\n                break;\n",
            "            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button when PointsInBag:\n                HandInBag(button.Pressed);\n                break;\n",
            "            case InputEventMouseMotion motion when Input.MouseMode == Input.MouseModeEnum.Captured:\n                Look(motion.Relative.X",
            "            case InputEventMouseButton { Pressed: true }:\n                Input.MouseMode = Input.MouseModeEnum.Captured;\n",
        ];
        var places = order.Select(o => Match.ReplaceLineEndings("\n").IndexOf(o, StringComparison.Ordinal)).ToArray();

        Assert.All(places, p => Assert.True(p > 0, "client/Match.cs no longer gives the mouse to the open bag the way this test reads it: change the test with it"));
        Assert.Equal(places.Order(), places);
        Assert.Contains("private bool PointsInBag => bagOpen && Input.MouseMode == Input.MouseModeEnum.Captured;", OnScreen, StringComparison.Ordinal);
        Assert.DoesNotContain("Look(", Body("private void PointInBag(Vector2 by)"), StringComparison.Ordinal);
    }

    // Where a thing lies in the bag is the player's own: the button asks the hand and the slots, and no message goes.
    [Fact]
    public void TheButtonInTheOpenBagMovesByTheRulesAndTellsNobody()
    {
        var hand = Body("private void HandInBag(bool down)");
        Assert.Contains("bagHand.Down(SlotPointedAt);", hand, StringComparison.Ordinal);
        Assert.Contains("bagHand.Up(SlotPointedAt) is { } move && bagSlots.Move(move.From, move.To)", hand, StringComparison.Ordinal);
        Assert.DoesNotContain("connection", hand, StringComparison.Ordinal);

        // What was moved is still the chosen one, wherever the pointer has gone before the next frame.
        Assert.Matches(@"bagSlots\.Move\(move\.From, move\.To\)\)\s+\{[^}]*chosenSlot = move\.To;", hand);
        Assert.Contains("screen.SlotAt(at)", OnScreen, StringComparison.Ordinal);

        // What is held stays the chosen one, whatever the pointer goes over.
        Assert.Contains("Choose(bagHand.Chooses(under));", Body("private void LookAtScreen(ulong now)"), StringComparison.Ordinal);
        Assert.Contains("GuiMatch.Choose(sees, bagHand.Chooses(SlotPointedAt))", Body("private void PointInBag(Vector2 by)"), StringComparison.Ordinal);
        Assert.Contains("screen.Hold(bagHand.Held is { } held && held == chosenSlot);", Body("private void LookAtScreen(ulong now)"), StringComparison.Ordinal);
    }

    // Else the pointer stands on the empty square and the corners round another; and a wheel turned in a drag would lose the drag.
    [Fact]
    public void ThePointerIsWhereTheChoiceIs()
    {
        Assert.Matches(@"if \(under == before && chosenSlot != before\)\n +\{[^}]*screen\.Point\(null\);\n +\}", Body("private void LookAtScreen(ulong now)"));
        Assert.Matches(@"if \(does == WheelDo\.Choose && bagHand\.Held is not null\)\n +\{[^}]*return true;\n +\}", Body("private bool WheelChooses(bool up)"));
    }

    // Else the button that comes up later, over another square or in a bag opened anew, moves what was held before.
    [Fact]
    public void WhatIsHeldInTheBagIsLetGoWhenTheMouseOrTheBagIsGone()
    {
        var match = Match.ReplaceLineEndings("\n");
        Assert.Contains("@event.IsActionPressed(actionNames[\"hand_over\"]):\n                bagHand.LetGo();\n", match, StringComparison.Ordinal);
        Assert.Contains("@event.IsActionPressed(actionNames[\"release_mouse\"]):\n                bagHand.LetGo();\n", match, StringComparison.Ordinal);
        Assert.Contains("        hasControls = value;\n        bagHand.LetGo();\n", match, StringComparison.Ordinal);

        // Before the return for the only window.
        Assert.Matches(@"_Notification\(int what\)\n    \{\n        if \(what == NotificationWMWindowFocusOut\)\n        \{[^}]*bagHand\.LetGo\(\);", match);
        Assert.Matches(@"if \(!bagOpen\)\n        \{[^}]*bagHand\.LetGo\(\);\n            screen\.Point\(null\);\n        \}", Body("private void LookAtScreen(ulong now)"));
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

    // The master's volume comes after its limiter: a slider that went to 6 dB took all of it over the ceiling. What is held is held by Volumes.
    [Fact]
    public void TheSoundPagesSlidersEndWhereTheVolumesDo()
    {
        var bench = ClientProject.RepoFile("client", "Audio", "SoundBench.cs");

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

    // A method of MatchGui.cs, to its last brace.
    private static string Body(string head)
    {
        var from = OnScreen.IndexOf(head, StringComparison.Ordinal);
        Assert.True(from > 0, $"client/MatchGui.cs no longer has \"{head}\": change the test with it");
        return OnScreen[from..OnScreen.IndexOf("\n    }\n", from, StringComparison.Ordinal)];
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

    // One who is stopped by what the client does not know of is put back at something unseen.
    [Fact]
    public void TheClientAsksTheSameSolidsAsTheServer()
    {
        Assert.Contains("SolidWorld.Of(welcome?.Silo ?? false, welcome?.Outpost ?? false, welcome?.Car ?? false)", ClientProject.RepoFile("client", "Match.Solids.cs"), StringComparison.Ordinal);
        Assert.Contains("land?.Know(w.Outpost ? outpost.View : null, w.Car);", Match, StringComparison.Ordinal);
        Assert.Contains("car.Place(OnGround);", Match, StringComparison.Ordinal);

        // The camera asks the same boxes.
        var land = ClientProject.RepoFile("client", "LandView.cs");
        Assert.Contains("car?.Free(", land, StringComparison.Ordinal);
        Assert.Contains("car?.IsIn(", land, StringComparison.Ordinal);
        Assert.Contains("CarSite.On()", land, StringComparison.Ordinal);
    }

    // Its measures stand in the list alone: here are the two greys, how deep a box is sunk, and what makes metres and halves.
    [Fact]
    public void TheCarIsDrawnByTheListAlone()
    {
        var view = ClientProject.RepoFile("client", "CarView.cs");

        Assert.Contains("TheCar.Place.Things", view, StringComparison.Ordinal);
        Assert.Subset(new HashSet<string> { "0.42f", "0.52f", "1f", "100f", "2" }, Figures().Matches(view).Select(m => m.Value).ToHashSet(StringComparer.Ordinal));
        Assert.DoesNotContain("Label", view, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"\b\d[\w.]*")]
    private static partial Regex Figures();

    [GeneratedRegex(@"TapActions =\s*\[(.*?)\];", RegexOptions.Singleline)]
    private static partial Regex TapActions();

    [GeneratedRegex(@"""(\w+)""")]
    private static partial Regex Words();

    [GeneratedRegex(@"\bTapped\(""(\w+)""\)")]
    private static partial Regex Tapped();
}
