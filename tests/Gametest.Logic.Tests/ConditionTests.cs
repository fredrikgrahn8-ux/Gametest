using Gametest.Logic;
using Xunit;

namespace Gametest.Logic.Tests;

public class ConditionTests
{
    [Fact]
    public void FreshIsFullSuitAndHealthy()
    {
        Assert.Equal(100, Condition.Fresh.Suit);
        Assert.Equal(BodyState.Healthy, Condition.Fresh.Body);
    }

    [Fact]
    public void HitsWearTheSuitThenTheBody()
    {
        var c = Condition.Fresh.Hit(40);
        Assert.Equal(new Condition(60, BodyState.Healthy), c);
        c = c.Hit(40);
        Assert.Equal(new Condition(20, BodyState.Healthy), c);
        c = c.Hit(40);
        Assert.Equal(new Condition(0, BodyState.Healthy), c);
        c = c.Hit(40);
        Assert.Equal(new Condition(0, BodyState.Damaged), c);
        c = c.Hit(40);
        Assert.Equal(new Condition(0, BodyState.Downed), c);
        c = c.Hit(40);
        Assert.Equal(new Condition(0, BodyState.Downed), c);
    }

    [Fact]
    public void AHitOfZeroChangesNothing()
    {
        Assert.Equal(Condition.Fresh, Condition.Fresh.Hit(0));
        var bare = new Condition(0, BodyState.Healthy);
        Assert.Equal(bare, bare.Hit(0));
        var damaged = new Condition(0, BodyState.Damaged);
        Assert.Equal(damaged, damaged.Hit(0));
    }

    [Fact]
    public void ASmallHitOnABareSuitStillHurtsTheBody() =>
        Assert.Equal(new Condition(0, BodyState.Damaged), new Condition(0, BodyState.Healthy).Hit(1));

    [Fact]
    public void ASuitExactlyUsedUpStaysHealthy() =>
        Assert.Equal(new Condition(0, BodyState.Healthy), new Condition(40, BodyState.Healthy).Hit(40));

    [Fact]
    public void ADownedPlayerWithSuitLeftStaysAsIs()
    {
        var c = new Condition(50, BodyState.Downed);
        Assert.Equal(c, c.Hit(10));
    }

    [Fact]
    public void HitRefusesNegativeDamage() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Condition.Fresh.Hit(-1));
}
