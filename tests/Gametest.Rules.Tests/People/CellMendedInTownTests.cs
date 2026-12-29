using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.People;

// A town mends (the owner's answer of 27 December 2026): where a body outlives its window, whoever stands on their feet in town has
// suit and body whole from the turn they are there. Out of town a wound follows its player: over a logout, and over the night.
public class CellMendedInTownTests
{
    private static readonly State Inside = OutpostWorld.AtCounter;

    // Half a metre outside the town's edge, and half a metre inside it.
    private static readonly State JustOutside = new(Outpost.XCm + Outpost.RadiusCm + 50, Outpost.ZCm, 0);
    private static readonly State JustInside = JustOutside with { XCm = JustOutside.XCm - 100 };

    public static TheoryData<int, BodyState> Wounds => new() { { 40, BodyState.Healthy }, { 0, BodyState.Healthy }, { 0, BodyState.Damaged } };

    private static Condition Of(LeavingScene scene, int player) => Of(scene.Seen, player);

    private static Condition Of(IReadOnlyList<(int PlayerId, WorldState Message)> told, int player)
    {
        var you = told.Single(t => t.PlayerId == player).Message.You!;
        return new(you.Suit, (BodyState)you.Body);
    }

    private static Condition Of(LastSeen seen) => new(seen.Suit, (BodyState)seen.Body);

    // The next evening of a row: the world module reads it, and the player comes in where it says.
    private static Cell NextEvening(HandOver saved, out State place)
    {
        var preset = OutpostPresetTests.Load("evening");
        var world = new World(preset, new Registry(preset.Partition, preset.CellManager));
        world.Resume([new SavedPlayer(saved, 0, 0, 0, 900, 1)]);
        var reply = world.Join(saved.PlayerId);
        var cell = new Cell { Outpost = true, Distress = true, LogOut = true };
        cell.Tick(2_000);
        cell.Join(saved.PlayerId, reply.Place, "abc", condition: new(reply.Suit, (BodyState)reply.Body), returns: reply.Returns, turn: 2_000);
        place = reply.Place;
        return cell;
    }

    [Theory]
    [MemberData(nameof(Wounds))]
    public void OneWhoIsHurtAndWalksIntoTownIsWholeInThatTurn(int suit, BodyState body)
    {
        var scene = new LeavingScene(distress: true);
        scene.Come(1, JustOutside, condition: new(suit, body));
        scene.Come(2, JustOutside with { ZCm = JustOutside.ZCm + 200 });
        scene.Run(30);
        Assert.Equal(new(suit, body), Of(scene, 1));
        Assert.Equal((suit, (byte)body), (scene.Sees(2, 1).Suit, scene.Sees(2, 1).Body));

        scene[1].At = JustInside;
        scene.RunTurn();

        Assert.Equal(Condition.Fresh, Of(scene, 1));
        Assert.Equal((100, (byte)BodyState.Healthy), (scene.Sees(2, 1).Suit, scene.Sees(2, 1).Body));

        // And nothing else of waking in town: it stands where it went, works at once, and is told of no rescue.
        Assert.Equal(JustInside, scene.Place(1));
        Assert.False(scene.Cell.IsJustBack(1));
        Assert.Empty(scene.Cell.WokenToTell());
    }

    [Fact]
    public void OneWhoIsHurtJustOutsideIsStillHurt()
    {
        var scene = new LeavingScene(distress: true);
        scene.Come(1, JustOutside, condition: new(40, BodyState.Damaged));
        scene.Run(600);

        Assert.Equal(new(40, BodyState.Damaged), Of(scene, 1));
    }

    [Fact]
    public void AWoundFromTheFieldFollowsOverALogoutAndOverTheNight()
    {
        var scene = new LeavingScene(distress: true);
        scene.Come(1, LeavingScene.AtSilo, condition: new(0, BodyState.Damaged));
        scene.Cell.AskLogOut(1, true);
        scene.GoesAt(scene.Turn + (LogOut.Seconds * 10));
        var (last, saved) = (scene.Cell.LastSeenOf(1)!, scene.Cell.SaveOf(1)!);
        Assert.Equal(new(0, BodyState.Damaged), Of(last));

        var cell = NextEvening(saved, out var place);

        Assert.Equal(LeavingScene.AtSilo, place);
        Assert.Equal(new(0, BodyState.Damaged), Of(cell.Tick(2_001), 1));
    }

