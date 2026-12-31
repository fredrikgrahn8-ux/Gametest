using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// The line between two servers goes through the middle of his round, and his first post is in the east. A line lies at a whole number of
// 250 m, so the round is the car's, moved to one. The ground is open, so that whoever is on one of the sides sees him wherever he is.
public class WatchOnTwoServersTests
{
    private const int West = TwoServers.West;
    private const int East = TwoServers.East;
    private const int LineXCm = -125_000;
    private const byte Burst = (byte)FightAbility.ControlledBurst;

    private static readonly FightFigures Ours = FightFile.Parse(OurFight.Json) with { HarmVariesPerMille = 0 };
    private static readonly WatchWorld Round = new(new WatchRound(LineXCm, TheCar.Watch.MiddleZCm, [.. TheCar.Watch.Corners.Select(c => (c.XCm - TheCar.Watch.MiddleXCm + LineXCm, c.ZCm))]));
    private static readonly State Post = Round.FirstPost;

    // Each 25 m from his first post, on its own side.
    private static readonly State InTheWest = Post with { XCm = Post.XCm - 2_500 };
    private static readonly State InTheEast = Post with { XCm = Post.XCm + 2_500 };

    [Fact]
    public void BothSidesSeeHim()
    {
        var world = New((server, _) => server == East, walks: true);
        world.Run(12);
        var (spot, clientTurn, farthestWest) = (new RoundSpot(0, 0), 1u, int.MaxValue);
        var keeps = world.Acts;
        world.Acts = server =>
        {
            keeps!(server);
            if (server == East)
            {
                spot = RoundWalk.Step(Round.Round, spot, 17, back: false, stopsAtPosts: false);
                clientTurn += world.Turn % 2 + 1;
                var (xCm, zCm) = RoundWalk.At(Round.Round, spot);
                farthestWest = Math.Min(farthestWest, xCm);
                Assert.Equal(UpdateResult.Updated, world[East].Update(Watch.Id, new PlayerState(clientTurn, new State(xCm, zCm, 0))));
            }
        };

        // 126 m, at a calm walk and without a stop.
        for (var turn = 0; turn < 750; turn++)
        {
            world.Run(1);
            Assert.Equal([255], SeenBy(world, 1).Select(o => (int)o.Place));
            Assert.Equal([255], SeenBy(world, 2).Select(o => (int)o.Place));
        }

        Assert.InRange(farthestWest, LineXCm - 1_500, LineXCm - 1_480);
        Assert.Empty(world.HandOvers);
        Assert.Equal(East, world.ServerOf(Watch.Id));
    }

    [Fact]
    public void HeIsHitFromTheOtherSideOnce()
    {
        var world = New((server, _) => server == East);
        world.Run(12);
        Assert.Equal(Watch.Id, world[West].Mark(1, world.Turn));
        world.Run(60);
        world[West].Press(1, Burst, 1, world.Turn + 1);
        world.Run(20);

        var shot = Assert.Single(world.Told).Shot;
        Assert.Equal((1, Watch.Id, 210), (shot.Who, shot.At, shot.HarmTenths));
        Assert.Equal((East, shot), Assert.Single(world.Felt));
        Assert.Equal((2_000 - 210, 500), (world[East].FighterOf(Watch.Id)!.SuitTenths, world[East].FighterOf(Watch.Id)!.BodyTenths));
        var told = Assert.Single(world.SeenBy, s => s.Player == 1).Shot;
        Assert.Equal((1, Watch.Id, (byte)FightHeft.Hit), (told.Shooter, told.Target, told.Heft));
    }

    // He in the east and a player in the west fire at each other. Each shot does its harm once, where the one it hits stands; and he knows from the
    // shot alone who it is that he has been hit by, for that one was never warned.
    [Fact]
    public void HeFightsWhoStandsOnTheOtherServer()
    {
        var world = New((server, _) => server == East);
        var watches = world.Acts;
        var (pressed, said) = (new List<uint>(), new List<WatchSaid>());
        world.Acts = server =>
        {
            watches!(server);
            if (server == East)
            {
                world[East].Steer(world.Turn);
                said.AddRange(world[East].WatchToLog());
                pressed.AddRange(world[East].WatchToLog().Where(s => s.Did == WatchDid.Presses).Select(_ => world.Turn));
            }
            else if (world.Turn > TwoServers.Start + 20)
            {
                world[West].Mark(1, world.Turn, Watch.Id);
                if (world.Turn % 25 == 0)
                {
                    world[West].Press(1, Burst, 1, world.Turn);
                }
            }
        };
        world.Run(200);

        Assert.Empty(world.Fell);
        Assert.True(pressed.Count >= 3);
        Assert.Contains(said, s => s is { Did: WatchDid.Fights, Whom: 1 });
        Assert.DoesNotContain(said, s => s.Did == WatchDid.Refused);
        Assert.DoesNotContain(world.Answers, a => a.Player == Watch.Id);
        foreach (var (who, at, server) in new[] { (Watch.Id, 1, West), (1, Watch.Id, East) })
        {
            var fired = world.Told.Select(t => t.Shot).Where(s => s.Who == who && s.At == at).ToList();
            var felt = world.Felt.Where(f => f.Shot.Who == who).ToList();
            Assert.True(fired.Count >= 3);
            Assert.Equal(fired.SkipLast(1), felt.Select(f => f.Shot).Take(fired.Count - 1));
            Assert.Equal(felt.Count, felt.Distinct().Count());
            Assert.All(felt, f => Assert.Equal(server, f.Server));
            var he = world[server].FighterOf(at)!;
            Assert.Equal(felt.Sum(f => f.Shot.HarmTenths), Ours.SuitTenths + Ours.BodyTenths - he.SuitTenths - he.BodyTenths);
        }
    }

