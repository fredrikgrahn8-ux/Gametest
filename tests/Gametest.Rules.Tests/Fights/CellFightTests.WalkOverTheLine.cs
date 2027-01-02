using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// Whoever can only walk goes to another server, or is taken up from a save: he is held to the walk from the same turn and for as long,
// is let be as long after it, and is put back for one fault once, whichever of the two servers does it. Player 2 is hit from nowhere.
public partial class CellFightTests
{
    private const int West = TwoServers.West;
    private const int East = TwoServers.East;

    // He jogs on until he is put back. The first jog that is refused comes in the same turn as when he stays.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 0)]
    [InlineData(4, 0)]
    [InlineData(4, 2)]
    [InlineData(5, 0)]
    [InlineData(null, 0)]
    public void HeIsHeldToTheWalkFromTheSameTurnOverTheLine(int? after, uint heldFor)
    {
        foreach (var first in new[] { West, East })
        {
            var (world, hit, at) = SlowedInTheWest(first, heldFor, goes: after == 0);
            var clientTurn = 10u;
            for (var turn = hit + 1; turn <= hit + Cell.WalksFromTurns + 4; turn++)
            {
                if (turn == hit + after)
                {
                    world.HandsOver(Two);
                }

                at = at with { XCm = at.XCm + Jog };
                world.Says(Two, new PlayerState(++clientTurn, at));
                world.Run(1);
            }

            var it = $"{first} first";
            var (put, _, _, back) = Assert.Single(world.PutBacks);

            // What he says just as he goes over is sent on by the server he left, and may be a turn older when it comes.
            var isSentOn = first == East && heldFor == 0 && after is 4 or 5 ? 1u : 0;
            Assert.InRange(put, hit + Cell.WalksFromTurns + 1, hit + Cell.WalksFromTurns + 1 + isSentOn);
            Assert.InRange(back.Turn, 10 + Cell.WalksFromTurns - isSentOn, 10 + Cell.WalksFromTurns);
            Assert.Equal((it, after is null ? West : East), (it, world.ServerOf(Two)));
            Assert.Equal((it, hit + Walks), (it, world[world.ServerOf(Two)].FighterOf(Two)!.OnlyWalksUntil));

            // He walks from there, on whichever side, and is taken at his word.
            at = back.State;
            for (var turn = 0; turn < 3; turn++)
            {
                at = at with { XCm = at.XCm + Stroll };
                world.Says(Two, new PlayerState(++clientTurn, at));
                world.Run(1);
            }

            world.Run(1);
            Assert.Single(world.PutBacks);
            Assert.Equal((it, at), (it, world[world.ServerOf(Two)].SaveOf(Two)!.State));
        }
    }

    // He goes over the line and back again within one walk, and jogs all the while: it is one walk, and he is put back in it once.
    [Theory]
    [InlineData(1, 2)]
    [InlineData(1, 5)]
    [InlineData(2, 4)]
    [InlineData(3, 6)]
    [InlineData(4, 8)]
    [InlineData(5, 7)]
    [InlineData(7, 8)]
    [InlineData(7, 12)]
    public void HeIsHeldToOneWalkOverTheLineAndBack(uint there, uint back)
    {
        foreach (var first in new[] { West, East })
        {
            var (world, hit, at) = SlowedInTheWest(first);
            var clientTurn = 10u;
            for (var turn = hit + 1; turn <= hit + Walks - 1; turn++)
            {
                if (turn == hit + there || turn == hit + back)
                {
                    world.HandsOver(Two);
                }

                at = at with { XCm = at.XCm + Jog };
                world.Says(Two, new PlayerState(++clientTurn, at));
                world.Run(1);
            }

            var it = $"{first} first";
            Assert.Equal((it, West, 2), (it, world.ServerOf(Two), world.HandOvers.Count));
            Assert.True(world.PutBacks.Count == 1, $"{it}: put back in {string.Join(", ", world.PutBacks.Select(p => $"{p.Turn - hit} by {p.Server}"))}");

            // As above: what he says just as he leaves a server that is turned last may be a turn older when it comes.
            var isSentOn = (first == East ? there : back) is 4 or 5 ? 1u : 0;
            Assert.InRange(world.PutBacks[0].Turn, hit + Cell.WalksFromTurns + 1, hit + Cell.WalksFromTurns + 1 + isSentOn);
            Assert.Equal((it, hit + Walks), (it, world[West].FighterOf(Two)!.OnlyWalksUntil));
        }
    }

