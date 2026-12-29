using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class HandOverHoldTests
{
    private static HandOver For(int player) => new(player, new State(0, 0, 0), 1, 1);

    [Fact]
    public void AnAcceptedReplyReleasesWhatWasHeldAtOrBeforeIt()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 3, 100);
        hold.Hold(2, For(5), 5, 100);

        Assert.Equal([4], hold.Release(4, Verdict.Accepted).Select(r => r.HandOver.PlayerId));
        Assert.Equal([5], hold.Release(5, Verdict.Accepted).Select(r => r.HandOver.PlayerId));
        Assert.Empty(hold.Release(6, Verdict.Accepted));
    }

    [Fact]
    public void StaleReleasesNothing()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 3, 100);

        Assert.Empty(hold.Release(9, Verdict.Stale));
        Assert.Equal(1, hold.Count);
    }

    [Fact]
    public void ReplacedDropsAll()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 3, 100);
        hold.Hold(2, For(5), 5, 100);

        Assert.Empty(hold.Release(9, Verdict.Replaced));
        Assert.True(hold.IsEmpty);
    }

    [Fact]
    public void AnOlderAcceptedReplyReleasesOnlyItsOwn()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 7, 100);

        Assert.Empty(hold.Release(6, Verdict.Accepted));
        var released = Assert.Single(hold.Release(7, Verdict.Accepted));
        Assert.Equal(4, released.HandOver.PlayerId);
        Assert.Equal(2, released.Target);
    }

    [Fact]
    public void AHoldOfTheSamePlayerReplacesTheEarlier()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 3, 100);
        hold.Hold(3, For(4), 8, 101);

        Assert.Equal(1, hold.Count);
        Assert.Empty(hold.Release(3, Verdict.Accepted));
        var released = Assert.Single(hold.Release(8, Verdict.Accepted));
        Assert.Equal(3, released.Target);
    }

    [Fact]
    public void AReportIsWantedForAHoldNotYetReportedOrAlreadyAnswered()
    {
        var hold = new HandOverHold();
        Assert.False(hold.WantsReport(4, 4));

        hold.Hold(2, For(4), 5, 100);
        Assert.True(hold.WantsReport(4, 3));
        Assert.False(hold.WantsReport(5, 4));
        Assert.True(hold.WantsReport(5, 5));
    }

    [Fact]
    public void ALateAcceptedReplyReleasesOnceInALaterTurn()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 5, 100);

        Assert.False(hold.WantsReport(5, 4));
        Assert.Equal([4], hold.Players);
        Assert.Single(hold.Release(5, Verdict.Accepted));
        Assert.Empty(hold.Release(5, Verdict.Accepted));
        Assert.Empty(hold.Players);
    }

    [Fact]
    public void HeldLongerThanNamesEachOnce()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 3, 100);

        Assert.Empty(hold.HeldLongerThan(105, 10));
        Assert.Equal([4], hold.HeldLongerThan(111, 10));
        Assert.Empty(hold.HeldLongerThan(120, 10));
    }

    [Fact]
    public void HeldLongerThanDoesNotWrapWhenTheTurnIsBeforeTheHold()
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 3, 100);
        Assert.Empty(hold.HeldLongerThan(90, 10));
    }

    [Theory]
    [InlineData(90, false)]
    [InlineData(100, false)]
    [InlineData(110, false)]
    [InlineData(111, true)]
    public void AReleasedHandOverKnowsWhetherItWasHeldTooLong(uint sent, bool tooLong)
    {
        var hold = new HandOverHold();
        hold.Hold(2, For(4), 3, 100);
        Assert.Equal(tooLong, Assert.Single(hold.Release(3, Verdict.Accepted)).IsHeldLongerThan(sent, 10));
    }

    [Fact]
    public void TheHandOverHeldForAPlayerCanBeRead()
    {
        var hold = new HandOverHold();
        var handOver = For(4) with { Carried = [3] };
        hold.Hold(2, handOver, 7, 100);

        Assert.Equal(handOver, hold.HandOverOf(4));
        Assert.Null(hold.HandOverOf(5));
    }

    [Fact]
    public void TargetsListsEachHeldPlayerWithItsTarget()
    {
        var hold = new HandOverHold();
        hold.Hold(3, For(5), 5, 100);
        hold.Hold(2, For(4), 3, 100);

        Assert.Equal([new InTransit(4, 2), new InTransit(5, 3)], hold.Targets);
    }
}
