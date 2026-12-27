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
        Assert.Contains("pace.Look(new(Plays, Tapped(\"stroll\"), keys.IsDown(\"creep\"), keys.IsDown(\"run\"), downed), (long)now)", Match, StringComparison.Ordinal);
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
        Assert.Contains("@event.IsActionPressed(\"hand_over\"):\n                bagHand.LetGo();\n", match, StringComparison.Ordinal);
        Assert.Contains("@event.IsActionPressed(\"release_mouse\"):\n                bagHand.LetGo();\n", match, StringComparison.Ordinal);
        Assert.Contains("        hasControls = value;\n        bagHand.LetGo();\n", match, StringComparison.Ordinal);

        // Before the return for the only window.
        Assert.Matches(@"_Notification\(int what\)\n    \{\n        if \(what == NotificationWMWindowFocusOut\)\n        \{[^}]*bagHand\.LetGo\(\);", match);
        Assert.Matches(@"if \(!bagOpen\)\n        \{[^}]*bagHand\.LetGo\(\);\n            screen\.Point\(null\);\n        \}", Body("private void LookAtScreen(ulong now)"));

        // The bag closes when the line is lost: a click takes the mouse again, and would hold something in a bag that nobody sees.
        var lost = match.IndexOf("        lostBecause = reason;\n", StringComparison.Ordinal);
        Assert.InRange(match.IndexOf("        bagOpen = false;\n", lost, StringComparison.Ordinal), lost, match.IndexOf("\n    }\n", lost, StringComparison.Ordinal));

        // And its key does not open it again behind the way back in.
        Assert.Contains("var pressed = Tapped(\"bag\") && hasControls && !oldScreen && lostBecause is null;", Body("private void ScreenKeys(ulong now)"), StringComparison.Ordinal);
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

    [GeneratedRegex(@"TapActions =\s*\[(.*?)\];", RegexOptions.Singleline)]
    private static partial Regex TapActions();

    [GeneratedRegex(@"""(\w+)""")]
    private static partial Regex Words();

    [GeneratedRegex(@"\bTapped\(""(\w+)""\)")]
    private static partial Regex Tapped();

    // Two windows of one player's must never stand at the gateway at once, and the new match opens the same port again.
    [Fact]
    public void WhoComesBackHasClosedTheOldLineAndTheOldPortFirst()
    {
        var leaving = ClientProject.RepoFile("client", "Match.Leaving.cs");
        var goes = leaving.IndexOf("StartMenu.ComeBack(this, address, slot,", StringComparison.Ordinal);
        Assert.InRange(leaving.IndexOf("connection?.Dispose();", StringComparison.Ordinal), 1, goes);
        Assert.InRange(leaving.IndexOf("handoff?.Dispose();", StringComparison.Ordinal), 1, goes);
        Assert.Contains("NewMatch(address, smokeRun: false, slot, from.HandoffPort,", ClientProject.RepoFile("client", "StartMenu.cs"), StringComparison.Ordinal);
    }

    // The way out is looked at before the screen and the work, so that Esc stops the work in the same frame.
    [Fact]
    public void TheWayOutIsAskedForBeforeTheScreenIsMade()
    {
        Assert.InRange(Match.IndexOf("LookAtLeaving((long)now);", StringComparison.Ordinal), 1, Match.IndexOf("        LookAtScreen(now);", StringComparison.Ordinal));
        foreach (var call in new[] { "LeavingEscape();", "LeavingPress(@event);", "CloseWayOut();", "TakeLeaving(told);", "lostBecause = reason;", "serverTurn = positions.Turn;" })
        {
            Assert.Contains(call, Match, StringComparison.Ordinal);
        }
    }

    // A press is judged in one place, whatever else it does; what E does on the screen while it counts is that same press, and is not sent twice.
    [Fact]
    public void ThatOneStaysIsSaidInOnePlace()
    {
        var leaving = ClientProject.RepoFile("client", "Match.Leaving.cs");
        Assert.Contains("leaving.Press(", leaving, StringComparison.Ordinal);

        // The keys that play and stop music have no physical code, and would pass for a key without a name.
        Assert.Contains("(key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode).ToString()", leaving, StringComparison.Ordinal);
        Assert.Contains("leaving.Escape(hasPlace: !GuiNow.Counts(screenState));", leaving, StringComparison.Ordinal);
        Assert.All(MatchFiles, f => Assert.DoesNotContain("AskToLogOut(", f, StringComparison.Ordinal));
        Assert.All(MatchFiles, f => Assert.DoesNotContain("leaving.Press(", f, StringComparison.Ordinal));
    }

    // The thirty seconds count from the cross. What is taken down after it can fail, as the engine did with a lamp that was lit,
    // and then the servers heard nothing for five seconds more.
    [Fact]
    public void TheGoodbyeIsSaidAtTheCrossAndNotAfterTheRestIsTakenDown()
    {
        var told = Match.IndexOf("if (what == NotificationWMCloseRequest)", StringComparison.Ordinal);
        Assert.InRange(told, 1, Match.IndexOf("if (smoke || slot is null || timeline is not null)", told, StringComparison.Ordinal));
        var block = Match[told..Match.IndexOf('}', told)];
        Assert.Contains("connection?.Dispose();", block, StringComparison.Ordinal);
        Assert.Contains("connection = null;", block, StringComparison.Ordinal);
    }

    // Who has just come back is told "ready in" at the silo, and is not drawn at work that the server does not let them do.
    [Fact]
    public void NobodyIsDrawnAtWorkThatIsNotYetTheirs() =>
        Assert.Contains("HoldsWork = workHeld && leaving.MayShoot(serverTurn),", Match, StringComparison.Ordinal);

    // The shot that is heard, and the wait after it, are for one that the server fires.
    [Fact]
    public void TheShotsSoundAndItsWaitAskTheSameRule()
    {
        var (gui, sound) = (ClientProject.RepoFile("client", "MatchGui.cs"), ClientProject.RepoFile("client", "Match.Sound.cs"));
        Assert.Contains("leaving.MayShoot(serverTurn) && AimedShot.CanFire(", gui, StringComparison.Ordinal);
        Assert.Contains("target && ShotIsFired(target, ", gui, StringComparison.Ordinal);
        Assert.Contains("return ShotIsFired(target, ", sound, StringComparison.Ordinal);
        Assert.Single(MatchFiles, f => f.Contains("AimedShot.CanFire(", StringComparison.Ordinal));
    }

    // The old land gives the engine's settings back when it goes: after the new one has said what it wants, all would be made once more.
    [Fact]
    public void TheOldMatchIsGoneBeforeTheOneThatComesBackIsMadeReady()
    {
        var menu = ClientProject.RepoFile("client", "StartMenu.cs");
        Assert.Contains("Swap(from, match, oldFirst: true);", menu, StringComparison.Ordinal);
        Assert.InRange(menu.IndexOf("tree.Root.RemoveChild(from);", StringComparison.Ordinal), 1, menu.IndexOf("tree.Root.AddChild(to);", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLampIsAsTheBodyHasIt() => Assert.Contains("lampWanted = w.Lamp;", Match, StringComparison.Ordinal);
}
