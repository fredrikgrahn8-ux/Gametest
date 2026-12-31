using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// An aim, and two servers: whoever takes it is handed over in the middle, or the one it is at is. The aim is of 6 turns, costs 2 500 of
// heat and 55 turns until it is ready again, and 750 and 33 when it came to nothing.
public partial class FightAcrossTheBorderTests
{
    private const byte Heavy = (byte)FightAbility.CoveringFire;
    private const uint Aim = 6;

    // What there is of player 1 while he aims: states of his that come in on both sides, or the hand-over alone.
    private const string Stands = "stands";
    private const string HandedOver = "handed over";

    public static TheoryData<uint, uint, int, string> Crossings()
    {
        var data = new TheoryData<uint, uint, int, string>();
        foreach (var first in new[] { West, East })
        {
            for (var after = 0u; after <= Aim; after++)
            {
                data.Add(after, 0, first, Stands);
                data.Add(after, 1, first, Stands);
                data.Add(after, 0, first, HandedOver);
            }
        }

        return data;
    }

    // Player 1 takes aim at player 2 across the line, and is handed over to its server so many turns after.
    [Theory]
    [MemberData(nameof(Crossings))]
    public void AnAimGoesAlongOverTheLine(uint after, uint heldFor, int first, string how)
    {
        var alone = TakesAim(Locked(), how);
        alone.Run((int)Aim + 2);
        var harm = Assert.Single(alone.Told).Shot.HarmTenths;
        Assert.True(harm >= 1_000, $"it does {harm} when nobody goes anywhere");

        var world = Locked();
        world.Order = [first, 3 - first];
        world.HeldFor = heldFor;
        var pressed = TakesAim(world, how).Turn;
        world.Run((int)after - 1);
        if (after > 0)
        {
            world.HandsOver(One);
            world.Run(1);
        }
        else
        {
            // In the very turn it began.
            world = Locked();
            world.Order = [first, 3 - first];
            world.HeldFor = heldFor;
            world.HandsOver(One);
            pressed = TakesAim(world, how).Turn;
        }

        world.Run(20);
        Assert.Equal([One], world.HandOvers.Select(h => h.Player));
        Assert.Equal((pressed + after, East), (world.HandOvers[0].Turn, world.ServerOf(One)));
        var (server, shot) = Assert.Single(world.Told);
        Assert.Equal((after == Aim ? West : East, One, Two, Heavy, harm), (server, shot.Who, shot.At, shot.Ability, shot.HarmTenths));
        Assert.InRange(shot.Turn, pressed + Aim, pressed + Aim + 1);
        Assert.Single(world.TakenBy(Two));
        Assert.Equal((1_300 - harm, 2_500 - (2 * (int)(world.Turn - shot.Turn))), (Left(world[East], Two).Suit + Left(world[East], Two).Body, world[East].FighterOf(One)!.Heat));

        // It was answered as it began, and nothing came to nothing.
        Assert.Equal([(pressed, One, new PressAnswer(1, 0, 55))], world.Answers);
        Assert.Equal((pressed + 55, pressed + Aim + 7), (world[East].FighterOf(One)!.ReadyFrom(FightAbility.CoveringFire), world[East].FighterOf(One)!.ActsFrom));
    }

    public static TheoryData<uint, uint, int, string> CrossingsAndBack()
    {
        var data = new TheoryData<uint, uint, int, string>();
        foreach (var first in new[] { West, East })
        {
            for (var there = 1u; there < Aim; there++)
            {
                for (var back = there + 1; back <= Aim; back++)
                {
                    data.Add(there, back, first, Stands);
                    data.Add(there, back, first, HandedOver);
                }
            }
        }

        return data;
    }

