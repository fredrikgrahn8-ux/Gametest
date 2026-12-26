using Gametest.Logic.Fights;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FightHarmTests
{
    private static readonly FightFigures F = FightTestFigures.Ours;
    private static readonly FightAbilityFigures Burst = F.Of(FightAbility.ControlledBurst)!;
    private static readonly FightAbilityFigures Fire = F.Of(FightAbility.CoveringFire)!;

    [Fact]
    public void TheLockTheHeatAndWhatGetsThereCount()
    {
        Assert.Equal(105, FightHarm.Of(Burst, 5_000, 0, 0, FightShare.Whole, F));
        Assert.Equal(78, FightHarm.Of(Burst, 10_000, 0, 0, FightShare.Whole.Times(370), F));       // 77.7
        Assert.Equal(91, FightHarm.Of(Burst, 9_000, 7_000, 0, FightShare.Whole.Times(600), F));    // 90.72
        Assert.Equal(0, FightHarm.Of(Burst, 0, 0, 0, FightShare.Whole, F));
    }

    [Fact]
    public void OnlyAHeavyIsWorthMoreAndOnlyOnOneOverheated()
    {
        Assert.Equal(1250, FightHarm.Of(Fire, 10_000, 0, 6_000, FightShare.Whole, F));
        Assert.Equal(1000, FightHarm.Of(Fire, 10_000, 0, 5_999, FightShare.Whole, F));
        Assert.Equal(210, FightHarm.Of(Burst, 10_000, 0, 6_000, FightShare.Whole, F));
    }

    // The lock, the heat of the one who shoots, the heat of the one hit and what gets there.
    [Fact]
    public void AllFourCountAtOnce() => Assert.Equal(540, FightHarm.Of(Fire, 9_000, 7_000, 6_000, FightShare.Whole.Times(600), F));

    // Rounded once: were the harm rounded before the throw, they would be 123 and 73.
    [Fact]
    public void AThrowIsOneMoreFactor()
    {
        Assert.Equal(122, FightHarm.Of(Burst, 9_000, 7_000, 0, FightShare.Whole.Times(1350).Times(600), F));   // 122.472
        Assert.Equal(74, FightHarm.Of(Burst, 9_000, 0, 0, FightShare.Whole.Times(650).Times(600), F));         // 73.71
    }

    [Fact]
    public void AShotThatGetsNowhereDoesNothing()
    {
        Assert.Equal(0, FightHarm.Of(Fire, 10_000, 0, 6_000, FightShare.Whole.Times(0), F));
        Assert.Equal(0, FightHarm.Of(Fire, 10_000, 0, 6_000, default, F));
    }

    [Fact]
    public void TheSameShotFromTheSamePlaceAlwaysDoesTheSame()
    {
        for (var i = 0; i < 1000; i++)
        {
            Assert.Equal(91, FightHarm.Of(Burst, 9_000, 7_000, 0, FightShare.Whole.Times(600), F));
        }
    }

    [Fact]
    public void WhatTheSuitCannotTakeGoesIntoTheBody()
    {
        Assert.Equal((1700, 500), FightHarm.Taken(2000, 500, 300));
        Assert.Equal((0, 500), FightHarm.Taken(300, 500, 300));
        Assert.Equal((0, 300), FightHarm.Taken(100, 500, 300));
        Assert.Equal((0, 0), FightHarm.Taken(100, 50, 300));
        Assert.Equal((100, 50), FightHarm.Taken(100, 50, 0));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_001)]
    public void ALockOrAHeatThatIsNoneIsRefused(int value)
    {
        Named("lockNow", Assert.Throws<ArgumentOutOfRangeException>(() => FightHarm.Of(Burst, value, 0, 0, FightShare.Whole, F)));
        Named("shooterHeat", Assert.Throws<ArgumentOutOfRangeException>(() => FightHarm.Of(Burst, 0, value, 0, FightShare.Whole, F)));
        Named("targetHeat", Assert.Throws<ArgumentOutOfRangeException>(() => FightHarm.Of(Burst, 0, 0, value, FightShare.Whole, F)));
    }

    [Fact]
    public void LessThanNothingIsRefused()
    {
        Named("suitTenths", Assert.Throws<ArgumentOutOfRangeException>(() => FightHarm.Taken(-1, 0, 0)));
        Named("bodyTenths", Assert.Throws<ArgumentOutOfRangeException>(() => FightHarm.Taken(0, -1, 0)));
        Named("harmTenths", Assert.Throws<ArgumentOutOfRangeException>(() => FightHarm.Taken(0, 0, -1)));
    }
}
