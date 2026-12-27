using Gametest.Logic.Fights;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FightHeatTests
{
    private static readonly FightFigures F = FightTestFigures.Ours;

    [Fact]
    public void ASuitCoolsForEveryTurnThatHasPassed()
    {
        Assert.Equal(10, FightHeat.Cooled(100, 3, F));
        Assert.Equal(100, FightHeat.Cooled(100, 0, F));
        Assert.Equal(0, FightHeat.Cooled(50, 3, F));
        Assert.Equal(0, FightHeat.Cooled(10_000, uint.MaxValue, F));
    }

    [Fact]
    public void HeatStaysBetweenNothingAndFull()
    {
        Assert.Equal(5_900, FightHeat.With(5_000, 900));
        Assert.Equal(3_000, FightHeat.With(5_000, -2_000));
        Assert.Equal(10_000, FightHeat.With(9_500, 900));
        Assert.Equal(0, FightHeat.With(500, -2_000));
        Assert.Equal(10_000, FightHeat.With(10_000, int.MaxValue));
        Assert.Equal(0, FightHeat.With(0, int.MinValue));
    }

    [Fact]
    public void TheHitsOfOneWhoIsHotAreWorthLess()
    {
        Assert.Equal(1000, FightHeat.Worth(0, F).Of(1000));
        Assert.Equal(1000, FightHeat.Worth(4_000, F).Of(1000));
        Assert.Equal(99_993, FightHeat.Worth(4_001, F).Of(100_000));   // 99 993.3
        Assert.Equal(800, FightHeat.Worth(7_000, F).Of(1000));
        Assert.Equal(600, FightHeat.Worth(10_000, F).Of(1000));
        Assert.Equal(0, FightHeat.Worth(10_000, F with { HeatCostsFrom = 9_999, HeatCostsPerMille = 1000 }).Of(1000));
    }

    [Fact]
    public void OverheatedFromTheFigureItself()
    {
        Assert.False(FightHeat.IsOver(5_999, F));
        Assert.True(FightHeat.IsOver(6_000, F));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_001)]
    public void AHeatThatIsNoneIsRefused(int heat)
    {
        Named("heat", Assert.Throws<ArgumentOutOfRangeException>(() => FightHeat.Cooled(heat, 1, F)));
        Named("heat", Assert.Throws<ArgumentOutOfRangeException>(() => FightHeat.With(heat, 0)));
        Named("heat", Assert.Throws<ArgumentOutOfRangeException>(() => FightHeat.Worth(heat, F)));
        Named("heat", Assert.Throws<ArgumentOutOfRangeException>(() => FightHeat.IsOver(heat, F)));
    }
}
