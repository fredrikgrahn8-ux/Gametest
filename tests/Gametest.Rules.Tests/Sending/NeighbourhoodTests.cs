using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Sending;

public class NeighbourhoodTests
{
    [Fact]
    public void NeighbourhoodFindsAcrossSquareEdges()
    {
        // The edge between squares 0 and 1 is at x = 100 000 cm; between -1 and 0 at x = 0.
        var grid = new Neighbourhood([
            (2, new State(99_999, 0, 0)),
            (3, new State(100_001, 0, 0)),
            (4, new State(-1, 0, 0)),
            (5, new State(1, 0, 0)),
        ]);

        Assert.Equal([2, 3], grid.Within(new State(100_000, 0, 0), 1).Order());
        Assert.Equal([4, 5], grid.Within(new State(0, 0, 0), 1).Order());
        Assert.Equal([3], grid.Within(new State(100_002, 0, 0), 1));
        Assert.Equal([4], grid.Within(new State(-2, 0, 0), 1));
    }

    [Fact]
    public void WithinIncludesExactlyTheRadiusAndNotOneCentimetreMore()
    {
        var grid = new Neighbourhood([
            (2, new State(0, 100_000, 0)),
            (3, new State(0, -100_001, 0)),
            (4, new State(60_000, 80_000, 0)),
        ]);

        Assert.Equal([2, 4], grid.Within(new State(0, 0, 0), 100_000).Order());
    }

    [Fact]
    public void FarCornersAndRepeatsAreHandled()
    {
        var grid = new Neighbourhood([
            (2, new State(int.MinValue, int.MinValue, 0)),
            (3, new State(int.MaxValue, int.MaxValue, 0)),
            (3, new State(int.MaxValue, int.MaxValue, 0)),
        ]);

        Assert.Equal([2], grid.Within(new State(int.MinValue, int.MinValue, 0), 100_000));
        Assert.Equal([3], grid.Within(new State(int.MaxValue - 5, int.MaxValue, 0), 100_000));
        Assert.Empty(grid.Within(new State(0, 0, 0), 100_000));
    }
}
