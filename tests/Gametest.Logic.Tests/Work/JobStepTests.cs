using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class JobStepTests
{
    private static WorkStep Make(string name, int seconds) => new(name, seconds, 1, 1);

    [Fact]
    public void TheThreeWaysShareTheNameAndAreFoundByWay()
    {
        var fast = Make("x", 1);
        var quiet = Make("x", 2);
        var safe = Make("x", 3);
        var step = new JobStep(fast, quiet, safe);
        Assert.Equal("x", step.Name);
        Assert.Same(fast, step.In(WorkWay.Fast));
        Assert.Same(quiet, step.In(WorkWay.Quiet));
        Assert.Same(safe, step.In(WorkWay.Safe));
    }

    [Fact]
    public void DifferentNamesThrow()
    {
        var ex = Assert.Throws<ArgumentException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("y", 1)));
        Assert.Contains("share a name", ex.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => new JobStep(Make("x", 1), Make("y", 1), Make("x", 1)));
        Assert.Throws<ArgumentException>(() => new JobStep(Make("y", 1), Make("x", 1), Make("x", 1)));
    }

    [Fact]
    public void ANullWayThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new JobStep(null!, Make("x", 1), Make("x", 1)));
        Assert.Throws<ArgumentNullException>(() => new JobStep(Make("x", 1), null!, Make("x", 1)));
        Assert.Throws<ArgumentNullException>(() => new JobStep(Make("x", 1), Make("x", 1), null!));
    }

    [Fact]
    public void ANotAWayThrows()
    {
        var step = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1));
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => step.In((WorkWay)3));
        Assert.Contains("not a way", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FastHasThePriceAndTheOthersNone()
    {
        var step = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), 100);
        Assert.Equal(100, step.FastOre);
        Assert.Equal(100, step.OreLost(WorkWay.Fast));
        Assert.Equal(0, step.OreLost(WorkWay.Quiet));
        Assert.Equal(0, step.OreLost(WorkWay.Safe));
    }

    [Fact]
    public void ANegativePriceThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), -1));

    [Fact]
    public void AStepWithoutAPriceCostsNothing()
    {
        var step = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1));
        Assert.Equal(0, step.OreLost(WorkWay.Fast));
        Assert.Equal(0, step.OreLost(WorkWay.Quiet));
        Assert.Equal(0, step.OreLost(WorkWay.Safe));
    }

    [Fact]
    public void ThePriceOfANotWayThrows()
    {
        var step = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), 5);
        Assert.Throws<ArgumentOutOfRangeException>(() => step.OreLost((WorkWay)99));
    }

    [Fact]
    public void AStepNeedsOneOrTwoHands()
    {
        Assert.Equal(1, new JobStep(Make("x", 1), Make("x", 1), Make("x", 1)).Hands);
        Assert.Equal(1, new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), Hands: 1).Hands);
        Assert.Equal(2, new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), 5, 2).Hands);
        Assert.Throws<ArgumentOutOfRangeException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), Hands: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), Hands: 3));
    }

    [Fact]
    public void OnlyTheFastWayOfAnAnchoredStepHasOneAnchor()
    {
        var anchored = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), FastOneAnchor: true);
        Assert.True(anchored.OneAnchor(WorkWay.Fast));
        Assert.False(anchored.OneAnchor(WorkWay.Quiet));
        Assert.False(anchored.OneAnchor(WorkWay.Safe));
        var plain = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1));
        Assert.False(plain.OneAnchor(WorkWay.Fast));
        Assert.False(plain.OneAnchor(WorkWay.Quiet));
        Assert.False(plain.OneAnchor(WorkWay.Safe));
        Assert.Throws<ArgumentOutOfRangeException>(() => anchored.OneAnchor((WorkWay)9));
    }

    [Fact]
    public void OnlyTheFastWayBreaksOrLowersTheMaximum()
    {
        var step = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), FastBreaks: true, FastMaxLoss: 10);
        Assert.True(step.Breaks(WorkWay.Fast));
        Assert.False(step.Breaks(WorkWay.Quiet));
        Assert.False(step.Breaks(WorkWay.Safe));
        Assert.Equal(10, step.MaxLost(WorkWay.Fast));
        Assert.Equal(0, step.MaxLost(WorkWay.Quiet));
        Assert.Equal(0, step.MaxLost(WorkWay.Safe));
        var plain = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1));
        Assert.False(plain.Breaks(WorkWay.Fast));
        Assert.False(plain.Breaks(WorkWay.Quiet));
        Assert.False(plain.Breaks(WorkWay.Safe));
        Assert.Equal(0, plain.MaxLost(WorkWay.Fast));
        Assert.Equal(0, plain.MaxLost(WorkWay.Quiet));
        Assert.Equal(0, plain.MaxLost(WorkWay.Safe));
        Assert.Throws<ArgumentOutOfRangeException>(() => step.Breaks((WorkWay)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => step.MaxLost((WorkWay)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), FastMaxLoss: -1));
    }

    [Fact]
    public void TheThrowsNameTheirParameter()
    {
        var step = new JobStep(Make("x", 1), Make("x", 1), Make("x", 1));
        Named("FastMaxLoss", Assert.Throws<ArgumentOutOfRangeException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), FastMaxLoss: -1)));
        Named("FastOre", Assert.Throws<ArgumentOutOfRangeException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), FastOre: -1)));
        Named("Hands", Assert.Throws<ArgumentOutOfRangeException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("x", 1), Hands: 0)));
        Named("way", Assert.Throws<ArgumentOutOfRangeException>(() => step.Breaks((WorkWay)9)));
        Named("way", Assert.Throws<ArgumentOutOfRangeException>(() => step.MaxLost((WorkWay)9)));
        Named("way", Assert.Throws<ArgumentOutOfRangeException>(() => step.OneAnchor((WorkWay)9)));
        Named("way", Assert.Throws<ArgumentOutOfRangeException>(() => step.OreLost((WorkWay)9)));
        Named("way", Assert.Throws<ArgumentOutOfRangeException>(() => step.In((WorkWay)9)));
        Named("Safe", Assert.Throws<ArgumentException>(() => new JobStep(Make("x", 1), Make("x", 1), Make("y", 1))));
        Named("Safe", Assert.Throws<ArgumentNullException>(() => new JobStep(Make("x", 1), Make("x", 1), null!)));
        Named("Fast", Assert.Throws<ArgumentNullException>(() => new JobStep(null!, Make("x", 1), Make("x", 1))));
        Named("Quiet", Assert.Throws<ArgumentNullException>(() => new JobStep(Make("x", 1), null!, Make("x", 1))));
    }

    private static void Named(string parameter, ArgumentException thrown)
    {
        Assert.Equal(parameter, thrown.ParamName);
        string reason = thrown.Message.Split(" (Parameter", StringSplitOptions.None)[0].Trim();
        Assert.NotEmpty(reason);
    }
}
