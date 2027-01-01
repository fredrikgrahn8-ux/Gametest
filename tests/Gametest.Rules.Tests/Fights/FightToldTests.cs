using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// Who is told of a shot, and how: whoever sees the one who fires is told who it was, whoever only hears it hears it as roughly as in
// every other world, and nobody is told of harm before the server of the one it was fired at has taken it. Whom it was fired at is told
// to whoever fired it, to him, and to whoever sees him. The figures are the tests'
// own: a suit of 100, a body of 30, a pause of 0.7 s, 31 a burst with no chance in it.
public partial class FightToldTests
{
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const byte Hit = (byte)FightHeft.Hit;
    private const byte None = (byte)FightHeft.None;
    private const int One = 1;
    private const int Two = 2;
    private const int Three = 3;
    private const int Four = 4;
    private const int West = TwoServers.West;
    private const int East = TwoServers.East;

    // A lock on one who stands still is full after so many turns, and before that it has been decided whom each perceives.
    private const int FullOnStill = 40;
    private const int Seen = 12;

    private static readonly FightFigures Ours = new()
    {
        PauseTurns = 7,
        BetweenRepliesTurns = 9,
        PressKeptTurns = 4,
        SuitTenths = 1000,
        BodyTenths = 300,
        HarmVariesPerMille = 0,
        HeatCools = 20,
        HeatCostsFrom = 9_000,
        HeatCostsPerMille = 100,
        HeatOverFrom = 9_500,
        OverHarmPerMille = 1_100,
        LockGrows = 900,
        LockGrowsSlow = 250,
        ShowsTurns = 40,
        LockLostPerTenth = 4,
        StoppedHeatPerMille = 300,
        StoppedRecoveryPerMille = 600,
        LockKeptTurns = 30,
        ThinLets = 700,
        SolidLets = 250,
        Reach = new(130, 60),
        Abilities = Abilities(310),
    };

    private static readonly State Outside = new(Outpost.XCm + Outpost.RadiusCm + 50, Outpost.ZCm, 0);
    private static readonly State InTown = Outside with { XCm = Outside.XCm - 100 };

    [Fact]
    public void WhoSeesTheShooterIsToldWho()
    {
        var cell = New(default, new(2_000, 0, 0), new(0, 2_000, 0));
        var turn = Locks(cell, 0);

        Shoots(cell, ++turn);
        var shot = new ToldShot(One, Two, Burst, Hit, 0);
        Assert.Equal([(One, turn, shot), (Two, turn, shot), (Three, turn, shot)], Told(cell));
        Assert.Empty(cell.HeardToSend(turn));

        // Once.
        Run(cell, ++turn);
        Assert.Empty(Told(cell));
        Assert.Empty(cell.HeardToSend(turn));
    }

    // Half of the car stands between the two who shoot and those behind it. One of these sees the one who is hit, and the other neither.
    [Fact]
    public void WhoDoesNotSeeHimHearsHimRoughly()
    {
        var half = Middle("K1");
        var cell = Place(new Cell { Fight = World(Ours), Car = true }, By(half, -1_000, 0), By(half, -1_000, -1_500), By(half, 1_000, 0), By(half, 700, 300));
        var turn = Locks(cell, 0);

        Shoots(cell, ++turn);
        var seen = new ToldShot(One, Two, Burst, Hit, 0);
        Assert.Equal([(One, turn, seen), (Two, turn, seen), (Three, turn, seen with { Shooter = 0 })], Told(cell));
        Assert.Equal([(Three, new HeardSound((byte)LoudKind.Shot, -9_000, 250)), (Four, new HeardSound((byte)LoudKind.Shot, -8_000, 250))], Heard(cell, turn));
    }

