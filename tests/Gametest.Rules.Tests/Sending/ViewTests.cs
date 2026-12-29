using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Sending;

public class ViewTests
{
    private static Positions At(uint turn, params (int Id, int X)[] moved) =>
        new(turn, moved.Select(m => new Moved(m.Id, new State(m.X, 0, 0))).ToArray());

    [Fact]
    public void TheSnapshotCarriesTheNewestTurnsTimeOfDay()
    {
        var view = new View(1);
        var first = view.Take(At(5, (2, 500)) with { DayMs = 7_000, Weather = 1 });
        Assert.NotNull(first);
        Assert.Equal(7_000u, first.Value.Snapshot.DayMs);
        Assert.Equal(1, first.Value.Snapshot.Weather);

        // A newer turn's chunk that is no news (nobody new moved) still brings its time of day.
        Assert.Null(view.Take(At(6) with { DayMs = 7_100 }));

        // A late chunk of an older turn moves someone, but its older time of day is not taken.
        var late = view.Take(At(4, (3, 100)) with { DayMs = 6_900 });
        Assert.NotNull(late);
        Assert.Equal(7_100u, late.Value.Snapshot.DayMs);

        // Another chunk of the newest turn carries the same time; a newer turn's own is taken.
        var next = view.Take(At(7, (2, 600)) with { DayMs = 7_200 });
        Assert.NotNull(next);
        Assert.Equal(7_200u, next.Value.Snapshot.DayMs);
        Assert.Equal(7u, next.Value.Snapshot.Turn);
    }

    [Fact]
    public void RarelyThenPositionsShowsTheMergedOther()
    {
        var view = new View(1);
        Assert.Null(view.Take(new Rarely(2, 3, 1, 70, 1)));
        Assert.Null(view.Take(new Effect(2, 40, true, 60)));
        var result = view.Take(At(5, (2, 500)));

        Assert.NotNull(result);
        var other = Assert.Single(result.Value.Snapshot.Others);
        Assert.Equal(
            new Other(2, new State(500, 0, 0), NoticesYou: 1, Place: 3, YourLock: 40, Marked: true, WarnPercent: 60, Suit: 70, Body: 1),
            other);
    }

    [Fact]
    public void RarelyWithoutPositionsShowsNothing()
    {
        var view = new View(1);
        view.Take(new Rarely(2, 3, 1, 70, 1));
        var result = view.Take(At(5, (3, 100)));

        Assert.NotNull(result);
        Assert.Equal([3], result.Value.Snapshot.Others.Select(o => o.PlayerId));
    }

    [Fact]
    public void PositionsWithoutRarelyShowsDefaults()
    {
        var view = new View(1);
        var result = view.Take(At(5, (2, 500)));

        Assert.NotNull(result);
        Assert.Equal(new Other(2, new State(500, 0, 0)), Assert.Single(result.Value.Snapshot.Others));
    }

    [Fact]
    public void AnOlderChunkNeverMovesAnOtherBack()
    {
        var view = new View(1);
        view.Take(At(6, (2, 600)));
        Assert.Null(view.Take(At(5, (2, 500))));

        var result = view.Take(At(7, (3, 0)));
        Assert.NotNull(result);
        Assert.Equal(new State(600, 0, 0), result.Value.Snapshot.Others.Single(o => o.PlayerId == 2).State);
    }

    [Fact]
    public void OneWhoLeftIsNotShownAgainByWhatWasOnItsWay()
    {
        var view = new View(1);
        view.Take(At(5, (2, 500), (3, 300)));
        Assert.Null(view.Take(new PlayerLeft(2)));
        view.Take(new Rarely(2, 3, 1, 70, 1));
        view.Take(new Effect(2, 40, true, 60));
        var result = view.Take(At(6, (2, 600), (3, 300)));

        Assert.NotNull(result);
        Assert.Equal([3], result.Value.Snapshot.Others.Select(o => o.PlayerId));
        Assert.Equal([3], result.Value.Moved);
    }

