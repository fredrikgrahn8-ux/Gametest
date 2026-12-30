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

    [Fact]
    public void AClickSendsWhom()
    {
        var held = new MarkHeld();
        Assert.Equal(new Mark(7), held.Click(7, 0));
        Assert.True(held.Holds(10));
        Assert.Null(held.Target);
    }

    // 0 is nobody, and as a mark it is the nearest: a click on nobody must never mark somebody.
    [Fact]
    public void AClickOnNobodyMarksNobody()
    {
        var held = new MarkHeld();
        Assert.Throws<ArgumentOutOfRangeException>(() => held.Click(0, 0));
        Assert.False(held.Holds(10));
    }

    [Fact]
    public void TheSameOneTwiceIsAskedOnce()
    {
        var held = new MarkHeld();
        held.Click(7, 0);
        Assert.Null(held.Click(7, 0));
        Assert.Null(held.Click(7, 999));
        Assert.Equal(new Mark(7), held.Click(7, 1000));
    }

    [Fact]
    public void TheOneThatIsHeldIsNotAskedForAgain()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true)], 50);
        Assert.Null(held.Click(7, 100));
        Assert.Null(held.Click(7, 5000));
        Assert.Equal(7, held.Target?.PlayerId);
    }

    [Fact]
    public void AClickOnAnotherAsksWithOneHeld()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true, yourLock: 30)], 50);

        Assert.Equal(new Mark(8), held.Click(8, 100));
        Assert.Equal(7, held.Target?.PlayerId);

        held.Take([At(7), At(8, marked: true)], 200);
        Assert.Equal(8, held.Target?.PlayerId);
    }

    // World states sent before the server had the click still show the old mark: they are no answer to it.
    [Fact]
    public void TheOldMarkSeenAfterAClickIsNoAnswerToIt()
    {
        var held = new MarkHeld();
        held.Click(7, 0);
        held.Take([At(7, marked: true), At(8)], 50);
        held.Click(8, 100);

        held.Take([At(7, marked: true), At(8)], 120);

        Assert.Equal(7, held.Target?.PlayerId);
        Assert.Null(held.Click(8, 150));
    }

    // The last click is the one that counts, also when it is for the one the world state still shows.
    [Fact]
    public void AClickBackOnTheOldOneIsAskedForWhileAnotherIsPending()
    {
        var held = new MarkHeld();
        held.Click(7, 0);
        held.Take([At(7, marked: true), At(8)], 50);
        held.Click(8, 100);

        Assert.Equal(new Mark(7), held.Click(7, 150));
    }

    // The click is at the server before the shot: a tracer at the one who is still shown would go past the one who is hit.
    [Fact]
    public void AShotRightAfterAClickIsNotSaidToBeAtTheOldOne()
    {
        var held = new MarkHeld();
        Assert.Equal(0, held.FiredAt(0));
        held.Press(0);
        Assert.Equal(0, held.FiredAt(10));
        held.Take([At(7, marked: true), At(8)], 50);
        Assert.Equal(7, held.FiredAt(50));

        held.Click(8, 100);
        Assert.Equal(7, held.Target?.PlayerId);
        Assert.Equal(0, held.FiredAt(100));
        held.Take([At(7, marked: true), At(8)], 120);
        Assert.Equal(0, held.FiredAt(120));
        held.Take([At(7), At(8, marked: true)], 150);
        Assert.Equal(8, held.FiredAt(150));

        // Refused: whoever was marked is marked still.
        held.Click(7, 200);
        Assert.Equal(0, held.FiredAt(200 + MarkHeld.PendingForMs - 1));
        Assert.Equal(8, held.FiredAt(200 + MarkHeld.PendingForMs));
        held.LetGo(1_300);
        Assert.Equal(0, held.FiredAt(1_300));
    }

    // Town bars a shot at whoever stands in it: the one marked before does, the one who was just clicked may not, and only the server knows by whom it goes.
    [Fact]
    public void AShotRightAfterAClickIsNotJudgedByTheOldOne()
    {
        var held = new MarkHeld();
        Assert.Null(held.ShotTarget(0));
        held.Click(7, 0);
        Assert.Null(held.ShotTarget(10));
        held.Take([At(7, marked: true), At(8)], 50);
        Assert.Equal(7, held.ShotTarget(50)?.PlayerId);

        held.Click(8, 100);
        held.Take([At(7, marked: true), At(8)], 120);
        Assert.Equal(7, held.Target?.PlayerId);
        Assert.Null(held.ShotTarget(120));
        held.Take([At(7), At(8, marked: true)], 150);
        Assert.Equal(8, held.ShotTarget(150)?.PlayerId);

        // No answer in time: whoever is marked still is judged again.
        held.Click(7, 200);
        Assert.Null(held.ShotTarget(200 + MarkHeld.PendingForMs - 1));
        Assert.Equal(8, held.ShotTarget(200 + MarkHeld.PendingForMs)?.PlayerId);
    }

    [Fact]
    public void AClickThatWasRefusedLeavesTheOldOneHeld()
    {
        var held = new MarkHeld();
        held.Click(7, 0);
        held.Take([At(7, marked: true), At(8)], 50);
        held.Click(8, 100);
        held.Take([At(7, marked: true), At(8)], 1090);

        Assert.Null(held.Click(7, 1100));
        Assert.Equal(7, held.Target?.PlayerId);
    }

    [Fact]
    public void AClickRightAfterAClearIsShownAtOnce()
    {
        var held = new MarkHeld();
        held.Click(7, 0);
        held.Take([At(7, marked: true), At(8)], 50);
        held.Press(100);

        Assert.Equal(new Mark(8), held.Click(8, 150));
        held.Take([At(7), At(8, marked: true)], 200);

        Assert.Equal(8, held.Target?.PlayerId);
    }

    [Fact]
    public void TabAfterAClickLetsGo()
    {
        var held = new MarkHeld();
        held.Click(7, 0);
        Assert.IsType<ClearMark>(held.Press(10));
        Assert.False(held.Holds(10));
        Assert.Equal(new Mark(7), held.Click(7, 20));
    }

    // Esc: what Tab does with a mark, also with one that the server has not answered yet, whoever asked for it.
    [Fact]
    public void LetGoClearsWhatIsHeldOrAskedFor()
    {
        var held = new MarkHeld();
        held.Press(0);
        held.Take([At(7, marked: true, yourLock: 30)], 50);
        Assert.Equal(new ClearMark(), held.LetGo(5_000));
        Assert.Null(held.Target);
        Assert.False(held.Holds(5_000));

        foreach (var asks in new Action<MarkHeld>[] { m => m.Press(0), m => m.Click(7, 0) })
        {
            var asked = new MarkHeld();
            asks(asked);
            Assert.Equal(new ClearMark(), asked.LetGo(999));
            Assert.Null(asked.Target);
            Assert.False(asked.Holds(999));
            Assert.Null(asked.LetGo(999));
        }
    }

    [Fact]
    public void LetGoNeverMarks()
    {
        var held = new MarkHeld();
        Assert.Null(held.LetGo(0));
        Assert.Equal(new Mark(), held.Press(10));
        Assert.Null(held.LetGo(10 + MarkHeld.PendingForMs));
        Assert.Equal(new Mark(), held.Press(10 + MarkHeld.PendingForMs));

        // Nobody was let go of, so the answer to the next mark is shown at once.
        var fresh = new MarkHeld();
        fresh.LetGo(0);
        fresh.Take([At(7, marked: true)], 10);
        Assert.Equal(7, fresh.Target?.PlayerId);
    }

    // The server had the mark, and tells of it before it has the clearing.
    [Fact]
    public void AWorldStateOnItsWayBringsNobodyBack()
    {
        var held = new MarkHeld();
        held.Click(7, 0);
        held.LetGo(40);
        held.Take([At(7, marked: true)], 90);
        Assert.Null(held.Target);
        Assert.False(held.Holds(90));
        held.Take([At(7)], 150);
        Assert.Null(held.LetGo(160));
    }
}