    // He who fired it, the one he fired at, and one who sees both.
    [Fact]
    public void TheTargetIsNamedToWhoSeesHimOrIsHim()
    {
        var cell = New(default, AtTwo, AtThree);
        var turn = Locks(cell, 0);
        Shoots(cell, ++turn);
        var shot = new ToldShot(One, Two, Burst, Hit, 0);
        Assert.Equal([(One, turn, shot), (Two, turn, shot), (Three, turn, shot)], Told(cell));

        // From 90 m, where one who stands still is not seen and one who fires is: he who fired is told of his own shot all the same. Of two who
        // stand beside the one who is hit and the one who fires, the one is told of the first alone and the other of the second.
        cell = new Cell { Fight = World(Ours) };
        turn = MarksFromAfar(cell, default, new(9_000, 0, 0), new(9_000, 1_000, 0), 2);
        cell.Join(Four, new(0, 1_000, 0), "abc");
        turn = Run(cell, turn + 1, FullOnStill);
        turn = TakesAim(cell, turn, default);
        cell.Tick(turn);
        turn = Run(cell, turn + 1, (int)Aim);
        var far = new ToldShot(One, Two, Heavy, Hit, 0);
        Assert.Equal([(One, turn, far), (Two, turn, far), (Three, turn, far with { Shooter = 0 }), (Four, turn, far with { Target = 0, Heft = None })], Told(cell));
    }

