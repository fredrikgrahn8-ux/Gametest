using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class DurabilityTests
{
    [Fact]
    public void ADurabilityIsWithinItsMaximum()
    {
        Assert.Equal(70, new Durability(70, 100).Now);
        Assert.Equal(100, new Durability(70, 100).Max);
        Assert.Equal(0, new Durability(0, 1).Now);
        Assert.Equal(100, new Durability(100, 100).Now);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(-1, 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(101, 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(0, 101));
    }

    [Fact]
    public void BreakingLeavesTheMaximum()
    {
        var broken = new Durability(70, 100).Break();
        Assert.Equal(new Durability(0, 100), broken);
        Assert.True(broken.Broken);
        Assert.False(new Durability(70, 100).Broken);
    }

    [Fact]
    public void LoweringKeepsNowWithinTheNewMaximum()
    {
        var d = new Durability(70, 100);
        Assert.Equal(new Durability(70, 80), d.Lowered(20));
        Assert.Equal(new Durability(50, 50), d.Lowered(50));
        Assert.Equal(new Durability(70, 100), d.Lowered(0));
        Assert.Equal(new Durability(1, 1), d.Lowered(200));
        Assert.Equal(new Durability(0, 80), new Durability(0, 100).Lowered(20));
        Assert.Throws<ArgumentOutOfRangeException>(() => d.Lowered(-1));
    }

    [Fact]
    public void LoweringByLessThanNothingThrowsAtTheBorder()
    {
        Named("by", Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(50, 50).Lowered(-1)));
    }

    [Fact]
    public void TheThrowsNameTheirParameter()
    {
        Named("max", Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(0, 0)));
        Named("max", Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(0, 101)));
        Named("now", Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(-1, 5)));
        Named("now", Assert.Throws<ArgumentOutOfRangeException>(() => new Durability(6, 5)));
    }

    private static void Named(string parameter, ArgumentException thrown)
    {
        Assert.Equal(parameter, thrown.ParamName);
        string reason = thrown.Message.Split(" (Parameter", StringSplitOptions.None)[0].Trim();
        Assert.NotEmpty(reason);
    }
}
