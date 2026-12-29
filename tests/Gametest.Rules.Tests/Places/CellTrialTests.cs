using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

namespace Gametest.Rules.Tests.Places;

// Who falls where one practises lies for six seconds and stands up, whole, at its own start; ten seconds after the last fall all
// are whole. The places, the figures, the ground and what stands on it are those of fight-car. The two stand 5 m apart in the open,
// and nobody moves but where a test says so.
public class CellTrialTests
{
    /// <summary>What a player does as it falls, and when it stands up.</summary>
    public enum PlayerIs
    {
        /// <summary>Stands still all the time.</summary>
        Still,

        /// <summary>Stands still, and walks off when it is told that it is up.</summary>
        WalkingOff,

        /// <summary>Runs as it falls, on until it is told; and stands still after.</summary>
        Running,

        /// <summary>The same, with the keys held all along.</summary>
        RunningOn,
    }

    private const int One = 1;
    private const int Two = 2;
    private const int FromAfar = 9;

    private const uint Up = 60;
    private const uint Whole = 100;

    // The turn that most tests let somebody fall in.
    private const uint F = 500;

    private static readonly Preset FightCar = Load();
    private static readonly State AtOne = new(-136_900, -36_900, 1_100);
    private static readonly State AtTwo = new(-136_400, -36_900, 2_200);
    private static readonly BookedBy By = new(1, 1);

    // One shot from its fall, with the suit gone.
    private static readonly Condition AlmostDown = new(0, BodyState.Damaged);
    private static readonly Condition Down = new(0, BodyState.Downed);
    private static readonly Condition HurtTo60 = new(60, BodyState.Healthy);