    // Half of the car hides the one who is hit from one of those who see the one who fires, here and over the border.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ElseTheShotIsToldWithoutHim(bool isOverTheBorder)
    {
        var half = Middle("K1");
        var world = new TwoServers(Ours, () => new Cell { Fight = World(Ours), Car = true }) { AllAreNear = true };
        world[West].Join(One, By(half, -1_000, -1_500), "abc");
        world[isOverTheBorder ? East : West].Join(Two, By(half, -1_000, 0), "abc");
        world[West].Join(Three, By(half, 1_000, 0), "abc");
        world[East].Join(Four, By(half, 1_000, 100), "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(FullOnStill);
        world[West].Press(One, Burst, 1, world.Turn + 1);
        world.Run(5);

        Assert.Equal(Hit, Assert.Single(world.TakenBy(Two)).Heft);
        Assert.Equal(
            [(One, One, Two, Hit), (Two, One, Two, Hit), (Three, One, 0, None), (Four, One, 0, None)],
            world.SeenBy.OrderBy(s => s.Player).Select(s => (s.Player, s.Shot.Shooter, s.Shot.Target, s.Shot.Heft)));
        Assert.All(world.SeenBy, s => Assert.Equal(Burst, s.Shot.Ability));
        Assert.Empty(world.HeardBy);
    }

    // Neither of the two is seen by the fourth, who stands behind half of the car: he hears it.
    [Fact]
    public void WithoutBothNothingIsTold()
    {
        var half = Middle("K1");
        var cell = Place(new Cell { Fight = World(Ours), Car = true }, By(half, -1_000, 0), By(half, -1_000, -1_500), By(half, -1_000, 1_500), By(half, 700, 300));
        var turn = Locks(cell, 0);
        Shoots(cell, ++turn);
        Assert.Equal([One, Two, Three], Told(cell).Select(t => t.PlayerId));
        Assert.Equal([Four], Heard(cell, turn).Select(h => h.PlayerId));
    }

    // One that nobody here is shown fires from the neighbour's side: the one who is hit is told what it did, and so is whoever sees it.
    [Fact]
    public void WhoIsHitByOneItDoesNotSeeIsToldHowHard()
    {
        var cell = New(default, new(2_000, 0, 0));
        Run(cell, 10);
        cell.HearFrom(2, [new LoudSound((byte)LoudKind.Shot, 40_000, 0, 10, 9)], 11);
        cell.TakeShots([new FightShot(9, 1, 10, Two, 300, Burst, (byte)FightHeft.Bite)], 11);
        Run(cell, 11);

        var shot = new ToldShot(0, Two, Burst, (byte)FightHeft.Bite, 1);
        Assert.Equal([(One, 11u, shot), (Two, 11u, shot)], Told(cell));
        Assert.Equal([One, Two], Heard(cell, 11).Select(h => h.PlayerId));

        // One that did nothing there is no news to who does not see it fired.
        cell.HearFrom(2, [new LoudSound((byte)LoudKind.Shot, 40_000, 0, 11, 9)], 12);
        cell.TakeShots([new FightShot(9, 2, 11, Two, 0, Burst, None)], 12);
        Run(cell, 12);
        Assert.Empty(Told(cell));
        Assert.Equal([One, Two], Heard(cell, 12).Select(h => h.PlayerId));
    }

    // It lay there already when the hit came, and there was nothing left to take.
    [Fact]
    public void AHitOnOneWhoLiesThereIsToldAsOneThatDidNothing()
    {
        var cell = New(default, new(2_000, 0, 0));
        cell.NeighboursNear = _ => new HashSet<int> { 2 };
        Run(cell, 1, 10);
        cell.SetShadows(2, [new Other(9, new(1_000, 0, 0))], 11);
        cell.TakeShots([new FightShot(9, 1, 10, Two, 1_300, Burst, Hit), new FightShot(8, 1, 10, Two, 310, Burst, Hit)], 11);
        Run(cell, 11);

        // Both in the turn it falls in, as with two who fire at it here.
        Assert.Equal([Hit, Hit], cell.ShotsToTell()[0].Message.Shots.Select(s => s.Heft));
        cell.TakeShots([new FightShot(9, 2, 11, Two, 310, Burst, Hit)], 12);
        Run(cell, 12);
        var shot = new ToldShot(9, Two, Burst, None, 1);
        Assert.Equal([(One, 12u, shot), (Two, 12u, shot)], Told(cell));
        Assert.Equal(None, cell.ShotsFor(2).Single(s => s is { Who: 9, Number: 2 }).Heft);
    }

    // What stops at something solid is told as what did nothing. Whoever has the shooter marked is sent him all the same, and does not see
    // him by it. The third stands on the shooter's side, and is not told whom he fired at beyond it.
    [Fact]
    public void AShotThatStopsIsToldAsOneThatDidNothing()
    {
        var half = Middle("K1");
        var cell = Place(new Cell { Fight = World(Ours), Car = true }, By(half, -1_000, 1_000), By(half, 1_000, 1_000), By(half, -1_500, -1_500));
        var turn = Locks(cell, 0);
        Assert.Equal(One, cell.Mark(Two, turn));
        cell.Update(One, new PlayerState(1, By(half, -1_000, 0)));
        cell.Update(Two, new PlayerState(1, By(half, 1_000, 0)));

        Shoots(cell, ++turn);
        var shot = new ToldShot(One, Two, Burst, None, 0, Hidden);
        Assert.Equal([(One, turn, shot), (Three, turn, shot with { Target = 0, By = 0 })], Told(cell));
        Assert.Equal([Two], Heard(cell, turn).Select(h => h.PlayerId));
    }

    // Where it stopped is known where it was fired, so there is no word from the other server to wait for.
    [Fact]
    public void AShotAcrossTheBorderThatStopsIsToldAtOnce()
    {
        var (half, shoe) = (Middle("K1"), Middle("M"));
        var world = new TwoServers(Ours, () => new Cell { Fight = World(Ours), Car = true }) { AllAreNear = true, Order = [East, West] };
        world[West].Join(One, By(shoe, -1_000, 0), "abc");
        world[East].Join(Two, By(shoe, 1_000, 0), "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(10);
        world[West].Update(One, new PlayerState(1, By(half, -1_000, 0)));
        world[East].Update(Two, new PlayerState(1, By(half, 1_000, 0)));
        world.Run(5);

        world[West].Press(One, Burst, 1, world.Turn + 1);
        world.Run(6);
        var fired = Assert.Single(world.Told).Shot;
        Assert.Equal(0, fired.HarmTenths);
        Assert.Equal([(fired.Turn, One, new ToldShot(One, Two, Burst, None, 0, Hidden), fired.Turn)], world.SeenBy);
        Assert.Equal([Two], world.HeardBy.Select(h => h.Player));
    }

    // Sixty who walk about the car, whose halves hide some of them from the others, half of them on each server. With one shot in three
    // turns each can be asked about by itself; with all that they can press it is counted, and some of the copies are lost.
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void EveryShotIsToldInExactlyOneWay(int seed, bool isCounted)
    {
        const int people = 60;
        const int turns = 600;
        var middle = Middle("M");
        var figures = Ours with { SuitTenths = 90_000, PressKeptTurns = 0 }; // no press waits, so no two shots come nearer than it is said below
        var random = new Random(seed);
        var world = new TwoServers(figures, () => new Cell { Fight = World(figures), Car = true }) { AllAreNear = true };
        var at = Enumerable.Range(1, people).ToDictionary(id => id, id => By(middle, random.Next(-3_000, 3_000), random.Next(-3_000, 3_000)));
        foreach (var (id, place) in at)
        {
            world[SideOf(id)].Join(id, place, "abc");
        }

        world.Run(Seen);
        var shooters = new Dictionary<uint, int>();
        world.IsLate = _ => random.Next(3) == 0;
        world.Arrives = _ => !isCounted || random.Next(6) > 0;
        world.Acts = server =>
        {
            foreach (var id in at.Keys.Where(id => SideOf(id) == server))
            {
                at[id] = By(at[id], random.Next(-30, 31), random.Next(-30, 31));
                world[server].Update(id, new PlayerState(2 * world.Turn, at[id]));
                if (random.Next(20) == 0)
                {
                    world[server].ClearMark(id);
                }

                world[server].Mark(id, world.Turn);
                if (isCounted ? random.Next(3) == 0 : id == shooters.GetValueOrDefault(world.Turn))
                {
                    world[server].Press(id, Burst, 1, world.Turn);
                }
            }
        };
        for (var turn = 0; turn < turns; turn++)
        {
            world.Order = random.Next(2) == 0 ? [West, East] : [East, West];
            if (turn % 3 == 0)
            {
                shooters[world.Turn + 1] = random.Next(1, people + 1);
            }

            world.Run(1);
        }

        world.Acts = null;
        world.Arrives = _ => true;
        world.Run(6);

        Assert.True(world.Told.Count > 120, $"only {world.Told.Count} shots");
        var across = world.Told.Count(t => SideOf(t.Shot.At) != t.Server);
        Assert.True(across > world.Told.Count / 3, $"only {across} of {world.Told.Count} over the border");
        var seen = world.SeenBy.Where(s => s.Shot.Shooter != 0 && s.Shot.Shooter != s.Player).ToList();
        var (bySight, byEar) = (0, 0);
        foreach (var player in at.Keys)
        {
            var others = world.Told.Select(t => t.Shot).Where(s => s.Who != player).ToList();
            var itSaw = seen.Where(s => s.Player == player).ToList();
            var itHeard = world.HeardBy.Where(h => h.Player == player).ToList();
            (bySight, byEar) = (bySight + itSaw.Count, byEar + itHeard.Count);
            Assert.Equal(itSaw.Count, itSaw.Select(s => (s.Shot.Shooter, s.FiredIn)).Distinct().Count());
            Assert.Empty(itSaw.Select(s => (s.Shot.Shooter, s.FiredIn)).Except(others.Select(s => (s.Who, s.Turn))));
            Assert.Equal((player, others.Count), (player, itSaw.Count + itHeard.Count));
            foreach (var shot in isCounted ? [] : others)
            {
                var ways = itSaw.Count(s => s.Turn - shot.Turn <= 2) + itHeard.Count(h => h.Turn - shot.Turn <= 2);
                Assert.True(ways == 1, $"seed {seed}: player {player} is told of {shot} in {ways} ways");
            }
        }

        Assert.True(bySight > 1_000 && byEar > 1_000, $"hardly tried: {bySight} by sight and {byEar} by ear");

        // And whom it was fired at is named to those who see him in that turn, and to nobody else.
        var firedAt = world.Told.ToDictionary(t => (t.Shot.Who, t.Shot.Turn), t => t.Shot.At);
        var (named, unnamed, covered) = (0, 0, 0);
        foreach (var (turn, player, shot, firedIn) in seen)
        {
            var target = firedAt[(shot.Shooter, firedIn)];
            var isKnown = player == target || world.InSightOf[(turn, player)].Contains(target);
            Assert.Equal((player, turn, isKnown ? target : 0), (player, turn, shot.Target));
            Assert.True(isKnown || (shot.Heft, shot.By) == (None, 0), $"seed {seed}: player {player} is told what {shot} did");
            Assert.True(shot.By != Hidden || shot.Heft == None, $"seed {seed}: {shot} got through what hides");
            covered += shot.By == 0 ? 0 : 1;
            (named, unnamed) = (named + (isKnown ? 1 : 0), unnamed + (isKnown ? 0 : 1));
        }

        Assert.True(named > 1_000 && unnamed > 100 && covered > 100, $"hardly tried: {named} with him and {unnamed} without, {covered} at one who had cover");
        Assert.All(world.SeenBy.Where(s => s.Shot.Shooter == 0), s => Assert.True(s.Shot.By == 0 && (s.Player == s.Shot.Target || world.InSightOf[(s.Turn, s.Player)].Contains(s.Shot.Target))));

        // What took of it is told alike to all who are told of it, wherever they are, once its harm is known to be taken.
        Assert.All(
            world.SeenBy.Where(s => s.Shot is { Shooter: not 0, Target: not 0, Heft: not None }).GroupBy(s => (s.Shot.Shooter, s.FiredIn)), told => Assert.Single(told.Select(s => s.Shot.By).Distinct()));

        // And that all of it was taken is told to all who are told of both, on both sides of the border. Few are fired so, by those who happen to stand there: each way is tried by itself too (WhatIsHiddenIsToldAlikeOnBothSides).
        var stopped = world.SeenBy.Where(s => s.Shot is { Shooter: not 0, Target: not 0 }).GroupBy(s => (s.Shot.Shooter, s.FiredIn)).Where(told => told.Any(s => s.Shot.By == Hidden)).ToList();
        Assert.All(stopped, told => Assert.All(told, s => Assert.Equal((s.Player, Hidden), (s.Player, s.Shot.By))));
        var otherSide = stopped.Sum(told => told.Count(s => SideOf(s.Player) != SideOf(s.Shot.Shooter)));
        Assert.True(otherSide > 20, $"hardly tried: {otherSide} on the other side");

        static int SideOf(int id) => id % 2 == 0 ? East : West;
    }

    [Fact]
    public void NoReceiverIsToldTheHarmOrTheSeed()
    {
        Assert.Equal(["Turn", "Shots"], Fields(typeof(ShotsTold)));
        Assert.Equal(["Shooter", "Target", "Ability", "Heft", "Ago", "By"], Fields(typeof(ToldShot)));

        static string[] Fields(Type type) => [.. type.GetConstructors().Single(c => c.GetParameters().Length > 1).GetParameters().Select(p => p.Name!)];
    }

    // Two on each side, all in sight of each other. What the target's server took is told on both sides, and on the shooter's not before.
    [Theory]
    [InlineData(West, East, false, 1, 0)]
    [InlineData(East, West, false, 1, 1)]
    [InlineData(West, East, true, 2, 1)]
    [InlineData(East, West, true, 2, 1)]
    public void OverTheBorderItIsToldOnceAndAtMostTwoTurnsLate(int first, int then, bool isLate, byte thereAgo, byte hereAgo)
    {
        var world = OverTheBorder();
        world.Order = [first, then];
        world.IsLate = _ => isLate;
        world[West].Press(One, Burst, 1, world.Turn + 1);
        world.Run(1);
        Assert.Equal(310, Assert.Single(world.Told).Shot.HarmTenths);
        var fired = world.Turn;
        if (world.Felt.Count == 0)
        {
            Assert.Empty(world.SeenBy);
            world.Run(1);
        }

        Assert.Single(world.Felt);
        Assert.DoesNotContain(world.SeenBy, s => s.Player is One or Three && s.Turn < fired + thereAgo);
        world.Run(10);
        var (here, there) = (new ToldShot(One, Two, Burst, Hit, thereAgo), new ToldShot(One, Two, Burst, Hit, hereAgo));
        Assert.Equal([(One, here), (Two, there), (Three, here), (Four, there)], world.SeenBy.OrderBy(s => s.Player).Select(s => (s.Player, s.Shot)));
        Assert.All(world.SeenBy, s => Assert.Equal(fired, s.FiredIn));
        Assert.Empty(world.HeardBy);
    }

    // He walks into town, or is handed over, in the turn it is fired in, or his server is not heard: nobody takes the harm, and nobody
    // is told of any. That it was fired they are.
    [Theory]
    [InlineData("handed over")]
    [InlineData("in town")]
    [InlineData("not heard")]
    public void HarmThatNobodyTookIsToldToNobody(string he)
    {
        var world = OverTheBorder(he == "in town");
        world.Order = [West, East];
        world[West].Press(One, Burst, 1, world.Turn + 1);
        if (he == "handed over")
        {
            // Neither knows yet of what the other did in this turn: he is fired at where he stood in the last.
            world.IsLate = _ => true;
            world.HandsOver(Two);
        }
        else if (he == "in town")
        {
            Assert.Equal(UpdateResult.Updated, world[East].Update(Two, new PlayerState(1, InTown)));
        }
        else
        {
            world.Order = [West];
        }

        world.Run(12);
        Assert.Equal((310, 0), (Assert.Single(world.Told).Shot.HarmTenths, world.Felt.Count));
        Assert.All(world.SeenBy, s => Assert.Equal((One, Two, None), (s.Shot.Shooter, s.Shot.Target, s.Shot.Heft)));
        Assert.Equal([One, Three], world.SeenBy.Select(s => s.Player).Where(p => p is One or Three));
        Assert.All(world.SeenBy.Where(s => s.Player is One or Three), s => Assert.Equal(2, s.Shot.Ago));
    }

    // One fires here, or at a neighbour, at somebody who stands on a third server and is seen here. Only that one knows whether it hit.
    [Theory]
    [InlineData(0, Hit, 1)] // its word comes in the same turn as the shot
    [InlineData(1, Hit, 2)]
    [InlineData(2, None, 2)] // too late: it is told, and not told again
    [InlineData(-1, None, 2)]
    public void WhatHitsOnAThirdServerIsToldWhenThatServerSaysSo(int wordAfter, byte heft, byte ago)
    {
        var cell = New(default, new(3_000, 0, 0));
        for (uint turn = 1; turn <= 20; turn++)
        {
            cell.SetShadows(2, [new Other(9, new(1_000, 0, 0))], turn);
            cell.SetShadows(3, [new Other(77, new(2_000, 0, 0))], turn);
            var past = new FightShot(9, 5, 10, 77, 0, Burst, None);
            if (turn is >= 11 and <= 15)
            {
                cell.HearFrom(2, [new LoudSound((byte)LoudKind.Shot, 1_000, 0, 10, 9)], turn);
                cell.TakeShots([past], turn);
            }

            if (wordAfter >= 0 && turn >= 11 + wordAfter && turn <= 15)
            {
                cell.TakeShots([past with { Heft = Hit }], turn);
            }

            Run(cell, turn);
            var shot = new ToldShot(9, 77, Burst, heft, ago);
            Assert.Equal(turn == 10u + ago ? [(One, turn, shot), (Two, turn, shot)] : [], Told(cell));
            Assert.Empty(cell.HeardToSend(turn));
        }
    }

    // Those who stand near the line hear and see what goes on beyond it: a shot goes to every neighbour near enough to the one who fires
    // or to the one who is hit, with the harm for the target's server alone, and what it came to only when it was taken.
    [Fact]
    public void EveryNeighbourNearEnoughIsSentTheShot()
    {
        var cell = New(default, new(2_000, 0, 0));
        cell.NeighboursNear = at => at.XCm == 0 ? (HashSet<int>)[2, 3] : [3, 4];
        var turn = Locks(cell, 0);
        Shoots(cell, ++turn);
        var taken = new FightShot(One, 1, turn, Two, 0, Burst, Hit);
        Assert.Equal([taken, taken, taken], cell.ShotsFor(2).Concat(cell.ShotsFor(3)).Concat(cell.ShotsFor(4)));
        Assert.Empty(cell.ShotsFor(5));

        // It is decided when it is fired: whoever comes near afterwards has heard it already.
        cell.NeighboursNear = _ => new HashSet<int> { 5 };
        turn = Run(cell, turn + 1, 4);
        Assert.Equal((1, 0), (cell.ShotsFor(4).Count, cell.ShotsFor(5).Count));
        turn = Run(cell, turn + 1, 1);
        Assert.Empty(cell.ShotsFor(4));

        // One across the border is hit: his server has the harm, and says to those near him that he has taken it.
        cell = New(default(State));
        cell.NeighboursNear = _ => new HashSet<int> { 2, 3 };
        for (turn = 1; turn <= Seen + FullOnStill; turn++)
        {
            cell.SetShadows(2, [new Other(Two, new(2_000, 0, 0))], turn);
            cell.Mark(One, turn - 1);
            Run(cell, turn);
        }

        cell.Press(One, Burst, 1, turn);
        Run(cell, turn);
        var shot = new FightShot(One, 1, turn, Two, 310, Burst, Hit);
        Assert.Equal([shot], cell.ShotsFor(2));
        Assert.Equal([shot with { HarmTenths = 0, Heft = None }], cell.ShotsFor(3));

        var his = New(default(State), new State(2_000, 0, 0));
        his.NeighboursNear = _ => new HashSet<int> { 1, 3 };
        Run(his, 1, (int)turn);
        his.TakeShots([shot], turn + 1);
        Run(his, turn + 1);
        Assert.Equal([shot with { HarmTenths = 0 }, shot with { HarmTenths = 0 }], his.ShotsFor(1).Concat(his.ShotsFor(3)));
    }

    // Two at each other over the line, who walk over it to and fro, while copies come late or not at all: whatever harm anybody is told
    // of was taken, by the one it is told of and in that turn.
    [Fact]
    public void NobodyIsEverToldOfHarmThatDidNotHappen()
    {
        const int turnsAWay = 30;
        var (hefts, nothing, lost) = (0, 0, 0);
        for (var seed = 0; seed < 10; seed++)
        {
            var random = new Random(seed);
            var figures = Ours with { SuitTenths = 90_000 };
            var world = new TwoServers(figures) { Walks = true };
            int[] all = [One, Two, Three, Four];
            all.ToList().ForEach(id => world[id % 2 == 1 ? West : East].Join(id, Now(id), "abc"));
            world.IsLate = _ => random.Next(3) == 0;
            world.Arrives = _ => random.Next(8) > 0;
            world.Acts = server =>
            {
                foreach (var id in all)
                {
                    if (world[server].Update(id, new PlayerState(2 * world.Turn, Now(id))) == UpdateResult.Ignored)
                    {
                        continue;
                    }

                    world[server].Mark(id, world.Turn);
                    world[server].Press(id, Burst, 1, world.Turn);
                }
            };
            for (var turn = 0; turn < 600; turn++)
            {
                world.Order = random.Next(2) == 0 ? [West, East] : [East, West];
                world.HeldFor = random.Next(4) == 0 ? (uint)random.Next(4) : 0;
                world.Run(1);
            }

            var taken = all.SelectMany(world.TakenBy).ToHashSet();
            var harmed = world.SeenBy.Where(s => s.Shot.Heft != None).ToList();
            Assert.All(harmed, s => Assert.Contains(taken, t => t.At == s.Shot.Target && t.Turn == s.FiredIn && t.Heft == s.Shot.Heft && s.Shot.Shooter is var who && (who == 0 || who == t.Who)));
            hefts += harmed.Count;
            nothing += world.SeenBy.Count - harmed.Count;
            lost += world.Told.Select(t => t.Shot).Count(s => s.HarmTenths > 0 && !taken.Contains(s));

            State Now(int id)
            {
                var step = (int)((world.Turn + (uint)(id * 11)) % (2 * turnsAWay));
                var x = (step < turnsAWay ? step : (2 * turnsAWay) - step) * 40;
                return new(id % 2 == 1 ? -600 + x : 600 - x, id * 300, 0);
            }
        }

        Assert.True(hefts > 1_000 && nothing > 10 && lost > 3, $"hardly tried: {hefts} told of harm and {nothing} of none, and {lost} shots lost");
    }

    // Whoever falls is shown to those who saw it, by another rule than one who stands: it counts as seen to shoot all the same.
    [Fact]
    public void WhoShootsAndFallsInTheSameTurnIsStillSeenToShoot()
    {
        var figures = Ours with { Abilities = Abilities(1_300) };
        var cell = Place(new Cell { Fight = World(figures), Outpost = true, Distress = true }, default, new(2_000, 0, 0), new(0, 2_500, 0));
        var turn = Run(cell, 1, Seen);
        Assert.Equal((Two, One), (cell.Mark(One, turn), cell.Mark(Two, turn)));
        turn = Run(cell, turn + 1, FullOnStill) + 1;
        cell.Press(One, Burst, 1, turn);
        cell.Press(Two, Burst, 1, turn);
        Run(cell, turn);
        Assert.Equal((0, 0), (cell.FighterOf(One)!.BodyTenths, cell.FighterOf(Two)!.BodyTenths));
        ToldShot[] both = [new(One, Two, Burst, Hit, 0), new(Two, One, Burst, Hit, 0)];
        Assert.Equal([(One, turn, both[0]), (One, turn, both[1]), (Two, turn, both[0]), (Two, turn, both[1]), (Three, turn, both[0]), (Three, turn, both[1])], Told(cell));
        Assert.Empty(cell.HeardToSend(turn));
    }

    [Fact]
    public void AShotToldIsAtMostTwelveBytes()
    {
        var shot = new ToldShot(65_535, 65_534, Burst, (byte)FightHeft.Bite, 2);
        Assert.InRange(Bytes(1) - Bytes(0), 5, 12);
        Assert.InRange(Bytes(21), 21, 260);

        int Bytes(int count) => Codec.Encode(new ShotsTold(uint.MaxValue, [.. Enumerable.Repeat(shot, count)])).Length;
    }

    [Fact]
    public void InOtherWorldsAShotIsHeardAsToday()
    {
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "evening.json"));
        var cell = Place(new Cell { Outpost = preset.Outpost, Distress = preset.Distress, Silo = preset.Silo, Disturbs = preset.Silo }, default, new(2_000, 0, 0), new(0, 2_000, 0));
        cell.NeighboursNear = _ => new HashSet<int> { 2 };
        var turn = Run(cell, 1, Seen);
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Assert.NotNull(cell.Fire(One));
        Run(cell, ++turn);

        Assert.Equal([Two, Three], Heard(cell, turn).Select(h => h.PlayerId));
        Assert.Empty(cell.ShotsToTell());
        Assert.Empty(cell.ShotsFor(2));
    }