    // The new map comes to one server two turns before the other. The new owner has it first, and both have him; or the old one has, and
    // for a while nobody does.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithOneInEachForATurnHeIsSeenOnce(bool newOwnerFirst)
    {
        const uint At = TwoServers.Start + 21;
        var left = new List<(uint Turn, int PlayerId, PlayerLeft Message)>();
        var world = New((server, turn) => server == West ? turn >= (newOwnerFirst ? At : At + 2) : turn < (newOwnerFirst ? At + 2 : At), left: left);
        world.Run(12);

        // He stands a little off his post, so that the one who is born is known from him.
        world[East].Update(Watch.Id, new PlayerState(1, Post));
        world[East].Update(Watch.Id, new PlayerState(3, Post with { ZCm = Post.ZCm + 30 }));
        world.Run(8);
        var bodies = new List<int>();
        for (var turn = 0; turn < 10; turn++)
        {
            world.Run(1);
            bodies.Add(new[] { West, East }.Count(s => world[s].Members.Any(m => m.PlayerId == Watch.Id)));
            Assert.InRange(SeenBy(world, 1).Length, 0, 1);
            Assert.InRange(SeenBy(world, 2).Length, 0, 1);
        }

        var between = newOwnerFirst ? 2 : 0;
        Assert.Equal([between, between, 1, 1, 1, 1, 1, 1, 1, 1], bodies);
        Assert.Equal(West, world.ServerOf(Watch.Id));
        Assert.Equal(Post, Assert.Single(SeenBy(world, 1)).State);
        Assert.Equal(Post, Assert.Single(SeenBy(world, 2)).State);

        // Those with him who is born and with him who is let go are each told once, also when he has not been seen for a while: nobody is to
        // see him glide to his post.
        var (inTheWest, inTheEast) = newOwnerFirst ? (At, At + 2) : (At + 2, At);
        Assert.Equal([(TwoServers.Start + 1, 2), (inTheWest, 1), (inTheEast, 2)], left.OrderBy(l => (l.Turn > TwoServers.Start + 1, l.PlayerId)).Select(l => (l.Turn, l.PlayerId)));
        Assert.All(left, l => Assert.Equal(new PlayerLeft(Watch.Id), l.Message));
    }

    [Fact]
    public void ADeadServersWatchIsBornInTheOther()
    {
        var isDead = false;
        var left = new List<(uint Turn, int PlayerId, PlayerLeft Message)>();
        var world = New((server, _) => server == (isDead ? West : East), left: left);
        world[West].Join(3, InTheWest with { ZCm = InTheWest.ZCm + 3_000 }, "abc", 3);
        world.Run(12);
        Assert.Equal(Watch.Id, world[West].Mark(1, world.Turn));
        world[East].Update(Watch.Id, new PlayerState(1, Post));
        world[East].Update(Watch.Id, new PlayerState(3, Post with { ZCm = Post.ZCm + 30 }));
        world.Run(3);
        Assert.Equal(Post.ZCm + 30, Assert.Single(SeenBy(world, 1)).State.ZCm);

        // Its last copies stand there for three seconds, and then the map says that it is gone.
        world.Order = [West];
        world.Run(30);
        isDead = true;
        world[West].DropShadowsOf(East);
        for (var turn = 0; turn < 10; turn++)
        {
            world.Run(1);
            Assert.Single(world[West].Members, m => m == (Watch.Id, Post));
            Assert.Equal((Post, false), SeenBy(world, 1).Select(o => (o.State, o.Marked)).Single());
            Assert.Equal((Post, false), SeenBy(world, 3).Select(o => (o.State, o.Marked)).Single());
        }

        Assert.Equal([(TwoServers.Start + 1, 2), (TwoServers.Start + 46, 1), (TwoServers.Start + 46, 3)], left.Select(l => (l.Turn, l.PlayerId)));
    }

    private static Other[] SeenBy(TwoServers world, int player) => [.. world.StateOf(player).Others.Where(o => o.PlayerId == Watch.Id)];

    // Player 1 in the west and player 2 in the east, and he with the server whose map says that his first post is its own.
    // What the players are told at his births and when he is let go is kept in the list.
    private static TwoServers New(Func<int, uint, bool> isHis, bool walks = false, List<(uint Turn, int PlayerId, PlayerLeft Message)>? left = null)
    {
        var world = new TwoServers(
            Ours,
            () => new Cell { Fight = new(Ours, TwoServers.Seed, "{}"), Trial = new(new TrialRules(60, 100), _ => Post), Watch = Round },
            LineXCm)
        {
            Walks = walks,
        };
        world.Acts = server =>
        {
            var told = world[server].KeepWatch(world.Turn, isHis(server, world.Turn));
            left?.AddRange(told.Select(t => (world.Turn, t.PlayerId, t.Message)));
        };
        world[West].Join(1, InTheWest, "abc", 1);
        world[East].Join(2, InTheEast, "abc", 2);
        return world;
    }
}