    [Fact]
    public void OneWhoLeftIsShownAgainWhenItComesBackWithTheSameNumber()
    {
        // Step E6: one who logs out and comes back has the number one had, and the windows that stayed must see it.
        var view = new View(1);
        view.Take(At(5, (2, 500), (3, 300)));
        view.Take(new PlayerLeft(2));
        view.Take(new OutOfRange(2, 6));
        Assert.Equal([3], view.Take(At(6, (3, 300)))!.Value.Snapshot.Others.Select(o => o.PlayerId));

        view.Take(new Rarely(2, 3, 1, 70, 0));
        view.Take(new Effect(2, 40, true, 60));

        // What was sent before it left is not taken for a coming back, however late it is.
        Assert.Equal([3], view.Take(At(5 + View.OnItsWayTurns, (2, 500), (3, 300)))!.Value.Snapshot.Others.Select(o => o.PlayerId));

        var back = view.Take(At(6 + View.OnItsWayTurns, (2, 900), (3, 300)))!.Value;
        var shown = back.Snapshot.Others.Single(o => o.PlayerId == 2);
        Assert.Equal((new State(900, 0, 0), (byte)3, (byte)70, true), (shown.State, shown.Place, shown.Suit, shown.Marked));
        Assert.Contains(2, back.Moved);
    }

    [Fact]
    public void ASecondBodyThatGoesTakesNothingOfTheFirstWithIt()
    {
        // The server drops a body that it took up beside another server's (Cell.Elsewhere), and still sends the other's: its
        // rare values are not told again, so they are kept.
        var view = new View(1);
        view.Take(new Rarely(2, 3, 1, 70, 0));
        view.Take(new Effect(2, 40, true, 60));
        view.Take(At(5, (2, 500)));
        view.Take(new PlayerLeft(2));

        var shown = Assert.Single(view.Take(At(6 + View.OnItsWayTurns, (2, 900)))!.Value.Snapshot.Others);
        Assert.Equal(((byte)3, (byte)70, (byte)40), (shown.Place, shown.Suit, shown.YourLock));
    }

    [Fact]
    public void AComradeWhoLogsOutAndComesBackIsSeenByTheOneWhoStayed()
    {
        var (outbox, view, roster) = (new Outbox(1), new View(1), new Roster(1));
        var comrade = new Other(2, new State(200, 0, 0), Place: 2);
        IReadOnlyList<int> Turn(uint turn, params Other[] others)
        {
            IReadOnlyList<int> shown = [];
            foreach (var (_, message) in outbox.Next(new WorldState(turn, others, new You(100, 0, 0)), new State(0, 0, 0)))
            {
                if (view.Take(message) is { } taken)
                {
                    shown = [.. roster.Apply(taken.Snapshot).Show.Select(o => o.PlayerId)];
                }
            }

            return shown;
        }

        Assert.Equal([2], Turn(5, comrade));
        view.Take(new PlayerLeft(2));
        Assert.True(roster.Leave(2));
        for (var turn = 6u; turn < 40; turn++)
        {
            Assert.Empty(Turn(turn));
        }

        Assert.Equal([2], Turn(40, comrade));
    }

    [Fact]
    public void MovedListsOnlyTheIdsInThisPositions()
    {
        var view = new View(1);
        view.Take(At(5, (2, 500)));
        var result = view.Take(At(6, (3, 300)));

        Assert.NotNull(result);
        Assert.Equal([3], result.Value.Moved);
        Assert.Equal([2, 3], result.Value.Snapshot.Others.Select(o => o.PlayerId).Order());
    }

    [Fact]
    public void TwoChunksOfOneTurnGiveTwoSnapshots()
    {
        var view = new View(1);
        var first = view.Take(new Positions(8, [new Moved(2, new State(200, 0, 0))], new You(90, 0, 10)));
        var second = view.Take(At(8, (3, 300)));

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(8u, first.Value.Snapshot.Turn);
        Assert.Equal(8u, second.Value.Snapshot.Turn);
        Assert.Equal([2], first.Value.Snapshot.Others.Select(o => o.PlayerId));
        Assert.Equal([2, 3], second.Value.Snapshot.Others.Select(o => o.PlayerId).Order());
        Assert.Equal(new You(90, 0, 10), first.Value.Snapshot.You);
    }