    private static Dictionary<FightAbility, FightAbilityFigures> Abilities(int burstTenths) => new()
    {
        [FightAbility.ControlledBurst] = new(FightKind.Action, 0, burstTenths, 100, 0, false),
        [FightAbility.CoveringFire] = new(FightKind.Heavy, 6, 1000, 2_500, 55, false),
        [FightAbility.CoolingPulse] = new(FightKind.Reply, 0, 0, -100, 500, true),
    };

    private static Rules.Fights.FightWorld World(FightFigures figures) => new(figures, TwoServers.Seed, "{}");

    private static Cell New(params State[] places) => Place(new Cell { Fight = World(Ours) }, places);

    // The players 1, 2, 3 and so on, each at its place.
    private static Cell Place(Cell cell, params State[] places)
    {
        for (var i = 0; i < places.Length; i++)
        {
            cell.Join(i + 1, places[i], "abc");
        }

        return cell;
    }

    // Player 1 has a full lock on player 2. The turn it is.
    private static uint Locks(Cell cell, uint from)
    {
        var turn = Run(cell, from + 1, Seen);
        Assert.Equal(Two, cell.Mark(One, turn));
        return Run(cell, turn + 1, FullOnStill);
    }

    // The turn, or as many from it, as the cell server runs them; the last of them.
    private static uint Run(Cell cell, uint turn, int turns = 1)
    {
        for (var i = 0; i < turns; i++)
        {
            cell.RunFight(turn + (uint)i);
            cell.Tick(turn + (uint)i);
        }

        return turn + (uint)turns - 1;
    }

