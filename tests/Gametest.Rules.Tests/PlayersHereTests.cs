using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PlayersHereTests
{
    [Fact]
    public void AServersNewestReportStandsInPlaceOfItsLast()
    {
        var here = new PlayersHere();
        here.Take(new OwnedReport(1, 1, [3, 1]));
        here.Take(new OwnedReport(2, 2, [2], Transit: [new InTransit(3, 1)]));
        Assert.Equal([1, 2, 3], here.Now);

        here.Take(new OwnedReport(1, 1, [1]));
        here.Take(new OwnedReport(2, 2, [2]));
        Assert.Equal([1, 2], here.Now);
    }

    [Fact]
    public void AReplacedServersPlayersAreTheOnesTheNextTellsOf()
    {
        var here = new PlayersHere();
        here.Take(new OwnedReport(1, 1, [1, 2]));
        here.Take(new OwnedReport(2, 2, [1]));

        here.Forget(1);

        Assert.Equal([1], here.Now);
    }
}
