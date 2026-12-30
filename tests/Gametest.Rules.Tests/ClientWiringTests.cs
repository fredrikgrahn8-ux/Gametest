using System.Text.RegularExpressions;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Tests;

/// <summary>
/// What of the client no test can run: that it asks the rules where the rules decide. The tests read its text, so they are red
/// where a line is lost, also in a join of two branches that builds.
/// </summary>
public partial class ClientWiringTests
{
    private static IReadOnlyList<string> Beside => ["MatchGui.cs", "Match.Sound.cs", "Match.Distress.cs", "Match.Heard.cs", "Match.Solids.cs", "Match.Trial.cs", "Match.Fight.cs"];

    private static string Match { get; } = ClientProject.RepoFile("client", "Match.cs");

    private static string OnScreen { get; } = ClientProject.RepoFile("client", "MatchGui.cs").ReplaceLineEndings("\n");

    private static string Trial { get; } = ClientProject.RepoFile("client", "Match.Trial.cs");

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
        Assert.Contains("pace.Look(new(Plays, Tapped(\"stroll\"), keys.IsDown(\"creep\"), keys.IsDown(\"run\"), downed, WayAsked(), OnlyWalks), (long)now)", Match, StringComparison.Ordinal);
    }

    // Whoever a shot has slowed walks by the newest word of it, at the keys and in a window that only comes along.
    [Fact]
    public void WhoIsSlowedWalksAsTheServerSays()
    {
        Assert.Contains("private bool OnlyWalks => lastYou?.OnlyWalksTurns > 0;", Match, StringComparison.Ordinal);
        Assert.Contains("wish += OnlyWalks ? along.LimitLength(CarriedLoad.SpeedCmPerSecond(FootSpeeds.StrollCmPerSecond, carriedG) / 100f) : along;", Match, StringComparison.Ordinal);
    }

    // Nobody else is shown yet at the Welcome, so who was there is known only by looking on from it.
    [Fact]
    public void TheFirstWindowLooksForTheSecondFromItsWelcomeOn()
    {
        Assert.Contains("secondJoin = new SecondWindowJoin(w.PlayerId);", Match, StringComparison.Ordinal);
        Assert.Contains("secondJoin?.Look(others.Keys, (long)Time.GetTicksMsec()) == true", Match, StringComparison.Ordinal);
    }

    // A shot goes from where the drawn carbine has its muzzle, however it is held, and only while one is in hand.
    [Fact]
    public void TheClientDrawsFromTheMuzzleItHolds()
    {
        var (hands, fight, view) = (Client("WeaponHands.cs"), Client("Match.Fight.cs"), Client("ShotView.cs"));
        Assert.Contains("* new Vector3(carbine.Muzzle, 0, 0)", MemberOf(hands, "internal Vector3? MuzzleNow"), StringComparison.Ordinal);
        Assert.Contains("internal Vector3? MuzzleNow => Person?.MuzzleNow;", Client("Player.cs"), StringComparison.Ordinal);
        Assert.Contains("public Vector3? MuzzleNow => weapon.MuzzleNow;", Client("PersonFigure.cs"), StringComparison.Ordinal);
        Assert.Contains("new ShotStage(id => NodeOf(id)?.MuzzleNow, id => NodeOf(id)?.ChestNow, ShareOfWay, IsSpent)", fight, StringComparison.Ordinal);
        Assert.Contains("stage.Muzzle(shot.Shooter) is not { } from", view, StringComparison.Ordinal);
        Assert.DoesNotContain("Vector3.Up", fight, StringComparison.Ordinal);
        Assert.DoesNotContain("Player", view, StringComparison.Ordinal);
    }

    // The barrel points at the chest that the shot goes to; the eyes go to the face.
    [Fact]
    public void TheBarrelPointsWhereTheShotGoes()
    {
        Assert.Contains("work, worth, player.Lies, marked?.ChestNow, marked?.GetInstanceId() ?? 0), delta);", Client("LandPeople.cs"), StringComparison.Ordinal);
        Assert.Contains("now.Aims && around.Mark is { } mark", Client("PersonFigure.cs"), StringComparison.Ordinal);
    }

    // All flash, but only the first few that do in a picture light the ground: the own one, and then the nearest (ShotsShown.Drawn).
    [Fact]
    public void OnlySoManyFlashesLightTheGround()
    {
        var view = Client("ShotView.cs");
        Assert.Equal(8, ShotsShown.MostLit);
        Assert.Contains("lit = 0;\n        foreach (var shot in shots)", view, StringComparison.Ordinal);
        Assert.Contains("if (lit++ < ShotsShown.MostLit)\n        {\n            (light.Visible,", view, StringComparison.Ordinal);
        Assert.DoesNotContain("light.Visible,", view.Replace("if (lit++ < ShotsShown.MostLit)\n        {\n            (light.Visible,", "", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    // The press and what is told come to the same list, which is looked at once a picture when all stand where they are to be drawn.
    [Fact]
    public void TheShotsAreShownFromOneList()
    {
        var fight = Client("Match.Fight.cs");
        Assert.Contains("shots.Own(shown, OwnId, markHeld.Target?.PlayerId ?? 0, now);", fight, StringComparison.Ordinal);
        Assert.Contains("case ShotsTold told when welcome is not null:\n                shots.Take(told, OwnId, (long)Time.GetTicksMsec());", Client("Match.cs"), StringComparison.Ordinal);
        Assert.Contains("land?.Follow([own, .. others.Values.Select(o => o.Node)], delta);\n        ShowShots((long)now);", Client("Match.cs"), StringComparison.Ordinal);
    }

    // What is heard of a fight is what is shown of it, from where each is drawn; what the ear was told of a shot and a hit before is for the other worlds.
    [Fact]
    public void TheShotsAreHeardFromTheListThatIsShown()
    {
        var sound = Client("Match.Sound.cs");
        Assert.Contains("return fight is null ? seen : SoundFight(seen, xCm, zCm);", sound, StringComparison.Ordinal);
        Assert.Contains("return fightHeard.Look(seen, shots.Now(now), [.. SoundBodies(xCm, zCm)], OwnId, ShotSounds.Weapon, now);", sound, StringComparison.Ordinal);
        Assert.Contains("SoundPlaceOf(ground.WorldCm(other.Node.Position.X), ground.WorldCm(other.Node.Position.Z), xCm, zCm)", MemberOf(sound, "        foreach (var (id, other) in others)"), StringComparison.Ordinal);
        Assert.Contains("Shot = ShotSounds.Weapon with { Id = soundTally.Shots,", sound, StringComparison.Ordinal);
        Assert.Contains("Rounds = fight is not null && soundTally.ShotFrom is null ? ShotsShown.Rounds : 1", sound, StringComparison.Ordinal);
        Assert.Contains("(match.fight is null || Shots == before) && match.heardSounds.LastShot is { } last", sound, StringComparison.Ordinal);
        Assert.Contains("heardSounds.IsFight = fight is not null;", MemberOf(Client("Match.Fight.cs"), "private bool TakesFight("), StringComparison.Ordinal);
    }

    private static string Client(string file) => ClientProject.RepoFile("client", file).ReplaceLineEndings("\n");

    // From its head to the blank line after it.
    private static string MemberOf(string file, string head)
    {
        var at = file.IndexOf(head, StringComparison.Ordinal);
        Assert.True(at >= 0, $"there is no {head}");
        return file[at..file.IndexOf("\n\n", at, StringComparison.Ordinal)];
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

    // The hips lead, and the chest goes some of the way after them.
    [Fact]
    public void TheChestIsTurnedByItsShare()
    {
        Assert.Contains("turned.Turn(way.Legs, way.Hips, way.Chest);", ClientProject.RepoFile("client", "PlaceholderBody.cs"), StringComparison.Ordinal);
        Assert.Contains("way.Go(posed is null ? speed : 0, Way, delta, IsShouldered, ChestTurned, aims);", ClientProject.RepoFile("client", "PlaceholderBody.cs"), StringComparison.Ordinal);
        var hands = ClientProject.RepoFile("client", "WeaponHands.cs");
        // In this order: the other way round a hand comes off the weapon. And the elbows go with what hangs, which no measure of the hands tells.
        Assert.Contains("var follows = Quaternion.Identity.Slerp((chest * (share * wanted).Inverse()).Normalized(), now.Hangs) * carried;", hands, StringComparison.Ordinal);
        Assert.Contains("PlaceArm(skeleton, 0, right, hold!.RightWrist, carried * aim * now.RightElbow);", hands, StringComparison.Ordinal);
        Assert.Contains("PlaceArm(skeleton, 1, left, hold.LeftWrist, carried * aim * now.LeftElbow);", hands, StringComparison.Ordinal);
    }

    // What is told keeps nothing between two frames, so the figure keeps that the weapon is down, and the legs are told by it too.
    [Fact]
    public void ARunnersWeaponIsKeptDownByTheFigure()
    {
        var figure = ClientProject.RepoFile("client", "PersonFigure.cs");
        var told = figure.IndexOf("(now, around) = (does with", StringComparison.Ordinal);
        var kept = figure.IndexOf("isDown = PersonBearing.IsDownForARun(does.Speed, isDown);", StringComparison.Ordinal);
        var taken = figure.IndexOf("now = now with { Aims = now.Aims && !isDown };", StringComparison.Ordinal);

        Assert.InRange(told, 0, kept);
        Assert.InRange(kept, told, taken);
        Assert.InRange(taken, kept, figure.IndexOf("body.Go(now.Goes);", StringComparison.Ordinal));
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

    // A collar that only bent with the neck stood beside the head as an empty funnel when one aimed. It is told after the head, whose way it goes.
    [Fact]
    public void TheCollarFollowsTheHeadToTheSight()
    {
        var hands = ClientProject.RepoFile("client", "WeaponHands.cs");

        Assert.Contains("body.Throat = (skeleton.FindBone($\"{coat}_{SuitCloth.Collar}\"), skeleton.FindBone($\"{coat}_{SuitCloth.Gaiter}\"));", ClientProject.RepoFile("client", "WornSuit.cs"), StringComparison.Ordinal);
        Assert.InRange(hands.IndexOf("BendThroat(skeleton);", StringComparison.Ordinal), hands.IndexOf("Turn(skeleton, head, looks);", StringComparison.Ordinal), hands.Length);
        Assert.Contains("CollarBend.Moves(HandShape.ToNum(gone))", hands, StringComparison.Ordinal);
    }

    // Where the neck would have it is not where it is drawn: it glides there. And who has had the weapon down begins anew.
    [Fact]
    public void TheHeadGlidesAlongTheSightsLine()
    {
        var hands = ClientProject.RepoFile("client", "WeaponHands.cs");

        Assert.Contains("var asked = WeaponHold.HeadBehindSight(", hands, StringComparison.Ordinal);
        Assert.Contains("var sighted = HandShape.ToGodot(headAlong.Go(asked, HandShape.ToNum(line - eye), HandShape.ToNum(ahead), seconds));", hands, StringComparison.Ordinal);
        Assert.Contains("at = at.Lerp(sighted, now.Sighted);", hands, StringComparison.Ordinal);
        Assert.Contains("headAlong.LetGo();", hands, StringComparison.Ordinal);
        Assert.Contains("Stand(skeleton, delta);", hands, StringComparison.Ordinal);
    }

    // At once upright when he comes to be seen or is put somewhere else, slowly so when he begins to work, and else by how he goes: his own way, and not the one that is told the legs, which has his turn toward the mark in it.
    [Fact]
    public void TheTrunkIsToldOfEveryChange()
    {
        var figure = ClientProject.RepoFile("client", "PersonFigure.cs");

        Assert.Contains("leans.Stand();", figure, StringComparison.Ordinal);
        Assert.Contains("leans.Rest(step);", figure, StringComparison.Ordinal);
        Assert.Contains("leans.Go(now.Speed, goesTo - Mathf.RadToDeg(GetParent<Node3D>().GlobalRotation.Y), -Mathf.RadToDeg(GlobalRotation.Y), step, now.Aims);", figure, StringComparison.Ordinal);
        // The weapon's hands and what the others do bend the same back, and both are to lean as far.
        Assert.Contains("steadied) + (float)leans.Ahead, (float)leans.Right,", figure, StringComparison.Ordinal);
        Assert.Contains("(now.Deed == Deed.Lies ? 0 : more) + (float)leans.Ahead, (float)leans.Right,", figure, StringComparison.Ordinal);
        // Nor does he nod to what he leans for his pace and his load, or for the aim, when he comes to be seen or is put somewhere else.
        Assert.Contains("lean = Mathf.Lerp(lean, wanted, isPlaced ? 1 : 1 - Mathf.Exp(-6 * step));", figure, StringComparison.Ordinal);
        Assert.Contains("steadied = Mathf.Lerp(steadied, now.Aims ? 1 : 0, isPlaced ? 1 : 1 - Mathf.Exp(-6 * step));", figure, StringComparison.Ordinal);
    }

    // The feet stand turned under who holds a weapon and stands, and the hips and the chest with them: the way there and back is gone over, but for who comes to be seen or is put somewhere else.
    [Fact]
    public void HowTheFeetStandIsGoneOverTo() =>
        Assert.Contains(
            "weapon.Walking = Mathf.Lerp(weapon.Walking, (float)Math.Clamp(now.Speed / 1.5, 0, 1), isPlaced ? 1 : 1 - Mathf.Exp(-9 * step));", ClientProject.RepoFile("client", "PersonFigure.cs"), StringComparison.Ordinal);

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

    // The key at a backpack that somebody left asks by its own number, and the hands reach for it.
    [Fact]
    public void ABackpackIsAskedForByItsNumber()
    {
        var gui = ClientProject.RepoFile("client", "MatchGui.cs").ReplaceLineEndings("\n");
        Assert.Contains("                AskFor(backpack.Id);\n                stoops.Asked((long)Time.GetTicksMsec());\n", gui, StringComparison.Ordinal);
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

    // Where a thing lies in the bag is the player's own: the button asks the hand and the slots, and no message goes. What goes over to the
    // other side is told, and what is thrown away is only asked about.
    [Fact]
    public void TheButtonInTheOpenBagDoesWhatTheRulesSayOfADrag()
    {
        var hand = Body("private void HandInBag(bool down)");
        Assert.Contains("bagHand.Down(SlotPointedAt);", hand, StringComparison.Ordinal);
        Assert.Contains("if (bagHand.Up(SlotPointedAt) is not { } move)", hand, StringComparison.Ordinal);
        Assert.Contains("switch (BagDrop.Of(sees, move.From, move.To).Does)", hand, StringComparison.Ordinal);
        Assert.Contains("case DropDoes.Crosses:\n                Cross(move.From);\n                break;", hand, StringComparison.Ordinal);
        Assert.Contains("case DropDoes.AsksToThrow:\n                bagHand.Asks(move.From, sees);\n", hand, StringComparison.Ordinal);
        Assert.DoesNotContain("connection", hand, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\bDo\(", hand);

        // What was moved is still the chosen one, wherever the pointer has gone before the next frame.
        Assert.Matches(@"case DropDoes\.MovesInBag when bagSlots\.Move\(move\.From, move\.To\):\s+//[^\n]*\s+chosenSlot = move\.To;", hand);
        Assert.Contains("screen.SlotAt(at)", OnScreen, StringComparison.Ordinal);

        // What is held stays the chosen one, whatever the pointer goes over.
        Assert.Contains("Choose(bagHand.Chooses(under));", Body("private void LookAtScreen(ulong now)"), StringComparison.Ordinal);
        Assert.Contains("GuiMatch.Choose(sees, bagHand.Chooses(SlotPointedAt))", Body("private void PointInBag(Vector2 by)"), StringComparison.Ordinal);
        Assert.Contains("screen.Hold(bagHand.Held is { } held && held == chosenSlot);", Body("private void LookAtScreen(ulong now)"), StringComparison.Ordinal);
    }

    // The silo is asked to open with every opening of the bag, by its own key and by E, and to shut however the bag is shut; what is told of it
    // is what is shown, with a square for each thing that it keeps.
    [Fact]
    public void WhatStandsBesideTheBagOpensAndShutsWithIt()
    {
        var opens = Body("private void OpenBag(ulong now)");
        Assert.Contains("if (besideOpen.Opens(sees, (long)now) is { } press)\n        {\n            connection?.SendReliable(press);", opens, StringComparison.Ordinal);
        Assert.Contains("bagOpen = true;", opens, StringComparison.Ordinal);
        Assert.Equal(1, OnScreen.Split("bagOpen = true;").Length - 1);
        Assert.Matches(@"if \(open\)\s+\{\s+OpenBag\(now\);", Body("private void ScreenKeys(ulong now)"));
        Assert.Contains("case GuiDo.OpenBeside when !bagOpen:\n                OpenBag(Time.GetTicksMsec());\n                break;", Body("private void Do(GuiDo does)"), StringComparison.Ordinal);

        Assert.Matches(@"if \(!bagOpen\)\n        \{[^}]*screen\.Point\(null\);\n            if \(besideOpen\.Shuts\(\) is \{ \} press\)\n            \{\n                connection\?\.SendReliable\(press\);", Body("private void LookAtScreen(ulong now)"));
        Assert.Contains("case BesideNow told when welcome is not null:\n                besideOpen.Take(told, (long)Time.GetTicksMsec());\n                screenAtMs = 0;\n", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("BagOpen = bagOpen && !besideOpen.Waits((long)now),", OnScreen, StringComparison.Ordinal);
        Assert.Contains("Beside = besideOpen.Told,\n        BesideAtMs = besideOpen.ToldAtMs,\n        BesideSlots = besideOpen.Slots,\n", OnScreen, StringComparison.Ordinal);
    }

    // What is held or asked about is looked at before each state is made: a yes would else be for something that has come in its place.
    [Fact]
    public void WhatIsAskedAboutIsLookedAtBeforeTheScreenIsMade()
    {
        var look = Body("private void LookAtScreen(ulong now)");
        string[] order =
        [
            "sees = SeesNow(now);", "bagHand.Look(sees);", "if (besideOpen.HasTurned(sees))", "chosenSlot = GuiMatch.FirstBeside(sees) ?? chosenSlot;\n                screen.Point(null);",
            "Choose(bagHand.Chooses(under));", "sees = sees with { HeldSpot = bagHand.Held, AskedSpot = bagHand.Asked };", "screenState = GuiMatch.StateOf(sees);",
        ];
        var places = order.Select(o => look.IndexOf(o, StringComparison.Ordinal)).ToArray();
        Assert.All(places, p => Assert.True(p > 0, "client/MatchGui.cs no longer looks at the hand the way this test reads it: change the test with it"));
        Assert.Equal(places.Order(), places);
        Assert.Single(MatchFiles.SelectMany(f => f.Split("GuiMatch.StateOf(").Skip(1)));
    }

    // Only the yes throws away, just what was asked about, and after it nothing is asked.
    [Fact]
    public void OnlyTheYesThrowsAway()
    {
        Assert.Matches(@"case GuiDo\.ThrowAway when bagHand\.Asked is \{ \} asked:\s+foreach \(var gone in GuiMatch\.ToThrow\(sees, asked\)\)\s+\{\s+connection\?\.SendReliable\(gone\);\s+\}\s+bagHand\.LetGo\(\);", Body("private void Do(GuiDo does)"));
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("GuiMatch.ToThrow(").Skip(1)));
        Assert.All(ClientProject.Code(), f => Assert.DoesNotContain("new ThrowAway(", f.Text, StringComparison.Ordinal));
        Assert.Single(MatchFiles.SelectMany(f => f.Split("GuiDo.ThrowAway").Skip(1)));
        Assert.Contains("case GuiDo.Cross:\n                Cross(sees.ChosenSlot);\n                break;", Body("private void Do(GuiDo does)"), StringComparison.Ordinal);
    }

    // Where nothing is sent the body does not stoop, and the log does not say that something went over.
    [Fact]
    public void WhatDoesNotGoOverIsNeitherLoggedNorReachedFor()
    {
        var cross = Body("private void Cross(int spot)");
        Assert.Matches(@"Cross\(int spot\)\s+\{\s+if \(GuiMatch\.ToCross\(sees, spot\) is not \{ Count: > 0 \} presses\)\s+\{\s+return;\s+\}\s+foreach \(var press in presses\)\s+\{\s+connection\?\.SendReliable\(press\);\s+\}", cross);
        Assert.Contains("stoops.Asked(", cross, StringComparison.Ordinal);
        Assert.Contains("match: over from slot", cross, StringComparison.Ordinal);
    }

    // The wheel says no to the question; it neither chooses another thing nor changes the way of the work behind it.
    [Fact]
    public void TheWheelSaysNoToTheQuestion() =>
        Assert.Matches(@"if \(does == WheelDo\.Keep\)\n +\{\n +bagHand\.LetGo\(\);\n +screenAtMs = 0;\n +return true;\n +\}", Body("private bool WheelChooses(bool up)"));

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
        Assert.Matches(@"if \(!bagOpen\)\n        \{[^}]*bagHand\.LetGo\(\);\n            screen\.Point\(null\);\n", Body("private void LookAtScreen(ulong now)"));

        // The bag closes when the line is lost: a click takes the mouse again, and would hold something in a bag that nobody sees.
        var lost = match.IndexOf("        lostBecause = reason;\n", StringComparison.Ordinal);
        Assert.InRange(match.IndexOf("        bagOpen = false;\n", lost, StringComparison.Ordinal), lost, match.IndexOf("\n    }\n", lost, StringComparison.Ordinal));

        // And its key does not open it again behind the way back in.
        Assert.Contains("var pressed = Tapped(\"bag\") && hasControls && !oldScreen && lostBecause is null;", Body("private void ScreenKeys(ulong now)"), StringComparison.Ordinal);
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

    [GeneratedRegex(@"case TrialNow told:\s*TakeTrial\(told\);")]
    private static partial Regex TakesTheWord();

    [GeneratedRegex(@"if \(glide\.IsOld\(back, now\)\)\s*\{[^;]*;\s*return;\s*\}[\s\S]*var isNewPlace = StandsUpBy\(back, now\);\s*glide\.Take\(back, x \* 100\.0, z \* 100\.0, now, isNewPlace, clientTurns\?\.Next \?\? 0\);\s*fetched \|= isNewPlace \|\| IsFar\(back\.State\);")]
    private static partial Regex TakesWhatIsNew();

    [GeneratedRegex(@"if \(!trial\.IsTold \|\| !risen\.IsNewPlace\(other, hasMoved, now\)[^{}]*\)\s*\{\s*return;\s*\}[^{}]*\.StartAnew\(\);")]
    private static partial Regex StartsAnew();

    [GeneratedRegex(@"says\.Take\(told, trial, \(long\)Time\.GetTicksMsec\(\)\);[\s\S]*screenAtMs = 0;")]
    private static partial Regex TellsTheScreen();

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

    // One who plays alone gets one window: no second process, no port to hand the keys over by, and no slot. The two windows
    // are still what [Enter] starts, since the page gives the focus to that button alone.
    [Fact]
    public void TheStartPageCanStartOneWindow()
    {
        var (scene, menu) = (Client("StartMenu.tscn"), Client("StartMenu.cs"));

        Assert.Contains(
            """
            [node name="Alone" type="Button" parent="Center/Lines/Buttons"]
            unique_name_in_owner = true
            layout_mode = 2
            text = "Start alone (1 window)"
            """.ReplaceLineEndings("\n"),
            scene,
            StringComparison.Ordinal);
        Assert.Contains("text = \"Start test match (2 windows)\"", scene, StringComparison.Ordinal);
        Assert.InRange(scene.IndexOf("name=\"Alone\"", StringComparison.Ordinal), scene.IndexOf("name=\"Start\"", StringComparison.Ordinal), scene.Length);

        // The page does not know which world the cluster runs, so it names none.
        Assert.DoesNotContain("preset:", scene, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("alone = GetNode<Button>(\"%Alone\");", menu, StringComparison.Ordinal);
        Assert.Contains("alone.Pressed += OnAlonePressed;", menu, StringComparison.Ordinal);
        Assert.Contains("start.Pressed += OnStartPressed;", menu, StringComparison.Ordinal);

        // Lit when the other is, and never otherwise.
        Assert.Equal(menu.Split("start.Disabled = true;").Length, menu.Split("alone.Disabled = true;").Length);
        Assert.Contains("alone.Disabled = false;", Whole("private void Show("), StringComparison.Ordinal);
        Assert.Equal(2, menu.Split("alone.Disabled = false;").Length);

        var pressed = Whole("private void OnAlonePressed(");
        Assert.Contains("if (found is null)", pressed, StringComparison.Ordinal);
        Assert.Contains("Swap(this, NewMatch(found, smokeRun: false, slot: null));", pressed, StringComparison.Ordinal);
        Assert.All(["TestMatch", "HandoffPorts", "WatchSecondWindow", "handoffPort"], w => Assert.DoesNotContain(w, pressed, StringComparison.Ordinal));

        Assert.Contains("TestMatch.StartSecondWindow(", Whole("private void OnStartPressed("), StringComparison.Ordinal);
        var focus = Whole("private void FocusFirstButton(");
        Assert.Contains("? start\n", focus, StringComparison.Ordinal);
        Assert.DoesNotContain("alone", focus, StringComparison.Ordinal);

        string Whole(string head)
        {
            var from = menu[menu.IndexOf(head, StringComparison.Ordinal)..];
            return from[..from.IndexOf("\n    }", StringComparison.Ordinal)];
        }
    }

    // Asking uses the answer up, so it is asked once, and only for a put-back that is taken.
    [Fact]
    public void TheClientAsksTheTrialForANewPlace()
    {
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("TakesNewPlace(").Length - 1));
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("= StandsUpBy(").Length - 1));
        var taken = Match[Match.IndexOf("private void TakePutBack(", StringComparison.Ordinal)..];
        Assert.Matches(TakesWhatIsNew(), taken[..taken.IndexOf("\n    }", StringComparison.Ordinal)].ReplaceLineEndings("\n"));
        Assert.Contains("headingDegrees = back.State.HeadingCentiDegrees / 100.0;", Trial, StringComparison.Ordinal);
        Assert.Contains("clientTurns?.SendNext();", Trial, StringComparison.Ordinal);
        Assert.Matches(TakesTheWord(), Match);
        Assert.Contains("downed = trial.Lies(you.Body == (byte)Gametest.Logic.BodyState.Downed);", Match, StringComparison.Ordinal);
        Assert.Contains("downed = trial.Lies(lastYou?.Body == (byte)Gametest.Logic.BodyState.Downed);", Trial, StringComparison.Ordinal);
    }

    // Whoever lies there has nothing to press; the keys are followed all the same, so that a hold is no press once it is up. Only in this world.
    [Fact]
    public void TheScreenIsToldOfTheTrialAndTheKeysDoNothingMeanwhile()
    {
        Assert.Contains("Trial = trial,", OnScreen, StringComparison.Ordinal);
        Assert.Matches(TellsTheScreen(), Trial);
        Assert.Contains("private bool LiesInTrial => trial.IsTold && downed;", Trial, StringComparison.Ordinal);
        Assert.Contains("if (does == GuiDo.ComeBack || (does != GuiDo.None && !LiesInTrial))", Body("private void KeyE("), StringComparison.Ordinal);
        Assert.Contains("if (LiesInTrial || distress.IsDown || leaving.IsUp || PressTown())", Body("private void PickUpNearest("), StringComparison.Ordinal);
        Assert.Contains("GuiKeys.Bag(pressed, bagOpen, workHeld, distress.IsDown || LiesInTrial)", OnScreen, StringComparison.Ordinal);
        Assert.Contains("if (Plays && !outpost.RowsOpen && !LiesInTrial)", Body("private void NumberKeys("), StringComparison.Ordinal);
        Assert.Contains("AbilityText.BackpackKeysAct(workHeld) && !LiesInTrial && givePressed)", Match, StringComparison.Ordinal);
        Assert.Contains("if (Tapped(\"hand\") && !LiesInTrial)", Match, StringComparison.Ordinal);
        Assert.Contains("if (Tapped(\"wear\") && !padShoulder && !LiesInTrial)", Match, StringComparison.Ordinal);
    }

    // No other world draws anybody otherwise than before.
    [Fact]
    public void OnlyWhereOnePractisesDoesAnotherStartAnew()
    {
        Assert.Matches(StartsAnew(), Trial);
        Assert.Single(MatchFiles, f => f.Contains("StartAnew()", StringComparison.Ordinal));
        var (anew, added) = (Match.IndexOf("StandsAnew(other, moved.Contains(other.PlayerId), now);", StringComparison.Ordinal), Match.IndexOf("entry.Interpolator.Add(now, other.State);", StringComparison.Ordinal));
        Assert.InRange(anew, 1, added);
        Assert.Contains("risen.Forget(playerId);", Match, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLampIsAsTheBodyHasIt() => Assert.Contains("lampWanted = w.Lamp;", Match, StringComparison.Ordinal);
}
