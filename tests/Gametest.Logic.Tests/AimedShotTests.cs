using Gametest.Logic;
using Xunit;

namespace Gametest.Logic.Tests;

public class AimedShotTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(10000, AimedShot.RangeCm);
        Assert.Equal(30, AimedShot.CooldownTurns);
        Assert.Equal(40, AimedShot.MaxDamage);
        Assert.Equal(300, AimedShot.LockLossOnHit);
        Assert.Equal(50, AimedShot.ShowsForTurns);
    }

    [Theory]
    [InlineData(1000, 40)]
    [InlineData(400, 16)]
    [InlineData(500, 20)]
    [InlineData(24, 0)]
    [InlineData(25, 1)]
    [InlineData(0, 0)]
    public void DamageScalesWithQuality(int quality, int expected) =>
        Assert.Equal(expected, AimedShot.Damage(quality));

    [Fact]
    public void DamageRefusesNegative() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => AimedShot.Damage(-1));

    [Theory]
    [InlineData(true, 10000, 30, BodyState.Healthy, true)]
    [InlineData(true, 0, 30, BodyState.Damaged, true)]
    [InlineData(true, 10000, int.MaxValue, BodyState.Healthy, true)]
    [InlineData(false, 100, 100, BodyState.Healthy, false)]
    [InlineData(true, 10001, 100, BodyState.Healthy, false)]
    [InlineData(true, 100, 29, BodyState.Healthy, false)]
    [InlineData(true, 100, 0, BodyState.Healthy, false)]
    [InlineData(true, 100, 100, BodyState.Downed, false)]
    public void CanFireNeedsEveryCondition(bool mark, int dist, int turns, BodyState body, bool expected) =>
        Assert.Equal(expected, AimedShot.CanFire(mark, dist, turns, body));

    [Fact]
    public void CanFireRefusesNegativeInput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AimedShot.CanFire(true, -1, 30, BodyState.Healthy));
        Assert.Throws<ArgumentOutOfRangeException>(() => AimedShot.CanFire(true, 0, -1, BodyState.Healthy));
    }

    [Theory]
    [InlineData(1000, 700)]
    [InlineData(300, 0)]
    [InlineData(200, 0)]
    [InlineData(301, 1)]
    [InlineData(0, 0)]
    public void LockAfterHitLosesThreeHundred(int quality, int expected) =>
        Assert.Equal(expected, AimedShot.LockAfterHit(quality));

    [Fact]
    public void LockAfterHitRefusesNegative() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => AimedShot.LockAfterHit(-1));

    [Theory]
    [InlineData(Movement.Still, 0, Movement.Running)]
    [InlineData(Movement.Still, 49, Movement.Running)]
    [InlineData(Movement.Still, 50, Movement.Still)]
    [InlineData(Movement.Walking, 49, Movement.Running)]
    [InlineData(Movement.Walking, 50, Movement.Walking)]
    [InlineData(Movement.Walking, int.MaxValue, Movement.Walking)]
    public void ShownIsRunningFiftyTurnsAfterAShot(Movement measured, int turns, Movement expected) =>
        Assert.Equal(expected, AimedShot.Shown(measured, turns));

    [Fact]
    public void ShownRefusesNegative() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => AimedShot.Shown(Movement.Still, -1));
}