    // He goes over the line and back again within one aim: it is one aim still, and costs and does what it does without a line.
    [Theory]
    [MemberData(nameof(CrossingsAndBack))]
    public void AnAimGoesAlongOverTheLineAndBack(uint there, uint back, int first, string how)
    {
        var alone = TakesAim(Locked(), how);
        alone.Run((int)Aim + 2);
        var harm = Assert.Single(alone.Told).Shot.HarmTenths;

        var world = Locked();
        world.Order = [first, 3 - first];
        var pressed = TakesAim(world, how).Turn;
        world.Run((int)there - 1);
        world.HandsOver(One);
        world.Run((int)(back - there));
        world.HandsOver(One);
        world.Run(20);

        Assert.Equal([(pressed + there, One), (pressed + back, One)], world.HandOvers);
        Assert.Equal(West, world.ServerOf(One));
        var shot = Assert.Single(world.Told).Shot;
        Assert.Equal((One, Two, Heavy, harm), (shot.Who, shot.At, shot.Ability, shot.HarmTenths));
        Assert.InRange(shot.Turn, pressed + Aim, pressed + Aim + 1);
        Assert.Single(world.TakenBy(Two));
        Assert.Equal(1_300 - harm, Left(world[East], Two).Suit + Left(world[East], Two).Body);
        var he = world[West].FighterOf(One)!;
        Assert.Equal((2_500 - (2 * (int)(world.Turn - shot.Turn)), pressed + 55, pressed + Aim + 7), (he.Heat, he.ReadyFrom(FightAbility.CoveringFire), he.ActsFrom));
        Assert.Equal([(pressed, One, new PressAnswer(1, 0, 55))], world.Answers);
    }

    // Whoever let go of his aim waits as long before he acts again on the other side.
    [Fact]
    public void WhoLetGoOfHisAimWaitsAsLongOverTheLine()
    {
        var world = Locked();
        var pressed = TakesAim(world, Stands).Turn;
        world[West].FighterOf(One)!.LetAimGo();
        world.HandsOver(One);
        world.Run(3);
        var he = world[East].FighterOf(One)!;
        Assert.Equal((null, pressed + Aim + 7), (he.Aims, he.ActsFrom));
    }

    // He is handed over in the middle of it and is long on his way. Up to three turns after its time the shot goes on the other side; later
    // than that nobody would know any more what it was, and it is let go of: nothing is fired and nothing paid, and all it concerns are told.
    [Theory]
    [InlineData(3, West, Stands)]
    [InlineData(3, East, Stands)]
    [InlineData(3, West, HandedOver)]
    [InlineData(3, East, HandedOver)]
    [InlineData(4, West, Stands)]
    [InlineData(4, East, Stands)]
    [InlineData(4, West, HandedOver)]
    [InlineData(4, East, HandedOver)]
    [InlineData(12, West, Stands)]
    public void AnAimThatComesTooLateIsLetGoOf(uint late, int first, string how)
    {
        // Player 3 sees him from the side he leaves, and player 2 from the side he comes to.
        const int three = 3;
        var world = Locked();
        world[West].Join(three, AtOne with { ZCm = 1_000 }, "abc");
        world.Run(Seen);
        world.Order = [first, 3 - first];
        var pressed = TakesAim(world, how).Turn;
        world.Run(1);

        // What is sent is taken up in the same turn where the other server is turned later, and in the next one where it is turned first.
        world.HeldFor = Aim - 2 + late - (first == East ? 1u : 0);
        world.HandsOver(One);
        world.Run((int)(Aim - 1 + late - 1));
        Assert.Equal((0, 0), (world.ServerOf(One), world.Told.Count));
        Assert.Equal(pressed + Aim, SeenBy(three).AimGoesAt);
        world.Run(1);

        Assert.Equal((pressed + Aim + late, East), (world.Turn, world.ServerOf(One)));
        var he = world[East].FighterOf(One)!;
        Assert.Null(he.Aims);
        Assert.Equal((0u, false), (SeenBy(Two).AimGoesAt, SeenBy(Two).AimsAtYou));
        Assert.Equal((pressed + 55, pressed + Aim + 7), (he.ReadyFrom(FightAbility.CoveringFire), he.ActsFrom));
        if (late <= 3)
        {
            Assert.Equal((pressed + Aim + late, One), Assert.Single(world.Told) is var (_, shot) ? (shot.Turn, shot.Who) : default);
            Assert.Single(world.Answers);
            world.Run(1);
            Assert.Equal(0u, SeenBy(three).AimGoesAt);
            return;
        }

        Assert.Equal((pressed + Aim + late, One, new PressAnswer(0, (byte)FightRefusal.Stopped, (ushort)(55 - Aim - late))), world.Answers[^1]);
        world.Run(1);
        Assert.Equal(0u, SeenBy(three).AimGoesAt);
        world.Run(20);
        Assert.Empty(world.Told);
        Assert.Equal((0, 2), (he.Heat, world.Answers.Count));
        Assert.Equal((1_000, 300), Left(world[East], Two));

        Other SeenBy(int player) => world.StateOf(player).Others.Single(o => o.PlayerId == One);
    }

