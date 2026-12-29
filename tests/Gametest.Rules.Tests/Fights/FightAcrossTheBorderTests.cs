using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// Two cell servers and a fight between them: each hit counts once or, when its target moved on in the same moment, not at all, and
// whoever changes server is not fired at meanwhile. The figures are the tests' own: a suit of 100, a body of 30, a pause of 0.7 s, 31 a
// burst with no chance in it, and a press is kept for 4 turns.
public class FightAcrossTheBorderTests
{
    private const ulong Seed = 0x9E37_79B9_7F4A_7C15;
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const int One = 1;
    private const int Two = 2;
    private const int West = 1;
    private const int East = 2;
    private const uint Start = 1_000;
    private const int Kept = 4;

    // What a lock grows in a turn on one who stands still and has not fired, and on one who shows; and after how many turns it is full.
    private const int Slow = 250;
    private const int Quick = 900;
    private const int FullOnStill = 40;

    // After so many turns it has been decided whom each perceives.
    private const int Seen = 12;

    private static readonly FightFigures Ours = new()
    {
        PauseTurns = 7,
        BetweenRepliesTurns = 9,
        PressKeptTurns = Kept,
        SuitTenths = 1000,
        BodyTenths = 300,
        HarmVariesPerMille = 0,
        HeatCools = 2,
        HeatCostsFrom = 9_000,
        HeatCostsPerMille = 100,
        HeatOverFrom = 9_500,
        OverHarmPerMille = 1_100,
        LockGrows = Quick,
        LockGrowsSlow = Slow,
        ShowsTurns = 40,
        LockLostPerTenth = 4,
        StoppedHeatPerMille = 300,
        StoppedRecoveryPerMille = 600,
        Abilities = Abilities(310),
    };

    private static readonly State AtOne = new(-1_000, 0, 0);
    private static readonly State AtTwo = new(1_000, 0, 0);

    [Theory]
    [InlineData(West, East)]
    [InlineData(East, West)]
    public void AHitOverTheBorderCountsOnce(int first, int then)
    {
        var world = Locked();
        world.Order = [first, then];
        var shot = Shoots(world, One);
        Assert.Equal((One, Two, 310, Burst, (byte)FightHeft.Hit, world.Turn), (shot.Who, shot.At, shot.HarmTenths, shot.Ability, shot.Heft, shot.Turn));
        world.Run(39);

        // It goes along for five turns, and to that server alone.
        Assert.Equal([0u, 1, 2, 3, 4], world.Sent.Select(s => s.Turn - shot.Turn));
        Assert.All(world.Sent, s => Assert.Equal((West, shot), (s.From, s.Shot)));
        Assert.Equal((East, shot), Assert.Single(world.Felt));
        Assert.Equal((690, 300), Left(world[East], Two));
        Assert.Equal((1000, 300), Left(world[West], One));

        // One that was long on its way.
        foreach (var late in (uint[])[40, 49, 50, 51, 90])
        {
            world.Run((int)(shot.Turn + late - world.Turn - 1));
            world[East].TakeShots([shot], world.Turn + 1);
            world.Run(1);
        }

        Assert.Single(world.Felt);
        Assert.Equal((690, 300), Left(world[East], Two));
    }

    [Fact]
    public void AHitOverTheBorderIsFeltLikeAnyOther()
    {
        var world = Locked();
        Assert.Equal(One, world[East].Mark(Two, world.Turn));
        world.Run(3);
        Assert.Equal(3 * Slow, world[East].FighterOf(Two)!.Lock);
        Shoots(world, One);

        // It costs him of his own lock on the one who fired, who shows by it.
        Assert.Equal(new You(69, 0, 31), YouOf(world, Two));
        Assert.Equal((3 * Slow) + Quick - (4 * 310), world[East].FighterOf(Two)!.Lock);
        world.Run(1);
        Assert.Equal(new You(69, 0, 0), YouOf(world, Two));
    }

    // The server of the one who fires fell, and gives its numbers anew from a save up to five seconds old.
    [Fact]
    public void TheSameNumberInALaterTurnIsAnotherShot()
    {
        var world = Locked();
        var shot = new FightShot(One, 7, world.Turn, Two, 100, Burst, (byte)FightHeft.Graze);
        FightShot[] others = [shot with { Turn = shot.Turn + 1 }, shot with { Number = 8 }, shot with { Who = 9 }];
        world[East].TakeShots([shot, .. others, shot, .. others], world.Turn + 1);
        world[East].TakeShots(others, world.Turn + 1);
        world.Run(1);

        Assert.Equal([shot, .. others], world.Felt.Select(f => f.Shot));
        Assert.Equal((600, 300), Left(world[East], Two));
    }

