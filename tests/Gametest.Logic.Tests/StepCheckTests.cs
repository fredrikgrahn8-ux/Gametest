using Gametest.Logic.Things;

namespace Gametest.Logic.Tests;

public class StepCheckTests
{
    private const int TurnsPerSecond = 10;

    private static readonly Obstacle[] NoObstacles = [];

    private static readonly Ground World = Ground.SmallWorld;

    // A passable point with passable points 1 cm .. 2000 cm east of it, found by scanning the valley floor.
    private static readonly (int X, int Z) Start = FindRun(2000);

    private static readonly (int X, int Z, int ToX) Cross = FindCross();

    private static readonly (int X, int Z) Edge = FindEdge();

    private static (int X, int Z, int ToX) FindCross()
    {
        for (var x = -143_100; x < 190_000; x += 53)
        {
            for (var z = -67_000; z < 190_000; z += 59)
            {
                if (!World.Passable(x, z) || World.Passable(x + 100, z))
                {
                    continue;
                }

                for (var d = 200; d <= 300; d += 100)
                {
                    if (World.Passable(x + d, z))
                    {
                        return (x, z, x + d);
                    }
                }
            }
        }

        throw new InvalidOperationException("no crossing in the small world");
    }

    private static (int X, int Z) FindEdge()
    {
        for (var x = -190_000; x < 190_000; x += 53)
        {
            for (var z = -112_000; z < 190_000; z += 59)
            {
                if (World.Passable(x, z) && !World.Passable(x + 100, z))
                {
                    return (x, z);
                }
            }
        }

        throw new InvalidOperationException("no shore in the small world");
    }

    private static (int X, int Z) FindRun(int lengthCm)
    {
        for (var x = -190_000; x < 190_000; x += 997)
        {
            for (var z = -110_000; z < 190_000; z += 991)
            {
                if (RunIsPassable(x, z, lengthCm))
                {
                    return (x, z);
                }
            }
        }

        throw new InvalidOperationException("no passable run in the small world");
    }

    private static bool RunIsPassable(int x, int z, int lengthCm)
    {
        for (var d = 0; d <= lengthCm; d += 10)
        {
            if (!World.Passable(x + d, z))
            {
                return false;
            }
        }

        return true;
    }

    private static StepVerdict East(int distanceCm, uint turns, IReadOnlyList<Obstacle>? obstacles = null) =>
        StepCheck.Check(World, Start.X, Start.Z, Start.X + distanceCm, Start.Z, turns, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, obstacles ?? NoObstacles);

    [Fact]
    public void AStepAtRunSpeedOnTheValleyFloorIsTaken()
    {
        Assert.True(World.Passable(Start.X, Start.Z));
        Assert.True(World.Passable(Start.X + 80, Start.Z));
        Assert.Equal(StepVerdict.Taken, East(80, 1));
    }

    [Fact]
    public void AStepJustInsideTheMarginIsTaken() => Assert.Equal(StepVerdict.Taken, East(100, 1));

    [Fact]
    public void AStepJustOverTheMarginIsTooFast() => Assert.Equal(StepVerdict.TooFast, East(101, 1));

    [Fact]
    public void AStepOverManyTurnsIsJudgedByItsAverageSpeed() => Assert.Equal(StepVerdict.Taken, East(400, 5));

    [Fact]
    public void ZeroElapsedTurnsIsStale() => Assert.Equal(StepVerdict.Stale, East(0, 0));

    [Fact]
    public void StandingStillIsTaken() => Assert.Equal(StepVerdict.Taken, East(0, 1));

    [Fact]
    public void AStepThatCrossesImpassableGroundIsRefusedEvenIfItEndsPassable()
    {
        Assert.True(World.Passable(Cross.X, Cross.Z));
        Assert.True(World.Passable(Cross.ToX, Cross.Z));
        Assert.False(World.Passable(Cross.X + 100, Cross.Z));
        Assert.Equal(StepVerdict.Impassable, StepCheck.Check(World, Cross.X, Cross.Z, Cross.ToX, Cross.Z, 5, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));
    }