    [Fact]
    public void AChunkWithoutYouKeepsTheSuitButNotTheFlash()
    {
        var view = new View(1);
        view.Take(new Positions(8, [], new You(90, 1, 10)));
        var result = view.Take(At(8, (3, 300)));

        Assert.NotNull(result);
        Assert.Equal(new You(90, 1, 0), result.Value.Snapshot.You);
    }

    [Fact]
    public void ADuplicatedFirstChunkDoesNotRepeatTheFlash()
    {
        var view = new View(1);
        view.Take(new Positions(8, [new Moved(3, new State(300, 0, 0))], new You(90, 1, 10)));
        var again = view.Take(new Positions(8, [new Moved(3, new State(300, 0, 0))], new You(90, 1, 10)));
        var later = view.Take(At(8, (4, 400)));

        Assert.Null(again);
        Assert.NotNull(later);
        Assert.Equal(new You(90, 1, 0), later.Value.Snapshot.You);
    }

    [Fact]
    public void AnEmptyPositionsWithYouIsNews()
    {
        var view = new View(1);
        var result = view.Take(new Positions(8, [], new You(90, 0, 0)));

        Assert.NotNull(result);
        Assert.Empty(result.Value.Snapshot.Others);
        Assert.Empty(result.Value.Moved);
    }

    [Fact]
    public void OutOfRangeRemovesTheOtherAndAStaleChunkDoesNotBringItBack()
    {
        var view = new View(1);
        view.Take(At(6, (2, 600), (3, 300)));
        Assert.Null(view.Take(new OutOfRange(2)));
        Assert.Null(view.Take(At(5, (2, 500))));
        var result = view.Take(At(7, (3, 310)));

        Assert.NotNull(result);
        Assert.Equal([3], result.Value.Snapshot.Others.Select(o => o.PlayerId));

        var back = view.Take(At(8, (2, 800)));
        Assert.NotNull(back);
        Assert.Equal(new Other(2, new State(800, 0, 0)), back.Value.Snapshot.Others.Single(o => o.PlayerId == 2));
    }

    [Fact]
    public void AnOutOfRangeKeepsOutALateChunkSentBeforeItsTurn()
    {
        var view = new View(1);
        view.Take(At(15, (2, 1500), (3, 300)));
        // The server sent turns 16 to 19 and then, after turn 20, the reliable OutOfRange, which overtakes them.
        Assert.Null(view.Take(new OutOfRange(2, 20)));
        var late = view.Take(At(18, (2, 1800), (3, 310)));

        Assert.NotNull(late);
        Assert.Equal([3], late.Value.Snapshot.Others.Select(o => o.PlayerId));
        Assert.Equal([3], view.Take(At(21, (3, 320)))!.Value.Snapshot.Others.Select(o => o.PlayerId));
    }

    [Fact]
    public void OutOfRangeRemovesButALaterRarelyBringsBack()
    {
        var view = new View(1);
        view.Take(new Rarely(2, 3, 1, 70, 1));
        view.Take(At(6, (2, 600), (3, 300)));
        Assert.Null(view.Take(new OutOfRange(2)));
        var gone = view.Take(At(7, (3, 310)));
        Assert.NotNull(gone);
        Assert.Equal([3], gone.Value.Snapshot.Others.Select(o => o.PlayerId));

        // Unlike PlayerLeft, coming back into range shows the other again, with the rare values sent afresh.
        Assert.Null(view.Take(new Rarely(2, 4, 0, 50, 0)));
        var back = view.Take(At(9, (2, 900)));

        Assert.NotNull(back);
        Assert.Equal(new Other(2, new State(900, 0, 0), Place: 4, Suit: 50), back.Value.Snapshot.Others.Single(o => o.PlayerId == 2));
    }

    [Fact]
    public void TheViewNeverShowsItsOwnPlayer()
    {
        var view = new View(1);
        var result = view.Take(At(5, (1, 100), (2, 200)));

        Assert.NotNull(result);
        Assert.Equal([2], result.Value.Snapshot.Others.Select(o => o.PlayerId));
        Assert.Equal([2], result.Value.Moved);
    }

