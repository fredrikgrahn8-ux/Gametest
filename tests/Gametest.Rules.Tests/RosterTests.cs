using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests;

public class RosterTests
{
    private static Other Someone(int id) => new(id, new State(0, 0, 0));

    [Fact]
    public void AnAcceptedWorldStateListsTheOthersToShow()
    {
        var roster = new Roster(ownId: 1);
        var change = roster.Apply(new WorldState(5, [Someone(1), Someone(2), Someone(3)]));
        Assert.Equal([2, 3], change.Show.Select(o => o.PlayerId));
        Assert.Empty(change.Remove);
    }

    [Fact]
    public void AnOtherIsShownWithHowItNoticesYouAndItsPlace()
    {
        var roster = new Roster(ownId: 1);
        var change = roster.Apply(new WorldState(5, [new Other(2, new State(0, 0, 0), NoticesYou: 1, Place: 2)]));
        var shown = Assert.Single(change.Show);
        Assert.Equal(1, shown.NoticesYou);
        Assert.Equal(2, shown.Place);
    }

    [Fact]
    public void AnOlderWorldStateIsDropped()
    {
        var roster = new Roster(ownId: 1);
        roster.Apply(new WorldState(5, [Someone(2)]));
        var older = roster.Apply(new WorldState(4, []));
        Assert.Empty(older.Show);
        Assert.Empty(older.Remove);
    }

    [Fact]
    public void ASecondChunkOfTheSameTurnIsApplied()
    {
        var roster = new Roster(ownId: 1);
        roster.Apply(new WorldState(5, [Someone(2)]));
        var same = roster.Apply(new WorldState(5, [Someone(2), Someone(3)]));
        Assert.Equal([2, 3], same.Show.Select(o => o.PlayerId));
        Assert.Empty(same.Remove);
    }

    [Fact]
    public void ALatePlayerStateAfterPlayerLeftDoesNotBringThePlayerBack()
    {
        var roster = new Roster(ownId: 1);
        roster.Apply(new WorldState(5, [Someone(2)]));
        Assert.True(roster.Leave(2));
        var change = roster.Apply(new WorldState(6, [Someone(2)]));
        Assert.Empty(change.Show);
        Assert.Empty(change.Remove);
    }

    [Fact]
    public void OneWhoLeftIsShownAgainWhenItComesBackWithTheSameNumber()
    {
        var roster = new Roster(ownId: 1);
        roster.Apply(new WorldState(5, [Someone(2)]));
        roster.Leave(2);
        Assert.Empty(roster.Apply(new WorldState(5 + View.OnItsWayTurns, [Someone(2)])).Show);
        Assert.Equal([2], roster.Apply(new WorldState(6 + View.OnItsWayTurns, [Someone(2)])).Show.Select(o => o.PlayerId));
        Assert.Equal([2], roster.Apply(new WorldState(7 + View.OnItsWayTurns, [])).Remove);
    }

    [Fact]
    public void LeavingTwiceOrBeforeBeingSeenIsHandled()
    {
        var roster = new Roster(ownId: 1);
        Assert.False(roster.Leave(9));
        roster.Apply(new WorldState(1, [Someone(2)]));
        Assert.True(roster.Leave(2));
        Assert.False(roster.Leave(2));
    }

    [Fact]
    public void APlayerMissingFromANewerWorldStateIsRemoved()
    {
        var roster = new Roster(ownId: 1);
        roster.Apply(new WorldState(1, [Someone(2), Someone(3)]));
        var change = roster.Apply(new WorldState(2, [Someone(3)]));
        Assert.Equal([3], change.Show.Select(o => o.PlayerId));
        Assert.Equal([2], change.Remove);
    }
}