    [Fact]
    public void AStepThatEndsOnImpassableGroundIsRefused()
    {
        Assert.True(World.Passable(Edge.X, Edge.Z));
        Assert.False(World.Passable(Edge.X + 100, Edge.Z));
        Assert.Equal(StepVerdict.Impassable, StepCheck.Check(World, Edge.X, Edge.Z, Edge.X + 100, Edge.Z, 1, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));
    }

    [Fact]
    public void StandingStillOnImpassableGroundIsRefused() =>
        Assert.Equal(StepVerdict.Impassable, StepCheck.Check(World, Edge.X + 100, Edge.Z, Edge.X + 100, Edge.Z, 1, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));

    [Fact]
    public void AStepIntoABoxIsBlocked()
    {
        Obstacle[] box = [new Obstacle(Start.X + 70, Start.Z - 5, Start.X + 90, Start.Z + 5)];
        Assert.Equal(StepVerdict.Blocked, East(80, 1, box));
    }

    [Fact]
    public void AStepPastABoxIsTaken()
    {
        Obstacle[] box = [new Obstacle(Start.X + 40, Start.Z + 200, Start.X + 60, Start.Z + 300)];
        Assert.Equal(StepVerdict.Taken, East(80, 1, box));
    }

    [Theory]
    [InlineData(0L, 0L)]
    [InlineData(1L, 1L)]
    [InlineData(10_000L, 1L)]
    [InlineData(10_001L, 2L)]
    [InlineData(40_000L, 2L)]
    [InlineData(40_001L, 3L)]
    [InlineData(640_000L, 8L)]
    public void SamplesAreTheDistanceOverAHundredRoundedUp(long distanceSquared, long expected) =>
        Assert.Equal(expected, StepCheck.SampleCount(distanceSquared));

    [Theory]
    [InlineData(1000, 90, 1, 3, 1030)]
    [InlineData(1000, 90, 3, 3, 1090)]
    [InlineData(1000, -90, 2, 3, 940)]
    [InlineData(-500, 7, 1, 2, -497)]
    public void SamplesAreEvenlySpacedFromTheStartToTheEnd(int start, long delta, long i, long n, int expected) =>
        Assert.Equal(expected, StepCheck.SampleAt(start, delta, i, n));

    [Fact]
    public void ADiagonalStepIsJudgedByItsLengthAcrossBothAxes()
    {
        // 70 by 70 is 99 cm, inside 100 cm a turn; 72 by 72 is 101.8 cm, outside.
        Assert.Equal(StepVerdict.Taken, StepCheck.Check(World, Start.X, Start.Z, Start.X + 70, Start.Z + 70, 1, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));
        Assert.Equal(StepVerdict.TooFast, StepCheck.Check(World, Start.X, Start.Z, Start.X + 72, Start.Z + 72, 1, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));
    }

    [Fact]
    public void ABoxOnTheLineIsFoundWhenSeveralSamplesAreInsideIt()
    {
        Obstacle[] box = [new Obstacle(Start.X + 50, Start.Z - 5, Start.X + 250, Start.Z + 5)];
        Assert.Equal(StepVerdict.Blocked, East(300, 3, box));
    }

    [Fact]
    public void ABoxOnlyAtTheEndPointBlocks()
    {
        Obstacle[] box = [new Obstacle(Start.X + 100, Start.Z, Start.X + 100, Start.Z)];
        Assert.Equal(StepVerdict.Blocked, East(100, 1, box));
    }

    [Fact]
    public void AStepAlongZSamplesTheLineAlongZ()
    {
        var found = false;
        var x = 0;
        var z = 0;
        for (var cz = Start.Z; cz < Start.Z + 5000 && !found; cz += 7)
        {
            found = World.Passable(Start.X, cz) && World.Passable(Start.X, cz + 100) && World.Passable(Start.X, cz + 200);
            (x, z) = (Start.X, cz);
        }

        Assert.True(found);
        Obstacle[] box = [new Obstacle(x - 5, z + 95, x + 5, z + 105)];
        Assert.Equal(StepVerdict.Blocked, StepCheck.Check(World, x, z, x, z + 200, 2, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, box));
        Obstacle[] elsewhere = [new Obstacle(x + 20, z + 95, x + 30, z + 105)];
        Assert.Equal(StepVerdict.Taken, StepCheck.Check(World, x, z, x, z + 200, 2, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, elsewhere));
    }

