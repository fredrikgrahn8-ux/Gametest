using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// What a cell server reports as in transit: its held hand-overs and its kept ones, each player once and never a member.
public class TransitListTests
{
    [Fact]
    public void HeldAndKeptPlayersAreMergedInPlayerOrder()
    {
        var transit = TransitList.Of([new InTransit(9, 2)], [new InTransit(4, 3), new InTransit(12, 2)], []);

        Assert.Equal([new InTransit(4, 3), new InTransit(9, 2), new InTransit(12, 2)], transit);
    }

    [Fact]
    public void AHeldPlayersOwnTargetWinsOverItsKeptOne()
    {
        var transit = TransitList.Of([new InTransit(7, 5)], [new InTransit(7, 2)], []);

        Assert.Equal([new InTransit(7, 5)], transit);
    }

    [Fact]
    public void AKeptPlayerThatIsAMemberAgainIsNotInTransit()
    {
        var transit = TransitList.Of([], [new InTransit(7, 2), new InTransit(8, 2)], [7]);

        Assert.Equal([new InTransit(8, 2)], transit);
    }

    [Fact]
    public void AHeldPlayerThatIsAMemberIsNotInTransit()
    {
        var transit = TransitList.Of([new InTransit(7, 2)], [], [7]);

        Assert.Empty(transit);
    }

    [Fact]
    public void AReportWithTheListIsValid()
    {
        int[] players = [7, 8];
        var transit = TransitList.Of([new InTransit(7, 2), new InTransit(3, 2)], [new InTransit(8, 4), new InTransit(3, 4)], players);

        Assert.True(new OwnedReport(1, 1, players, [], 1, [.. transit]).IsValid());
        Assert.Equal([new InTransit(3, 2)], transit);
    }

    [Fact]
    public void HeldReleasedAndKeptPlayersAreAllInTransit()
    {
        var transit = TransitList.Of([new InTransit(9, 2)], [new InTransit(5, 3)], [new InTransit(12, 2)], []);

        Assert.Equal([new InTransit(5, 3), new InTransit(9, 2), new InTransit(12, 2)], transit);
    }

    [Fact]
    public void APlayerReleasedButNotYetSentIsInTransit()
    {
        var transit = TransitList.Of([], [new InTransit(5, 3)], [], [4]);

        Assert.Equal([new InTransit(5, 3)], transit);
    }

    [Fact]
    public void AKeptPlayerThatIsAMemberIsNotInTransitWithTheReleased()
    {
        var transit = TransitList.Of([], [new InTransit(5, 3)], [new InTransit(7, 2)], [7]);

        Assert.Equal([new InTransit(5, 3)], transit);
    }

    [Fact]
    public void AReleasedPlayersTargetWinsOverItsKeptOne()
    {
        var transit = TransitList.Of([], [new InTransit(7, 5)], [new InTransit(7, 2)], []);

        Assert.Equal([new InTransit(7, 5)], transit);
    }

    [Fact]
    public void AReleasedPlayersTargetWinsOverItsHeldOne()
    {
        var transit = TransitList.Of([new InTransit(7, 2)], [new InTransit(7, 5)], [], []);

        Assert.Equal([new InTransit(7, 5)], transit);
    }
}