    [Fact]
    public void OtherMessagesAreNotNews()
    {
        var view = new View(1);
        Assert.Null(view.Take(new Mark()));
    }

    [Fact]
    public void AnOlderChunkDoesNotTakeBackTheSuit()
    {
        var view = new View(1);
        view.Take(new Positions(9, [], new You(60, 1, 0)));
        Assert.Null(view.Take(new Positions(8, [], new You(90, 0, 0))));
        var result = view.Take(At(9, (3, 300)));

        Assert.NotNull(result);
        Assert.Equal(new You(60, 1, 0), result.Value.Snapshot.You);
    }

    [Fact]
    public void AnOlderChunkThatMovesSomeoneShowsTheNewerSuit()
    {
        var view = new View(1);
        view.Take(new Positions(9, [], new You(60, 1, 0)));
        var result = view.Take(new Positions(8, [new Moved(3, new State(300, 0, 0))], new You(90, 0, 15)));

        Assert.NotNull(result);
        Assert.Equal(new You(60, 1, 0), result.Value.Snapshot.You);
    }

    [Fact]
    public void ALateOlderChunkIsStampedWithTheNewestTurn()
    {
        var view = new View(1);
        view.Take(At(9, (2, 200)));
        var result = view.Take(At(8, (3, 300)));

        Assert.NotNull(result);
        Assert.Equal(9u, result.Value.Snapshot.Turn);
        Assert.Equal([2, 3], result.Value.Snapshot.Others.Select(o => o.PlayerId).Order());
    }

    [Fact]
    public void AnOtherNotSentForThirtyTurnsIsRemoved()
    {
        var view = new View(1);
        view.Take(new Rarely(2, 3, 1, 70, 1));
        view.Take(At(10, (2, 200), (3, 300)));

        // At exactly StaleAfterTurns behind, the other stays; one turn more and it is let go.
        var atEdge = view.Take(At(10 + View.StaleAfterTurns, (3, 310)));
        var past = view.Take(At(11 + View.StaleAfterTurns, (3, 320)));

        Assert.Equal(30u, View.StaleAfterTurns);
        Assert.Equal([2, 3], atEdge!.Value.Snapshot.Others.Select(o => o.PlayerId).Order());
        Assert.Equal([3], past!.Value.Snapshot.Others.Select(o => o.PlayerId));
    }

    [Fact]
    public void ARarelyTakenBeforeTheSweepIsKept()
    {
        var view = new View(1);
        view.Take(At(10, (2, 200)));
        view.Take(At(35, (3, 300)));

        // After a hand-over the new server sends the other's rare values once; its old position is swept before its
        // first new positions come.
        view.Take(new Rarely(2, 4, 1, 50, 1));
        view.Take(new Effect(2, 30, true, 0));
        var swept = view.Take(At(41, (3, 310)));
        var back = view.Take(At(42, (2, 420)));

        Assert.DoesNotContain(swept!.Value.Snapshot.Others, o => o.PlayerId == 2);
        var other = Assert.Single(back!.Value.Snapshot.Others, o => o.PlayerId == 2);
        Assert.Equal(
            new Other(2, new State(420, 0, 0), NoticesYou: 1, Place: 4, YourLock: 30, Marked: true, WarnPercent: 0, Suit: 50, Body: 1),
            other);
    }

    [Fact]
    public void AStaleOtherComesBackWithItsNextPositions()
    {
        var view = new View(1);
        view.Take(new Rarely(2, 3, 1, 70, 1));
        view.Take(At(10, (2, 200)));
        view.Take(At(41, (3, 300)));

        // A late chunk from before it went stale does not bring it back.
        var late = view.Take(At(9, (2, 190)));
        view.Take(new Rarely(2, 4, 0, 50, 0));
        var back = view.Take(At(42, (2, 420)));

        Assert.Null(late);
        Assert.NotNull(back);
        var other = Assert.Single(back.Value.Snapshot.Others, o => o.PlayerId == 2);
        Assert.Equal(new State(420, 0, 0), other.State);
        Assert.Equal(4, other.Place);
        Assert.Contains(2, back.Value.Moved);
    }
}