    // The two servers' turns are the same clock's, so one that lies ahead comes of a fault. A little ahead it is a shot like any other,
    // and once. From where it would not be forgotten again in as many turns as an old one, it is none.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(49, 1)]
    [InlineData(50, 0)]
    [InlineData(4_000_000_000, 0)]
    [InlineData(-49, 1)]
    [InlineData(-50, 0)]
    public void AShotFromAnotherTimeIsNone(long ahead, int hits)
    {
        var world = Locked();
        var shot = new FightShot(9, 7, (uint)(world.Turn + 1 + ahead), Two, 100, Burst, (byte)FightHeft.Graze);
        for (var time = 0; time < 3; time++)
        {
            world[East].TakeShots([shot], world.Turn + 1);
        }

        world.Run(3);
        Assert.Equal(hits, world.Felt.Count);
        Assert.Equal((1000 - (hits * 100), 300), Left(world[East], Two));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 0)]
    public void AHitWhoseCopiesAreLostTwiceStillComes(int lost, int hits)
    {
        var world = Locked();
        var until = world.Turn + lost;
        world.Arrives = _ => world.Turn > until;
        Shoots(world, One);
        world.Run(12);

        Assert.Equal(hits, world.Felt.Count);
        Assert.Equal((1000 - (hits * 310), 300), Left(world[East], Two));
    }

    [Fact]
    public void AHitOnOneHandedOverInThatTurnIsNeverDoubled()
    {
        var came = new SortedDictionary<string, int>();
        for (var seed = 0; seed < 200; seed++)
        {
            var random = new Random(seed);
            var (from, to) = random.Next(2) == 0 ? (East, West) : (West, East);
            var world = new TwoServers(Ours);
            world[West].Join(One, AtOne, "abc");
            world[from].Join(Two, AtTwo, "abc");
            world.Run(Seen);
            Assert.Equal(Two, world[West].Mark(One, world.Turn));
            world.Run(FullOnStill);

            var fires = world.Turn + 5;
            var goes = fires + (uint)random.Next(5) - 2;
            var shooterGoes = random.Next(3) == 0 ? fires + (uint)random.Next(5) - 2 : 0;
            world.HeldFor = (uint)random.Next(4);
            world.Goes = id => (id == Two && world.Turn == goes) || (id == One && world.Turn == shooterGoes);
            world.Arrives = _ => seed % 2 == 0 || random.Next(5) > 0;
            world.IsLate = _ => random.Next(3) == 0;
            world.Acts = server =>
            {
                if (world.Turn == fires)
                {
                    world[server].Press(One, Burst, 1, world.Turn);
                }
            };
            for (var turn = 0; turn < 70; turn++)
            {
                world.Order = random.Next(2) == 0 ? [West, East] : [East, West];
                world.Run(1);
            }

            Assert.Equal((to, 300), (world.ServerOf(Two), world[to].FighterOf(Two)!.BodyTenths));
            var told = world.Told.Count(t => t.Shot.HarmTenths > 0);
            var harm = 1000 - world[to].FighterOf(Two)!.SuitTenths;
            Assert.True(told <= 1 && harm == world.TakenBy(Two).Count() * 310 && harm <= told * 310, $"seed {seed}: {told} shots told, and {harm} taken");
            var what = told == 0 ? "never went" : harm > 0 ? "once" : "lost";
            came[what] = came.GetValueOrDefault(what) + 1;

            // As long as every copy arrives it can only be lost when he moved on in that very turn.
            Assert.True(what != "lost" || seed % 2 == 1 || goes == world.Told.Single().Shot.Turn, $"seed {seed}: lost, and he went in {goes}");
        }

        Assert.True(came.GetValueOrDefault("once") > 50 && came.GetValueOrDefault("lost") > 3, $"hardly tried: {string.Join(", ", came.Select(c => $"{c.Key} {c.Value}"))}");
    }

    // He is handed over, and his hand-over is held some turns.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void AShotAtOneOnHisWayWaitsAndCostsNothing(uint heldFor)
    {
        var world = LockedInTheWest();
        world.HeldFor = heldFor;
        world.HandsOver(Two);
        world.Run(1);
        world[West].Press(One, Burst, 5, world.Turn + 1);
        for (var turn = 0; turn < heldFor; turn++)
        {
            world.Run(1);
            NothingWent(world);
        }

        // In this turn his shadow comes, and it goes.
        world.Run(1);
        Assert.Equal((One, 5, 0), (world[West].AnswersToTell().Single().PlayerId, world[West].AnswersToTell().Single().Answer.Number, world[West].AnswersToTell().Single().Answer.Why));
        Assert.Equal((West, world.Turn), (Assert.Single(world.Told).Server, world.Told[0].Shot.Turn));
        world.Run(12);
        Assert.Equal((690, 300), Left(world[East], Two));
        Assert.Single(world.Felt);
    }

    [Fact]
    public void AShotAtOneWhoNeverArrivesIsRefusedAsThePause()
    {
        var world = LockedInTheWest();
        world.HeldFor = 1_000;
        world.HandsOver(Two);
        world.Run(1);
        world[West].Press(One, Burst, 5, world.Turn + 1);
        for (var turn = 0; turn <= Kept; turn++)
        {
            world.Run(1);
            NothingWent(world);
        }

        world.Run(1);
        Assert.Equal([(One, new PressAnswer(5, (byte)FightRefusal.Pause, 0))], world[West].AnswersToTell());
        world.Run(5);
        NothingWent(world);

        // He is still between them, and still marked.
        Assert.Equal((Two, FightLock.Full), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
    }

    // His hand-over is lost: he is gone before the press has waited its time out, and there is nobody to fire at any more.
    [Fact]
    public void AShotAtOneWhoIsGoneMeanwhileSaysThatNobodyIsMarked()
    {
        var world = LockedInTheWest();
        world.HandsOver(Two);
        world.LosesHandOvers = true;
        world.Run(3);
        world[West].Press(One, Burst, 5, world.Turn + 1);
        world.Run(4);
        NothingWent(world);
        world.Run(1);
        Assert.Equal([(One, new PressAnswer(5, (byte)FightRefusal.NobodyMarked, 0))], world[West].AnswersToTell());
        NothingWent(world);
    }

    // The next server shows him where he was handed over, and he has walked on since: he is known to be there, and can be hit.
    [Fact]
    public void AShotGoesWhenHisShadowComesThoughHeHasWalkedOn()
    {
        var world = LockedInTheWest();
        world.HandsOver(Two);
        world.Run(1);
        Assert.Equal(UpdateResult.Updated, world[West].UpdateBridge(Two, new PlayerState(9, AtTwo with { XCm = AtTwo.XCm + 40 })));
        world[West].Press(One, Burst, 1, world.Turn + 1);
        world.Run(1);
        Assert.Equal((West, 310), (Assert.Single(world.Told).Server, world.Told[0].Shot.HarmTenths));
        world.Run(3);
        Assert.Equal((690, 300), Left(world[East], Two));

        // He stands where he has gone, not where he was handed over.
        world = LockedInTheWest();
        world.HandsOver(Two);
        world.Run(1);
        Assert.Equal(UpdateResult.Updated, world[West].UpdateBridge(Two, new PlayerState(9, AtTwo with { XCm = AtOne.XCm + 10_001 })));
        world.Run(1);
        Assert.Null(world[West].FighterOf(One)!.Marked);
    }

    // On his way from one neighbour to another he may be shown by both for a turn. The hit goes to one of them, so that both cannot take it.
    [Fact]
    public void AHitOnOneWhomTwoNeighboursShowGoesToOneOfThem()
    {
        var cell = new Cell { Fight = new(Ours, Seed, "{}") };
        cell.Tick(Start);
        cell.Join(One, AtOne, "abc");
        cell.SetShadows(2, [new Other(Two, new(-900, 0, 0))], Start);
        cell.SetShadows(3, [new Other(Two, new(-900, 0, 0))], Start);
        Assert.Equal(Two, cell.Mark(One, Start));
        for (var turn = Start + 1; turn < Start + 5; turn++)
        {
            cell.RunFight(turn);
            cell.Tick(turn);
        }

        cell.Press(One, Burst, 1, Start + 5);
        cell.RunFight(Start + 5);
        Assert.Equal((1, 0), (cell.ShotsFor(2).Count, cell.ShotsFor(3).Count));
    }

    [Theory]
    [InlineData("stands", Slow)]
    [InlineData("fired", Quick)]
    [InlineData("walks", Quick)]
    public void OneAcrossTheBorderWhoFiredShowsAsOneWhoFired(string he, int grows)
    {
        var world = Beside();
        if (he == "walks")
        {
            world.Acts = server =>
            {
                if (server == East)
                {
                    world[East].Update(Two, new PlayerState(2 * world.Turn, AtTwo with { ZCm = ((int)(world.Turn - Start)) * 40 }));
                }
            };
        }

        Assert.Equal(One, world[East].Mark(Two, world.Turn));
        world.Run(15);
        if (he == "fired")
        {
            Shoots(world, Two);
        }

        world.Run(3);
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(3);
        Assert.Equal(3 * grows, world[West].FighterOf(One)!.Lock);

        // His server falls silent for good, and he is seen as he was for some turns yet.
        world.Order = [West];
        world.Run(1);
        world[West].DropShadowsOf(East);
        world.Run(5);
        Assert.Equal((Two, 9 * grows), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
    }

    [Theory]
    [InlineData(West, East)]
    [InlineData(East, West)]
    public void BothFallInTheSameTurnOverTheBorder(int first, int then)
    {
        var world = Beside(Ours with { Abilities = Abilities(1_300) });
        Assert.Equal((Two, One), (world[West].Mark(One, world.Turn), world[East].Mark(Two, world.Turn)));
        world.Run(FullOnStill);
        world.Order = [first, then];
        world[West].Press(One, Burst, 1, world.Turn + 1);
        world[East].Press(Two, Burst, 1, world.Turn + 1);
        world.Run(2);

        Assert.Equal(((0, 0), (0, 0)), (Left(world[West], One), Left(world[East], Two)));
        Assert.Equal([One, Two], world.Fell.Order());
        Assert.Equal(2, world.Felt.Count);

        // And nobody has one who lies there marked.
        world.Run(1);
        Assert.Equal((null, null), (world[West].FighterOf(One)!.Marked, world[East].FighterOf(Two)!.Marked));
    }

    [Fact]
    public void WhoIsSeenToLieAcrossTheBorderIsLetGoAtOnce()
    {
        var world = Locked();
        world[East].TakeShots([new FightShot(9, 1, world.Turn, Two, 1_300, Burst, (byte)FightHeft.Bite)], world.Turn + 1);
        world.Order = [East, West];
        world.Run(1);
        Assert.Equal((0, 0), Left(world[East], Two));
        Assert.Equal((null, 0), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
        Assert.Equal((0, 0), LockOf(world[West], One));
    }

    [Fact]
    public void AMarkOutlivesALostNeighbourByFiveTurns()
    {
        var world = Locked();
        world.Order = [West];
        world.Run(1);
        world[West].DropShadowsOf(East);
        for (var turn = 0; turn < Cell.BridgeLifetimeTurns; turn++)
        {
            world.Run(1);
            Assert.Equal((Two, FightLock.Full), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
            Assert.Equal((Two, 100), world.ShownMarked(One));
        }

        // Now he is gone from what is seen, and in the next turn from what is known.
        world.Run(1);
        Assert.Equal((0, 0), world.ShownMarked(One));
        world.Run(1);
        Assert.Equal((null, 0), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
        Assert.Equal((0, 0), LockOf(world[West], One));

        // For good, also when his server is heard again.
        world.Order = [East, West];
        world.Run(3);
        Assert.Null(world[West].FighterOf(One)!.Marked);
    }

    // A click names one who stands on the other server, past one who is nearer. A step over the line loses neither the mark nor the lock.
    [Fact]
    public void ANamedOneAcrossTheBorderIsMarkedAndKeptOverTheLine()
    {
        const int nearer = 3;
        var world = Beside();
        world[West].Join(nearer, new(-900, 0, 0), "abc");
        world.Run(Seen);
        Assert.Equal(nearer, world[West].Mark(One, world.Turn));
        world.Run(5);

        Assert.Equal(Two, world[West].Mark(One, world.Turn + 1, Two));
        Assert.Equal((Two, 0), LockOf(world[West], One));
        world.Run(6);
        Assert.Equal((Two, 5 * Slow), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));

        world.HandsOver(Two);
        world.Run(FullOnStill);
        Assert.Equal((West, Two, FightLock.Full), (world.ServerOf(Two), world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
    }

    // Two fight where one server ends and the next begins, and one of them goes over. Both keep whom they had marked, and each lock is
    // what it would be if they had stayed on one server. The one row that is not here is told below: he comes towards the other, and late.
    [Theory]
    [InlineData(West, 0, West, East)]
    [InlineData(West, 0, East, West)]
    [InlineData(West, 3, West, East)]
    [InlineData(East, 0, West, East)]
    [InlineData(East, 0, East, West)]
    public void WhenOneOfTwoCrossesBothKeepMarkAndLock(int from, uint heldFor, int first, int then)
    {
        var world = new TwoServers(Ours) { Order = [first, then], HeldFor = heldFor };
        var alone = new TwoServers(Ours) { Order = [West] };
        foreach (var (each, place) in new[] { (world, from), (alone, West) })
        {
            each[West].Join(One, AtOne, "abc");
            each[place].Join(Two, AtTwo, "abc");
            each.Run(Seen);
            Assert.Equal((Two, One), (each[West].Mark(One, each.Turn), each[place].Mark(Two, each.Turn)));
            each.Run(10);
        }

        world.HandsOver(Two);
        for (var turn = 0; turn < 25; turn++)
        {
            alone.Run(1);
            world.Run(1);
            Assert.Equal((Two, alone[West].FighterOf(One)!.Lock), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
            if (world.ServerOf(Two) is var there and not 0)
            {
                // Whoever comes to a server that has run its turn is reckoned to it in the next one.
                var he = world[there].FighterOf(Two)!;
                Assert.Equal((One, alone[West].FighterOf(Two)!.Lock - ((int)(world.Turn - he.Reckoned) * Slow)), (he.Marked, he.Lock));
            }
        }

        // And they go on where they were.
        Assert.Equal(3 - from, world.ServerOf(Two));
        world.Run(FullOnStill);
        world[West].Press(One, Burst, 1, world.Turn + 1);
        world[3 - from].Press(Two, Burst, 1, world.Turn + 1);
        world.Run(2);
        Assert.Equal(((690, 300), (690, 300)), (Left(world[West], One), Left(world[3 - from], Two)));
    }

    // He comes towards the one who has marked him, and the world module answers a turn late. In the turns between, his old server shows
    // him no more and the new one does not have him yet: nobody says where he is, and the mark on him goes with its lock. He himself
    // keeps his. He can be marked again as soon as he is there, and that lock begins at nothing.
    [Theory]
    [InlineData(1, West, East)]
    [InlineData(1, East, West)]
    [InlineData(3, West, East)]
    [InlineData(3, East, West)]
    public void WhoComesTowardsYouLateIsMarkedNoMore(uint heldFor, int first, int then)
    {
        var world = new TwoServers(Ours) { Order = [first, then], HeldFor = heldFor };
        world[West].Join(One, AtOne, "abc");
        world[East].Join(Two, AtTwo, "abc");
        world.Run(Seen);
        Assert.Equal((Two, One), (world[West].Mark(One, world.Turn), world[East].Mark(Two, world.Turn)));
        world.Run(10);
        world.HandsOver(Two);
        world.Run((int)heldFor + 2);

        Assert.Equal(West, world.ServerOf(Two));
        Assert.Equal((null, 0), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
        Assert.Equal((0, 0), LockOf(world[West], One));
        Assert.Equal((One, true), (world[West].FighterOf(Two)!.Marked, world[West].FighterOf(Two)!.Lock > 10 * Slow));

        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(1);
        Assert.Equal((Two, Slow), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
    }

    // Take on a stand-in does nothing and says nothing. So a hit is given only to one who stands here, and never to one who is
    // marked here and stands elsewhere.
    [Fact]
    public void AHitForOneWhoIsNotHereIsNotTaken()
    {
        var world = Locked();
        var shot = new FightShot(9, 1, world.Turn, Two, 100, Burst, (byte)FightHeft.Graze);
        world[West].TakeShots([shot, shot with { At = 77, Number = 3 }], world.Turn + 1);
        world.Run(1);
        Assert.Empty(world.Felt);
        Assert.Equal([shot, shot with { At = 77, Number = 3 }], world[West].ShotsNotTaken());

        // It is decided when it comes: he is not hit half a second later, when he has come here and the copies still say it.
        world.HandsOver(Two);
        world.Run(2);
        Assert.Equal(West, world.ServerOf(Two));
        world[West].TakeShots([shot], world.Turn + 1);
        world.Run(1);
        Assert.Equal((1000, 300), Left(world[West], Two));

        // One that comes in the same inbox as he does finds him.
        world.HandsOver(Two);
        world.HeldFor = 1;
        world.Run(1);
        world[East].TakeShots([shot with { Number = 2 }], world.Turn + 1);
        Assert.Equal(0, world.ServerOf(Two));
        world.Run(1);
        Assert.Equal((900, 300), Left(world[East], Two));
    }

    // Those who stand elsewhere are in the rules for the turn that is run, and nowhere else.
    [Fact]
    public void OneMarkedAcrossTheBorderIsNoFighterHere()
    {
        var world = Locked();
        Assert.Null(world[West].FighterOf(Two));
        world[West].Press(Two, Burst, 1, world.Turn + 1);
        world.Run(1);
        Assert.Empty(world[West].AnswersToTell());
        Assert.Empty(world.Told);
        Assert.Equal([One], world[West].Members.Select(m => m.PlayerId));
        Assert.False(world[West].ClearMark(Two));
        world.HandsOver(Two);
        world.Run(3);
        Assert.Equal((West, (1000, 300)), (world.ServerOf(Two), Left(world[West], Two)));
    }

    [Fact]
    public void AMarkAcrossTheBorderIsLostBeyondAHundredMetres()
    {
        var world = Locked();
        Assert.Equal(UpdateResult.Updated, world[East].Update(Two, new PlayerState(1, AtTwo with { XCm = AtOne.XCm + 10_000 })));
        world.Run(2);
        Assert.Equal(Two, world[West].FighterOf(One)!.Marked);
        Assert.Equal(UpdateResult.Updated, world[East].Update(Two, new PlayerState(2, AtTwo with { XCm = AtOne.XCm + 10_001 })));
        world.Run(2);
        Assert.Null(world[West].FighterOf(One)!.Marked);
    }

    // The car stands on the border, and each of its halves hides a person.
    [Fact]
    public void AShotThatStopsBehindSomethingIsNotSent()
    {
        var (half, shoe) = (Middle("K1"), Middle("M"));
        var world = new TwoServers(Ours, () => new Cell { Fight = new(Ours, Seed, "{}"), Car = true });
        world[West].Join(One, shoe with { XCm = shoe.XCm - 1_000 }, "abc");
        world[East].Join(Two, shoe with { XCm = shoe.XCm + 1_000 }, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(10);
        Assert.Equal(10 * Slow, world[West].FighterOf(One)!.Lock);
        Assert.Equal(UpdateResult.Updated, world[West].Update(One, new PlayerState(1, half with { XCm = half.XCm - 1_000 })));
        Assert.Equal(UpdateResult.Updated, world[East].Update(Two, new PlayerState(1, half with { XCm = half.XCm + 1_000 })));
        world.Order = [East, West];
        world.Run(5);
        Assert.Equal((Two, 10 * Slow), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));

        world[West].Press(One, Burst, 1, world.Turn + 1);
        world.Run(6);
        Assert.Equal((0, 0), (Assert.Single(world.Told).Shot.HarmTenths, world.Sent.Count));
        Assert.Equal((1000, 300), Left(world[East], Two));
    }

    [Fact]
    public void WhoHasWalkedIntoTownAcrossTheBorderIsNotHit()
    {
        var outside = new State(Outpost.XCm + Outpost.RadiusCm + 50, Outpost.ZCm, 0);
        var world = new TwoServers(Ours, () => new Cell { Fight = new(Ours, Seed, "{}"), Outpost = true });
        world[West].Join(One, outside with { XCm = outside.XCm + 2_000 }, "abc");
        world[East].Join(Two, outside, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(FullOnStill);
        Shoots(world, One, turns: 0);
        Assert.Equal(UpdateResult.Updated, world[East].Update(Two, new PlayerState(1, outside with { XCm = outside.XCm - 100 })));
        world.Order = [West, East];
        world.Run(1);
        Assert.Equal((310, 0), (Assert.Single(world.Told).Shot.HarmTenths, world.Felt.Count));
        Assert.Equal([world.Told[0].Shot], world[East].ShotsNotTaken());

        // He is in town, and a press at him is told of it. The shot comes four times more and is lost once.
        world[West].Press(One, Burst, 2, world.Turn + 1);
        world.Run(1);
        Assert.Empty(world[East].ShotsNotTaken());
        Assert.Equal([One], world[West].StoppedByTown());
        Assert.Null(world[West].FighterOf(One)!.Marked);

        // Nor is he hit when he steps out while the copies still say it.
        Assert.Equal(UpdateResult.Updated, world[East].Update(Two, new PlayerState(2, outside)));
        world.Run(6);
        Assert.Equal((5, 0), (world.Sent.Count, world.Felt.Count));
        Assert.Equal((1000, 300), Left(world[East], Two));
    }

    // As on one server: the one whose shot it was that did it, if he was aware of them.
    [Theory]
    [InlineData(500, 7)]
    [InlineData(9_500, 0)]
    public void WhoFellToOneAcrossTheBorderIsToldWhose(int apart, byte by)
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        var world = new TwoServers(Ours, () => new Cell { Fight = new(Ours, Seed, "{}"), Trial = new(new TrialRules(60, 100), _ => at) });
        world[West].Join(One, at with { ZCm = at.ZCm + apart }, "abc", 7);
        world[East].Join(Two, at, "abc", 2);
        world.Run(3);
        foreach (var (who, number, harm) in new[] { (9, 1u, 1_000), (One, 1u, 310), (9, 2u, 310) })
        {
            world[East].TakeShots([new FightShot(who, number, world.Turn, Two, harm, Burst, (byte)FightHeft.Hit)], world.Turn + 1);
        }

        world.Run(1);
        var down = world[East].TrialToTell().Single(t => t.PlayerId == Two).Message;
        Assert.Equal(((byte)TrialState.Down, (byte)TrialHit.ControlledBurst, by), (down.State, down.What, down.By));
    }

    [Fact]
    public void InAnotherWorldNothingOfThisIsTaken()
    {
        var cell = new Cell();
        cell.Join(One, default, "abc");
        cell.TakeShots([new FightShot(9, 1, 1, One, 100, Burst, (byte)FightHeft.Hit)], 1);
        cell.RunFight(1);
        cell.Tick(1);
        Assert.Equal(100, cell.Copies.Single().Suit);
        Assert.Empty(cell.ShotsFelt());
        Assert.Empty(cell.ShotsFor(East));
    }

    [Fact]
    public void ABotOnEachSideFightsToTheEndAcrossTheLine()
    {
        const int turnsAWay = 30;
        var (across, missing, crossed) = (0, 0, 0);
        for (var seed = 0; seed < 25; seed++)
        {
            var random = new Random(seed);
            var world = new TwoServers(Ours with { HarmVariesPerMille = 300, Abilities = Abilities(70) }) { Walks = true };
            world[West].Join(One, new(-600, 0, 0), "abc");
            world[East].Join(Two, new(600, 300, 0), "abc");
            world.Run(Seen);
            var began = world.Turn;
            byte press = 0;
            world.IsLate = _ => random.Next(3) == 0;
            world.Acts = server =>
            {
                foreach (var id in new[] { One, Two })
                {
                    // Forth and back over the line, each from his own side.
                    var step = (int)((world.Turn - began + (uint)(seed % 7 * id)) % (2 * turnsAWay));
                    var x = (step < turnsAWay ? step : (2 * turnsAWay) - step) * 40;
                    var at = id == One ? new State(-600 + x, 0, 0) : new State(600 - x, 300, 0);
                    var state = new PlayerState(2 * world.Turn, at);
                    if (world[server].Update(id, state) == UpdateResult.Ignored)
                    {
                        world[server].UpdateBridge(id, state);
                        continue;
                    }

                    world[server].Mark(id, world.Turn);
                    var he = world[server].FighterOf(id)!;
                    if (he.ActsFrom <= world.Turn + (uint)random.Next(3) && he.Lock > 2_000)
                    {
                        world[server].Press(id, Burst, press++, world.Turn);
                    }
                }
            };
            for (var turn = 0; world.Fell.Count == 0; turn++)
            {
                Assert.True(turn < 5_000, $"seed {seed}: nobody ever falls");
                world.Order = random.Next(2) == 0 ? [West, East] : [East, West];
                world.HeldFor = random.Next(4) == 0 ? (uint)random.Next(4) : 0;
                world.Run(1);
            }

            world.Acts = null;
            world.Run(12);

            // Every shot by name: felt once, or fired at one who was handed over in that very turn.
            foreach (var (server, shot) in world.Told.Where(t => t.Shot.HarmTenths > 0))
            {
                var felt = world.TakenBy(shot.At).Count(s => s == shot);
                var isHere = world.OwnTargets.Contains(shot);
                across += isHere ? 0 : 1;
                missing += 1 - felt;
                Assert.True(felt == 1 || (felt == 0 && !isHere && world.HandOvers.Contains((shot.Turn, shot.At))), $"seed {seed}: {shot} from server {server} was felt {felt} times");
            }

            Assert.All(world.Felt, f => Assert.Contains((3 - f.Server, f.Shot), world.Told));
            foreach (var id in new[] { One, Two })
            {
                var he = world[world.ServerOf(id)].FighterOf(id)!;
                Assert.Equal(Math.Min(1_300, world.TakenBy(id).Sum(s => s.HarmTenths)), 1_300 - he.SuitTenths - he.BodyTenths);
                Assert.Equal(world.Fell.Contains(id), he.IsDown);
            }

            crossed += world.HandOvers.Count;
        }

        Assert.True(across > 200 && crossed > 200 && missing is > 0 and < 100, $"{across} shots went over the border, {missing} were lost, and there were {crossed} crossings");
    }

    private static Dictionary<FightAbility, FightAbilityFigures> Abilities(int burstTenths) => new()
    {
        [FightAbility.ControlledBurst] = new(FightKind.Action, 0, burstTenths, 100, 0, false),
        [FightAbility.CoveringFire] = new(FightKind.Heavy, 6, 1000, 2_500, 55, false),
        [FightAbility.CoolingPulse] = new(FightKind.Reply, 0, 0, -100, 500, true),
    };

    // Player 1 in the west and player 2 in the east, 20 m from each other, and each server has heard of the other's.
    private static TwoServers Beside(FightFigures? figures = null)
    {
        var world = new TwoServers(figures ?? Ours);
        world[West].Join(One, AtOne, "abc");
        world[East].Join(Two, AtTwo, "abc");
        world.Run(Seen);
        return world;
    }

    // Player 1 has a full lock on player 2, across the border.
    private static TwoServers Locked()
    {
        var world = Beside();
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(FullOnStill);
        Assert.Equal((Two, FightLock.Full), (world[West].FighterOf(One)!.Marked, world[West].FighterOf(One)!.Lock));
        return world;
    }

    // The same with both in the west.
    private static TwoServers LockedInTheWest()
    {
        var world = new TwoServers(Ours);
        world[West].Join(One, AtOne, "abc");
        world[West].Join(Two, AtTwo, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world.Run(FullOnStill);
        return world;
    }

    // He fires at the one across the border in the next turn, and the turn after it, if any, is run too.
    private static FightShot Shoots(TwoServers world, int who, int turns = 1)
    {
        world[world.ServerOf(who)].Press(who, Burst, 1, world.Turn + 1);
        world.Run(turns);
        return turns == 0 ? default : world.Told.Single(t => t.Shot.Who == who).Shot;
    }

    private static void NothingWent(TwoServers world)
    {
        var he = world[West].FighterOf(One)!;
        Assert.Equal((0, 0u), (he.Heat, he.ActsFrom));
        Assert.Empty(world.Told);
        Assert.Empty(world.Sent);
        Assert.Empty(world[West].LoudHere);
        Assert.Equal(0u, world[West].Copies.Single(c => c.PlayerId == One).ShotTurn);
    }

    private static (int Suit, int Body) Left(Cell cell, int who) => (cell.FighterOf(who)!.SuitTenths, cell.FighterOf(who)!.BodyTenths);

    private static (int Target, int Quality) LockOf(Cell cell, int who) => cell.Copies.Where(c => c.PlayerId == who).Select(c => (c.LockTarget, c.LockQuality)).Single();

    private static You YouOf(TwoServers world, int who) => world.StateOf(who).You! with { Sensors = null, Signature = null, Zone = null };

    private static State Middle(string thing)
    {
        var on = TheCar.Place.Things.Single(t => t.Name == thing).Solid.On;
        return new((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2, 0);
    }

    /// <summary>
    /// Two cell servers that are turned as the host turns them: what has come from the other, what the windows do, the fight, the
    /// hand-overs, the copies, the tick. What one sends reaches the other in its next turn, which is this one when it is turned later.
    /// </summary>
    private sealed class TwoServers
    {
        private readonly Partition sides = Partition.SplitAtX(0, West, East);
        private readonly Cell[] cells;
        private readonly List<(uint Comes, byte[] Data)>[] inboxes = [[], []];
        private readonly List<(int From, HandOver HandOver, uint SentIn)> held = [];
        private readonly HashSet<int> going = [];
        private readonly IReadOnlyList<(int PlayerId, WorldState Message)>[] states = [[], []];

        public TwoServers(FightFigures figures, Func<Cell>? make = null)
        {
            make ??= () => new Cell { Fight = new(figures, Seed, "{}") };
            cells = [make(), make()];
            Array.ForEach(cells, c => c.Tick(Start));
        }

        public uint Turn { get; private set; } = Start;

        /// <summary>The servers in the order they are turned. One that is not named stands still.</summary>
        public int[] Order { get; set; } = [West, East];

        /// <summary>How many turns a hand-over is held before it is sent.</summary>
        public uint HeldFor { get; set; }

        /// <summary>Whether whoever is over the line is handed over.</summary>
        public bool Walks { get; init; }

        public bool LosesHandOvers { get; set; }

        /// <summary>Whether the copies that a server sends now arrive.</summary>
        public Func<int, bool> Arrives { get; set; } = _ => true;

        /// <summary>Whether what a server sends now is too late for this turn also when the other is turned later, as when both run at once.</summary>
        public Func<int, bool> IsLate { get; set; } = _ => false;

        /// <summary>Whether a player is handed over in this turn.</summary>
        public Func<int, bool> Goes { get; set; } = _ => false;

        /// <summary>What comes from the windows in a server's turn.</summary>
        public Action<int>? Acts { get; set; }

        /// <summary>Every shot that went, by the server it was fired on.</summary>
        public List<(int Server, FightShot Shot)> Told { get; } = [];

        /// <summary>Those of them whose target stood on the same server.</summary>
        public HashSet<FightShot> OwnTargets { get; } = [];

        /// <summary>Every shot from the other server that was felt on one.</summary>
        public List<(int Server, FightShot Shot)> Felt { get; } = [];

        /// <summary>Every shot in every list of copies.</summary>
        public List<(uint Turn, int From, FightShot Shot)> Sent { get; } = [];

        public List<int> Fell { get; } = [];

        public List<(uint Turn, int Player)> HandOvers { get; } = [];

        public Cell this[int server] => cells[server - 1];

        public int ServerOf(int player) => new[] { West, East }.SingleOrDefault(s => this[s].SaveOf(player) is not null);

        public IEnumerable<FightShot> TakenBy(int player) => OwnTargets.Concat(Felt.Select(f => f.Shot)).Where(s => s.At == player);

        public WorldState StateOf(int player) => states[ServerOf(player) - 1].Single(s => s.PlayerId == player).Message;

        /// <summary>Whom a player is shown to have marked, and how full the lock is; 0 for nobody.</summary>
        public (int Whom, int Percent) ShownMarked(int player) =>
            StateOf(player).Others.Where(o => o.Marked).Select(o => (o.PlayerId, (int)o.YourLock)).SingleOrDefault();

        /// <summary>The player is handed over in the turn that is run next, after the fight.</summary>
        public void HandsOver(int player) => going.Add(player);

        public void Run(int turns)
        {
            for (var turn = 0; turn < turns; turn++)
            {
                Turn++;
                Array.ForEach(Order, RunOne);
            }
        }

        private void RunOne(int server)
        {
            var (cell, other) = (this[server], 3 - server);
            foreach (var (_, data) in inboxes[server - 1].Where(m => m.Comes <= Turn))
            {
                if (Codec.TryDecodeInternal<HandOver>(data) is { } handOver)
                {
                    cell.Adopt(handOver);
                }
                else
                {
                    var copies = Codec.DecodeInternal<ShadowCopies>(data);
                    cell.SetShadows(copies.FromServer, copies.Players, Turn);
                    cell.TakeShots(copies.Shots, Turn);
                }
            }

            inboxes[server - 1].RemoveAll(m => m.Comes <= Turn);
            Acts?.Invoke(server);
            foreach (var e in cell.RunFight(Turn))
            {
                if (e.Kind == FightEventKind.Fell)
                {
                    Fell.Add(e.Who);
                }
                else if (e is { Kind: FightEventKind.Went, At: { } at })
                {
                    var shot = new FightShot(e.Who, e.Number, e.Turn, at, e.HarmTenths, (byte)e.Ability!, (byte)e.Heft);
                    Told.Add((server, shot));
                    if (cell.SaveOf(at) is not null && e.HarmTenths > 0)
                    {
                        OwnTargets.Add(shot);
                    }
                }
            }

            Felt.AddRange(cell.ShotsFelt().Select(s => (server, s)));
            IsMirrored(cell);
            var leavers = Walks ? cell.Leavers(sides, server, Turn).Select(l => l.PlayerId) : cell.Members.Select(m => m.PlayerId).Where(id => going.Remove(id) || (Goes(id) && !HandOvers.Contains((Turn, id))));
            foreach (var id in leavers.ToList())
            {
                held.Add((server, cell.Release(id)!, Turn + HeldFor));
                HandOvers.Add((Turn, id));
            }

            var comes = IsLate(server) ? Turn + 1 : Turn;
            foreach (var one in held.Where(h => h.From == server).ToList())
            {
                cell.KeepBridge(one.HandOver.PlayerId, Turn);
                if (one.SentIn <= Turn)
                {
                    held.Remove(one);
                    if (!LosesHandOvers)
                    {
                        inboxes[other - 1].Add((comes, Codec.EncodeInternal(cell.Latest(one.HandOver))));
                    }
                }
            }

            FightShot[] shots = [.. cell.ShotsFor(other)];
            Assert.Empty(cell.ShotsFor(server).Concat(cell.ShotsFor(3)));
            Sent.AddRange(shots.Select(s => (Turn, server, s)));
            if (Arrives(server))
            {
                inboxes[other - 1].Add((comes, Codec.EncodeInternal(new ShadowCopies(server, [.. cell.CopiesFor(other)], Shots: shots.Length == 0 ? null : shots))));
            }

            states[server - 1] = cell.Tick(Turn);
            IsMirrored(cell);
        }

        private static void IsMirrored(Cell cell)
        {
            foreach (var copy in cell.Copies)
            {
                var he = cell.FighterOf(copy.PlayerId)!;
                Assert.Equal((he.Marked ?? 0, he.Lock / 10), (copy.LockTarget, copy.LockQuality));
                Assert.Equal((int)Math.Ceiling(he.SuitTenths / 10m), copy.Suit);
            }
        }
    }
}