    [Fact]
    public void OneShotDownStandsUpAtItsOwnStartAfterSixSeconds()
    {
        var cell = Pair();
        var f = ShootsDown(cell, One, Two);

        cell.Tick(f + Up - 1);
        Assert.Equal((AtTwo, Down), (PlaceOf(cell, Two), Of(cell, Two)));

        cell.Tick(f + Up);
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh), (PlaceOf(cell, Two), Of(cell, Two)));
        Assert.Equal(-9000, PlaceOf(cell, Two).HeadingCentiDegrees);
        Assert.Equal(AtOne, PlaceOf(cell, One));
    }

    [Fact]
    public void OneWhosePlaceIsNotKnownStandsUpAtTheFirst()
    {
        var cell = New();
        cell.Join(7, AtTwo, "abc", condition: Down);

        Run(cell, 1, 61);

        Assert.Equal((FightCar.PlaceFor(0), Condition.Fresh), (PlaceOf(cell, 7), Of(cell, 7)));
    }

    [Fact]
    public void EverythingIsStillOn()
    {
        var cell = new Cell
        {
            Trial = new TrialWorld(FightCar.Trial!, FightCar.PlaceFor),
            GroundThings = [(3, 0, 0, GearThings.TestTool), (4, 0, 0, GearThings.TestSuit), (5, 0, 0, CrateRecipe.First), (6, 0, 0, CellThings.Pack)],
            Charges = [(6, 30)],
        };
        cell.Join(One, AtOne, "abc", 1);
        cell.Adopt(new HandOver(
            Two,
            AtTwo,
            20,
            Place: 2,
            Suit: 0,
            Body: (byte)BodyState.Damaged,
            Carried: [3, 4, 5, 6],
            ChargesWh: [0, 0, 0, 30],
            DrawnWh: [0, 0, 0, 0],
            Places: [(byte)GearPlace.Tool, (byte)GearPlace.ChestPlate, (byte)GearPlace.None, (byte)GearPlace.Backpack],
            Ore: 40,
            CellsWh: 1_200));
        var before = On(cell, Two);
        Assert.Equal((byte)GearPlace.Tool, before.Places[0]);
        Assert.Equal((byte)GearPlace.ChestPlate, before.Places[1]);

        Run(cell, 1, F);
        Falls(cell, Two, F);
        for (var turn = F + 1; turn <= F + Whole + 10; turn++)
        {
            cell.Tick(turn);
            Assert.Empty(cell.Falls(By, turn));
        }

        Assert.Equal(FightCar.PlaceFor(1), PlaceOf(cell, Two));
        var after = On(cell, Two);
        Assert.Equal(before.Carried, after.Carried);
        Assert.Equal(before.Places, after.Places);
        Assert.Equal((40, 1_200L), (after.Ore, after.CellsWh));
        Assert.Equal((before.Ore, before.CellsWh), (after.Ore, after.CellsWh));
        Assert.Equal(30, cell.ChargeOf(6));
        Assert.Empty(cell.WokenToTell());
        Assert.Empty(cell.DistressToTell());
        Assert.Empty(cell.BackpacksToTell());
    }

    // Also when it is asked so late that the distress signal would long have woken it: nothing is booked, and it does not wake.
    [Fact]
    public void NoFallIsBookedHoweverLateItIsAsked()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Falls(cell, Two, F);
        cell.Tick(F + 1);

        Assert.Empty(cell.Falls(By, F + 10_000));

        Assert.Equal((AtTwo, Down), (PlaceOf(cell, Two), Of(cell, Two)));
        Assert.Empty(cell.WokenToTell());
    }

    // Nor does asking start the clock of one who came in lying there: that is from the first turn it is seen.
    [Fact]
    public void AskingForTheFallsStartsNoClock()
    {
        var cell = New();
        cell.Join(Two, AtTwo, "abc", 2, condition: Down);

        Assert.Empty(cell.Falls(By, F - 10));
        cell.Tick(F);

        Assert.Equal(F, cell.SaveOf(Two)!.DownedAt);
    }

    [Fact]
    public void TheOtherIsWholeAfterTen()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        Falls(cell, Two, F);

        Run(cell, F + 1, F + Whole - 1);
        Assert.Equal(HurtTo60, Of(cell, One));

        cell.Tick(F + Whole);
        Assert.Equal((AtOne, Condition.Fresh), (PlaceOf(cell, One), Of(cell, One)));
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh), (PlaceOf(cell, Two), Of(cell, Two)));
        Assert.All(cell.Saves(), s => Assert.Equal(0u, s.DownedAt));
    }

    // Hit in the last turn before: whole is whole, and no hit is shown on a suit that says 100.
    [Fact]
    public void AHitJustBeforeAllAreWholeIsNotShown()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Whole - 1);
        Hits(cell, One, F + Whole - 1, 40);

        var you = cell.Tick(F + Whole).Single(t => t.PlayerId == One).Message.You!;

        Assert.Equal((100, 0), ((int)you.Suit, (int)you.HitDamage));
    }

    [Fact]
    public void TheTurnOfTheFallGoesAlongUntilAllAreWhole()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Falls(cell, Two, F);
        Assert.Equal(F, cell.SaveOf(Two)!.DownedAt);

        Run(cell, F + 1, F + Whole - 1);
        Assert.Equal(F, cell.SaveOf(Two)!.DownedAt);

        cell.Tick(F + Whole);
        Assert.Equal(0u, cell.SaveOf(Two)!.DownedAt);
    }

    [Fact]
    public void BothDownInTheSameTurnBothStandUp()
    {
        var cell = New();
        cell.Join(One, AtOne, "abc", 1, condition: Down);
        cell.Join(Two, AtTwo, "abc", 2, condition: Down);

        Run(cell, F, F + Up - 1);
        Assert.Equal([(AtOne, Down), (AtTwo, Down)], Both(cell));

        cell.Tick(F + Up);
        Assert.Equal([(FightCar.PlaceFor(0), Condition.Fresh), (FightCar.PlaceFor(1), Condition.Fresh)], Both(cell));

        Hits(cell, One, F + Up, 40);
        Run(cell, F + Up + 1, F + Whole - 1);
        Assert.Equal(HurtTo60, Of(cell, One));
        cell.Tick(F + Whole);
        Assert.Equal(Condition.Fresh, Of(cell, One));
    }

    [Fact]
    public void OneShotDownAgainLiesSixSecondsAnew()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Up);
        Assert.Equal(Condition.Fresh, Of(cell, Two));

        const uint G = F + 80;
        Run(cell, F + Up + 1, G);
        Falls(cell, Two, G);
        Assert.Equal(G, cell.SaveOf(Two)!.DownedAt);

        for (var turn = G + 1; turn < G + Up; turn++)
        {
            cell.Tick(turn);
            Assert.Equal((Down, HurtTo60), (Of(cell, Two), Of(cell, One)));
        }

        cell.Tick(G + Up);
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh), (PlaceOf(cell, Two), Of(cell, Two)));

        Run(cell, G + Up + 1, G + Whole - 1);
        Assert.Equal(HurtTo60, Of(cell, One));
        cell.Tick(G + Whole);
        Assert.Equal(Condition.Fresh, Of(cell, One));
    }

    // Two falls with some seconds between: the later one says when all are whole, and each stands up by its own.
    [Fact]
    public void TheLatestFallSaysWhenAllAreWhole()
    {
        var cell = Pair();
        cell.Join(3, new State(-136_000, -38_900, 0), "abc", 3);
        Run(cell, 1, F);
        Hits(cell, 3, F, 40);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + 30);
        Falls(cell, One, F + 30);

        Run(cell, F + 31, F + Up);
        Assert.Equal((Down, Condition.Fresh), (Of(cell, One), Of(cell, Two)));
        Run(cell, F + Up + 1, F + 30 + Up);
        Assert.Equal((FightCar.PlaceFor(0), Condition.Fresh), (PlaceOf(cell, One), Of(cell, One)));

        Run(cell, F + 31 + Up, F + 29 + Whole);
        Assert.Equal(HurtTo60, Of(cell, 3));
        cell.Tick(F + 30 + Whole);
        Assert.Equal(Condition.Fresh, Of(cell, 3));
    }

    [Fact]
    public void OneWhoLiesThereIsLeftAlone()
    {
        var cell = new Cell
        {
            Trial = new TrialWorld(FightCar.Trial!, FightCar.PlaceFor),
            GroundThings = [(5, AtTwo.XCm, AtTwo.ZCm, CrateRecipe.First)],
        };
        cell.Join(One, AtOne, "abc", 1);
        cell.Join(Two, AtTwo, "abc", 2, condition: AlmostDown);
        Run(cell, 1, 200);
        Assert.Equal(One, cell.Mark(Two, cell.Turn));
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Run(cell, 201, F);
        Assert.Equal(Down, cell.Fire(One)!.Condition);
        Run(cell, F + 1, F + 31);

        // To the other it is nobody to mark, to lock on or to hit.
        Assert.All(cell.Copies, c => Assert.Equal(0, c.LockTarget));
        Assert.Null(cell.Mark(One, cell.Turn));
        Assert.Null(cell.Fire(One));
        Assert.Equal(Down, Hits(cell, Two, F + 31, 40));
        Assert.Equal(F, cell.SaveOf(Two)!.DownedAt);

        // And it does nothing itself.
        Assert.Null(cell.Mark(Two, cell.Turn));
        Assert.Null(cell.Fire(Two));
        Assert.Equal(ThingAction.Ignored, cell.TryPickUp(Two, 5, F + 31));
        Assert.Equal(UpdateResult.Ignored, cell.Update(Two, PlayerState.Of(50, AtTwo, lamp: false, working: true, way: 0)));
        Assert.False(cell.CallForHelp(Two));
        Assert.Equal(0u, cell.SaveOf(Two)!.CalledAt);
    }

    // A tool in its hands, and another beside it with a crate. What each does is answered until it falls, and again when it is up.
    [Fact]
    public void OneWhoLiesThereHandlesNothing()
    {
        const int Tool = 6;
        const int Crate = 7;
        var beside = AtTwo with { XCm = AtTwo.XCm + 100 };
        var cell = new Cell
        {
            Trial = new TrialWorld(FightCar.Trial!, FightCar.PlaceFor),
            GroundThings = [(Tool, AtTwo.XCm, AtTwo.ZCm, GearThings.TestTool), (Crate, beside.XCm, beside.ZCm, CrateRecipe.First)],
        };
        cell.Join(Two, AtTwo, "abc", 2, condition: AlmostDown);
        cell.Join(3, beside, "abc", 3);
        Run(cell, 1, F - 1);
        Takes(Two, Tool);
        Takes(3, Crate);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(Two, Tool, (byte)GearPlace.Tool, F - 100));
        cell.FinishMoves(F - 1);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(Two, Tool));
        Assert.Equal(ThingRefusal.None, cell.TryUseAbility(Two, Tool, 1)?.Refusal);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + 31);

        Assert.Null(cell.TryUseAbility(Two, Tool, 1));
        Assert.Null(cell.TryPlace(Two, Tool, (byte)GearPlace.None, F + 31));
        Assert.Equal(ThingAction.Ignored, cell.TryPutDown(Two, Tool, F + 31));
        Assert.Equal(ThingAction.Ignored, cell.TryGive(Two, Tool, 3, F + 31));
        Assert.Equal(ThingAction.Refused(ThingRefusal.NoOneToGive), cell.TryGive(3, Crate, Two, F + 31));

        Run(cell, F + 32, F + Up);
        Assert.Equal(ThingRefusal.None, cell.TryUseAbility(Two, Tool, 1)?.Refusal);
        Assert.NotNull(cell.TryPutDown(Two, Tool, F + Up).Booking);

        void Takes(int player, int thing) => cell.Settle(cell.TryPickUp(player, thing, F - 100).Booking!.Key, BookOutcome.Booked, F - 100);
    }

    // Whoever saw it fall sees it lie there; where it stands up it is somebody new, and nothing it saw before is seen on.
    [Fact]
    public void NobodySeesTheWayToWhereOneStandsUp()
    {
        var far = new State(FightCar.PlaceFor(1).XCm, FightCar.PlaceFor(1).ZCm - 30_000, 0);
        var cell = Pair(at: far);
        var f = ShootsDown(cell, One, Two);

        IReadOnlyList<(int PlayerId, WorldState Message)> told = [];
        for (var turn = f + 1; turn < f + Up; turn++)
        {
            told = cell.Tick(turn);
            Assert.Equal(far.ZCm, Assert.Single(Others(told, One)).State.ZCm);
        }

        Assert.Equal(One, Assert.Single(Others(told, Two)).PlayerId);

        for (var turn = f + Up; turn < f + Whole + 40; turn++)
        {
            told = cell.Tick(turn);
            Assert.Empty(Others(told, One));
            Assert.Empty(Others(told, Two));
        }
    }

    // At 87 m nobody is seen who stands still, but by a lock; and that is let go as it falls.
    [Fact]
    public void WhoeverShotItDownFromAfarSeesItLieThere()
    {
        var cell = Pair();
        cell.Tick(1);
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        var client = 0u;
        for (var turn = 2u; turn <= 200; turn++)
        {
            // It walks there, at 6 m/s, heard every other turn.
            if (turn <= 160 && turn % 2 == 0)
            {
                Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(client += 3, AtTwo with { XCm = Math.Min(AtOne.XCm + 8_700, AtTwo.XCm + ((int)turn * 60)) })));
            }

            cell.Tick(turn);
        }

        Assert.Equal(Down, cell.Fire(One)!.Condition);

        for (var turn = 201u; turn <= 250; turn++)
        {
            Assert.Equal((byte)BodyState.Downed, Assert.Single(Others(cell.Tick(turn), One)).Body);
        }

        Assert.Empty(Others(cell.Tick(251), One));
    }

    // The two below: the same when no turn at all came while it lay there, so that no lock on it was let go and no sight forgotten.
    [Fact]
    public void ASightDoesNotFollowToWhereOneStandsUp()
    {
        var cell = Pair(at: new State(FightCar.PlaceFor(1).XCm, FightCar.PlaceFor(1).ZCm - 30_000, 0));
        var f = ShootsDown(cell, One, Two);

        // In a turn in which nobody's sight is judged anew by itself.
        const uint Later = Up + 1;
        Assert.NotEqual(0u, (f + Later) % Buoy.DecideEveryTurns);
        var told = cell.Tick(f + Later);

        Assert.Equal(Condition.Fresh, Of(cell, Two));
        Assert.Empty(Others(told, One));
        Assert.Empty(Others(told, Two));
    }

    [Fact]
    public void ALockDoesNotFollowToWhereOneStandsUp()
    {
        var cell = Pair(at: new State(FightCar.PlaceFor(1).XCm, FightCar.PlaceFor(1).ZCm - 6_000, 0));
        var f = ShootsDown(cell, One, Two);
        Assert.Equal(Two, cell.Copies.Single(c => c.PlayerId == One).LockTarget);

        cell.Tick(f + Up);

        Assert.Equal(Condition.Fresh, Of(cell, Two));
        Assert.Equal(0, cell.Copies.Single(c => c.PlayerId == One).LockTarget);
    }

    [Fact]
    public void OneWhoFallsOnItsOwnStartStandsUpThere()
    {
        var start = FightCar.PlaceFor(1);
        var cell = New();
        cell.Join(Two, start, "abc", 2, condition: AlmostDown);
        Run(cell, 1, F);
        Falls(cell, Two, F);

        Run(cell, F + 1, F + Up);

        Assert.Equal((start, Condition.Fresh), (PlaceOf(cell, Two), Of(cell, Two)));
    }

    // Its client sends where it lies until it is told that it is up: no such state is a step from the start, however near that is. It
    // is put back, and from its first state at the start it walks as anybody does, also when its states come three at a time.
    [Theory]
    [InlineData(200)]
    [InlineData(1_500)]
    [InlineData(3_000)]
    public void WhoStandsUpNearIsNotTakenBackToWhereItFell(int cm)
    {
        var start = FightCar.PlaceFor(1);
        var fell = start with { ZCm = start.ZCm + cm };
        var cell = Pair(at: fell);
        cell.Tick(1);
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(10, fell)));
        Run(cell, 2, F);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Up);

        var client = 100u;
        var putBacks = 0;
        for (var turn = F + Up; turn < F + Up + 10; turn++)
        {
            cell.Tick(turn);
            Assert.Equal(turn == F + Up ? 1 : 0, cell.RisenToTell().Count);
            for (var state = 0; state < 1 + (turn % 2); state++)
            {
                Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(client++, fell), out var refusal));
                putBacks += refusal!.PutBack is null ? 0 : 1;
                Assert.Equal(start, refusal.PutBack?.State ?? start);
                Assert.Equal(start, PlaceOf(cell, Two));
            }
        }

        Assert.Equal(5, putBacks);
        for (var step = 0; step < 30; step++)
        {
            if (step % 3 == 0)
            {
                cell.Tick(F + Up + 10 + (uint)(step * 2 / 3));
            }

            Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(client++, start with { XCm = start.XCm - (step * 53) })));
        }

        Assert.Equal(start.XCm - (29 * 53), PlaceOf(cell, Two).XCm);

        // From then on it is anybody: ten of its states lost on the way cost it nothing.
        cell.Tick(F + Up + 40);
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(client + 10, start with { XCm = start.XCm - (40 * 53) })));
    }

    /// <summary>How far from its start one falls, how long a message is on its way, and what the player does.</summary>
    public static TheoryData<int, int, PlayerIs> NearFalls()
    {
        var falls = new TheoryData<int, int, PlayerIs>();
        foreach (var player in Enum.GetValues<PlayerIs>())
        {
            foreach (var cm in new[] { 5, 70, 100, 130, 200, 220 })
            {
                falls.Add(cm, 40, player);
                falls.Add(cm, 100, player);
                falls.Add(cm, 200, player);
            }
        }

        return falls;
    }

    // The server and a window with some way between them: from where it fell, however near its start, the two agree within two seconds
    // that it is at the start, or has walked on from there, and then it is let be. It is told where it stands as it stands up.
    [Theory]
    [MemberData(nameof(NearFalls))]
    public void TheWindowAndTheServerAgreeSoonAfterItStoodUp(int cm, int delayMs, PlayerIs player)
    {
        Assert.Equal(string.Empty, StandsUpAndIsLetBe(cm, delayMs, player));
    }

    // It runs off at once, and the first that is heard of it is a step from the start. Further off it is not believed to have been there.
    [Theory]
    [InlineData(107, UpdateResult.Updated)]
    [InlineData(150, UpdateResult.Refused)]
    public void TheFirstStateIsFromTheStartOrAStepFromIt(int cm, UpdateResult result)
    {
        var start = FightCar.PlaceFor(1);
        var cell = Pair(at: start with { ZCm = start.ZCm + 3_000 });
        Run(cell, 1, F);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Up + 5);

        Assert.Equal(result, cell.Update(Two, new PlayerState(100, start with { XCm = start.XCm - cm })));

        // Refused or not, it is let in from the start itself.
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(101, start with { XCm = start.XCm - 60 })));
    }

    // Its client's turns go on, and it has not walked from where it fell, half a step from its start.
    [Fact]
    public void OneWhoStoodUpWalksOnFromThere()
    {
        var start = FightCar.PlaceFor(1);
        var fell = start with { XCm = start.XCm + 30 };
        var cell = Pair(at: fell);
        cell.Update(Two, new PlayerState(10, fell));
        cell.Update(Two, new PlayerState(11, fell));
        Run(cell, 1, F);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Up);

        Assert.Equal(Movement.Still, cell.MovementOf(Two));
        Assert.Equal(UpdateResult.Ignored, cell.Update(Two, new PlayerState(10, start)));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(12, start with { XCm = start.XCm - 20 })));
        Assert.Equal(start.XCm - 20, PlaceOf(cell, Two).XCm);

        // Judged from there: 100 m further on it cannot be.
        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(13, start with { XCm = start.XCm - 10_000 })));
    }

    [Fact]
    public void OneWhoLeavesWhileDownIsNotStuck()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + 20);

        // No call for help is made of it, as the closing of a window is with the distress signal.
        var last = cell.LastSeenOf(Two)!;
        Assert.Equal(new LastSeen(AtTwo, 0, (byte)BodyState.Downed), last);
        cell.Leave(Two);

        Run(cell, F + 21, F + Whole - 1);
        Assert.Equal(HurtTo60, Of(cell, One));
        cell.Tick(F + Whole);
        Assert.Equal(Condition.Fresh, Of(cell, One));

        const uint T = F + 300;
        Run(cell, F + Whole + 1, T - 1);
        cell.Join(Two, last.Place, "abc", 2, condition: new Condition(last.Suit, (BodyState)last.Body), calledAt: last.CalledAt);
        Run(cell, T, T + Up - 1);
        Assert.Equal((AtTwo, Down), (PlaceOf(cell, Two), Of(cell, Two)));
        cell.Tick(T + Up);
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh), (PlaceOf(cell, Two), Of(cell, Two)));
        Assert.Equal(0u, cell.SaveOf(Two)!.CalledAt);
    }

    // It leaves in the very turn of its fall, before the next tick: the fall counts for the others.
    [Fact]
    public void AFallCountsAlsoWhenItsPlayerLeavesInTheSameTurn()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        Falls(cell, Two, F);
        cell.Leave(Two);

        Run(cell, F + 1, F + Whole - 1);
        Assert.Equal(HurtTo60, Of(cell, One));
        cell.Tick(F + Whole);
        Assert.Equal(Condition.Fresh, Of(cell, One));
    }

    // The known limit: one who leaves hurt, and comes back when nothing is going on, is as it was.
    [Fact]
    public void OneWhoComesBackHurtIsHurtUntilTheNextFall()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        var last = cell.LastSeenOf(One)!;
        cell.Leave(One);
        Run(cell, F + 1, F + 50);
        cell.Join(One, last.Place, "abc", 1, condition: new Condition(last.Suit, (BodyState)last.Body));

        const uint G = F + 400;
        Run(cell, F + 51, G);
        Assert.Equal(HurtTo60, Of(cell, One));

        Falls(cell, Two, G);
        Run(cell, G + 1, G + Whole);
        Assert.Equal(Condition.Fresh, Of(cell, One));
    }

    // The clock that ran as it fell is over; it leaves by a new one, from when it is up again.
    [Fact]
    public void ALogOutWaitsUntilOneIsUp()
    {
        const uint LogOutTurns = Gametest.Logic.Outposts.LogOut.Seconds * 10;
        var cell = Pair(logOut: true);
        Run(cell, 1, F);
        cell.AskLogOut(Two, true);
        Run(cell, F + 1, F + LogOutTurns - 10);
        Assert.NotEqual(0u, cell.SaveOf(Two)!.LeavesAt);

        // It falls a second before it would go, and closes the window as it lies there.
        const uint G = F + LogOutTurns - 10;
        Falls(cell, Two, G);
        StaysTo(cell, G + 1, G + 20);
        Assert.True(cell.WindowLeft(Two));
        StaysTo(cell, G + 21, G + Up);
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh), (PlaceOf(cell, Two), Of(cell, Two)));
        Assert.Equal(0u, cell.SaveOf(Two)!.CalledAt);

        // Up, with nobody at the window, it goes as anybody else does: nobody is stuck in the world.
        StaysTo(cell, G + Up + 1, G + Up + LogOutTurns);
        cell.Tick(G + Up + LogOutTurns + 1);
        Assert.Equal([Two], cell.Leaving(G + Up + LogOutTurns + 1));
        Assert.Equal(new LastSeen(FightCar.PlaceFor(1)), cell.LastSeenOf(Two));
    }

    // One who sits there and asked before the fall is not sent away as it lies, nor after: it asks again when it is up.
    [Fact]
    public void ALogOutAskedForBeforeAFallIsOver()
    {
        var cell = Pair(logOut: true);
        Run(cell, 1, F);
        cell.AskLogOut(Two, true);
        Falls(cell, Two, F);
        cell.AskLogOut(Two, true);
        StaysTo(cell, F + 1, F + 700);
        Assert.Equal(0u, cell.SaveOf(Two)!.LeavesAt);

        cell.AskLogOut(Two, true);
        Assert.NotEqual(0u, cell.SaveOf(Two)!.LeavesAt);
    }

    [Fact]
    public void TurnsThatSkipDoNotKeepAnyoneDown()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + 10);

        cell.Tick(F + 300);

        Assert.Equal([(AtOne, Condition.Fresh), (FightCar.PlaceFor(1), Condition.Fresh)], Both(cell));
        Assert.Equal(0u, cell.SaveOf(Two)!.DownedAt);
    }

    [Fact]
    public void ATurnThatComesTwiceChangesNothing()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        Falls(cell, Two, F);
        for (var turn = F + 1; turn < F + Up; turn++)
        {
            cell.Tick(turn);
            cell.Tick(turn);
        }

        Assert.Equal(Down, Of(cell, Two));
        cell.Tick(F + Up);
        Assert.Equal(Condition.Fresh, Of(cell, Two));
        Assert.Equal(HurtTo60, Of(cell, One));
    }

    // A fall that is said to be later than now, by a server whose turns ran ahead, is now.
    [Fact]
    public void AFallThatIsYetToComeIsNow()
    {
        var cell = New();
        cell.Adopt(new HandOver(Two, AtTwo, 20, Place: 2, Suit: 0, Body: (byte)BodyState.Downed, DownedAt: 90_000));

        Run(cell, F, F + Up - 1);
        Assert.Equal((Down, F), (Of(cell, Two), cell.SaveOf(Two)!.DownedAt));
        cell.Tick(F + Up);
        Assert.Equal(Condition.Fresh, Of(cell, Two));
    }

    // Somebody on another cell server lies there: ten seconds from when that is first seen here all are whole here, and once.
    [Fact]
    public void AFallOnAnotherServerMakesAllWholeHereToo()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        var lies = new Other(FromAfar, new State(-120_000, -38_900, 0), Suit: 0, Body: (byte)BodyState.Downed);
        for (var turn = F + 1; turn <= F + Whole; turn++)
        {
            cell.SetShadows(2, [lies], turn);
            cell.Tick(turn);
            Assert.Equal(HurtTo60, Of(cell, One));
        }

        cell.SetShadows(2, [lies], F + Whole + 1);
        cell.Tick(F + Whole + 1);
        Assert.Equal(Condition.Fresh, Of(cell, One));

        // It is still said to lie there, by a server that knows no better. That is the same fall.
        Hits(cell, One, F + Whole + 1, 40, lies);
        for (var turn = F + Whole + 2; turn <= F + 400; turn++)
        {
            cell.SetShadows(2, [lies], turn);
            cell.Tick(turn);
        }

        Assert.Equal(HurtTo60, Of(cell, One));
    }

    // The last save of a server that is replaced while one lies there says so and since when, also in a world that is kept, and it
    // is by that turn that it stands up.
    [Fact]
    public void OneWhoLiesThereAsItsServerIsReplacedLiesThereStill()
    {
        var before = Pair();
        Run(before, 1, F);
        Falls(before, Two, F);
        before.Tick(F + 1);
        SavedPlayer[] rows = [.. before.Saves().Select(p => Saves.Of(p, FightCar.Partition) with { Turn = F + 1 })];

        const uint Back = F + 40;
        var after = New();
        after.Expect(One);
        after.Expect(Two);
        after.Tick(Back - 1);
        after.TakeSave(Saves.OfTakeover(rows, Back, keepsWorld: true, wakes: after.HasDistress || after.Trial is not null));
        Assert.Equal(UpdateResult.TakenUp, after.Update(Two, new PlayerState(900, AtTwo)));
        Assert.Equal(F, after.SaveOf(Two)!.DownedAt);

        Run(after, Back, F + Up - 1);
        Assert.Equal((AtTwo, Down), (PlaceOf(after, Two), Of(after, Two)));
        after.Tick(F + Up);
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh), (PlaceOf(after, Two), Of(after, Two)));
    }

    // It left lying there, came back a while later and was not saved again before the server fell: its fall is long past, and it stands
    // up in its first turn, at its own start.
    [Fact]
    public void OneWhoseOnlySaveIsOldStandsUpAtOnce()
    {
        var row = Saves.Of(new HandOver(Two, AtTwo, 20, Place: 2, Suit: 0, Body: (byte)BodyState.Downed, DownedAt: F), FightCar.Partition) with { Turn = F + 1 };
        const uint Back = F + 5_000;
        var after = New();
        after.Expect(Two);
        after.Tick(Back - 1);
        after.TakeSave(Saves.OfTakeover([row], Back, keepsWorld: true, wakes: after.HasDistress || after.Trial is not null));

        Assert.Equal(UpdateResult.TakenUp, after.Update(Two, new PlayerState(900, AtTwo)));
        after.Tick(Back);

        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh), (PlaceOf(after, Two), Of(after, Two)));
    }

    // The window is closed as it lies there, and then its server falls. The next one takes it up by itself: it stands up at its own
    // start by the turn it fell in, or at once when that is long past, and goes as anybody else whose window is gone.
    [Theory]
    [InlineData(40u, F + Up)]
    [InlineData(5_000u, F + 5_000)]
    public void OneWhoLiesThereWithNoWindowStandsUpOnTheNextServerToo(uint later, uint up)
    {
        const uint LogOutTurns = Gametest.Logic.Outposts.LogOut.Seconds * 10;
        var before = Pair(logOut: true);
        Run(before, 1, F);
        Falls(before, Two, F);
        before.Tick(F + 1);
        Assert.True(before.WindowLeft(Two));
        before.Tick(F + 2);
        var row = Saves.Of(before.SaveOf(Two)!, FightCar.Partition) with { Turn = F + 2 };
        Assert.Equal((true, 0u, F), (row.Player.Away, row.Player.LeavesAt, row.Player.DownedAt));

        var after = New(logOut: true);
        after.Expect(Two);
        after.Tick(F + later - 1);
        after.WindowLeft(Two);
        after.TakeSave(Saves.OfTakeover([row], F + later, keepsWorld: true, wakes: after.HasDistress || after.Trial is not null));
        for (var turn = F + later; turn < up; turn++)
        {
            after.Tick(turn);
            Assert.Equal((AtTwo, Down), (PlaceOf(after, Two), Of(after, Two)));
            Assert.Empty(after.Leaving(turn));
        }

        after.Tick(up);
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh, true), (PlaceOf(after, Two), Of(after, Two), after.IsAway(Two)));
        StaysTo(after, up + 1, up + LogOutTurns - 1);
        Run(after, up + LogOutTurns, up + LogOutTurns + 1);
        Assert.Equal([Two], after.Leaving(up + LogOutTurns + 1));
    }

    // All was closed as it lay there, in a world that is kept. The next evening it does not lie there, and its fall of the evening
    // before is nobody's: it begins at its own start, whole. One who stood is where it stood, when a body outlives its window.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneKeptLyingThereBeginsWholeAtItsStart(bool logOut)
    {
        var preset = FightCar with { LogOut = logOut };
        var world = new World(preset, new Registry(preset.Partition, preset.CellManager));
        var lies = new HandOver(Two, AtTwo, 20, Place: 2, Suit: 0, Body: (byte)BodyState.Downed, DownedAt: F);
        world.Resume([new SavedPlayer(new HandOver(One, AtOne, 20, Place: 1), 0, 0, 0, F + 1), new SavedPlayer(lies, 0, 0, 0, F + 1)]);
        Assert.Equal(logOut ? AtOne : FightCar.PlaceFor(0), world.Join(One).Place);
        var reply = world.Join(Two);
        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh, 0u, false), (reply.Place, new Condition(reply.Suit, (BodyState)reply.Body), reply.CalledAt, reply.Returns));

        var cell = New(logOut);
        cell.Tick(F + 900_000);
        cell.Join(Two, reply.Place, "abc", reply.PlaceNumber, condition: new Condition(reply.Suit, (BodyState)reply.Body), calledAt: reply.CalledAt, returns: reply.Returns);
        cell.WearAgain(Two, lies);
        cell.Tick(F + 900_001);

        Assert.Equal((FightCar.PlaceFor(1), Condition.Fresh, 0u, false), (PlaceOf(cell, Two), Of(cell, Two), cell.SaveOf(Two)!.DownedAt, cell.IsTrialOn));
        Assert.Equal(new TrialNow((byte)TrialState.Whole, 0), Assert.Single(cell.TrialToTell()).Message);
        Assert.Empty(cell.RisenToTell());
    }

    // It ran as it fell, so its window had it 3 m on. That window is closed, and the new one has it where it lies, a small step from
    // its start: what that one says before it is told is where it lay, and no step from the start.
    [Fact]
    public void ANewWindowHasItWhereItLiesAndNotWhereTheOldOneHadIt()
    {
        var start = FightCar.PlaceFor(1);
        var lies = start with { ZCm = start.ZCm + 40 };
        var cell = Pair(at: lies, logOut: true);
        Run(cell, 1, F);
        Falls(cell, Two, F);
        cell.Update(Two, new PlayerState(5_000, lies with { ZCm = lies.ZCm + 300 }));
        Run(cell, F + 1, F + Up - 2);
        cell.WindowLeft(Two);
        cell.Tick(F + Up - 1);
        Assert.True(cell.WindowBack(Two));
        Assert.Equal(lies, cell.WelcomeOf(Two, "abc")!.Place);
        cell.Tick(F + Up);

        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(1, lies)));
        Assert.Equal(start, PlaceOf(cell, Two));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(2, start)));
    }

    [Fact]
    public void NobodyWaitsForAnything()
    {
        var cell = Pair();
        Run(cell, 1, F);
        Hits(cell, One, F, 40);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Whole);
        var places = cell.Members;
        Assert.Equal([(AtOne, Condition.Fresh), (FightCar.PlaceFor(1), Condition.Fresh)], Both(cell));

        for (var turn = F + Whole + 1; turn <= F + Whole + 600; turn++)
        {
            cell.Tick(turn);
            Assert.Equal(places, cell.Members);
            Assert.All(cell.Saves(), s => Assert.Equal((100, (byte)BodyState.Healthy, 0u, 0u, 0u), (s.Suit, s.Body, s.DownedAt, s.CalledAt, s.LeavesAt)));
        }
    }

    [Fact]
    public void WithoutTheKeyTheFallenLieThere()
    {
        var cell = new Cell();
        cell.Join(One, AtOne, "abc", 1);
        cell.Join(Two, AtTwo, "abc", 2, condition: AlmostDown);
        var f = ShootsDown(cell, One, Two);
        Hits(cell, One, f, 40);

        Run(cell, f + 1, f + 2_000);

        Assert.Equal([(AtOne, HurtTo60), (AtTwo, Down)], Both(cell));
        Assert.All(cell.Saves(), s => Assert.Equal(0u, s.DownedAt));
        Assert.Empty(cell.RisenToTell());
        Assert.Empty(cell.TrialToTell());
        Assert.Empty(cell.HeardFromTheirStart());
    }

    [Fact]
    public void TheFallenIsToldWhatHitAndByWhom()
    {
        var cell = Pair();
        ShootsDown(cell, One, Two);

        Assert.Equal([(One, new TrialNow((byte)TrialState.Waits, 100)), (Two, new TrialNow((byte)TrialState.Down, 60, (byte)TrialHit.AimedShot, 1))], cell.TrialToTell());
        Assert.Empty(cell.TrialToTell());
    }

    // Somebody far off, on another cell server, whom the fallen has neither seen nor heard. A lock that its helmet warns of (from half
    // on) is what makes it aware.
    [Theory]
    [InlineData(400, 0)]
    [InlineData(600, 3)]
    public void WhoShotUnawaresIsNotTold(int lockQuality, byte by)
    {
        var cell = Pair();
        Run(cell, 1, F - 1);
        var far = new Other(FromAfar, new State(-120_000, -30_000, 0), Place: 3, LockTarget: Two, LockQuality: lockQuality);
        cell.SetShadows(2, [far], F);
        Assert.Equal(by != 0, Others(cell.Tick(F), Two).Any(o => o.PlayerId == FromAfar));

        cell.SetShadows(2, [far with { ShotTarget = Two, ShotDamage = 40, ShotTurn = F }], F);

        Assert.Equal(Down, Of(cell, Two));
        Assert.Contains((Two, new TrialNow((byte)TrialState.Down, 60, (byte)TrialHit.AimedShot, by)), cell.TrialToTell());
    }

    [Fact]
    public void EachIsToldAsItComesAndWhenItChanges()
    {
        var cell = Pair();
        List<(uint Turn, int Player, TrialNow Message)> told = [];
        for (var turn = 1u; turn <= F + 300; turn++)
        {
            cell.Tick(turn);
            told.AddRange(cell.RisenToTell().Select(r => (turn, r.PlayerId, r.Now)));
            told.AddRange(cell.TrialToTell().Select(t => (turn, t.PlayerId, t.Message)));
            if (turn == F)
            {
                Falls(cell, Two, F);
            }
            else if (turn == F + 70)
            {
                cell.Join(3, new State(-136_000, -38_900, 0), "abc", 3);
            }
        }

        Assert.Equal(
        [
            (1, One, new TrialNow(0, 0)),
            (1, Two, new TrialNow(0, 0)),
            (F + 1, One, new TrialNow(2, 99)),
            (F + 1, Two, new TrialNow(1, 59, 1)),
            (F + Up, Two, new TrialNow(2, 40)),
            (F + 71, 3, new TrialNow(2, 29)),
            (F + Whole, One, new TrialNow(0, 0)),
            (F + Whole, Two, new TrialNow(0, 0)),
            (F + Whole, 3, new TrialNow(0, 0)),
        ], told);
    }

    // Another fall puts off when all are whole, and whoever waits for that is told so: the seconds go by it, and are never out before.
    [Fact]
    public void ASecondFallIsToldToWhoeverWaits()
    {
        var cell = Pair();
        cell.Join(3, new State(-136_000, -38_900, 0), "abc", 3, condition: AlmostDown);
        var facts = new TrialFacts();
        List<(uint Turn, TrialNow Message)> told = [];
        for (var turn = 1u; turn <= F + 30 + Whole; turn++)
        {
            cell.Tick(turn);
            foreach (var (_, message) in cell.TrialToTell().Where(t => t.PlayerId == One))
            {
                facts.Take(message, turn * TurnClock.TurnMilliseconds);
                told.Add((turn, message));
            }

            if (turn is F or F + 30)
            {
                Falls(cell, turn == F ? Two : 3, turn);
            }

            Assert.Equal(facts.State == TrialState.Waits, facts.SecondsLeft(turn * TurnClock.TurnMilliseconds) > 0);
        }

        Assert.Equal([(1, new TrialNow(0, 0)), (F + 1, new TrialNow(2, 99)), (F + 31, new TrialNow(2, 99)), (F + 30 + Whole, new TrialNow(0, 0))], told);
    }

    [Fact]
    public void StandingUpIsToldBeforeThePlace()
    {
        var cell = Pair();
        cell.Update(Two, new PlayerState(10, AtTwo));
        Run(cell, 1, F);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Up - 1);
        Assert.Empty(cell.RisenToTell());

        cell.Tick(F + Up);

        Assert.Equal([(Two, new TrialNow((byte)TrialState.Waits, 40), new PutBack(10, FightCar.PlaceFor(1)))], cell.RisenToTell());
        Assert.Empty(cell.RisenToTell());
        Assert.DoesNotContain(cell.TrialToTell(), t => t.PlayerId == Two);
    }

    // A window takes no put-back older than one it has taken. While it was waited for it was put back with the turns of its own refused
    // states; then it is shot down again, unheard. What it is told as it stands up is newer than all of them.
    [Fact]
    public void WhereItStandsIsNeverToldWithAnOldTurn()
    {
        var cell = Pair();
        cell.Update(Two, new PlayerState(10, AtTwo));
        Run(cell, 1, F);
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Up);
        var window = new PutBackGlide();
        Assert.True(window.Take(Assert.Single(cell.RisenToTell()).Place, 0, 0, 0));
        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(100, AtTwo), out var refusal));
        Assert.True(window.Take(refusal!.PutBack!, 0, 0, 0));

        Falls(cell, Two, F + Up);
        Assert.Equal(UpdateResult.Ignored, cell.Update(Two, new PlayerState(101, AtTwo)));
        Assert.Equal(UpdateResult.Ignored, cell.Update(Two, new PlayerState(103, AtTwo)));
        Assert.Equal(UpdateResult.Ignored, cell.Update(Two, new PlayerState(102, AtTwo)));
        Run(cell, F + Up + 1, F + Up + Up);

        var place = Assert.Single(cell.RisenToTell()).Place;
        Assert.Equal(new PutBack(103, FightCar.PlaceFor(1)), place);
        Assert.True(window.Take(place, 0, 0, 0));
    }

    // A window that comes back counts its turns from the beginning: with one of the old window's it would take no put-back again. It is
    // told anew how it stands.
    [Fact]
    public void ANewWindowIsToldAnewAndByItsOwnTurns()
    {
        var cell = Pair(logOut: true);
        cell.Update(Two, new PlayerState(4_000, AtTwo));
        Run(cell, 1, F);
        Falls(cell, Two, F);
        cell.Update(Two, new PlayerState(5_000, AtTwo));
        Run(cell, F + 1, F + 20);
        Assert.Contains((Two, new TrialNow((byte)TrialState.Down, 40, (byte)TrialHit.AimedShot)), cell.TrialToTell());

        cell.WindowLeft(Two);
        cell.Tick(F + 21);
        Assert.True(cell.WindowBack(Two));
        cell.Update(Two, new PlayerState(3, AtTwo));
        cell.Tick(F + 22);
        Assert.Contains((Two, new TrialNow((byte)TrialState.Down, 38, (byte)TrialHit.AimedShot)), cell.TrialToTell());
        Run(cell, F + 23, F + Up);

        Assert.Equal(new PutBack(3, FightCar.PlaceFor(1)), Assert.Single(cell.RisenToTell()).Place);
    }

    // The host saves it in the turn its window is first heard from there, and once.
    [Fact]
    public void WhoIsHeardFromItsStartIsSaidOnce()
    {
        var start = FightCar.PlaceFor(1);
        var cell = Pair();
        Run(cell, 1, F);
        cell.Update(Two, new PlayerState(10, AtTwo));
        Falls(cell, Two, F);
        Run(cell, F + 1, F + Up);
        cell.RisenToTell();
        cell.Update(Two, new PlayerState(100, AtTwo));
        Assert.Empty(cell.HeardFromTheirStart());

        cell.Update(Two, new PlayerState(101, start));
        cell.Update(Two, new PlayerState(102, start));

        Assert.Equal([Two], cell.HeardFromTheirStart());
        cell.Update(Two, new PlayerState(103, start));
        Assert.Empty(cell.HeardFromTheirStart());
    }

    // What is wrong two seconds after one who fell this far from its start stood up, or in the two seconds after; nothing when all is well.
    private static string StandsUpAndIsLetBe(int cm, int delayMs, PlayerIs player)
    {
        var start = FightCar.PlaceFor(1);
        var runs = player is PlayerIs.Running or PlayerIs.RunningOn;
        var cell = Pair(at: start with { ZCm = start.ZCm + cm + (runs ? 800 : 0) });
        var client = new SimulatedClient(PlaceOf(cell, Two), delayMs) { Walks = runs ? (0, -800) : (0, 0) };
        long? upAt = null;
        for (var look = 0; ; look++)
        {
            var now = look * 1000L / SimulatedClient.LooksPerSecond;
            if (now > upAt + 4_000)
            {
                return client.PutBackAtMs.Any(p => p > upAt + 2_000) ? $"put back {client.PutBackAtMs.Count} times" : string.Empty;
            }

            // A turn of the server: what has come, the tick, and what is told. Whoever stands up is told where, before all else.
            if (now % TurnClock.TurnMilliseconds == 0)
            {
                foreach (var state in client.Arrived(now))
                {
                    cell.Update(Two, state, out var refusal);
                    if (refusal?.PutBack is { } back)
                    {
                        client.Tell(back, now);
                    }
                }

                var you = cell.Tick(cell.Turn + 1).Single(t => t.PlayerId == Two).Message;
                var risen = cell.RisenToTell().Where(r => r.PlayerId == Two).ToList();
                if (upAt is null && Of(cell, Two) == Condition.Fresh)
                {
                    upAt = now;
                    client.Walks = player == PlayerIs.WalkingOff ? (-600, 0) : player == PlayerIs.RunningOn ? client.Walks : (0, 0);
                }

                if ((now == upAt) != (risen.Count == 1))
                {
                    return $"told {risen.Count} times where it stands, {now - upAt} ms after it stood up";
                }

                foreach (var (_, up, place) in risen)
                {
                    client.Tell(up, now);
                    client.Tell(place, now);
                }

                foreach (var (_, trial) in cell.TrialToTell().Where(t => t.PlayerId == Two))
                {
                    client.Tell(trial, now);
                }

                client.Tell(you, now);
                if (Of(cell, Two) == AlmostDown && cell.Turn >= 5 && PlaceOf(cell, Two).ZCm <= start.ZCm + cm)
                {
                    Falls(cell, Two, cell.Turn);
                }

                var (has, sent) = (PlaceOf(cell, Two), cell.SaveOf(Two)!.LastTurn is { } last ? client.Sent[last] : default);
                if (now >= upAt + 2_000 && (has != sent || (player is PlayerIs.Still or PlayerIs.Running && has != start) || (player == PlayerIs.WalkingOff && has.ZCm != start.ZCm)))
                {
                    return $"{now - upAt} ms after it stood up the server has it at {has}, and it was at {sent}";
                }
            }

            client.Look(now);
        }
    }

    private static Cell New(bool logOut = false) => new(Ground.SmallWorld) { Car = true, LogOut = logOut, Trial = new TrialWorld(FightCar.Trial!, FightCar.PlaceFor) };

    // Player 1, and 5 m from it player 2, one shot from its fall.
    private static Cell Pair(State? at = null, bool logOut = false)
    {
        var two = at ?? AtTwo;
        var cell = New(logOut);
        cell.Join(One, at is null ? AtOne : two with { XCm = two.XCm - 500 }, "abc", 1);
        cell.Join(Two, two, "abc", 2, condition: AlmostDown);
        return cell;
    }

    private static void Run(Cell cell, uint first, uint last)
    {
        for (var turn = first; turn <= last; turn++)
        {
            cell.Tick(turn);
        }
    }

    // The same, and player 2 goes in none of them.
    private static void StaysTo(Cell cell, uint first, uint last)
    {
        for (var turn = first; turn <= last; turn++)
        {
            cell.Tick(turn);
            Assert.True(cell.Leaving(turn).Count == 0, $"somebody goes at turn {turn}");
        }
    }

    // A lock and a shot, with which the target falls. The turn it falls in.
    private static uint ShootsDown(Cell cell, int shooter, int target)
    {
        cell.Tick(1);
        Assert.Equal(target, cell.Mark(shooter, cell.Turn));
        Run(cell, 2, 200);
        Assert.Equal(Down, cell.Fire(shooter)!.Condition);
        return 200;
    }

    // A shot from somebody on another cell server, which does this harm in this turn and is not seen again.
    private static Condition Hits(Cell cell, int target, uint turn, int damage, params Other[] beside)
    {
        Assert.Equal(turn, cell.Turn);
        var shot = Assert.Single(cell.SetShadows(2, [new Other(FromAfar + target, new State(-120_000, -30_000, 0), ShotTarget: target, ShotDamage: damage, ShotTurn: turn), .. beside], turn));
        cell.SetShadows(2, beside, turn);
        return shot.Condition!.Value;
    }

    // It is shot down in this turn, whatever it had left.
    private static void Falls(Cell cell, int target, uint turn)
    {
        for (var shot = 0u; Of(cell, target) != Down; shot++)
        {
            Assert.True(shot < 5);
            cell.SetShadows(2, [new Other(FromAfar + 10 + target, new State(-120_000, -30_000, 0), ShotTarget: target, ShotDamage: 100, ShotTurn: turn - shot)], turn);
        }

        cell.SetShadows(2, [], turn);
    }

    private static State PlaceOf(Cell cell, int player) => cell.Members.Single(m => m.PlayerId == player).State;

    private static Condition Of(Cell cell, int player) => cell.Copies.Where(c => c.PlayerId == player).Select(c => new Condition(c.Suit, (BodyState)c.Body)).Single();

    private static HandOver On(Cell cell, int player) => cell.SaveOf(player)!;

    private static (State, Condition)[] Both(Cell cell) => [.. cell.Copies.Select(c => (c.State, new Condition(c.Suit, (BodyState)c.Body)))];

    private static Other[] Others(IReadOnlyList<(int PlayerId, WorldState Message)> told, int player) => told.Single(t => t.PlayerId == player).Message.Others;

    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        return Preset.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "cluster", "presets", "fight-car.json")));
    }
}