    // The server he leaves put him back before it handed him over, in that turn, or while that was held, and what he had sent by then comes to
    // the other. Or he was on his way already, and what he says comes to the one he left for some turns more: then the other puts him back.
    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(0, 2, 1)]
    [InlineData(1, 3, 1)]
    [InlineData(2, 3, 2)]
    [InlineData(1, 0, 3)]
    [InlineData(3, 0, 3)]
    [InlineData(4, 0, 4)]
    public void WhoIsPutBackAboutTheLineIsPutBackOnce(uint after, uint heldFor, uint route)
    {
        foreach (var (first, isLate) in new[] { (West, false), (East, false), (West, true) })
        {
            var (world, hit, at) = SlowedInTheWest(first, heldFor);
            world.RouteTurns = route;
            world.IsLate = _ => isLate;
            var clientTurn = 10u;
            var goes = hit + Cell.WalksFromTurns + 1 + 2 - after;
            for (var turn = hit + 1; turn <= hit + Walks - 1; turn++)
            {
                if (turn == goes)
                {
                    world.HandsOver(Two);
                }

                at = at with { XCm = at.XCm + Jog };
                world.Says(Two, new PlayerState(++clientTurn, at));
                world.Run(1);
            }

            var it = $"{first} first, late {isLate}";
            Assert.Equal((it, East), (it, world.ServerOf(Two)));
            Assert.True(world.PutBacks.Count == 1, $"{it}: put back in {string.Join(", ", world.PutBacks.Select(p => $"{p.Turn - hit} by {p.Server}"))}");
        }
    }

    [Fact]
    public void WhoWasJustSlowedIsNotSlowedAgainOverTheLine()
    {
        var (world, hit, _) = SlowedInTheWest(West);
        world.HandsOver(Two);
        world.Run((int)Walks + 2);
        Assert.Equal((East, hit + Walks), (world.ServerOf(Two), world[East].FighterOf(Two)!.OnlyWalksUntil));

        // He is let be for twelve turns after it.
        Hits(world, East, 2);
        Assert.Equal((hit + Walks, 980), (world[East].FighterOf(Two)!.OnlyWalksUntil, world[East].FighterOf(Two)!.SuitTenths));
        world.Run(12);
        Hits(world, East, 3);
        Assert.Equal(world.Turn + Walks, world[East].FighterOf(Two)!.OnlyWalksUntil);
    }

    // He is saved two turns after the hit, and taken up so many turns after it: he jogs from there until he may no more.
    [Theory]
    [InlineData(4)]
    [InlineData(8)]
    public void TheSlowGoesIntoASave(uint after)
    {
        var (world, hit, _) = SlowedInTheWest(West);
        world.Run(2);
        var saved = world[West].SaveOf(Two)!;
        var row = Codec.DecodeInternal<SavedPlayer>(Codec.EncodeInternal(new SavedPlayer(saved, 0, 0, 0, world.Turn, 1)));
        Assert.Null(row.Player.Fight!.PutBack);

        var cell = new Cell(Ground.SmallWorld) { Fight = World(Slowing(Heavy)) };
        var turn = hit + after;
        cell.Tick(turn);
        cell.TakeSave([row]);
        cell.Expect(Two);
        var two = new Walker(cell, Two, saved.State, 11);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(Two, new PlayerState(11, saved.State)));
        Assert.Equal(hit + Walks, cell.FighterOf(Two)!.OnlyWalksUntil);
        for (; turn < hit + Cell.WalksFromTurns; turn++)
        {
            two.IsTaken(Jog);
            Turn(cell, turn + 1);
        }

        Assert.NotNull(two.IsRefused(Jog).PutBack);
        Turn(cell, ++turn);
        turn = Goes(cell, two, turn, hit + Walks - turn, Stroll);
        Assert.Equal(0, YouOf(Turn(cell, ++turn).States, Two).OnlyWalksTurns);

        // And he is let be for as long after it.
        new FightTurn(Slowing(Heavy), Seed).Take(turn, cell.FighterOf(Two)!, 99, 10, FightAbility.CoveringFire, []);
        Assert.Equal(hit + Walks, cell.FighterOf(Two)!.OnlyWalksUntil);
    }

    // The turns have begun from the start since he was saved: he walks no longer than a hit now would make him, and is held to it as soon.
    [Fact]
    public void ASlowFromLaterTurnsIsHeldWithinThese()
    {
        var (world, hit, _) = SlowedInTheWest(West);
        var saved = world[West].SaveOf(Two)!;
        var cell = new Cell(Ground.SmallWorld) { Fight = World(Slowing(Heavy)) };
        cell.Tick(20);
        cell.TakeSave([new SavedPlayer(saved, 0, 0, 0, hit, 1)]);
        cell.Expect(Two);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(Two, new PlayerState(11, saved.State)));
        Assert.Equal(20 + Walks, cell.FighterOf(Two)!.OnlyWalksUntil);
        var two = new Walker(cell, Two, saved.State, 11);
        Goes(cell, two, 20, Cell.WalksFromTurns, Jog);
        two.IsRefused(Jog);
    }

    // As AnHonestPlayerIsPutBackOnceAtMost, and he goes over the line about then: once at most all the same. While his hand-over is held no
    // server tells him anything, so whoever is handed over just as he is hit may hear of it too late, however good his line is.
    [Theory]
    [InlineData(50, 0)]
    [InlineData(100, 0)]
    [InlineData(180, 0)]
    [InlineData(300, 1)]
    [InlineData(500, 1)]
    public void OverTheLineTooAnHonestPlayerIsPutBackOnceAtMost(int delayMs, int atMost)
    {
        var over = 0;
        foreach (var way in Ways)
        {
            for (var goesAfter = -2; goesAfter <= 14; goesAfter++)
            {
                foreach (var (heldFor, route, first) in new[] { (0u, 1u, West), (0u, 1u, East), (0u, 3u, West), (2u, 1u, West), (2u, 3u, East), (5u, 2u, West) })
                {
                    var (sent, taken, servers, crossed) = GoesOverTheLine(delayMs, way, goesAfter, heldFor, route, first);
                    var he = $"{way}, over the line {goesAfter} turns after the hit, held for {heldFor}, route {route}, {first} first";
                    Assert.True(crossed, $"{he}: he never came there");
                    Assert.True(sent <= (heldFor > 0 ? 1 : atMost) && taken == sent, $"{he}: put back {sent} times, by {servers}, and {taken} came to him");
                    over += heldFor > 0 ? 0 : sent;
                }
            }
        }

        Assert.Equal(atMost > 0, over > 0);
    }

    private static (int Sent, int Taken, string By, bool Crossed) GoesOverTheLine(int delayMs, string way, int goesAfter, uint heldFor, uint route, int first)
    {
        const int hitAt = 1_000;
        var world = OverTheLine(first);
        world.HeldFor = heldFor;
        world.RouteTurns = route;
        var client = new SimulatedClient(world[West].SaveOf(Two)!.State, delayMs);
        var toldOf = 0;
        var isHit = false;
        for (var look = 0; ; look++)
        {
            var now = look * 1000L / SimulatedClient.LooksPerSecond;
            if (now % TurnClock.TurnMilliseconds == 0)
            {
                if (now >= hitAt + 5_000)
                {
                    return (world.PutBacks.Count, client.PutBackAtMs.Count, string.Join(" and ", world.PutBacks.Select(p => $"{p.Server} in {p.Turn}")), world.ServerOf(Two) == East);
                }

                foreach (var state in client.Arrived(now))
                {
                    world.Says(Two, state);
                }

                // While he is between the two there is nobody to hit.
                if (now >= hitAt && !isHit && world.ServerOf(Two) is var server and not 0)
                {
                    world[server].TakeShots([Shot(world.Turn, 1)], world.Turn);
                    isHit = true;
                }

                if (now == hitAt + (goesAfter * TurnClock.TurnMilliseconds))
                {
                    world.HandsOver(Two);
                }

                world.Run(1);
                foreach (var put in world.PutBacks.Skip(toldOf))
                {
                    client.Tell(put.Back, now);
                }

                toldOf = world.PutBacks.Count;
                if (world.ServerOf(Two) != 0)
                {
                    client.Tell(world.StateOf(Two), now);
                }
            }

            var (sin, cos) = way switch
            {
                "ahead" => (0, 1),
                "to and fro" => (0, (now / 700) % 2 == 0 ? 1 : -1),
                _ => Math.SinCos(now / 400.0),
            };
            var speed = client.OnlyWalks ? FootSpeeds.StrollCmPerSecond : FootSpeeds.WalkCmPerSecond;
            client.Walks = ((int)(speed * cos), (int)(speed * sin));
            client.Look(now);
        }
    }

    // Two servers on the ground of the small world, and player 2 on the first of them, wherever the line between them goes.
    private static TwoServers OverTheLine(int first)
    {
        var figures = Slowing(Heavy);
        var world = new TwoServers(figures, () => new Cell(Ground.SmallWorld) { Fight = World(figures) }) { AllAreNear = true, Order = [first, 3 - first] };
        world[West].Join(Two, Start with { XCm = Start.XCm + 2_000 }, "abc");
        world.Run(3);
        return world;
    }

    // He has jogged there for a while, and is hit in the turn that was run.
    private static (TwoServers World, uint Hit, State At) SlowedInTheWest(int first, uint heldFor = 0, bool goes = false)
    {
        var world = OverTheLine(first);
        world.HeldFor = heldFor;
        var at = world[West].SaveOf(Two)!.State;
        for (var clientTurn = 1u; clientTurn <= 10; clientTurn++)
        {
            at = at with { XCm = at.XCm + Jog };
            world.Says(Two, new PlayerState(clientTurn, at));
            if (clientTurn < 10)
            {
                world.Run(1);
            }
        }

        if (goes)
        {
            world.HandsOver(Two);
        }

        Hits(world, West, 1);
        Assert.True(goes || world[West].FighterOf(Two)!.OnlyWalksUntil == world.Turn + Walks, "he was not slowed");
        return (world, world.Turn, at);
    }

    private static void Hits(TwoServers world, int server, uint number)
    {
        world[server].TakeShots([Shot(world.Turn, number)], world.Turn);
        world.Run(1);
    }

    private static FightShot Shot(uint turn, uint number) => new(99, number, turn, Two, 10, Heavy, (byte)FightHeft.Hit);
}
