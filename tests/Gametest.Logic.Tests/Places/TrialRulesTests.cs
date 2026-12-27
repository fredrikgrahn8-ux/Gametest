using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Places;

// When one who fell in a trial stands up, and when all are whole. The figures are unlike the ones in the world's file.
public class TrialRulesTests
{
    private static readonly TrialRules Rules = new(7, 11);

    [Theory]
    [InlineData(100u, false)]
    [InlineData(106u, false)]
    [InlineData(107u, true)]
    [InlineData(250u, true)]
    public void OneIsUpFromTheSeventhTurn(uint turn, bool up) =>
        Assert.Equal(up, Rules.IsUp(100, turn));

    [Fact]
    public void ATurnFromBeforeTheFallIsNotUp()
    {
        Assert.False(Rules.IsUp(100, 90));
        Assert.Equal(17, TrialRules.TurnsLeft(Rules.UpAt(100), 90));
    }

    [Fact]
    public void OneStandsUpSevenTurnsAfterItsFall() =>
        Assert.Equal(107u, Rules.UpAt(100));

    [Fact]
    public void AllAreWholeElevenTurnsAfterTheLastFall() =>
        Assert.Equal(111u, Rules.WholeAt(100));

    [Theory]
    [InlineData(110u, 1)]
    [InlineData(111u, 0)]
    [InlineData(112u, 0)]
    [InlineData(uint.MaxValue, 0)]
    public void TheTurnsLeftNeverGoBelowNone(uint turn, int left) =>
        Assert.Equal(left, TrialRules.TurnsLeft(Rules.WholeAt(100), turn));

    [Fact]
    public void NothingWrapsAtTheEndOfTheTurns()
    {
        const uint Fell = uint.MaxValue - 3;

        Assert.Equal(uint.MaxValue, Rules.UpAt(Fell));
        Assert.False(Rules.IsUp(Fell, uint.MaxValue - 1));
        Assert.True(Rules.IsUp(Fell, uint.MaxValue));
        Assert.Equal(uint.MaxValue, Rules.WholeAt(Fell));
        Assert.Equal(3, TrialRules.TurnsLeft(Rules.WholeAt(Fell), Fell));
        Assert.Equal(int.MaxValue, TrialRules.TurnsLeft(uint.MaxValue, 0));
    }
}