    [Fact]
    public void TheSpeedLimitIsTheTopSpeedWithItsMargin()
    {
        Assert.Equal(800, StepCheck.TopSpeedCmPerSecond);
        Assert.Equal(25, StepCheck.SpeedMarginPercent);
        Assert.Equal(1000, StepCheck.LimitCmPerSecond);
        Assert.Equal(100, StepCheck.SampleEveryCm);
        Assert.Equal(50u, StepCheck.MaxStepClientTurns);
    }

    [Fact]
    public void AStepAcrossTheWholeIntRangeIsNotTaken()
    {
        Assert.Equal(StepVerdict.TooFast, StepCheck.Check(World, int.MinValue, 0, int.MaxValue, 0, uint.MaxValue, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));
        Assert.Equal(StepVerdict.TooFast, StepCheck.Check(World, int.MinValue, int.MinValue, int.MaxValue, int.MaxValue, uint.MaxValue, int.MaxValue, StepCheck.TopSpeedCmPerSecond, NoObstacles));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ATurnRateOfZeroOrLessIsRefused(int turnsPerSecond) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => StepCheck.Check(World, 0, 0, 0, 0, 1, turnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));

    [Fact]
    public void ALongWaitDoesNotBuyALongerStep()
    {
        // 50 turns at 10 a second is 5 s, so 5000 cm is the most; a wait of 1000 turns buys no more.
        Assert.Equal(StepVerdict.TooFast, East(5001, 1000));
        Assert.Equal(StepVerdict.TooFast, East(60_000, uint.MaxValue));
    }

    [Fact]
    public void AStartInsideAnObstacleIsNotBlocked()
    {
        Obstacle[] box = [new Obstacle(Start.X - 20, Start.Z - 20, Start.X + 20, Start.Z + 20)];
        Assert.Equal(StepVerdict.Taken, East(80, 1, box));
    }

    [Fact]
    public void StaleComesBeforeTooFast() =>
        Assert.Equal(StepVerdict.Stale, StepCheck.Check(World, 0, 0, 100_000, 0, 0, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));

    [Fact]
    public void TooFastComesBeforeImpassable() =>
        Assert.Equal(StepVerdict.TooFast, StepCheck.Check(World, Edge.X, Edge.Z, Edge.X + 150, Edge.Z, 1, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));

    [Fact]
    public void ImpassableComesBeforeBlockedWhenTheBadGroundIsFirst()
    {
        Obstacle[] box = [new Obstacle(Cross.ToX - 5, Cross.Z - 5, Cross.ToX + 5, Cross.Z + 5)];
        Assert.Equal(StepVerdict.Impassable, StepCheck.Check(World, Cross.X, Cross.Z, Cross.ToX, Cross.Z, 5, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, box));
    }

