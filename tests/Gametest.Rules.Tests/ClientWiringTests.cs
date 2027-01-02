using System.Text.RegularExpressions;
using Gametest.Rules.Camera;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests;

/// <summary>
/// What of the client no test can run: that it asks the rules where the rules decide. The tests read its text, so they are red
/// where a line is lost, also in a join of two branches that builds.
/// </summary>
public partial class ClientWiringTests
{
    private static IReadOnlyList<string> Beside => ["MatchGui.cs", "Match.Sound.cs", "Match.Distress.cs", "Match.Heard.cs", "Match.Solids.cs", "Match.Trial.cs", "Match.Fight.cs", "Match.Mouse.cs"];

    private static string Match { get; } = ClientProject.RepoFile("client", "Match.cs");

    private static string OnScreen { get; } = ClientProject.RepoFile("client", "MatchGui.cs").ReplaceLineEndings("\n");

    private static string Mouse { get; } = ClientProject.RepoFile("client", "Match.Mouse.cs").ReplaceLineEndings("\n");

    private static string Leaving { get; } = ClientProject.RepoFile("client", "Match.Leaving.cs").ReplaceLineEndings("\n");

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
        Assert.Contains("shots.Own(shown, OwnId, markHeld.FiredAt(now), now);", fight, StringComparison.Ordinal);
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
        Assert.Contains("Strolls = pace.Strolls,\n            CarriedG = carriedG,", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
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

    // The pointer is free with the bag open too: on a window a button is the window's, at the event's own place, and beside it the world's.
    [Fact]
    public void OnTheBagTheMouseIsTheBagsAndBesideItTheWorlds()
    {
        Assert.Contains("mouseHand.Down(side, screen?.IsOnWindow(at) == true, now) == MouseDoes.OnWindow", InMouse("private void GoesDown("), StringComparison.Ordinal);
        Assert.Contains("private bool PointsInBag => bagOpen && !Drags;", Mouse, StringComparison.Ordinal);
        Assert.Contains("private bool Drags => mouseHand.Does is MouseDoes.Looks or MouseDoes.Turns;", Mouse, StringComparison.Ordinal);

        // Where the hand moves it is where it is, and not the way back after a drag.
        Assert.Matches(@"else if \(PointsInBag && \(dx, dy\) != \(0, 0\)\)\n +\{\n +//[^\n]*\n +PointInBag\(motion\.Position\);\n", InMouse("private void Moves("));
        var points = Body("private void PointInBag(Vector2 at)");
        Assert.Contains("pointerRests.Moved(at.X, at.Y);", points, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\bLook\(", points);
    }

    [Fact]
    public void OnlyTheLeftButtonReachesTheBag()
    {
        const string AtTheBag = @"\n +HandInBag\({0}\);";
        Assert.Matches(@"== MouseDoes\.OnWindow && side == MouseSide\.Left\)\n +\{\n +PressOnWindow\(\);\n +if \(bagOpen\)\n +\{" + AtTheBag.Replace("{0}", "true, at, with", StringComparison.Ordinal), InMouse("private void GoesDown("));
        Assert.Matches(@"if \(bagOpen && side == MouseSide\.Left && mouseHand\.Does == MouseDoes\.OnWindow\)\n +\{" + AtTheBag.Replace("{0}", "false, at", StringComparison.Ordinal), InMouse("private void GoesUp("));
        Assert.Equal(2, MatchFiles.Sum(f => f.Split(" HandInBag(").Length - 1) - 1);
    }

    // For E and the wheel a pointer that has not moved leaves the choice as it is. For the button it is on nothing: a press there that lifted
    // the chosen thing could end on the line that throws away.
    [Fact]
    public void WhereTheButtonIsIsNeverTheChosenOne()
    {
        var hand = Body("private void HandInBag(");
        var asks = hand.IndexOf("BagDrop.Of(", StringComparison.Ordinal);
        Assert.True(asks > 0, "client/MatchGui.cs no longer asks what a drag does the way this test reads it: change the test with it");
        Assert.DoesNotContain("chosenSlot", hand[..asks], StringComparison.Ordinal);
        Assert.DoesNotContain("SlotPointedAt", hand, StringComparison.Ordinal);
        InOrder(hand, ["bagHand.Down(SlotUnderPointer, ", "var clicked = bagHand.Clicked(SlotUnderPointer);\n", "var square = bagHand.ClickedSquare(SlotUnderPointer);\n", "var dragged = bagHand.Up(SlotUnderPointer);\n", "if (Spots.AnswerOf(clicked)"]);
        Assert.Contains("private int? SlotUnderPointer => pointerRests.At is var (x, y) ? screen?.SlotAt(new Vector2(x, y)) : null;", OnScreen, StringComparison.Ordinal);
        Assert.Contains("private int? SlotPointedAt => pointerRests.At is null ? chosenSlot : SlotUnderPointer;", OnScreen, StringComparison.Ordinal);

        // The press is where it is told to be, and is no move of its own.
        InOrder(hand, ["pointerRests.Pressed(at.X, at.Y, (long)Time.GetTicksMsec());", "if (down)", "bagHand.Down("]);
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("pointerRests.Moved(").Length - 1));
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("pointerRests.Pressed(").Length - 1));
    }

    // Opened, shut, pushed down by what is said, a thing gone over, or chosen with the wheel: what is under the pointer then was not pointed at.
    [Fact]
    public void ThePointerShiftsWithTheSquares()
    {
        Assert.Contains("screen.SquaresMove += () => pointerRests.Shifted((long)Time.GetTicksMsec());", Body("private Control MakeScreen(Node hud)"), StringComparison.Ordinal);
        Assert.Matches(@"if \(BagPlaces\.HaveMoved\(before, places\)\)\n +\{\n +SquaresMove\?\.Invoke\(\);\n", ClientProject.RepoFile("client", "Gui", "GuiView.cs").ReplaceLineEndings("\n"));
        Assert.Contains("view.SquaresMove += () => SquaresMove?.Invoke();", ClientProject.RepoFile("client", "Gui", "MatchScreen.cs"), StringComparison.Ordinal);

        Assert.Matches(@"if \(besideOpen\.HasTurned\(sees\)\)\n +\{[^}]*pointerRests\.Shifted\(\(long\)now\);\n +\}", Body("private void LookAtScreen(ulong now)"));
        Assert.Contains("Choose(GuiMatch.ChooseNext(sees, up));\n            pointerRests.Shifted((long)Time.GetTicksMsec());\n", Body("private bool WheelChooses(bool up)"), StringComparison.Ordinal);

        // What goes over by a drag or by E may land under a pointer that stands still. After a click it lands on the other side, and the next click counts at once.
        Assert.Contains("case DropDoes.Crosses:\n                // It may land under a pointer that stands still.\n                Cross(move.From);\n                pointerRests.Shifted((long)Time.GetTicksMsec());\n                break;", Body("private void HandInBag("), StringComparison.Ordinal);
        Assert.Contains("case GuiDo.Cross:\n                Cross(sees.ChosenSlot);\n                pointerRests.Shifted((long)Time.GetTicksMsec());\n                break;", Body("private void Do(GuiDo does)"), StringComparison.Ordinal);
        Assert.DoesNotContain("pointerRests", Body("private void Cross(int spot, int count = 0)"), StringComparison.Ordinal);
        Assert.Contains("bagHand.Asks(move.From, sees, (long)Time.GetTicksMsec());\n                pointerRests.Shifted((long)Time.GetTicksMsec());\n", Body("private void HandInBag("), StringComparison.Ordinal);

        // What another has put under it since the last look was not there to be pointed at.
        Assert.Matches(@"var was = sees;\n +sees = SeesNow\(now\);", Body("private void LookAtScreen(ulong now)"));
        Assert.Matches(@"var \(before, under\) = \(chosenSlot, SlotPointedAt\);\n +if \(GuiMatch\.CameUnder\(was, sees, bagHand\.Chooses\(under\)\)\)\n +\{\n +pointerRests\.Shifted\(\(long\)now\);\n +under = chosenSlot;\n +\}\n\n +Choose\(bagHand\.Chooses\(under\)\);", Body("private void LookAtScreen(ulong now)"));

        // What is under it is looked at anew when the squares are drawn: the line that throws away is there only then.
        InOrder(Body("private void LookAtScreen(ulong now)"), ["screen.Show(", "screen.Point(bagHand.PointsAt(SlotUnderPointer));"]);
    }

    // The machine's own pointer has the game's shape, so there is one, and it does not come after the hand.
    [Fact]
    public void TheBagDrawsNoArrow()
    {
        foreach (var file in new[] { "GuiLayoutBeside.cs", "GuiLayoutBag.cs" })
        {
            Assert.DoesNotContain("ArrowMark", ClientProject.RepoFile("client", "Gui", file), StringComparison.Ordinal);
        }

        Assert.Equal(["GuiPointer.cs"], ClientProject.Code().Where(f => f.Text.Contains("SetCustomMouseCursor(", StringComparison.Ordinal)).Select(f => Path.GetFileName(f.File)));
        Assert.Contains("Resized += () => GuiPointer.Shape(Size);", ClientProject.RepoFile("client", "Gui", "MatchScreen.cs"), StringComparison.Ordinal);
        Assert.Contains("        GuiPointer.Shape(Size);\n", ClientProject.RepoFile("client", "Gui", "MatchScreen.cs").ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }

    // Nothing brings the place back to the nearest square: outside them it is on none, and what is let go there stays where it lay (BagHandTests, BagSquaresTests).
    [Fact]
    public void ADragOutOfTheWindowsPutsNothingAnywhere()
    {
        Assert.Contains("internal int? SlotAt(Vector2 at) => places?.SpotAt(at.X, at.Y);", ClientProject.RepoFile("client", "Gui", "GuiView.cs"), StringComparison.Ordinal);
        Assert.Contains("public int? SlotAt(Vector2 at) => view.SlotAt(at);", ClientProject.RepoFile("client", "Gui", "MatchScreen.cs"), StringComparison.Ordinal);
        Assert.Matches(@"if \(dragged is not \{ \} move\)\n +\{\n +return;\n +\}", Body("private void HandInBag("));
        Assert.All(ClientProject.Code(), f => Assert.DoesNotContain("places.Reachable(", f.Text, StringComparison.Ordinal));
    }

    // It is hidden and held in a drag that turns the view, and at no other time.
    [Fact]
    public void ThePointerIsFreeButInADrag()
    {
        Assert.Matches(@"if \(Drags\)\n +\{\n +Input\.MouseMode = Input\.MouseModeEnum\.Captured;\n", InMouse("private void HoldPointer()"));
        var sets = ClientProject.Code().Where(f => f.File != "WalkGround.cs").SelectMany(f => SetsTheMouse().Matches(f.Text).Select(m => (f.File, As: m.Groups[1].Value))).ToArray();
        Assert.Equal([("Match.Mouse.cs", "Captured")], sets.Where(s => s.As == "Captured"));
        Assert.Equal(["Match.Mouse.cs", "Match.cs"], sets.Select(s => s.File).Distinct().Order(StringComparer.Ordinal));
        Assert.Equal([("Match.cs", "Visible")], sets.Where(s => s.File == "Match.cs"));
        Assert.Contains("Input.MouseMode = Input.MouseModeEnum.Visible;", In(Match, "private void SetControls(bool value)"), StringComparison.Ordinal);
    }

    // The events of a picture have turned the camera already: the step, the figure and the camera of it have the same heading. The stick's turn comes after the step, as it did.
    [Fact]
    public void TheTurnIsTakenBeforeTheStepAndTheFigure()
    {
        var process = In(Match, "public override void _Process(double delta)");
        string[] order = ["        LookAtWork(now);\n", "        LookAtMouse(delta);\n", "        wish = Plays", "            Look(turn, ", "            StickTurned(turn, delta);\n", "        own.Place(OwnFeet(), headingDegrees);\n"];
        InOrder(process, order);
        Assert.Contains("ComeRound(MouseDoes.Turns, delta);", InMouse("private void StickTurned("), StringComparison.Ordinal);

        // One of the two brings it round in a picture, not both: it would go twice as fast.
        Assert.Matches(@"if \(!StickTurns\)\n +\{\n +ComeRound\(mouseHand\.Does, delta\);\n", InMouse("private void LookAtMouse("));
    }

    // The focus gone, F1, Esc, the line lost, refused, the match over, and whatever covers it: the release is heard in none of them.
    [Fact]
    public void WhatEndsADragFreesThePointer()
    {
        var match = Match.ReplaceLineEndings("\n");
        InOrder(InMouse("private void MouseIsLetGo(bool putBack = true)"), ["mouseHand.LetGo();", "bagHand.LetGo();", "gamepadPlays = false;", "FreePointer(putBack);"]);
        Assert.Contains("@event.IsActionPressed(actionNames[\"hand_over\"]):\n                MouseIsLetGo();\n", match, StringComparison.Ordinal);
        Assert.Contains("@event.IsActionPressed(actionNames[\"release_mouse\"]):\n                Escape();\n", match, StringComparison.Ordinal);
        InOrder(In(Leaving, "private void Escape()"), ["\n            MouseIsLetGo();\n", "return;"]);
        foreach (var place in new[] { "private void OnRefused(string reason)", "private void OnLost(string reason)", "public override void _ExitTree()" })
        {
            Assert.Contains("        MouseIsLetGo();\n", In(Match, place), StringComparison.Ordinal);
        }

        // One who has logged out is one whose line is lost.
        Assert.Contains("lostBecause == AgainText.LoggedOut", ClientProject.RepoFile("client", "Match.Leaving.cs"), StringComparison.Ordinal);
        Assert.Single(MatchFiles, f => f.Contains("lostBecause = ", StringComparison.Ordinal));

        // The land is covered, or the window has not the controls.
        Assert.Matches(@"if \(Plays\)\n +\{\n +mouseHand\.Look\(\(long\)Time\.GetTicksMsec\(\)\);\n +HoldPointer\(\);\n +\}\n +else\n +\{\n +MouseIsLetGo\(\);\n +\}", InMouse("private void LookAtMouse("));
        Assert.Matches(@"case not null when !Plays:\n[^:]*break;\n +case not null when TypesNumber\(@event\):\n +break;\n +case not null when Mouse\(@event\):", In(Match, "public override void _UnhandledInput(InputEvent @event)"));
    }

    // It would be pulled out of the window that one has gone to. Also in the only window, and before the return for it.
    [Fact]
    public void TheFocusGoneDoesNotPullThePointerBack()
    {
        var told = In(Match, "public override void _Notification(int what)");
        var alone = told.IndexOf("if (smoke || slot is null || timeline is not null)", StringComparison.Ordinal);
        Assert.InRange(told.IndexOf("if (what == NotificationWMWindowFocusOut)\n        {\n            // Also in the only window, which keeps the controls: the button may come up in another.\n            MouseIsLetGo(putBack: false);\n", StringComparison.Ordinal), 1, alone);
        Assert.InRange(told.IndexOf("if (what == NotificationWMWindowFocusIn)\n        {\n            mouseHand.Focused((long)Time.GetTicksMsec());\n", StringComparison.Ordinal), 1, alone);
    }

    // A warp while it is held moves nothing, and one that is seen is a jump.
    [Fact]
    public void ThePointerComesBackWhereItWas()
    {
        var frees = InMouse("private void FreePointer(bool putBack)");
        Assert.Matches(@"if \(putBack && Input\.MouseMode == Input\.MouseModeEnum\.Captured\)\n +\{", frees);
        InOrder(frees, ["Input.MouseMode = Input.MouseModeEnum.Hidden;", "Input.WarpMouse(wentDownAt);", "pointerBack.To(wentDownAt.X, wentDownAt.Y);", "Input.MouseModeEnum.Visible"]);

        // In a drag the engine says that the other button is at the middle of the window.
        Assert.Matches(@"if \(Input\.MouseMode != Input\.MouseModeEnum\.Captured\)\n +\{\n +wentDownAt = at;\n", InMouse("private void GoesDown("));
    }

    // The other button can go down before the way back is seen: it is no move of the hand, and the press is where the pointer is put.
    [Fact]
    public void TheWayBackTurnsNothing()
    {
        Assert.Contains("var (x, y) = pointerBack.Place(button.Position.X, button.Position.Y);", InMouse("private bool Mouse(InputEvent @event)"), StringComparison.Ordinal);
        InOrder(InMouse("private bool Mouse(InputEvent @event)"), ["GoesDown(side, new Vector2(x, y), now, StackPress.With(button.ShiftPressed, button.CtrlPressed));", "GoesUp(side, new Vector2(x, y), now);"]);
        InOrder(InMouse("private void Moves("), ["var by = (motion.Relative.X, motion.Relative.Y);", "var (dx, dy) = Input.MouseMode == Input.MouseModeEnum.Captured ? by : pointerBack.Moved(motion.Position.X, motion.Position.Y, by.X, by.Y);", "mouseHand.Move(dx, dy, now);"]);
        Assert.Contains("\n        pointerBack.Picture();\n", InMouse("private void LookAtMouse("), StringComparison.Ordinal);
    }

    // Every picture would cost more than it is worth: the ground is asked a height for each metre of the way.
    [Fact]
    public void PointingIsAskedAtMostEveryFiftyMilliseconds()
    {
        Assert.Equal(50, Pointing.EveryMs);
        InOrder(InMouse("private void LookAtPointed(long now)"), ["else if (askedAt is null || now - pointedAtMs >= Pointing.EveryMs)\n        {\n            AskPointed(now);\n        }", "ShowPointed();"]);
        InOrder(InMouse("private void AskPointed(long now)"), ["(pointedAtMs, askedAt) = (now, pointerAt);", "IsUnder(pointerAt!.Value);", "GuiPointed.Says(sees, on);", "asked = pointedSays is null ? default : on;"]);
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("Pointing.At(").Skip(1)));
        Assert.Single(MatchFiles.SelectMany(f => f.Split(" IsUnder(pointerAt").Skip(1)));

        // When it is asked is set where it is asked, and nowhere else; and it is asked by the picture and by a press of a pointer that has moved since.
        Assert.Single(MatchFiles.SelectMany(f => f.Split("(pointedAtMs, askedAt) = ").Skip(1)));
        Assert.Single(MatchFiles.SelectMany(f => f.Split("pointedAtMs = ").Skip(1)));
        Assert.Equal(2, MatchFiles.Sum(f => f.Split(" AskPointed(now);").Length - 1));

        // After the camera and everybody have their places in the picture: a name would else be of what the pointer was on in the one before.
        InOrder(In(Match, "public override void _Process(double delta)"), ["        PlaceCamera();\n", "                node.Place(OnGround(", "        FollowTarget();\n        LookAtPointed((long)now);\n"]);
    }

    // The camera can stand twelve metres behind the player, and the name over a thing goes by how far off the camera is: so the box does too, and by the same number.
    [Fact]
    public void AThingIsPointedAtOnlyWhereItsNameCanBeDrawn()
    {
        var crates = ClientProject.Code().Single(f => f.File.EndsWith("CrateView.cs", StringComparison.Ordinal)).Text;
        Assert.Contains("VisibilityRangeEnd = GuiPointed.NamedWithinMetres,", crates, StringComparison.Ordinal);
        Assert.Contains("(size.Y / 2) + GuiPointed.NameOverMetres,", crates, StringComparison.Ordinal);
        Assert.Contains("box.Position.DistanceTo(near) <= GuiPointed.NamedWithinMetres &&", crates, StringComparison.Ordinal);
        Assert.Contains("crates.BoxesNear(from)", InMouse("private Pointed IsUnder("), StringComparison.Ordinal);
        Assert.Contains("var (from, way) = (camera.ProjectRayOrigin(at), ", InMouse("private Pointed IsUnder("), StringComparison.Ordinal);
    }

    // Nor before the match is seen, in a drawn timeline, without a line, while the gamepad plays or a button is down, nor with the pointer outside the window: the words go in the same picture.
    [Fact]
    public void NoHoverWithoutTheControls()
    {
        var points = Mouse[Mouse.IndexOf("private bool PointsAtTheWorld => ", StringComparison.Ordinal)..].ReplaceLineEndings("\n");
        points = points[..points.IndexOf(";\n", StringComparison.Ordinal)];
        foreach (var when in new[] { "=> Plays && ", "start?.IsSeen != false", "timeline is null", "lostBecause is null", "!finished", "!gamepadPlays", "!mouseHand.IsDown", "pointerAt is { } at" })
        {
            Assert.Contains(when, points, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("||", points, StringComparison.Ordinal);
        Assert.Contains("private bool Plays => !smoke && hasControls && land?.IsCovered != true;", Match, StringComparison.Ordinal);
        Assert.Contains("if (!PointsAtTheWorld)\n        {\n            (asked, pointedSays, askedAt) = (default, null, null);\n        }", InMouse("private void LookAtPointed(long now)"), StringComparison.Ordinal);

        // Out of the window, also of one that has not the controls, and until it moves in one that gets them.
        var told = In(Match, "public override void _Notification(int what)");
        Assert.InRange(told.IndexOf("if (what == NotificationWMMouseExit)\n        {\n            pointerAt = null;\n", StringComparison.Ordinal), 1, told.IndexOf("if (smoke || slot is null || timeline is not null)", StringComparison.Ordinal));
        Assert.Contains("pointerAt = null;", In(Match, "private void SetControls(bool value)"), StringComparison.Ordinal);
    }

    // On the bag, the silo's squares and the rows the pointer is theirs. After a drag it is where it is put back, and not where the drag held it.
    [Fact]
    public void NoHoverOnAWindow()
    {
        Assert.Contains("&& screen?.IsOnWindow(at) == false && stackHand.Hangs is null;", Mouse, StringComparison.Ordinal);
        InOrder(InMouse("private void Moves("), ["if (Input.MouseMode != Input.MouseModeEnum.Captured)", "pointerBack.Place(motion.Position.X, motion.Position.Y);", "pointerAt = new Vector2(x, y);", "pointerBack.Moved("]);
        Assert.Contains("wentDownAt = at;\n            pointerAt = at;\n", InMouse("private void GoesDown("), StringComparison.Ordinal);
    }

    // The name is in one place and not in two, and with the old screen the line over the head stays, which says more.
    [Fact]
    public void WhoIsPointedAtHasNoNameOverTheHeadToo()
    {
        Assert.Contains("other.Node.IsPointedAt = !oldScreen && pointed == new Pointed(PointedKind.Player, id);", InMouse("private void LookAtPointed(long now)"), StringComparison.Ordinal);
        var player = ClientProject.RepoFile("client", "Player.cs");
        Assert.Contains("Label.Visible = shows && !isPointedAt;", player, StringComparison.Ordinal);
        Assert.Contains("Label.Visible = isWorthAName && !value;", player, StringComparison.Ordinal);
    }

    // Where the words have no room the pointer is on nothing: a click must not mark one whose name was not seen.
    [Fact]
    public void WhatIsNotShownIsNotPointedAt()
    {
        Assert.Contains("asked = pointedSays is null ? default : on;", InMouse("private void AskPointed(long now)"), StringComparison.Ordinal);
        Assert.Contains("private void ShowPointed() => pointed = screen?.Points(pointedSays, pointerAt ?? Vector2.Zero) == true ? asked : default;", Mouse, StringComparison.Ordinal);
        InOrder(InMouse("private void LookAtPointed(long now)"), ["AskPointed(now);", "ShowPointed();", "foreach (var (id, other) in others)"]);
        Assert.Single(MatchFiles.SelectMany(f => f.Split(" pointed = ").Skip(1)));
    }

    // Who has stepped in under a pointer that stands still, or has walked on before the button is let go, is not who was clicked: that is whose name stood
    // there when it went down. A pointer that has moved since is asked for there and then, by the very same question, words and room and all.
    [Fact]
    public void TheOneWhoseNameStoodThereIsMarked()
    {
        InOrder(InMouse("private Pointed PointedNow(long now)"), ["if (!PointsAtTheWorld)\n        {\n            return default;\n        }", "if (askedAt != pointerAt)\n        {\n            AskPointed(now);\n            ShowPointed();\n        }", "return pointed;"]);

        // Before the press is the mouse's, for the pointer is on nothing while a button is down; and before the gamepad's hidden pointer is taken for one that was seen.
        InOrder(InMouse("private void GoesDown("), ["pointerAt = at;", "pressedOn = side == MouseSide.Left ? PointedNow(now) : default;", "gamepadPlays = false;", "mouseHand.Down("]);
        InOrder(InMouse("private void GoesUp("), ["mouseHand.Look(now);\n", "if (mouseHand.Up(side, now))\n        {\n            Clicks(pressedOn, now);\n        }"]);
        Assert.Equal(1, MatchFiles.Sum(f => f.Split(" pressedOn = ").Length - 1));
        Assert.Equal(1, MatchFiles.Sum(f => f.Split(" Clicks(pressedOn, now);").Length - 1));

        var clicks = InMouse("private void Clicks(Pointed on, long now)");
        InOrder(clicks, ["case PointedKind.Nothing:\n                return;", "case PointedKind.Player:\n", "                if (markHeld.Click(on.Id, now) is not { } mark)\n                {\n                    return;\n                }", "connection?.SendReliable(mark);", "case var _ when !thingMark.Click(on, now):\n                return;", "PressThatMarks();", "screenAtMs = 0;", "{(on.Kind == PointedKind.Player ? \"asks to mark\" : \"marks\")}"]);
        Assert.DoesNotContain("pointed", clicks, StringComparison.Ordinal);
        Assert.Contains("private void PressThatMarks() => leaving.Press(\"Left\");", Leaving, StringComparison.Ordinal);
        Assert.Equal(1, MatchFiles.Append(Leaving).Sum(f => f.Split("PressThatMarks();").Length - 1));
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("markHeld.Click(").Skip(1)));
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("thingMark.Click(").Skip(1)));
    }

    // A window has the press for itself: the pointer is on nothing in the world there, and the release of one that began there is no click.
    [Fact]
    public void AClickOnAWindowMarksNobody()
    {
        Assert.Contains("&& screen?.IsOnWindow(at) == false && stackHand.Hangs is null;", Mouse, StringComparison.Ordinal);
        Assert.Contains("if (!PointsAtTheWorld)\n        {\n            return default;\n        }", InMouse("private Pointed PointedNow(long now)"), StringComparison.Ordinal);
        var hand = new MouseHand();
        hand.Down(MouseSide.Left, true, 1_000);
        Assert.False(hand.Up(MouseSide.Left, 1_050));
    }

    // Tab lets go of who is marked, or marks the nearest, and asks nothing of what was clicked beside them.
    [Fact]
    public void TabIsAsBefore()
    {
        Assert.Contains("connection?.SendReliable(markHeld.Press(now));", In(Match, "private void PressMark(long now)"), StringComparison.Ordinal);
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("markHeld.Press(").Skip(1)));
        Assert.Contains("if (Tapped(\"mark\"))\n            {\n                PressMark((long)now);\n            }", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }

    // What is marked is known before the screen is made of it, and what is gone or long out of reach is let go in the same look.
    [Fact]
    public void TheScreenIsToldOfWhatIsMarked()
    {
        InOrder(Body("private void LookAtScreen(ulong now)"), ["sees = SeesNow(now);", "thingMark.Look(sees, (long)now);", "sees = sees with { HeldSpot = bagHand.Held, AskedSpot = bagHand.Asked, Asks = stackHand.Asks, Hangs = stackHand.Hangs, Marked = thingMark.Held };", "screenState = GuiMatch.StateOf(sees);", "MarkedAt());"]);
        Assert.Contains("screen.Follow(TargetAt(), MarkedAt());", Body("private void FollowTarget()"), StringComparison.Ordinal);

        // It is kept for ten seconds out of reach, and so farther off than what is named.
        var at = InMouse("private Rect2 MarkedAt()");
        Assert.Contains("crates.BoxOf(thingMark.Held.Id)", at, StringComparison.Ordinal);
        Assert.DoesNotContain("BoxesNear", at, StringComparison.Ordinal);
        Assert.Contains("GuiMatch.MarkedThing(sees) ?? ThingPick.NearestCrate(", Body("private void PickUpNearest()"), StringComparison.Ordinal);
    }

    // Between the legs of the silo as the highland has it one sees whoever stands behind it, where the server's line meets a solid.
    [Fact]
    public void WhoIsSeenBetweenTheSilosLegsIsPointedAt()
    {
        var silo = ClientProject.RepoFile("client", "SiloView.cs");
        Assert.Contains("internal bool HasLegs => box.Layers == 0;", silo, StringComparison.Ordinal);
        Assert.Contains("GuiPointed.Silo(new(foot.X, foot.Y, foot.Z), HasLegs)", silo, StringComparison.Ordinal);
        Assert.Contains("SolidWorld.Of((welcome?.Silo ?? false) && !(silo.HasLegs && box.What.Kind == PointedKind.Player), ", InMouse("private Pointed IsUnder("), StringComparison.Ordinal);
    }

    // The camera sees over walls and round corners: the character's own line is the server's, and past what is drawn. One's own figure has no box, and so the pointer goes through it.
    [Fact]
    public void WhatIsPointedAtIsSeenByTheCharacterToo()
    {
        var under = InMouse("private Pointed IsUnder(Vector2 at)");
        InOrder(under, ["Pointing.At(Plain(from), Plain(way), pixelAtOne, boxes, GroundAt, Free, CharacterSees);", "Math.Min((float)walls(one, other), outpost.View.Free(one, other));", "SolidWorld.Of((welcome?.Silo ?? false) ", ", welcome?.Outpost ?? false, welcome?.Car ?? false)", "return Pointing.IsInSight(solids, Ground.SmallWorld, stands, Pointing.SeenAt(box.What, (", "&& Pointing.IsSeenFrom(Plain(eyes), box.What, boxes, GroundAt, Free);"]);
        Assert.DoesNotContain("own.", under, StringComparison.Ordinal);
        Assert.DoesNotContain("car", under.Replace("welcome?.Car", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void NobodyWalksInAWorldThatIsGone()
    {
        Assert.Contains("private bool Playing => timeline is not null || ((hasControls || gamepadPlays) && lostBecause is null);", Match, StringComparison.Ordinal);
        Assert.Contains("private Vector2 Asked() => Playing ? ", Match, StringComparison.Ordinal);
    }

    // Who works, or lies there, looks round with either button and with the stick, and stays as it was.
    [Fact]
    public void WhoWorksOrLiesThereTurnsOnlyTheCamera()
    {
        Assert.Contains("private bool StaysPut => workHeld || LiesThere;", Mouse, StringComparison.Ordinal);

        // Whoever fell in a trial is downed too (TheScreenIsToldOfTheTrialAndTheKeysDoNothingMeanwhile). It is asked in one place, for the eyes too.
        Assert.Contains("private bool LiesThere => downed || distress.IsDown;", Mouse, StringComparison.Ordinal);
        Assert.Contains("(LiesThere ? LyingEyesMetres : EyesMetres)", InMouse("private Pointed IsUnder("), StringComparison.Ordinal);
        Assert.Contains("comesRound = TurnAbout.IsComingRound(comesRound, does, StaysPut, cameraYawOffset);", InMouse("private void ComeRound(MouseDoes does, double delta)"), StringComparison.Ordinal);
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("TurnAbout.IsComingRound(").Length - 1));
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("TurnAbout.ComesRound(").Length - 1));

        var match = Match.ReplaceLineEndings("\n");
        Assert.DoesNotContain("workHeld", In(Match, "private void Look(double turn, double tilt)"), StringComparison.Ordinal);
        var stick = match.IndexOf("private bool StickLooks =>", StringComparison.Ordinal);
        Assert.DoesNotContain("workHeld", match[stick..match.IndexOf(';', stick)], StringComparison.Ordinal);

        // The picture in which the work begins turns nobody.
        InOrder(match, ["        LookAtWork(now);\n", "        LookAtMouse(delta);\n"]);
    }

    // A drag can begin and end between two pictures, and the character comes all the way round after it all the same.
    [Fact]
    public void AFlickWithinOnePictureBringsTheCharacterRound()
    {
        Assert.Contains("private void HearTurn() => comesRound = mouseHand.Does == MouseDoes.Turns || (comesRound && mouseHand.Does != MouseDoes.Looks);", Mouse, StringComparison.Ordinal);
        InOrder(InMouse("private void GoesUp("), ["mouseHand.Look(now);\n", "HearTurn();\n", "mouseHand.Up(side, now)"]);
        Assert.Contains("HearTurn();", InMouse("private void GoesDown("), StringComparison.Ordinal);
        InOrder(InMouse("private void Moves("), ["mouseHand.Move(", "HearTurn();"]);
    }

    // What the hand gives of a move turns the view, and not all of it: the first pixels of a drag turn nothing.
    [Fact]
    public void ADragTurnsByWhatTheHandGivesOfIt() =>
        Assert.Contains("Look(mouseHand.TurnsBy.X * CameraSettings.MouseDegreesPerPixel, mouseHand.TurnsBy.Y * CameraSettings.MouseDegreesPerPixel);", InMouse("private void Moves("), StringComparison.Ordinal);

    [Fact]
    public void ANewPlaceHasTheCameraBehind()
    {
        Assert.Contains("(cameraYawOffset, padsOffset, comesRound) = (0, 0, false);", Mouse, StringComparison.Ordinal);
        InOrder(In(Match, "private void OnWelcome(Welcome w)"), ["headingDegrees = w.Place.HeadingCentiDegrees / 100.0;\n        StandsBehind();\n", "PlaceCamera();"]);
        Assert.Contains("fetched = false;\n        StandsBehind();\n", ClientProject.RepoFile("client", "Match.Distress.cs").ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("headingDegrees = back.State.HeadingCentiDegrees / 100.0;\n        StandsBehind();\n", Trial.ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }

    // The camera stays where the mouse has put it. Only the gamepad's own button gives back what it took, and no more than that.
    [Fact]
    public void TheOffsetReturnsForTheGamepadAlone()
    {
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("CameraRig.ReturnTowardZero(").Length - 1));
        var process = In(Match, "public override void _Process(double delta)");
        Assert.Matches(@"if \(padsOffset != 0 && !keys\.IsDown\(""free_look""\)\)\n +\{\n +var left = CameraRig\.ReturnTowardZero\(padsOffset, CameraSettings\.FreeLookReturnDegreesPerSecond, delta\);\n +\(cameraYawOffset, padsOffset\) = \(Wrap\(cameraYawOffset - padsOffset \+ left\), left\);", process);
        Assert.Equal(1, MatchFiles.Sum(f => f.Split("padsOffset = Wrap(padsOffset + turn);").Length - 1));
        Assert.Matches(@"if \(StickTurns\)\n +\{\n +ComeRound\(MouseDoes\.Turns, delta\);\n +return;\n +\}\n\n +comesRound = false;\n +padsOffset = Wrap\(padsOffset \+ turn\);", InMouse("private void StickTurned("));
        Assert.Contains("private bool StickTurns => Plays && Playing && StickLooks && !keys.IsDown(\"free_look\");", Mouse, StringComparison.Ordinal);
    }

    // What the owner chose on 28 December 2026: the camera at the side changes nothing of where W, A and D go.
    [Fact]
    public void WGoesTheWayTheCharacterFacesAndAAndDStepAside()
    {
        var wish = In(Match, "private Vector2 Wish()");
        Assert.Contains("var h = Mathf.DegToRad(headingDegrees);", wish, StringComparison.Ordinal);
        Assert.DoesNotContain("CameraYawDegrees", wish, StringComparison.Ordinal);
        Assert.DoesNotContain("cameraYawOffset", wish, StringComparison.Ordinal);
    }

    [Fact]
    public void HeldWorkStillStandsStill() =>
        Assert.Contains("wish = Plays && !downed && standing && !workHeld && !HasLoggedOut ? Wish() : Vector2.Zero;", Match, StringComparison.Ordinal);

    [Fact]
    public void OnlyTheWindowWithTheControlsHearsTheMouse() =>
        Assert.Matches(@"if \(!hasControls\)\n +\{\n[^}]*return;\n +\}[\s\S]*switch \(@event\)", In(Match, "public override void _UnhandledInput(InputEvent @event)"));

    // To turn the view while the seconds count, or with the card up, is not to stay: only what comes of a click is.
    [Fact]
    public void AMousePressIsToldOfOnlyWhereItIsOnAWindow()
    {
        var leaving = ClientProject.RepoFile("client", "Match.Leaving.cs");
        Assert.DoesNotContain("InputEventMouse", leaving, StringComparison.Ordinal);
        Assert.Contains("private void PressOnWindow() => leaving.Press(MouseDoes.OnWindow);", leaving, StringComparison.Ordinal);
        Assert.DoesNotContain("CloseWayOut();", In(Match, "public override void _UnhandledInput(InputEvent @event)"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheWheelDoesNotAskForAHeldMouse()
    {
        Assert.Contains("if (!WheelChooses(@event.IsActionPressed(actionNames[\"zoom_in\"])))", Match, StringComparison.Ordinal);
        Assert.All(MatchFiles, f => Assert.DoesNotContain("mouseIsToComeBack", f, StringComparison.Ordinal));
    }

    // Where a thing lies in the bag is the player's own: the button asks the hand and the slots, and no message goes. What goes over to the
    // other side is told, and what is thrown away is only asked about.
    [Fact]
    public void TheButtonInTheOpenBagDoesWhatTheRulesSayOfADrag()
    {
        var hand = Body("private void HandInBag(");
        Assert.Contains("bagHand.Down(SlotUnderPointer, (long)Time.GetTicksMsec(), pointerRests.HasMoved, with);", hand, StringComparison.Ordinal);
        Assert.Contains("var dragged = bagHand.Up(SlotUnderPointer);\n", hand, StringComparison.Ordinal);
        Assert.Contains("if (dragged is not { } move)", hand, StringComparison.Ordinal);
        Assert.Contains("switch (BagDrop.Of(crossing.AsItLands(sees, move.From, move.To), move.From, move.To).Does)", hand, StringComparison.Ordinal);
        Assert.Contains("case DropDoes.Crosses:\n                // It may land under a pointer that stands still.\n                Cross(move.From);\n", hand, StringComparison.Ordinal);
        Assert.Contains("case DropDoes.AsksToThrow:\n                bagHand.Asks(move.From, sees, (long)Time.GetTicksMsec());\n", hand, StringComparison.Ordinal);
        Assert.DoesNotContain("connection", hand, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\bDo\(", hand);

        // What was moved is still the chosen one, wherever the pointer has gone before the next frame.
        Assert.Matches(@"case DropDoes\.MovesInBag when bagSlots\.Move\(move\.From, move\.To\):\s+crossing\.Moves\(move\.From, move\.To\);\s+//[^\n]*\s+chosenSlot = move\.To;", hand);
        // What is held stays the chosen one, whatever the pointer goes over.
        Assert.Contains("Choose(bagHand.Chooses(under));", Body("private void LookAtScreen(ulong now)"), StringComparison.Ordinal);
        Assert.Contains("GuiMatch.Choose(sees, bagHand.Chooses(SlotPointedAt))", Body("private void PointInBag(Vector2 at)"), StringComparison.Ordinal);
        Assert.Contains("GuiPointer.Held((bagHand.Held is { } held && held == chosenSlot) || stackHand.Hangs is not null);", Body("private void LookAtScreen(ulong now)"), StringComparison.Ordinal);
    }

    // What was held is read out of the press itself, and nothing asks the keys for it: Shift is the key for running too, and whoever has given that
    // another key has Shift here all the same. Every release is told to the hand in full before anything comes of it.
    [Fact]
    public void ShiftIsReadFromThePressItself()
    {
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("StackPress.With(").Skip(1)));
        Assert.Contains("GoesDown(side, new Vector2(x, y), now, StackPress.With(button.ShiftPressed, button.CtrlPressed));", InMouse("private bool Mouse(InputEvent @event)"), StringComparison.Ordinal);
        Assert.All(MatchFiles, f => Assert.DoesNotMatch(@"Key\.(Shift|Ctrl)|IsKeyPressed|IsPhysicalKeyPressed", f));

        var hand = Body("private void HandInBag(");
        var released = hand[(hand.IndexOf("return;", StringComparison.Ordinal) + "return;".Length)..];
        Assert.DoesNotContain("return;", released[..released.IndexOf("bagHand.Up(SlotUnderPointer);", StringComparison.Ordinal)], StringComparison.Ordinal);
        var asked = released[released.IndexOf("var clicked = ", StringComparison.Ordinal)..];
        Assert.DoesNotContain("return;", asked[..asked.IndexOf("var dragged = bagHand.Up(SlotUnderPointer);", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.Contains("if (square is { } on && StackPress.Of(crossing.AsItLands(sees, on.Spot), on.Spot, on.With) == StackDo.Crosses)\n        {\n            Cross(on.Spot);\n            return;\n        }", hand, StringComparison.Ordinal);
        Assert.Contains("if (square is { } from && StackPress.Of(crossing.AsItLands(sees, from.Spot), from.Spot, from.With) == StackDo.Splits)\n        {\n            stackHand.Opens(crossing.AsItLands(sees, from.Spot), from.Spot);\n", hand, StringComparison.Ordinal);
        Assert.Contains("if (clicked == Spots.TakeAll)\n        {\n            TakeAll();\n            return;\n        }", hand, StringComparison.Ordinal);
    }

    // Whatever goes over goes through the one line, which says what of it is sent now: E, a drag, Shift and a click, and Take all with its list in its
    // order, the ore first; what waited goes with a picture. What is sent is known as on its way before the next press, until it is answered.
    [Fact]
    public void WhatGoesOverGoesThroughTheLine()
    {
        InOrder(Body("private void TakeAll()"), ["if (GuiMatch.ToTakeAll(sees) is not { Count: > 0 } presses)", "return;", "if (Sends(crossing.Presses(presses, sees, (long)Time.GetTicksMsec())))"]);
        Assert.Contains("if (Sends(crossing.Presses(presses, sees, (long)Time.GetTicksMsec(), spot)))", Body("private void Cross(int spot, int count = 0)"), StringComparison.Ordinal);
        InOrder(Body("private bool Sends("), ["foreach (var press in presses)\n        {\n            connection?.SendReliable(press);\n        }", "sees = sees with { IsCrossing = crossing.IsBusy, ComesOver = crossing.ComesOver, GoesOut = crossing.GoesOut };"]);
        InOrder(Body("private void LookAtScreen(ulong now)"), ["sees = SeesNow(now);", "if (Sends(crossing.Look(sees, (long)now)))", "screenState = GuiMatch.StateOf(sees);"]);

        // None goes round it: the client makes no press itself, and asks for those that move something only there.
        Assert.All(ClientProject.Code(), f => Assert.DoesNotContain("new BesidePress(", f.Text, StringComparison.Ordinal));
        foreach (var once in new[] { "GuiMatch.ToCross(", "GuiMatch.ToTakeAll(", "crossing.Look(" })
        {
            Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split(once).Skip(1)));
        }

        Assert.Equal(2, ClientProject.Code().Sum(f => f.Text.Split("crossing.Presses(").Length - 1));
        Assert.Equal(3, ClientProject.Code().Sum(f => f.Text.Split("(Sends(crossing.").Length - 1));

        // The answers are heard before the picture that is made of them.
        InOrder(Match.ReplaceLineEndings("\n"), ["public override void _Process(double delta)", "connection?.Poll();", "LookAtScreen(now);"]);
        Assert.Contains("case BackpackNow now when welcome is not null:\n                if (crossing.Take(now) is { } from)\n                {\n                    bagSlots.OreGoesFrom(from, now.Ore);\n                }\n\n                ShowBackpack(now);\n", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("distress.LookAtBag(GuiMatch.WhyNoMoreOre(thingsCarried, crossing.ComesOver, oreCarried));\n        ShowDistress(DistressText.Line(distress, ", ClientProject.Code().Single(f => f.Text.Contains("private void LookAtDistress()", StringComparison.Ordinal)).Text.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("if (message is Emptied came)\n                {\n                    crossing.Take(came);\n                }\n", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }

    // The bag shuts, however that is; the player falls; Esc, F1, or the keys go to the other window: nothing that waited is sent after it.
    [Fact]
    public void WhatWaitsToGoOverIsLetGoWithTheBagTheMouseAndTheFall()
    {
        InOrder(Body("private void LookAtScreen(ulong now)"), ["ScreenKeys(now);", "if (!bagOpen || LiesThere)\n        {\n            crossing.LetGo();\n            stackHand.LetGo();\n        }", "crossing.Look("]);
        Assert.Contains("        crossing.LetGo();\n", InMouse("private void MouseIsLetGo(bool putBack = true)"), StringComparison.Ordinal);
        WhatIsHeldInTheBagIsLetGoWhenTheMouseOrTheBagIsGone();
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

        Assert.Matches(@"if \(!bagOpen\)\n        \{[^}]*pointerRests\.Shifted\(\(long\)now\);\n            if \(besideOpen\.Shuts\(\) is \{ \} press\)\n            \{\n                connection\?\.SendReliable\(press\);", Body("private void LookAtScreen(ulong now)"));
        Assert.Contains("case BesideNow told when welcome is not null:\n                besideOpen.Take(told, (long)Time.GetTicksMsec());\n                screenAtMs = 0;\n", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("BagOpen = bagOpen && !besideOpen.Waits((long)now),", OnScreen, StringComparison.Ordinal);
        Assert.Contains("Beside = besideOpen.Told,\n        BesideAtMs = besideOpen.ToldAtMs,\n        BesideSlots = besideOpen.Slots,\n        IsCrossing = crossing.IsBusy,\n        ComesOver = crossing.ComesOver,\n        GoesOut = crossing.GoesOut,\n", OnScreen, StringComparison.Ordinal);
    }

    // What is held or asked about is looked at before each state is made: a yes would else be for something that has come in its place.
    [Fact]
    public void WhatIsAskedAboutIsLookedAtBeforeTheScreenIsMade()
    {
        var look = Body("private void LookAtScreen(ulong now)");
        string[] order =
        [
            "sees = SeesNow(now);", "bagHand.Look(sees);", "if (stackHand.Spot is { } of)\n            {\n                stackHand.Look(crossing.AsItLands(sees, of));\n            }", "if (besideOpen.HasTurned(sees))", "chosenSlot = GuiMatch.FirstBeside(sees) ?? chosenSlot;\n                pointerRests.Shifted((long)now);",
            "Choose(bagHand.Chooses(under));", "sees = sees with { HeldSpot = bagHand.Held, AskedSpot = bagHand.Asked, Asks = stackHand.Asks, Hangs = stackHand.Hangs, Marked = thingMark.Held };", "screenState = GuiMatch.StateOf(sees);",
        ];
        var places = order.Select(o => look.IndexOf(o, StringComparison.Ordinal)).ToArray();
        Assert.All(places, p => Assert.True(p > 0, "client/MatchGui.cs no longer looks at the hand the way this test reads it: change the test with it"));
        Assert.Equal(places.Order(), places);
        Assert.Single(MatchFiles.SelectMany(f => f.Split("GuiMatch.StateOf(").Skip(1)));
    }

    // The one way to it is the button Confirm, clicked: the press and the release that BagHand has judged. No key and no wheel gets there, just
    // what was asked about is sent, and after it nothing is asked.
    [Fact]
    public void OnlyAClickOnConfirmThrowsAway()
    {
        InOrder(Body("private void HandInBag("), ["var clicked = bagHand.Clicked(SlotUnderPointer);\n", "var dragged = bagHand.Up(SlotUnderPointer);", "if (Spots.AnswerOf(clicked) is { } answer)\n        {\n            Answer(answer);\n            return;\n        }", "Spots.TakeAll"]);
        var answer = Body("private void Answer(BoxAnswer answer)");
        Assert.Matches(@"if \(bagHand\.Asked is not \{ \} asked\)\n +\{\n +return;\n +\}", answer);
        Assert.Matches(@"if \(answer == BoxAnswer\.Confirm\)\n +\{\n +var away = crossing\.Throws\(GuiMatch\.ToThrow\(sees, asked\), sees, \(long\)Time\.GetTicksMsec\(\), asked\);\n +foreach \(var gone in away\)\n +\{\n +connection\?\.SendReliable\(gone\);\n +\}", answer);
        InOrder(answer, ["GuiMatch.ToThrow(", "bagHand.LetGo();", "pointerRests.Shifted((long)Time.GetTicksMsec());"]);

        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("GuiMatch.ToThrow(").Skip(1)));
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("BoxAnswer.Confirm").Skip(1)));
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split(" Answer(answer)").Skip(1)));
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("bagHand.Clicked(").Skip(1)));
        Assert.All(ClientProject.Code(), f => Assert.DoesNotContain("new ThrowAway(", f.Text, StringComparison.Ordinal));
        Assert.All(MatchFiles, f => Assert.DoesNotContain("GuiDo.ThrowAway", f, StringComparison.Ordinal));
        Assert.Contains("case GuiDo.Cross:\n                Cross(sees.ChosenSlot);\n", Body("private void Do(GuiDo does)"), StringComparison.Ordinal);
    }

    // The right button turns the view on a window too, and only the left one is told to the bag. Pressed in a drag, the left one is told by the
    // engine to be at the middle of the window, where Confirm lies; and a pointer that the gamepad has hidden is on nothing until it moves.
    [Fact]
    public void TheRightButtonAnswersNothing()
    {
        OnlyTheLeftButtonReachesTheBag();
        foreach (var moves in new[] { false, true })
        {
            var mouse = new MouseHand();
            Assert.NotEqual(MouseDoes.OnWindow, mouse.Down(MouseSide.Right, onWindow: true, 1_000));
            mouse = new MouseHand();
            mouse.Down(MouseSide.Right, onWindow: false, 1_000);
            if (moves)
            {
                mouse.Move(50, 0, 1_010);
            }

            Assert.NotEqual(MouseDoes.OnWindow, mouse.Down(MouseSide.Left, onWindow: true, 1_020));
            mouse.Up(MouseSide.Right, 1_030);
            Assert.NotEqual(MouseDoes.OnWindow, mouse.Does);
        }

        InOrder(InMouse("private void GoesDown("), ["if (gamepadPlays)\n        {", "pointerRests.Shifted(now);\n        }", "gamepadPlays = false;", "HandInBag(true, at, with);"]);
    }

    // Esc and Start are one action, and what it does is asked before the mouse lets go of what it holds: that would answer the question too.
    [Fact]
    public void StartIsAsEsc()
    {
        var project = ClientProject.RepoFile("client", "project.godot").ReplaceLineEndings("\n");
        var action = project[project.IndexOf("\nrelease_mouse={", StringComparison.Ordinal)..];
        action = action[..action.IndexOf("\n}\n", StringComparison.Ordinal)];
        Assert.Contains("\"physical_keycode\":4194305", action, StringComparison.Ordinal);
        Assert.Contains("InputEventJoypadButton", action, StringComparison.Ordinal);
        Assert.Contains("\"button_index\":6", action, StringComparison.Ordinal);

        Assert.Contains("@event.IsActionPressed(actionNames[\"release_mouse\"]):\n                Escape();\n                break;", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        InOrder(In(Leaving, "private void Escape()"), ["GuiKeys.Esc(leaving.TakesEscape, Drags || bagHand.Held is not null || stackHand.Hangs is not null, bagHand.Asked is not null, ", "outpost.RowsOpen, bagOpen, markHeld.Holds(now) || thingMark.Held.Kind != PointedKind.Nothing, splits: stackHand.Asks is not null);", "MouseIsLetGo();", "stickGuard.Release();"]);
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("GuiKeys.Esc(").Skip(1)));
    }

    // Work shuts the bag, and the bag takes the question with it, so F at the open silo would answer it. Pressed while it stands F takes a new press.
    [Fact]
    public void TheWorkKeyDoesNotAnswerTheQuestion()
    {
        InOrder(In(Leaving, "private void LookAtLeaving(long now)"), ["workKeyIsSpent = keys.IsDown(\"work\") && (workKeyIsSpent || !bagHand.Hears(\"work\"));", "wish != Vector2.Zero"]);
        Assert.Contains("private bool WorkKeyDown => (keys.IsDown(\"work\") && !workKeyIsSpent) || eKey.Works;", OnScreen, StringComparison.Ordinal);
    }

    // Those that are touched and not held wait where they are read, all in one place: the press is followed and spent, so that none does its work
    // when the answer has come. Which they are is BagHand's to say (BagHandTests). 1 takes the tool out of the bag where a countdown asks for it.
    [Fact]
    public void TheKeysThatWouldTakeTheQuestionAwayAreSpentWhileItStands()
    {
        Assert.Contains("private bool Tapped(string action) => taps.Pressed(action, keys.IsDown(action)) && bagHand.Hears(action);", Match, StringComparison.Ordinal);
        var keys = Match[Match.IndexOf("private void BackpackKeys()", StringComparison.Ordinal)..];
        foreach (var action in BagHand.WaitForTheAnswer.Where(a => a != "work"))
        {
            Assert.Contains($"Tapped(\"{action}\")", keys, StringComparison.Ordinal);
            Assert.All(MatchFiles, f => Assert.DoesNotContain($"taps.Pressed(\"{action}\"", f, StringComparison.Ordinal));
        }

    }

    // 1, 2 and 3 are the abilities of a tool in hand, a shot, or take a tool out: none of it while something is asked. The press is read first, and so spent.
    [Fact]
    public void TheNumberKeysAreSilentWhileTheQuestionStands()
    {
        var keys = Body("private void NumberKeys(ulong now");
        InOrder(keys, ["(Tapped(\"fire\"), Tapped(\"ability_1\"), Tapped(\"ability_2\"))", "var pressed = bagHand.Asked is not null || stackHand.Hangs is not null ? default : numberKeys.Look(", "PressAbility(", "Fire(now);", "Do(GuiDo.TakeOut);"]);
        Assert.Single(MatchFiles.SelectMany(f => f.Split("numberKeys.Look(").Skip(1)));
    }

    // What the pointer is on is told to the hand when all of a picture is made, and only while it is seen: not hidden by the gamepad or a drag.
    [Fact]
    public void AButtonIsPressedOnlyWhereThePointerWasSeen()
    {
        var process = In(Match, "public override void _Process(double delta)");
        InOrder(process, ["        LookAtScreen(now);\n", "        LookAtMouse(delta);\n", "        FollowTarget();\n", "        bagHand.Shows(Input.MouseMode == Input.MouseModeEnum.Visible ? SlotUnderPointer : null);\n"]);
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("bagHand.Shows(").Skip(1)));
    }

    // Both within one picture: Esc is heard at its event and Tab when the picture is made, so a Tab that came first is done first.
    [Fact]
    public void TabAndEscComeInTheOrderTheyWerePressed()
    {
        InOrder(In(Leaving, "private void Escape()"), ["if (Plays && taps.Takes(\"mark\"))\n        {\n            PressMark(now);\n        }", "GuiKeys.Esc("]);
        Assert.Contains("if (Tapped(\"mark\"))\n            {\n                PressMark((long)now);\n            }", Match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("connection?.SendReliable(markHeld.Press(now));", In(Match, "private void PressMark(long now)"), StringComparison.Ordinal);
    }

    // A click is heard at its event too: a Tab after it would else let go of the one who was just clicked.
    [Fact]
    public void TabAndAClickComeInTheOrderTheyWerePressed() =>
        InOrder(InMouse("private void Clicks(Pointed on, long now)"), ["case PointedKind.Player:\n                FireBeforeTheClick(now);\n                if (Plays && taps.Takes(\"mark\"))\n                {\n                    PressMark(now);\n                }", "markHeld.Click(on.Id, now)"]);

    // Nobody is hit whom one had not marked when one pressed: a 1 of the same picture is heard before the click that marks another, and a shot that waits for the
    // hands is dropped wherever the mark is changed or let go of, before the server is told.
    [Fact]
    public void AShotGoesAtWhomeverWasMarkedWhenItWasPressed()
    {
        Assert.Contains("if (Plays && taps.Takes(\"fire\"))\n        {\n            NumberKeys((ulong)now, isOneAlone: true);\n        }\n", InMouse("private void FireBeforeTheClick(long now)"), StringComparison.Ordinal);
        Assert.Contains("var (one, two, three) = isOneAlone ? (true, false, false) : (Tapped(\"fire\"), Tapped(\"ability_1\"), Tapped(\"ability_2\"));", Body("private void NumberKeys(ulong now, "), StringComparison.Ordinal);

        // The mark is asked for and let go of by these three, and each tells the shot.
        Assert.Equal(3, ClientProject.Code().Sum(f => Regex.Count(f.Text, @"markHeld\.(Press|Click|LetGo)\(")));
        InOrder(In(Match, "private void PressMark(long now)"), ["shotWaits.MarkChanges();", "connection?.SendReliable(markHeld.Press(now));"]);
        InOrder(InMouse("private void Clicks(Pointed on, long now)"), ["markHeld.Click(on.Id, now) is not { } mark", "return;\n                }\n\n                shotWaits.MarkChanges();\n                connection?.SendReliable(mark);"]);
        InOrder(In(Leaving, "private void LetsGoOfWhatIsMarked(long now)"), ["if (markHeld.LetGo(now) is { } clear)\n        {\n            shotWaits.MarkChanges();\n            connection?.SendReliable(clear);"]);
    }

    // What of a square is clear of the question is read, and the corners round one that it covers a part of would be loose pieces beside it.
    [Fact]
    public void WhatTheQuestionOnlyTouchesIsStillRead()
    {
        var holders = ClientProject.RepoFile("client", "Gui", "GuiLayoutBeside.cs").ReplaceLineEndings("\n");
        Assert.Contains("if (IsUnder(all, marks[i].Box))\n            {\n                marks.RemoveAt(i);\n            }", holders, StringComparison.Ordinal);
        Assert.Contains("{ Slot: { } chosen } && !IsUnder(all, BoxOf(all, chosen)))\n        {\n            CornersOf(\"corner \"", holders, StringComparison.Ordinal);
        Assert.Contains("(all.Asks?.Box ?? all.Splits?.Box) is { } over && BoxOf(over).Intersects(box);", holders, StringComparison.Ordinal);
    }

    // One press does one thing: in a drag that turns the view beside the question it ends the drag, and the question stands.
    [Fact]
    public void EscInADragLeavesTheQuestion()
    {
        Assert.Contains("if ((bagHand.Asked is not null && does != EscDoes.Declines) || (stackHand.Spot is not null && does == EscDoes.WayOut))\n        {\n            DragIsLetGo();\n        }\n        else\n        {\n            MouseIsLetGo();\n        }", In(Leaving, "private void Escape()"), StringComparison.Ordinal);
        var lets = InMouse("private void DragIsLetGo()");
        InOrder(lets, ["mouseHand.LetGo();", "gamepadPlays = false;", "FreePointer(putBack: true);"]);
        Assert.DoesNotContain("bagHand", lets, StringComparison.Ordinal);
        Assert.DoesNotContain("stackHand", lets, StringComparison.Ordinal);
    }

    // Under the loading screen, without a line and in a drawn timeline Esc closes and lets go of nothing, as it shows no way out there. What closes is
    // closed as its own key does it; the silo alone, with the bag left open.
    [Fact]
    public void EscLetsGoAsTabDoes()
    {
        var escape = In(Leaving, "private void Escape()");
        InOrder(escape,
        [
            "if (!Plays || timeline is not null || lostBecause is not null)\n        {\n            return;\n        }",
            "case EscDoes.ShutsBeside when besideOpen.Shuts() is { } press:\n                connection?.SendReliable(press);",
            "case EscDoes.ShutsRows:\n                outpost.CloseRows();",
            "case EscDoes.ShutsBag:\n                bagOpen = false;",
            "case EscDoes.Unmarks:\n                LetsGoOfWhatIsMarked(now);",
            "case EscDoes.WayOut:\n                LeavingEscape();",
        ]);
        Assert.Contains("connection?.SendReliable(markHeld.Press(now));", Match, StringComparison.Ordinal);
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("markHeld.LetGo(").Skip(1)));
        Assert.Contains("bagOpen && besideOpen.Told is not null && GuiMatch.IsBesideOpen(sees)", escape, StringComparison.Ordinal);
    }

    // The person and the thing in the same press, and the server is told only of the person.
    [Fact]
    public void EscLetsGoOfThePersonAndTheThingInOnePress()
    {
        Assert.Contains("markHeld.Holds(now) || thingMark.Held.Kind != PointedKind.Nothing, splits: stackHand.Asks is not null);", In(Leaving, "private void Escape()"), StringComparison.Ordinal);
        InOrder(In(Leaving, "private void LetsGoOfWhatIsMarked(long now)"), ["thingMark.LetGo();\n", "if (markHeld.LetGo(now) is { } clear)\n        {\n            shotWaits.MarkChanges();\n            connection?.SendReliable(clear);\n        }"]);
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split("thingMark.LetGo(").Skip(1)));
        Assert.Single(ClientProject.Code().SelectMany(f => f.Text.Split(" LetsGoOfWhatIsMarked(now);").Skip(1)));
    }

    // Where nothing is sent the body does not stoop, and the log does not say that something went over.
    [Fact]
    public void WhatDoesNotGoOverIsNeitherLoggedNorReachedFor()
    {
        var cross = Body("private void Cross(int spot, int count = 0)");
        Assert.Matches(@"Cross\(int spot, int count = 0\)\s+\{\s+if \(GuiMatch\.ToCross\(crossing\.AsItLands\(sees, spot\), spot, count\) is not \{ Count: > 0 \} presses\)\s+\{\s+return;\s+\}\s+if \(Sends\([^\n]+\)\)\s+\{\s+GD\.Print\(\$""match: over from slot \{spot\}""\);\s+\}\s*$", cross);
        Assert.Matches(@"if \(presses\.Count == 0\)\n +\{\n +return false;\n +\}\n\n +stoops\.Asked\([^\n]*\);\n +return true;", Body("private bool Sends("));
    }

    // The wheel leaves the question as it is; it neither chooses another thing nor changes the way of the work behind it, nor moves the camera.
    [Fact]
    public void TheWheelLeavesTheQuestion() =>
        Assert.Matches(@"if \(does == WheelDo\.Keep\)\n +\{\n +return true;\n +\}", Body("private bool WheelChooses(bool up)"));

    // Else the pointer stands on the empty square and the corners round another; and a wheel turned in a drag would lose the drag.
    [Fact]
    public void ThePointerIsWhereTheChoiceIs()
    {
        Assert.Matches(@"if \(under == before && chosenSlot != before\)\n +\{[^}]*pointerRests\.Shifted\(\(long\)now\);\n +\}", Body("private void LookAtScreen(ulong now)"));
        Assert.Matches(@"if \(does == WheelDo\.Choose && bagHand\.Held is not null\)\n +\{[^}]*return true;\n +\}", Body("private bool WheelChooses(bool up)"));
    }

    // Else the button that comes up later, over another square or in a bag opened anew, moves what was held before.
    [Fact]
    public void WhatIsHeldInTheBagIsLetGoWhenTheMouseOrTheBagIsGone()
    {
        var match = Match.ReplaceLineEndings("\n");
        Assert.Contains("@event.IsActionPressed(actionNames[\"hand_over\"]):\n                MouseIsLetGo();\n", match, StringComparison.Ordinal);
        Assert.Contains("@event.IsActionPressed(actionNames[\"release_mouse\"]):\n                Escape();\n", match, StringComparison.Ordinal);
        InOrder(In(Leaving, "private void Escape()"), ["\n            MouseIsLetGo();\n", "return;"]);
        Assert.Contains("        bagHand.LetGo();\n", InMouse("private void MouseIsLetGo(bool putBack = true)"), StringComparison.Ordinal);
        Assert.Contains("        hasControls = value;\n        bagHand.LetGo();\n        stackHand.LetGo();\n", match, StringComparison.Ordinal);

        // Before the return for the only window.
        Assert.Matches(@"_Notification\(int what\)\n    \{\n        if \(what == NotificationWMWindowFocusOut\)\n        \{[^}]*MouseIsLetGo\(putBack: false\);", match);
        Assert.Matches(@"if \(!bagOpen\)\n        \{[^}]*bagHand\.LetGo\(\);\n            pointerRests\.Shifted\(\(long\)now\);\n", Body("private void LookAtScreen(ulong now)"));

        // The bag closes when the line is lost: a press would hold something in a bag that nobody sees.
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
    // 1 and 2 press no shot from hands that are in the open silo, and none while it is asked how many or while that hangs at the pointer.
    // While the number is typed N is no key of the match either, as M is none.
    [Fact]
    public void NoShotIsPressedAtTheOpenSiloNorWhileHowManyIsAsked()
    {
        var match = Match.ReplaceLineEndings("\n");
        var gui = ClientProject.RepoFile("client", "MatchGui.cs").ReplaceLineEndings("\n");
        var fight = ClientProject.RepoFile("client", "Match.Fight.cs").ReplaceLineEndings("\n");

        Assert.Contains("private bool HandsAreBusy => BusyHands.Are(workHeld, job, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f), bagOpen && besideOpen.IsOpen((long)Time.GetTicksMsec()));", gui, StringComparison.Ordinal);
        InOrder(In(fight, "private FightRefusal WhyNot(long now)"), [": HandsAreBusy ? FightRefusal.HandsBusy"]);
        InOrder(In(fight, "private FightRefusal WhyNotAim(long now)"), [": HandsAreBusy ? FightRefusal.HandsBusy"]);

        Assert.Contains("if (land?.IsCovered != true && stackHand.Asks is null)\n        {\n            TakeTaps(@event);", match, StringComparison.Ordinal);
        InOrder(In(gui, "private void NumberKeys(ulong now, bool isOneAlone = false)"), ["stackHand.Hangs is not null ? default : numberKeys.Look(", "Fire(now);", "Cover(now);"]);
        Assert.Contains("when handoff is not null:\n                // The window without the keys is the one that is heard, or no more. No key is this one's while a number is typed.\n                if (stackHand.Asks is null)\n                {\n                    handoff.SayHears(heardWindow.Press());", match, StringComparison.Ordinal);
    }

    private static string Body(string head) => In(OnScreen, head);

    // One of Match.Mouse.cs.
    private static string InMouse(string head) => In(Mouse, head);

    private static string In(string file, string head)
    {
        var text = file.ReplaceLineEndings("\n");
        var from = text.IndexOf(head, StringComparison.Ordinal);
        Assert.True(from > 0, $"the client's match no longer has \"{head}\": change the test with it");
        return text[from..(text.IndexOf("\n    }\n", from, StringComparison.Ordinal) + 1)];
    }

    private static void InOrder(string text, string[] order)
    {
        var at = -1;
        foreach (var next in order)
        {
            var place = text.IndexOf(next, StringComparison.Ordinal);
            Assert.True(place > at, $"\"{next}\" is not where this test reads it: {(place < 0 ? "it is not there" : "it comes too early")}");
            at = place;
        }
    }

    [GeneratedRegex(@"Input\.MouseMode = [^;]*?Input\.MouseModeEnum\.(\w+);")]
    private static partial Regex SetsTheMouse();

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

    [GeneratedRegex(@"\bInput\.(?:Is|Get)(?!MouseMode)\w*\(")]
    private static partial Regex EngineIsAsked();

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
        Assert.Contains("LeavingEscape();", In(Leaving, "private void Escape()"), StringComparison.Ordinal);
        foreach (var call in new[] { "Escape();", "LeavingPress(@event);", "TakeLeaving(told);", "lostBecause = reason;", "serverTurn = positions.Turn;" })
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

    // One question, and the key, the word and the shot all ask it. What it is asked with is put together in one place.
    [Fact]
    public void TheWindowAsksTheHandsBeforeItFires()
    {
        var code = string.Join('\n', ClientProject.Code().Select(c => c.Text.ReplaceLineEndings("\n")));
        Assert.Equal(2, code.Split("BusyHands.Are(").Length);
        Assert.Equal(2, code.Split("new Fire()").Length);
        Assert.Contains("BusyHands.Are(workHeld, job, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f), bagOpen && besideOpen.IsOpen((long)Time.GetTicksMsec()));", OnScreen, StringComparison.Ordinal);
        Assert.Contains("\n        HandsBusy = HandsAreBusy,\n", OnScreen, StringComparison.Ordinal);

        InOrder(MemberOf(Client("Match.Fight.cs"), "private FightRefusal WhyNot(long now) =>"), ["downed ? FightRefusal.Down", "HandsAreBusy ? FightRefusal.HandsBusy", "== Movement.Running ?"]);
        InOrder(MemberOf(Client("Match.Fight.cs"), "private FightRefusal WhyNotAim(long now) =>"), ["downed ? FightRefusal.Down", "HandsAreBusy ? FightRefusal.HandsBusy", "!markHeld.Holds(now) ?"]);

        // Without a fight: refused by the window with the word, or held until the state that lets go is sent. One who lies there is not told of the hands.
        InOrder(Body("private void Fire(ulong now)"), ["outpost.RefusesShot(", "PressBurst(", "if (HandsAreBusy)", "if (!downed)", "(int)FightRefusal.HandsBusy", "the hands are busy\");\n            return;\n        }\n", "if (shotWaits.Asks(", "SendShot((long)now);"]);
        InOrder(Body("private void SendShot(long now)"), ["shotsAsked++;", "new Fire()", "shotAtMs = now;"]);
        InOrder(In(Client("Match.cs"), "private void SendTick()"), ["var busy = HandsAreBusy;", "connection?.Send(pace.Tell(", "workHold.Presses), shotWaits.MustArrive(busy));", "fight?.Hands(busy);", "if (shotWaits.Told(busy, now))", "SendShot(now);"]);

        // The state that lets go takes the shot's own way, which alone keeps the order of the two.
        var line = Client("Net/Connection.cs");
        Assert.Contains("public void Send(PlayerState state, bool mustArrive = false) => SendPayload(Codec.Encode(state), mustArrive ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Unreliable);", line, StringComparison.Ordinal);
        Assert.Contains("public void SendReliable(IMessage message) => SendPayload(Codec.Encode(message), DeliveryMethod.ReliableOrdered);", line, StringComparison.Ordinal);
        InOrder(In(Client("Match.cs"), "private void LookAtWork(ulong now)"), ["workHeld = workHold.Held;", "says.LookAtHands(HandsAreBusy, (long)now);"]);

        // And the one who is drawn has let the weapon down by the same question.
        Assert.Contains("HandsBusy = HandsAreBusy,", In(Client("Match.cs"), "private void ShowDeeds()"), StringComparison.Ordinal);
    }

    // Whoever was marked before a click that is not answered is not the one the shot goes at: neither town, the wait nor the sound is reckoned from them.
    [Fact]
    public void AShotIsNotJudgedByTheOneMarkedBeforeAClick()
    {
        var (gui, sound) = (ClientProject.RepoFile("client", "MatchGui.cs"), ClientProject.RepoFile("client", "Match.Sound.cs"));
        InOrder(In(gui, "private void Fire(ulong now)"), ["var at = markHeld.ShotTarget((long)now);", "if (outpost.RefusesShot(at?.State))"]);
        InOrder(In(gui, "private void Cover(ulong now)"), ["if (outpost.RefusesShot(markHeld.ShotTarget((long)now)?.State))", "PressCover((long)now);"]);

        // Asked anew where the shot is sent: it can have waited, and another be marked meanwhile.
        InOrder(In(gui, "private void SendShot(long now)"), ["new Fire()", "if (markHeld.ShotTarget(now) is { } target && ShotIsFired(target, "]);
        foreach (var part in new[] { "private void Fire(ulong now)", "private void SendShot(long now)", "private void Cover(ulong now)" })
        {
            Assert.DoesNotContain("markHeld.Target", In(gui, part), StringComparison.Ordinal);
        }

        Assert.Contains("if (markHeld.ShotTarget(nowMs) is not { } target || outpost.RowsOpen || TownShots.Barred(lastYou?.Zone, target.State))", sound, StringComparison.Ordinal);
        Assert.DoesNotContain("markHeld.Target", sound, StringComparison.Ordinal);
    }

    // The old land gives the engine's settings back when it goes: after the new one has said what it wants, all would be made once more.
    [Fact]
    public void TheOldMatchIsGoneBeforeTheOneThatComesBackIsMadeReady()
    {
        var menu = ClientProject.RepoFile("client", "StartMenu.cs");
        Assert.Contains("Swap(from, match, oldFirst: true);", menu, StringComparison.Ordinal);
        Assert.InRange(menu.IndexOf("tree.Root.RemoveChild(from);", StringComparison.Ordinal), 1, menu.IndexOf("tree.Root.AddChild(to);", StringComparison.Ordinal));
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

    // While a number is asked for the keyboard is that window's: every action is silent, also for what went down with it, and what is down when it shuts stays so until it is let go (KeysFromBeforeTests).
    // F1 and Esc are heard before it. Enter says OK, which lets the number hang and sends nothing, and there is no other way to a yes near it.
    [Fact]
    public void WhileANumberIsAskedForNoKeyIsHeard()
    {
        var match = Match.ReplaceLineEndings("\n");
        Assert.Contains("keys.Look(land?.IsCovered == true || stackHand.Asks is not null);", In(Match, "public override void _Process(double delta)"), StringComparison.Ordinal);
        var heard = In(Match, "public override void _UnhandledInput(InputEvent @event)");
        Assert.Contains("if (land?.IsCovered != true && stackHand.Asks is null)\n        {\n            TakeTaps(@event);\n        }", heard, StringComparison.Ordinal);
        Assert.Equal(1, MatchFiles.Sum(f => f.Split(" TakeTaps(@event);").Length - 1));
        InOrder(heard, ["actionNames[\"hand_over\"]", "actionNames[\"release_mouse\"]", "case not null when !Plays:", "case not null when TypesNumber(@event):\n                break;", "case not null when Mouse(@event):", "case InputEventJoypadButton when"]);

        var types = Body("private bool TypesNumber(InputEvent @event)");
        InOrder(types, ["if (stackHand.Asks is null || @event is not (InputEventKey or InputEventJoypadButton))\n        {\n            return false;", "keys.Look(true);", "Pressed: true, Echo: false", "StackHand.DigitOf(key.Unicode, key.Keycode.ToString(), key.PhysicalKeycode.ToString()) is { } digit", "stackHand.Types(digit);", "case Key.Backspace:\n                stackHand.Erases();", "case Key.Enter or Key.KpEnter:\n                AcceptNumber(isButtonDown: mouseHand.Does == MouseDoes.OnWindow);\n                break;"]);
        var accepts = Body("private void AcceptNumber(bool isButtonDown = false)");
        Assert.Matches(@"AcceptNumber\(bool isButtonDown = false\)\s+\{\s+if \(stackHand\.Accepts\(isButtonDown\) && stackHand\.Hangs is \{ \} hangs\)\s+\{\s+GD\.Print\([^\n]+\);\s+\}\s*$", accepts);
        Assert.All(new[] { types, accepts }, t => Assert.DoesNotMatch("Confirm|Answer|connection|Send|Cross", t));
        Assert.Single(MatchFiles.SelectMany(f => f.Split("stackHand.Accepts(").Skip(1)));
        Assert.Contains("KeysAreTaken = () => stackHand.Asks is not null", ClientProject.RepoFile("client", "Match.Sound.cs"), StringComparison.Ordinal);
        Assert.Contains("AltPressed: false } || KeysAreTaken())", ClientProject.RepoFile("client", "Audio", "MatchSound.cs"), StringComparison.Ordinal);
        Assert.Contains("readonly StackHand stackHand = new();", OnScreen, StringComparison.Ordinal);
    }

    // An action that is read past the keys is heard while a number is typed. The engine is asked in these places alone: for the keys themselves, for how far a stick is out that the keys let through,
    // for whether the gamepad's camera button has come up, and for the rows, whose window cannot be open together with the bag's. The camera's key is forgotten meanwhile, so that one begun before is no tap.
    [Fact]
    public void NoActionIsReadPastTheKeys()
    {
        string[] mayAsk = ["private readonly KeysFromBefore keys = new(", "private float Axis(string less, string more) => (keys.IsDown(more) ?", "padShoulder &= Input.IsActionPressed(actionNames[\"wear\"]);"];
        var asks = MatchFiles.SelectMany(f => f.Split('\n')).Where(l => EngineIsAsked().IsMatch(l)).Select(l => l.Trim()).ToArray();
        Assert.Equal(mayAsk.Length, asks.Length);
        Assert.All(asks, l => Assert.Contains(mayAsk, m => l.StartsWith(m, StringComparison.Ordinal)));
        Assert.Contains("taps.Pressed(RowKeyName(key), Input.IsPhysicalKeyPressed(key)) && RowsOpen", ClientProject.RepoFile("client", "OutpostHud.cs"), StringComparison.Ordinal);

        InOrder(Match, ["var shoulderDown = taps.IsDown(\"shoulder\", keys.IsDown(\"shoulder\")) || padShoulder;", "shoulder.Look(Plays && stackHand.Asks is null ? shoulderDown : null, delta);"]);
        Assert.Contains("\"shoulder\"", TapActions().Match(Match).Groups[1].Value, StringComparison.Ordinal);
    }

    // What hangs is asked of first at a release: a click that lays it down is no click on the square, and the button is known as up all the same. At a press nothing is lifted beneath it.
    [Fact]
    public void AClickLaysDownWhatHangsAndDoesNothingElse()
    {
        var hand = Body("private void HandInBag(");
        Assert.Contains("if (stackHand.Hangs is null)\n            {\n                bagHand.Down(", hand, StringComparison.Ordinal);
        var lays = hand[hand.IndexOf("        if (stackHand.Hangs is not null)\n", StringComparison.Ordinal)..hand.IndexOf("var clicked = ", StringComparison.Ordinal)];
        InOrder(lays, ["stackHand.Lays(SlotUnderPointer);", "stackHand.Releases();", "bagHand.Up(SlotUnderPointer);", "if (laid is { } part)", "Cross(part.Spot, part.Count);\n                pointerRests.Shifted((long)Time.GetTicksMsec());", "return;\n        }\n"]);
        Assert.Equal(2, lays.Split("stackHand.Releases();").Length - 1);
        Assert.DoesNotContain("Clicked", lays, StringComparison.Ordinal);
        InOrder(hand, ["if (clicked == Spots.Ok)\n        {\n            AcceptNumber();\n            return;", "if (clicked == Spots.Cancel)\n        {\n            stackHand.LetGo();\n"]);

        // The slider is where the pointer is, from the press on.
        Assert.Contains("stackHand.Presses(SlotUnderPointer);\n            if (stackHand.IsSliding)\n            {\n                stackHand.Slides(screen?.ShareAt(at) ?? 0);", hand, StringComparison.Ordinal);
        Assert.Contains("if (stackHand.IsSliding)\n        {\n            stackHand.Slides(screen.ShareAt(at));\n            screenAtMs = 0;", Body("private void PointInBag(Vector2 at)"), StringComparison.Ordinal);
    }

    // F1, Esc, the focus and the controls gone, a lost line and a logout, the bag or the box shut, and a fall: the window goes, and what hangs with it. A hit takes nothing out of the hand.
    [Fact]
    public void WhatIsAskedForAndWhatHangsAreLetGoWithTheRest()
    {
        WhatIsHeldInTheBagIsLetGoWhenTheMouseOrTheBagIsGone();
        WhatWaitsToGoOverIsLetGoWithTheBagTheMouseAndTheFall();
        WhatEndsADragFreesThePointer();
        Assert.Contains("        bagHand.LetGo();\n        stackHand.LetGo();\n", InMouse("private void MouseIsLetGo(bool putBack = true)"), StringComparison.Ordinal);
        Assert.Contains("case EscDoes.ShutsSplit:\n                GD.Print(", In(Leaving, "private void Escape()"), StringComparison.Ordinal);
        Assert.Contains("private bool LiesThere => downed || distress.IsDown;", Mouse, StringComparison.Ordinal);

        // These and Cancel are all the places where it is let go: none of them is where a hit is heard.
        Assert.Equal(4, MatchFiles.Sum(f => f.Split("stackHand.LetGo();").Length - 1));
    }

    // It follows the pointer in every picture, and is not beside one that is hidden. While it hangs a click in the world marks nobody.
    [Fact]
    public void WhatHangsIsBesideThePointer()
    {
        InOrder(InMouse("private void LookAtPointed(long now)"), ["ShowPointed();", "ShowHangs();"]);
        Assert.Contains("private void ShowHangs() => screen?.Hangs(Drags || gamepadPlays || pointerAt is null ? null : GuiNow.AtThePointer(screenState), pointerAt ?? Vector2.Zero);", Mouse, StringComparison.Ordinal);
        Assert.Contains("screen?.IsOnWindow(at) == false && stackHand.Hangs is null;", Mouse, StringComparison.Ordinal);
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
