using Gametest.Logic.Fights;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FightLockTests
{
    private static readonly FightFigures F = FightTestFigures.Ours;

    [Fact]
    public void ALockGrowsFasterOnOneWhoShows()
    {
        Assert.Equal(800, FightLock.Grown(0, FightSight.Clear, true, 1, F));
        Assert.Equal(200, FightLock.Grown(0, FightSight.Clear, false, 1, F));
    }

    [Fact]
    public void ALockGrowsForEveryTurnThatHasPassed()
    {
        Assert.Equal(2_400, FightLock.Grown(0, FightSight.Clear, true, 3, F));
        Assert.Equal(700, FightLock.Grown(700, FightSight.Clear, true, 0, F));
        Assert.Equal(10_000, FightLock.Grown(9_900, FightSight.Clear, true, uint.MaxValue, F));
    }

    [Fact]
    public void ALockIsKeptWithoutSightAndGoesWithItsTarget()
    {
        Assert.Equal(5_000, FightLock.Grown(5_000, FightSight.Still, true, 9, F));
        Assert.Equal(0, FightLock.Grown(5_000, FightSight.Gone, true, 0, F));
    }

    [Fact]
    public void AHitCostsLock()
    {
        Assert.Equal(500, FightLock.AfterHit(1_000, 100, F));
        Assert.Equal(0, FightLock.AfterHit(100, 100, F));
        Assert.Equal(1_000, FightLock.AfterHit(1_000, 0, F));
        Assert.Equal(0, FightLock.AfterHit(10_000, int.MaxValue, F));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_001)]
    public void ALockThatIsNoneIsRefused(int now)
    {
        Named("now", Assert.Throws<ArgumentOutOfRangeException>(() => FightLock.Grown(now, FightSight.Gone, true, 1, F)));
        Named("now", Assert.Throws<ArgumentOutOfRangeException>(() => FightLock.AfterHit(now, 0, F)));
    }

    [Fact]
    public void WhatIsNoSightAndNoHarmIsRefused()
    {
        Named("sight", Assert.Throws<ArgumentOutOfRangeException>(() => FightLock.Grown(0, (FightSight)3, true, 1, F)));
        Named("harmTenths", Assert.Throws<ArgumentOutOfRangeException>(() => FightLock.AfterHit(0, -1, F)));
    }
}