    private static void Shoots(Cell cell, uint turn)
    {
        cell.HeardToSend(turn - 1);
        cell.Press(One, Burst, 1, turn);
        Assert.Contains(cell.RunFight(turn), e => e.Kind == FightEventKind.Went);
        cell.Tick(turn);
    }

    private static IEnumerable<(int PlayerId, uint Turn, ToldShot Shot)> Told(Cell cell) =>
        cell.ShotsToTell().SelectMany(t => t.Message.Shots.Select(s => (t.PlayerId, t.Message.Turn, s)));

    private static IEnumerable<(int PlayerId, HeardSound Sound)> Heard(Cell cell, uint turn) =>
        cell.HeardToSend(turn).SelectMany(h => h.Message.Sounds.Select(s => (h.PlayerId, s)));

    // Player 1 has a full lock on player 2, across the border; player 3 stands beside the one and player 4 beside the other.
    private static TwoServers OverTheBorder(bool byTheTown = false)
    {
        var two = byTheTown ? Outside : new State(1_000, 0, 0);
        var world = new TwoServers(Ours, () => new Cell { Fight = World(Ours), Outpost = byTheTown }) { AllAreNear = true };
        var (shooters, targets) = byTheTown ? (By(two, 2_000, 0), two) : (By(two, -2_000, 0), two);
        world[West].Join(One, shooters, "abc");
        world[West].Join(Three, By(shooters, 0, 2_500), "abc");
        world[East].Join(Two, targets, "abc");
        world[East].Join(Four, By(targets, 0, 2_500), "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(FullOnStill);
        return world;
    }

    private static State By(State at, int east, int north) => at with { XCm = at.XCm + east, ZCm = at.ZCm + north };

    private static State Middle(string thing)
    {
        var on = TheCar.Place.Things.Single(t => t.Name == thing).Solid.On;
        return new((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2, 0);
    }
}
