using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class MarkHeldTests
{
    private static Other At(int id, bool marked = false, byte yourLock = 0) =>
        new(id, new State(0, 0, 0), 0, 2, yourLock, marked);

    [Fact]
    public void WithoutAMarkTabSendsMark()
    {
        var held = new MarkHeld();
        Assert.False(held.Holds(0));
        Assert.IsType<Mark>(held.Press(0));
    }

    [Fact]
    public void AfterMarkTheMarkIsPendingUntilAWorldStateShowsIt()
    {
        var held = new MarkHeld();
        held.Press(0);
        Assert.True(held.Holds(10));
        Assert.Null(held.Target);
        held.Take([At(7)], 50);
        Assert.True(held.Holds(50));
        held.Take([At(7, marked: true)], 100);
        Assert.Equal(7, held.Target?.PlayerId);
        Assert.True(held.Holds(5000));
    }

    [Fact]
    public void APendingMarkNoWorldStateShowsIsDroppedAfterASecond()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7)], 999);
        Assert.True(held.Holds(999));
        Assert.False(held.Holds(MarkHeld.PendingForMs));
        Assert.IsType<Mark>(held.Press(MarkHeld.PendingForMs));
    }

    [Fact]
    public void TabWhilePendingSendsClearMark()
    {
        var held = new MarkHeld();
        held.Press(0);
        Assert.IsType<ClearMark>(held.Press(10));
        Assert.False(held.Holds(10));
    }

    [Fact]
    public void TabWhileHeldSendsClearMarkAndTheTargetIsGone()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true, yourLock: 30)], 50);
        Assert.IsType<ClearMark>(held.Press(100));
        Assert.Null(held.Target);
        Assert.False(held.Holds(100));
    }

    [Fact]
    public void AWorldStateSentBeforeTheClearStillShowingTheMarkIsIgnored()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true)], 50);
        held.Press(100);
        held.Take([At(7, marked: true, yourLock: 10)], 150);
        Assert.Null(held.Target);
        Assert.False(held.Holds(150));
        Assert.IsType<Mark>(held.Press(200));
    }

    [Fact]
    public void AfterTheClearIsSeenANewMarkShowsAgain()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true)], 50);
        held.Press(100);
        held.Take([At(7)], 150);
        held.Take([At(7, marked: true)], 200);
        Assert.Equal(7, held.Target?.PlayerId);
    }

    [Fact]
    public void AMarkTheServerDropsIsLetGo()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true, yourLock: 40)], 50);
        held.Take([At(7)], 100);
        Assert.Null(held.Target);
        Assert.False(held.Holds(100));
    }

    [Fact]
    public void TheTargetFollowsTheNewestWorldState()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true, yourLock: 10)], 50);
        held.Take([At(7, marked: true, yourLock: 20)], 100);
        Assert.Equal((byte)20, held.Target?.YourLock);
    }
}
