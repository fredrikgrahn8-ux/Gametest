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