    // Its row says that it stood there hurt, as one from before a town mended does, and one that was saved in the very turn it came in.
    [Fact]
    public void OneWhoLoggedOutInTownIsWholeTheNextEvening()
    {
        var scene = new LeavingScene(distress: true);
        scene.Come(1, Inside, condition: new(0, BodyState.Damaged));
        var saved = scene.Cell.SaveOf(1)!;
        Assert.Equal((0, (byte)BodyState.Damaged), (saved.Suit, saved.Body));
        scene.Cell.AskLogOut(1, true);
        scene.RunTurn();
        Assert.Equal([1], scene.Cell.Leaving(scene.Turn));
        Assert.Equal(Condition.Fresh, Of(scene.Cell.LastSeenOf(1)!));

        foreach (var row in new[] { scene.Cell.SaveOf(1)!, saved })
        {
            var cell = NextEvening(row, out var place);
            Assert.Equal(Inside, place);
            Assert.Equal(Condition.Fresh, Of(cell.Tick(2_001), 1));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneWhoLiesInTownIsNotRaisedByIt(bool distress)
    {
        var scene = new LeavingScene(distress: distress);
        scene.Come(1, Inside, condition: new(0, BodyState.Downed));
        scene.Run(DistressSignal.HelpSeconds * 10);

        Assert.Equal(new(0, BodyState.Downed), Of(scene, 1));
    }

    // On its way in it goes over to another cell server: the one that has it mends it, and the neighbour shows the same.
    [Fact]
    public void AfterAHandOverTheNeighbourShowsTheSame()
    {
        var from = new LeavingScene(distress: true);
        from.Come(1, JustOutside, condition: new(0, BodyState.Damaged));
        from.Come(2, JustOutside with { ZCm = JustOutside.ZCm + 200 });
        from[1].At = JustInside;
        from.Cell.Update(1, PlayerState.Of(1, JustInside, false, false, 0));
        var to = new Cell { Outpost = true, Distress = true, LogOut = true };
        to.Tick(from.Turn);
        to.Adopt(Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(from.Cell.Release(1)!)));

        Assert.Equal(Condition.Fresh, Of(to.Tick(from.Turn + 1), 1));

        from.Cell.SetShadows(2, [.. to.CopiesFor(1)], from.Turn + 1);
        var seen = Assert.Single(from.Cell.Tick(from.Turn + 1), s => s.PlayerId == 2).Message.Others.Single(o => o.PlayerId == 1);
        Assert.Equal((100, (byte)BodyState.Healthy), (seen.Suit, seen.Body));
    }

    // One who is hurt again after the town mended them is hurt: a town mends those who are in it, and nobody who has left.
    [Fact]
    public void WhoLeavesTownIsHurtAsBefore()
    {
        var scene = new LeavingScene(distress: true);
        scene.Come(1, Inside, condition: new(0, BodyState.Damaged));
        scene.Come(2, JustOutside with { XCm = JustOutside.XCm + 500 });
        scene.RunTurn();
        Assert.Equal(Condition.Fresh, Of(scene, 1));

        scene[1].At = JustOutside;
        scene.Run(20);
        Assert.Equal(JustOutside, scene.Place(1));
        Assert.Equal(Condition.Fresh, Of(scene, 1));
        Assert.Equal(2, scene.Cell.Mark(1, scene.Cell.Turn));
        Assert.Equal(1, scene.Cell.Mark(2, scene.Cell.Turn));
        for (var i = 0; i < 400 && Of(scene, 1) == Condition.Fresh; i++)
        {
            scene.RunTurn();
            scene.Cell.Fire(2);
        }

        scene.Run(100);
        Assert.NotEqual(Condition.Fresh, Of(scene, 1));
    }

    [Fact]
    public void WithoutTheRuleOfLoggingOutATownMendsNobody()
    {
        var scene = new LeavingScene(logOut: false, distress: true);
        scene.Come(1, JustOutside, condition: new(40, BodyState.Damaged));
        scene[1].At = Inside;
        scene.Run(100);

        Assert.Equal(new(40, BodyState.Damaged), Of(scene, 1));
    }
}