    [Fact]
    public void ANullGroundOrObstacleListIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => StepCheck.Check(null!, 0, 0, 0, 0, 1, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));
        Assert.Throws<ArgumentNullException>(() => StepCheck.Check(World, 0, 0, 0, 0, 1, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, null!));
    }

    [Theory]
    [InlineData(10, 20, true)]
    [InlineData(100, 200, true)]
    [InlineData(55, 120, true)]
    [InlineData(9, 120, false)]
    [InlineData(101, 120, false)]
    [InlineData(55, 19, false)]
    [InlineData(55, 201, false)]
    [InlineData(5, 120, false)]
    [InlineData(55, 300, false)]
    public void AnObstacleContainsItsEdgesAndNothingOutside(int x, int z, bool inside) =>
        Assert.Equal(inside, new Obstacle(10, 20, 100, 200).Contains(x, z));

    [Theory]
    [InlineData(800, 1000)]
    [InlineData(692, 865)]
    [InlineData(680, 850)]
    public void TheLimitIsTheTopSpeedWithItsMargin(int top, int limit) => Assert.Equal(limit, StepCheck.LimitFor(top));

    [Fact]
    public void TheLimitConstantIsTheLimitForTheTopSpeed() =>
        Assert.Equal(StepCheck.LimitCmPerSecond, StepCheck.LimitFor(StepCheck.TopSpeedCmPerSecond));

    [Fact]
    public void ALoadedMoverIsHeldToItsOwnLowerLimit()
    {
        // 15 client turns at 15 a second is one second, so the limit is the distance in centimetres; the speed is judged
        // before the ground, so a step just inside the limit is anything but TooFast.
        Assert.NotEqual(StepVerdict.TooFast, StepCheck.Check(World, Start.X, Start.Z, Start.X + 865, Start.Z, 15, 15, 692, NoObstacles));
        Assert.Equal(StepVerdict.TooFast, StepCheck.Check(World, Start.X, Start.Z, Start.X + 866, Start.Z, 15, 15, 692, NoObstacles));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(801)]
    public void ATopSpeedOutsideOneToTheTopIsRefused(int top) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => StepCheck.Check(World, 0, 0, 0, 0, 1, TurnsPerSecond, top, NoObstacles));

    [Fact]
    public void TheLimitOfAFullyLoadedRunnerIsNotBelowTheRunSpeed() =>
        Assert.True(StepCheck.LimitFor(CarriedLoad.SpeedCmPerSecond(FootSpeeds.RunCmPerSecond, Backpack.MaxWeightG)) >= FootSpeeds.RunCmPerSecond);

    private const int TakeUpTurnsPerSecond = 15;

    private static readonly (int X, int Z) LongRun = FindRun(19_500);

    private static StepVerdict TakeUp(int distanceCm, uint turns, uint maxClientTurns) =>
        StepCheck.Check(World, LongRun.X, LongRun.Z, LongRun.X + distanceCm, LongRun.Z, turns, TakeUpTurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles, maxClientTurns);

    [Fact]
    public void ATakeUpStepMayCoverTheSecondsSinceTheSave()
    {
        Assert.Equal(StepVerdict.Taken, TakeUp(4500, 135, 300));
        Assert.Equal(
            StepVerdict.TooFast,
            StepCheck.Check(World, LongRun.X, LongRun.Z, LongRun.X + 4500, LongRun.Z, 135, TakeUpTurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles));
    }

    [Fact]
    public void ATakeUpStepIsCreditedWithAtMostItsLongest()
    {
        Assert.Equal(StepVerdict.TooFast, TakeUp(21_000, 400, 300));
        Assert.Equal(StepVerdict.Taken, TakeUp(19_500, 400, 300));
    }

    [Fact]
    public void ATakeUpStepStillSamplesTheGround()
    {
        Assert.True(World.Passable(Edge.X, Edge.Z));
        Assert.False(World.Passable(Edge.X + 100, Edge.Z));
        Assert.Equal(
            StepVerdict.Impassable,
            StepCheck.Check(World, Edge.X - 4400, Edge.Z, Edge.X + 100, Edge.Z, 135, TakeUpTurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles, 300));
    }

    [Theory]
    [InlineData(0u, true)]
    [InlineData(1u, false)]
    [InlineData(300u, false)]
    [InlineData(301u, true)]
    public void TheLongestIsFromOneToThreeHundred(uint longest, bool throws)
    {
        Action check = () => _ = StepCheck.Check(World, 0, 0, 0, 0, 1, TakeUpTurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles, longest);
        if (throws)
        {
            Assert.Throws<ArgumentOutOfRangeException>(check);
        }
        else
        {
            check();
        }
    }

    [Fact]
    public void FiftyIsTheOldCheck()
    {
        (int Distance, uint Turns)[] steps = [(80, 1), (101, 1), (0, 0)];
        foreach (var (distance, turns) in steps)
        {
            Assert.Equal(
                StepCheck.Check(World, Start.X, Start.Z, Start.X + distance, Start.Z, turns, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles),
                StepCheck.Check(World, Start.X, Start.Z, Start.X + distance, Start.Z, turns, TurnsPerSecond, StepCheck.TopSpeedCmPerSecond, NoObstacles, 50));
        }
    }

    [Fact]
    public void TheLongestTakeUpIsTwentySeconds()
    {
        Assert.Equal(300u, StepCheck.LongestTakeUpClientTurns);
        Assert.Equal(20u, StepCheck.LongestTakeUpClientTurns / 15);
    }
}
