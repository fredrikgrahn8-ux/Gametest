using Gametest.Logic.Fights;

namespace Gametest.Logic.Tests.Fights;

public class FightChanceTests
{
    private const ulong Seed = 20_261_226;
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const FightAbility Fire = FightAbility.CoveringFire;

    private static readonly FightFigures None = FightTestFigures.Ours;
    private static readonly FightFigures Little = None with { HarmVariesPerMille = 5 };
    private static readonly FightFigures Much = None with { HarmVariesPerMille = 350 };

    // The answers were reckoned apart from the code. Another mixing gives others, and then two servers would no longer agree.
    [Theory]
    [InlineData(0xFEDC_BA98_7654_3210, 4_000_000_000, 7, FightAbility.CoveringFire, 1291)]
    [InlineData(Seed, 36_000, int.MaxValue, FightAbility.CoolingPulse, 1005)]
    [InlineData(Seed, 36_000, -1, FightAbility.CoveringFire, 771)]
    public void TheSameThrowIsTheSame(ulong seed, uint turn, int shooter, FightAbility ability, int answer)
    {
        Assert.Equal(answer, FightChance.Of(seed, turn, shooter, ability, Much));
        Assert.Equal(answer, FightChance.Of(seed, turn, shooter, ability, Much));
    }

    [Fact]
    public void EachArgumentCounts()
    {
        var (bySeed, byTurn, byShooter, byAbility) = (0, 0, 0, 0);
        for (var turn = 0u; turn < 200; turn++)
        {
            var thrown = FightChance.Of(Seed, turn, 1, Burst, Much);
            bySeed += FightChance.Of(Seed + 1, turn, 1, Burst, Much) != thrown ? 1 : 0;
            byTurn += FightChance.Of(Seed, turn + 1, 1, Burst, Much) != thrown ? 1 : 0;
            byShooter += FightChance.Of(Seed, turn, 2, Burst, Much) != thrown ? 1 : 0;
            byAbility += FightChance.Of(Seed, turn, 1, Fire, Much) != thrown ? 1 : 0;
        }

        Assert.InRange(bySeed, 150, 200);
        Assert.InRange(byTurn, 150, 200);
        Assert.InRange(byShooter, 150, 200);
        Assert.InRange(byAbility, 150, 200);
    }

    // Each of the eleven is due 909 times.
    [Fact]
    public void ItKeepsWithinItsSpanAndReachesBothEnds()
    {
        var times = new int[11];
        for (var turn = 0u; turn < 10_000; turn++)
        {
            var thrown = FightChance.Of(Seed, turn, 1, Burst, Little);
            Assert.InRange(thrown, 995, 1005);
            times[thrown - 995]++;
        }

        Assert.All(times, often => Assert.InRange(often, 700, 10_000));
    }

    // Both bounds are more than four times what chance itself would sway: the mean by 0.64, the share by 0.22 of 100.
    [Fact]
    public void ItIsFairInTheLong()
    {
        const int Throws = 100_000;
        var (sum, above, aboveAgain) = (0L, 0, 0);
        var before = false;
        for (var turn = 0u; turn < Throws; turn++)
        {
            var thrown = FightChance.Of(Seed, turn, 1, Burst, Much);
            sum += thrown;
            above += before ? 1 : 0;
            aboveAgain += before && thrown > 1000 ? 1 : 0;
            before = thrown > 1000;
        }

        Assert.InRange(sum, 997L * Throws, 1003L * Throws);
        Assert.InRange(aboveAgain * 100L, 49L * above, 51L * above);
        Assert.InRange(above, 1, Throws);
    }

    // A graze is under a third of the span below 1000 and a bite over a third above it. With no span there is only the hit.
    [Fact]
    public void AThirdOfTheThrowsGrazesAndAThirdBites()
    {
        (int Throw, FightHeft Heft)[] edges = [(650, FightHeft.Graze), (883, FightHeft.Graze), (884, FightHeft.Hit), (1116, FightHeft.Hit), (1117, FightHeft.Bite), (1350, FightHeft.Bite)];
        Assert.All(edges, edge => Assert.Equal(edge.Heft, FightChance.HeftOf(edge.Throw, Much)));
        Assert.Equal(FightHeft.Hit, FightChance.HeftOf(1000, None));

        var hefts = Enumerable.Range(650, 701).CountBy(thrown => FightChance.HeftOf(thrown, Much)).ToDictionary();
        Assert.Equal((234, 233, 234), (hefts[FightHeft.Graze], hefts[FightHeft.Hit], hefts[FightHeft.Bite]));
    }

    [Fact]
    public void NothingVariesWithNoSpan()
    {
        for (var turn = 0u; turn < 1000; turn++)
        {
            Assert.Equal(1000, FightChance.Of(Seed, turn, 1, Burst, None));
        }
    }

    // Thrown for every hit of every turn. The first round is not counted: what is made once is made in it.
    [Fact]
    public void ItAllocatesNothing()
    {
        _ = FightChance.Of(Seed, 0, 1, Burst, Little);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = 0;
        for (var turn = 0u; turn < 1000; turn++)
        {
            sum += FightChance.Of(Seed, turn, 1, Burst, Little);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.InRange(sum, 995_000, 1_005_000);
    }
}
