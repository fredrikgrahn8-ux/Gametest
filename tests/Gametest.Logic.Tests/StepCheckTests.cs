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
                if (!World.Passable(x, z) || World.Passable(x + 50, z))
                {
                    continue;
                }

                for (var d = 100; d <= 250; d += 50)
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
                if (World.Passable(x, z) && !World.Passable(x + 50, z))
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
        StepCheck.Check(World, Start.X, Start.Z, Start.X + distanceCm, Start.Z, turns, TurnsPerSecond, obstacles ?? NoObstacles);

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
        Assert.False(World.Passable(Cross.X + 50, Cross.Z));
        Assert.Equal(StepVerdict.Impassable, StepCheck.Check(World, Cross.X, Cross.Z, Cross.ToX, Cross.Z, 5, TurnsPerSecond, NoObstacles));
    }

    [Fact]
    public void AStepThatEndsOnImpassableGroundIsRefused()
    {
        Assert.True(World.Passable(Edge.X, Edge.Z));
        Assert.False(World.Passable(Edge.X + 50, Edge.Z));
        Assert.Equal(StepVerdict.Impassable, StepCheck.Check(World, Edge.X, Edge.Z, Edge.X + 50, Edge.Z, 1, TurnsPerSecond, NoObstacles));
    }

    [Fact]
    public void AStepIntoABoxIsBlocked()
    {
        Obstacle[] box = [new Obstacle(Start.X + 40, Start.Z - 5, Start.X + 60, Start.Z + 5)];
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
    [InlineData(2_500L, 1L)]
    [InlineData(2_501L, 2L)]
    [InlineData(10_000L, 2L)]
    [InlineData(10_001L, 3L)]
    [InlineData(160_000L, 8L)]
    public void SamplesAreTheDistanceOverFiftyRoundedUp(long distanceSquared, long expected) =>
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
        Assert.Equal(StepVerdict.Taken, StepCheck.Check(World, Start.X, Start.Z, Start.X + 70, Start.Z + 70, 1, TurnsPerSecond, NoObstacles));
        Assert.Equal(StepVerdict.TooFast, StepCheck.Check(World, Start.X, Start.Z, Start.X + 72, Start.Z + 72, 1, TurnsPerSecond, NoObstacles));
    }

    [Fact]
    public void ABoxOnTheLineIsFoundWhenSeveralSamplesAreInsideIt()
    {
        Obstacle[] box = [new Obstacle(Start.X + 30, Start.Z - 5, Start.X + 90, Start.Z + 5)];
        Assert.Equal(StepVerdict.Blocked, East(100, 1, box));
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
            found = World.Passable(Start.X, cz) && World.Passable(Start.X, cz + 40) && World.Passable(Start.X, cz + 80);
            (x, z) = (Start.X, cz);
        }

        Assert.True(found);
        Obstacle[] box = [new Obstacle(x - 5, z + 35, x + 5, z + 45)];
        Assert.Equal(StepVerdict.Blocked, StepCheck.Check(World, x, z, x, z + 80, 1, TurnsPerSecond, box));
        Obstacle[] elsewhere = [new Obstacle(x + 20, z + 35, x + 30, z + 45)];
        Assert.Equal(StepVerdict.Taken, StepCheck.Check(World, x, z, x, z + 80, 1, TurnsPerSecond, elsewhere));
    }

    [Fact]
    public void ANullGroundOrObstacleListIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => StepCheck.Check(null!, 0, 0, 0, 0, 1, TurnsPerSecond, NoObstacles));
        Assert.Throws<ArgumentNullException>(() => StepCheck.Check(World, 0, 0, 0, 0, 1, TurnsPerSecond, null!));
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
}
