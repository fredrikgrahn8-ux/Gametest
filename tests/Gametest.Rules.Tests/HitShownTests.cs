namespace Gametest.Rules.Tests;

public class HitShownTests
{
    private readonly HitShown shown = new(1_000);

    [Fact]
    public void AHitAndBeingDownAreToBeSeenAtOnce()
    {
        Assert.True(shown.Strikes(12, isDown: false, 0));
        Assert.True(shown.Strikes(0, isDown: true, 0));
        Assert.False(shown.Strikes(0, isDown: false, 0));
    }

    [Fact]
    public void TheLineGoesOnceWhenItsTimeIsOver()
    {
        _ = shown.Strikes(12, isDown: false, 5_000);
        Assert.False(shown.Goes(5_999, isSeen: true));
        Assert.True(shown.Goes(6_000, isSeen: true));
        Assert.False(shown.Goes(6_001, isSeen: true));
    }

    [Fact]
    public void ItsTimeBeginsWhenItCanBeRead()
    {
        _ = shown.Strikes(12, isDown: false, 5_000);
        Assert.False(shown.Goes(9_000, isSeen: false));
        Assert.False(shown.Goes(9_999, isSeen: true));
        Assert.True(shown.Goes(10_000, isSeen: true));
    }

    [Fact]
    public void ANewHitBeginsItAnew()
    {
        _ = shown.Strikes(12, isDown: false, 5_000);
        _ = shown.Strikes(0, isDown: false, 5_400);
        _ = shown.Strikes(3, isDown: false, 5_900);
        Assert.False(shown.Goes(6_500, isSeen: true));
        Assert.True(shown.Goes(6_900, isSeen: true));
    }

    [Fact]
    public void WithoutAHitThereIsNoLine() => Assert.False(shown.Goes(5_000, isSeen: true));
}
