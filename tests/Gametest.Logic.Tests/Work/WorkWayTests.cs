using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class WorkWayTests
{
    [Fact]
    public void NextGoesSafeQuietFastSafe()
    {
        Assert.Equal(WorkWay.Quiet, WorkWays.Next(WorkWay.Safe));
        Assert.Equal(WorkWay.Fast, WorkWays.Next(WorkWay.Quiet));
        Assert.Equal(WorkWay.Safe, WorkWays.Next(WorkWay.Fast));
    }

    [Fact]
    public void TheNamesAreSafeQuietAndFast()
    {
        Assert.Equal("safe", WorkWays.Name(WorkWay.Safe));
        Assert.Equal("quiet", WorkWays.Name(WorkWay.Quiet));
        Assert.Equal("fast", WorkWays.Name(WorkWay.Fast));
    }

    [Fact]
    public void ThePanelShowsFastQuietSafe() =>
        Assert.Equal([WorkWay.Fast, WorkWay.Quiet, WorkWay.Safe], WorkWays.Shown);

    [Fact]
    public void OnlyZeroToTwoAreWays()
    {
        Assert.True(WorkWays.IsWay(0));
        Assert.True(WorkWays.IsWay(1));
        Assert.True(WorkWays.IsWay(2));
        Assert.False(WorkWays.IsWay(3));
        Assert.False(WorkWays.IsWay(255));
    }

    [Fact]
    public void ANotAWayThrows()
    {
        var next = Assert.Throws<ArgumentOutOfRangeException>(() => WorkWays.Next((WorkWay)3));
        var name = Assert.Throws<ArgumentOutOfRangeException>(() => WorkWays.Name((WorkWay)3));
        Assert.Contains("not a way", next.Message, StringComparison.Ordinal);
        Assert.Contains("not a way", name.Message, StringComparison.Ordinal);
    }
}