    // It is the way between two servers alone that an aim is let go of for: one server that stood still for a while fires as before.
    [Fact]
    public void AnAimOnOneServerGoesAfterAStallToo()
    {
        var world = LockedInTheWest();
        var pressed = TakesAim(world, HandedOver).Turn;
        var told = world[West].RunFight(pressed + Aim + 9);
        Assert.Contains(told, e => e is { Kind: FightEventKind.Went, Who: One, At: Two });
    }

    // Where he stood when it began goes along, so what he goes before the line, between the two and after it is one way.
    [Theory]
    [InlineData(false, 15, 0, 15)]
    [InlineData(true, 15, 0, 15, 15)]
    [InlineData(true, 15, 15, 15)]
    [InlineData(true, 45)]
    [InlineData(true, 0, 0, 45)]
    public void AStepBreaksItOnWhicheverSideHeTakesIt(bool breaks, params int[] ways)
    {
        // He is handed over in the turn it begins. The first way he goes while that is held, and the second while it is on its way.
        var world = Locked();
        world.HeldFor = 1;
        world.HandsOver(One);
        world.Order = [East, West];
        var pressed = TakesAim(world, HandedOver).Turn;
        var at = AtOne;
        for (var i = 0; i < ways.Length; i++)
        {
            at = at with { ZCm = at.ZCm + ways[i] };
            var state = new PlayerState(10 + (10 * (uint)i), at);
            Assert.Equal(UpdateResult.Updated, world.ServerOf(One) == East ? world[East].Update(One, state) : world[West].UpdateBridge(One, state));
            world.Run(1);
        }

        world.Run(20);
        Assert.Equal(East, world.ServerOf(One));
        Assert.Equal(breaks ? 0 : 1, world.Told.Count);
        if (breaks)
        {
            var broke = world.Answers[^1];
            Assert.Equal((One, 0, (byte)FightRefusal.Broke), (broke.Player, broke.Answer.Number, broke.Answer.Why));
            Assert.True(broke.Turn < pressed + Aim, $"it broke {broke.Turn - pressed} turns after it began");
        }
    }

    // The silo is on both sides here, since it stands far from the line. He puts his hands to it before he is over, on his way or after it: the server that has him
    // then lets go of his aim, and whoever is aimed at on the one side and whoever sees him on the other are told of no aim any more.
    [Theory]
    [InlineData(1, 0, West)]
    [InlineData(1, 0, East)]
    [InlineData(2, 0, West)]
    [InlineData(2, 0, East)]
    [InlineData(2, 1, West)]
    [InlineData(2, 1, East)]
    [InlineData(3, 0, West)]
    [InlineData(3, 0, East)]
    [InlineData(4, 0, East)]
    public void HandsAtWorkEndItOnWhicheverSideHeIs(uint after, uint heldFor, int first)
    {
        const int three = 3;
        var at = new State(Silo.XCm - 200, Silo.ZCm, 0);
        var world = new TwoServers(Ours, () => new Cell { Fight = new(Ours, Seed, "{}"), Silo = true }) { AllAreNear = true };
        world[West].Join(One, at, "abc");
        world[East].Join(Two, at with { XCm = at.XCm - 2_000 }, "abc");
        world[West].Join(three, at with { ZCm = at.ZCm + 1_000 }, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn, Two));
        world.Run(FullOnStill);

        // He is handed over in the second turn of it, and says in each turn what his hands do.
        world[West].Update(One, new PlayerState(1, at));
        world[West].Update(One, new PlayerState(2, at));
        world.Order = [first, 3 - first];
        world.HeldFor = heldFor;
        world[West].Press(One, Heavy, 1, world.Turn + 1);
        var pressed = world.Turn + 1;
        var last = world.Turn;
        world.Acts = _ =>
        {
            if (world.Turn > last)
            {
                last = world.Turn;
                world.Says(One, PlayerState.Of(3 + (world.Turn - pressed), at, false, world.Turn >= pressed + after, (byte)WorkWay.Fast));
            }
        };
        world.Run(1);
        world.HandsOver(One);
        world.Run((int)Aim + 10);

        Assert.Equal(East, world.ServerOf(One));
        Assert.Empty(world.Told);
        Assert.Equal([(byte)FightRefusal.None, (byte)FightRefusal.HandsBusy], world.Answers.Select(a => a.Answer.Why));
        var ended = world.Answers[^1];
        Assert.Equal((One, 0, (ushort)(pressed + 55 - ended.Turn)), (ended.Player, ended.Answer.Number, ended.Answer.TurnsLeft));

        // A state that comes while he is on his way is known there when he is.
        Assert.InRange(ended.Turn, pressed + after, pressed + after + heldFor + 1);
        var he = world[East].FighterOf(One)!;
        Assert.Equal((null, 0, pressed + 55, pressed + Aim + 7), (he.Aims, he.Heat, he.ReadyFrom(FightAbility.CoveringFire), he.ActsFrom));
        Assert.Equal([(0u, false), (0u, false)], new[] { Two, three }.Select(p => world.StateOf(p).Others.Single(o => o.PlayerId == One)).Select(o => (o.AimGoesAt, o.AimsAtYou)));
        Assert.Equal((1_000, 300), Left(world[East], Two));
    }

    // It begins over on whichever server the three stand, and the new one has the whole warning on their own: a turn late where the news of it comes in the
    // next. The first is on the one side or the other too, and is never hit.
    [Theory]
    [InlineData(West, West, West)]
    [InlineData(West, West, East)]
    [InlineData(West, East, West)]
    [InlineData(West, East, East)]
    [InlineData(East, West, West)]
    [InlineData(East, West, East)]
    [InlineData(East, East, West)]
    [InlineData(East, East, East)]
    public void AnotherOneMarkedBeginsItOverOnWhicheverSideTheyStand(int turnedFirst, int first, int then)
    {
        const int three = 3;
        var world = new TwoServers(Ours) { AllAreNear = true, Order = [turnedFirst, 3 - turnedFirst] };
        world[West].Join(One, AtOne, "abc");
        world[first].Join(Two, first == West ? AtTwo with { XCm = -1_000, ZCm = 2_000 } : AtTwo, "abc");
        world[then].Join(three, then == West ? AtOne with { ZCm = 1_000 } : AtTwo with { ZCm = 1_000 }, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn, Two));
        world.Run(FullOnStill);
        var pressed = TakesAim(world, HandedOver).Turn;
        world.Run(3);
        Assert.Equal(three, world[West].Mark(One, world.Turn, three));
        var marked = world.Turn + 1;
        var warned = 0;
        for (var turn = marked; turn < marked + Aim + 2; turn++)
        {
            world.Run(1);
            var (old, its) = (SeenBy(Two), SeenBy(three));
            var isLate = then == East && turnedFirst == East ? 1u : 0;
            Assert.Equal(turn >= marked + isLate && turn < marked + Aim + isLate ? (marked + Aim, true) : its with { AtYou = false }, its);
            Assert.True(turn < marked + (first == East && turnedFirst == East ? 1u : 0) || !old.AtYou, $"the first is warned still in turn {turn - marked} after");
            warned += its.AtYou ? 1 : 0;
        }

        Assert.Equal((int)Aim, warned);
        var shot = Assert.Single(world.Told).Shot;
        Assert.Equal((One, three, marked + Aim), (shot.Who, shot.At, shot.Turn));
        Assert.Equal((1_000, 300), Left(world[first], Two));
        Assert.Single(world.TakenBy(three));
        Assert.Equal([(pressed, One, new PressAnswer(1, 0, 55)), (marked, One, new PressAnswer(0, 0, 55))], world.Answers);

        (uint GoesAt, bool AtYou) SeenBy(int player) => world.StateOf(player).Others.Where(o => o.PlayerId == One).Select(o => (o.AimGoesAt, o.AimsAtYou)).SingleOrDefault();
    }

    // He lets go of the first and is handed over, and marks on the other side. There it is known that he aims at nobody: whomever he marks has the whole
    // warning, the same one too, and he waits for the next from there.
    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    public void WhoLetGoOfTheFirstBeginsItOverOnTheOtherSideToo(bool another, uint heldFor)
    {
        const int three = 3;
        var world = Locked();
        world[East].Join(three, AtTwo with { ZCm = 1_000 }, "abc");
        world.Run(Seen);
        world.HeldFor = heldFor;
        var pressed = TakesAim(world, HandedOver).Turn;
        Assert.True(world[West].ClearMark(One));
        world.HandsOver(One);
        world.Run(3);
        Assert.Equal(East, world.ServerOf(One));
        var he = world[East].FighterOf(One)!;
        Assert.Equal((null, 0, pressed + Aim), (he.Marked, he.AimsAt, he.GoesAt));
        var at = another ? three : Two;
        Assert.Equal(at, world[East].Mark(One, world.Turn, at));
        var marked = world.Turn + 1;
        world.Run(1);
        var seen = world.StateOf(at).Others.Single(o => o.PlayerId == One);
        Assert.Equal((marked + Aim, true), (seen.AimGoesAt, seen.AimsAtYou));
        world.Run(10);
        var shot = Assert.Single(world.Told).Shot;
        Assert.Equal((at, marked + Aim), (shot.At, shot.Turn));
        Assert.Equal([(pressed, One, new PressAnswer(1, 0, 55)), (marked, One, new PressAnswer(0, 0, 55))], world.Answers);
        Assert.Equal(marked + 55, he.ReadyFrom(FightAbility.CoveringFire));
    }

    // Whoever came over with nothing pressed presses here, and puts his hands to the work before it has begun: it is dropped as where he came from.
    [Fact]
    public void HandsPutToWorkAfterThePressDropItOnTheOtherSideToo()
    {
        var at = new State(Silo.XCm - 200, Silo.ZCm, 0);
        var world = new TwoServers(Ours, () => new Cell { Fight = new(Ours, Seed, "{}"), Silo = true }) { AllAreNear = true };
        world[West].Join(One, at, "abc");
        world[East].Join(Two, at with { XCm = at.XCm - 2_000 }, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn, Two));
        world.Says(One, new PlayerState(1, at));
        world.HandsOver(One);
        world.Run(FullOnStill);
        Assert.Equal(East, world.ServerOf(One));
        world.Says(One, new PlayerState(2, at));
        world.Says(One, new PlayerState(3, at));
        world.Run(1);
        world[East].Press(One, Heavy, 1, world.Turn + 1);
        world.Says(One, PlayerState.Of(4, at, false, true, (byte)WorkWay.Fast));
        world.Says(One, PlayerState.Of(5, at, false, false, (byte)WorkWay.Fast));
        world.Run((int)Aim + 5);
        Assert.Equal([(One, new PressAnswer(1, (byte)FightRefusal.HandsBusy, 0))], world.Answers.Select(a => (a.Player, a.Answer)));
        Assert.Empty(world.Told);
    }

    // The hands were at work and are free again while his hand-over waits to be sent, or in one turn just after it: the server that has him then knows it.
    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 2)]
    [InlineData(2, 3)]
    public void HandsThatWereAtWorkOnTheWayEndItToo(uint heldFor, uint after)
    {
        var at = new State(Silo.XCm - 200, Silo.ZCm, 0);
        var world = new TwoServers(Ours, () => new Cell { Fight = new(Ours, Seed, "{}"), Silo = true }) { AllAreNear = true, HeldFor = heldFor };
        world[West].Join(One, at, "abc");
        world[East].Join(Two, at with { XCm = at.XCm - 2_000 }, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn, Two));
        world.Run(FullOnStill);
        world.Says(One, new PlayerState(1, at));
        world.Says(One, new PlayerState(2, at));
        world[West].Press(One, Heavy, 1, world.Turn + 1);
        var pressed = world.Turn + 1;
        world.HandsOver(One);
        world.Run((int)after);
        Assert.Equal(after <= heldFor ? 0 : East, world.ServerOf(One));
        world.Says(One, PlayerState.Of(3, at, false, true, (byte)WorkWay.Fast));
        world.Says(One, PlayerState.Of(4, at, false, false, (byte)WorkWay.Fast));
        world.Run((int)Aim + 10);

        Assert.Equal(East, world.ServerOf(One));
        Assert.Empty(world.Told);
        Assert.Equal([(byte)FightRefusal.None, (byte)FightRefusal.HandsBusy], world.Answers.Select(a => a.Answer.Why));
        Assert.InRange(world.Answers[^1].Turn, pressed + 1, pressed + Aim);
        Assert.Equal((1_000, 300), Left(world[East], Two));
    }

    // There is nobody to hit just then, so it costs what an aim that came to nothing costs. Whoever is there again in time is hit.
    [Theory]
    [InlineData(5, 3, false)]
    [InlineData(6, 0, true)]
    [InlineData(3, 0, true)]
    [InlineData(3, 9, false)]
    public void AnAimThatIsDoneWhileTheMarkedOneIsOnHisWayIsStopped(uint after, uint heldFor, bool goes)
    {
        var world = LockedInTheWest();
        world.HeldFor = heldFor;
        world.Order = [West, East];
        var pressed = TakesAim(world, Stands).Turn;
        world.Run((int)after - 1);
        world.HandsOver(Two);
        world.Run((int)(pressed + Aim - world.Turn));

        var he = world[West].FighterOf(One)!;
        Assert.Null(he.Aims);
        if (goes)
        {
            world.Run(2);
            Assert.Single(world.Told);
            Assert.Single(world.TakenBy(Two));
            Assert.Single(world.Answers);
            return;
        }

        Assert.Empty(world.Told);
        Assert.Equal((pressed + Aim, One, new PressAnswer(0, (byte)FightRefusal.Stopped, 33)), world.Answers[^1]);
        Assert.Equal((750, pressed + Aim + 33), (he.Heat, he.ReadyFrom(FightAbility.CoveringFire)));
        world.Run(20);
        Assert.Empty(world.Told);
        Assert.Equal((1_000, 300), Left(world[East], Two));
    }

    [Theory]
    [InlineData(West, East)]
    [InlineData(East, West)]
    public void AHeavyOverTheBorderSlowsAndCountsOnce(int first, int then)
    {
        var world = Locked(Slowing());
        world.Order = [first, then];
        var pressed = TakesAim(world, Stands).Turn;
        world.Run((int)Aim + 1);
        var shot = Assert.Single(world.Told).Shot;
        Assert.Equal(pressed + Aim, shot.Turn);
        var hit = world.Turn - (first == West ? 1u : 0);
        var until = world[East].FighterOf(Two)!.OnlyWalksUntil;
        Assert.Equal(hit + 15, until);
        Assert.Equal(0u, world[West].FighterOf(One)!.OnlyWalksUntil);

        // It comes four times more, and he goes over the line himself meanwhile.
        world.Run(1);
        world.HandsOver(Two);
        for (var turn = 0; turn < 20; turn++)
        {
            world.Run(1);
            if (world.ServerOf(Two) != 0)
            {
                Assert.Equal(until, world[world.ServerOf(Two)].FighterOf(Two)!.OnlyWalksUntil);
                Assert.Equal((int)Math.Max(0, (long)until - world.Turn), YouOf(world, Two).OnlyWalksTurns);
            }

            Assert.Equal(0, YouOf(world, One).OnlyWalksTurns);
        }

        Assert.Equal(West, world.ServerOf(Two));
        Assert.Single(world.Felt);
        Assert.Equal(1_300 - shot.HarmTenths, Left(world[West], Two).Suit + Left(world[West], Two).Body);
    }

    private static FightFigures Slowing()
    {
        var abilities = Abilities(310);
        abilities[FightAbility.CoveringFire] = abilities[FightAbility.CoveringFire] with { OnlyWalksTurns = 15, OnlyWalksRestTurns = 12 };
        return Ours with { Abilities = abilities };
    }

    // Player 1 stands, and begins to take aim in the turn that is run. Where states of his come in there are two a turn.
    private static TwoServers TakesAim(TwoServers world, string how)
    {
        world[West].Update(One, new PlayerState(1, AtOne));
        world[West].Update(One, new PlayerState(2, AtOne));
        world[West].Press(One, Heavy, 1, world.Turn + 1);
        var last = world.Turn;
        var clientTurn = 2u;
        if (how == Stands)
        {
            world.Acts = _ =>
            {
                if (world.Turn > last)
                {
                    last = world.Turn;
                    world.Says(One, new PlayerState(++clientTurn, AtOne));
                    world.Says(One, new PlayerState(++clientTurn, AtOne));
                }
            };
        }

        world.Run(1);
        Assert.Equal((byte)FightRefusal.None, Assert.Single(world.Answers).Answer.Why);
        return world;
    }
}
