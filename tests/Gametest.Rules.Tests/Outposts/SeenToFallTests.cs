using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Whoever had a person in sight as it went down sees it lie there for 5 s, in a world with the distress signal: a hit at a
// distance is no longer the end of what is seen. Ten turns are a second, and nobody is perceived at 87 m who stands still.
public class SeenToFallTests
{
    private const int Aims = 1;
    private const int Falls = 2;
    private const int Looks = 3;
    private const int FarCm = 8_700;

    private static readonly Condition AlmostDown = new(0, BodyState.Damaged);

    [Fact]
    public void TheOneWhoShootsSeesTheFallenFiveSecondsAndNoLonger()
    {
        var cell = NewCell();
        AimFar(cell);
        Assert.Equal(BodyState.Downed, cell.Fire(Aims)!.Condition!.Value.Body);

        var seen = SeenTurns(cell, Aims, from: 201, turns: 70);

        Assert.Equal((byte)BodyState.Downed, seen[0].Of.Body);
        Assert.Contains(seen, s => s.Turn == 201 + 49);
        Assert.DoesNotContain(seen, s => s.Turn >= 201 + 51);
        Assert.Equal(Enumerable.Range(201, 50), seen.Select(s => s.Turn));
    }

    [Fact]
    public void NobodyWhoDidNotSeeThemBeforeSeesThemByIt()
    {
        var cell = NewCell();
        AimFar(cell);
        Join(cell, Looks, FarCm - 8_500);
        cell.Tick(201);
        Assert.Null(Of(cell.Tick(202), Looks));
        Assert.NotNull(cell.Fire(Aims));

        for (uint turn = 203; turn < 260; turn++)
        {
            Assert.Null(Of(cell.Tick(turn), Looks));
        }
    }

    [Fact]
    public void SeeingIsEnoughWithoutALock()
    {
        var cell = NewCell();
        Join(cell, Looks, 0);
        cell.Tick(1);
        cell.SetShadows(2, [Person(500)], 2);
        Assert.NotNull(Of(cell.Tick(2), Looks));

        // Out of all reach in the very turn of the fall, and it was sent in the turn before.
        cell.SetShadows(2, [Person(FarCm, BodyState.Downed)], 3);

        Assert.NotNull(Of(cell.Tick(3), Looks));
        Assert.NotNull(Of(Later(cell, 3, 49, Person(FarCm, BodyState.Downed)), Looks));
        Assert.Null(Of(Later(cell, 3, 51, Person(FarCm, BodyState.Downed)), Looks));
    }

    [Fact]
    public void ItIsSightAloneNoMarkNoLockAndNoShot()
    {
        var cell = NewCell();
        AimFar(cell);
        Assert.NotNull(cell.Fire(Aims));

        for (uint turn = 201; turn < 250; turn++)
        {
            var fallen = Of(cell.Tick(turn), Aims)!;
            Assert.False(fallen.Marked);
            Assert.Equal(0, fallen.YourLock);
            Assert.Null(cell.Mark(Aims, cell.Turn));
            Assert.Null(cell.Fire(Aims));
        }
    }

    [Fact]
    public void TheCallForHelpIsSeenToo()
    {
        var cell = NewCell();
        AimFar(cell);
        Assert.NotNull(cell.Fire(Aims));
        Assert.Equal((byte)HandsHold.Nothing, Of(cell.Tick(201), Aims)!.Hands);

        Assert.True(cell.CallForHelp(Falls));

        Assert.Equal((byte)HandsHold.Signal, Of(cell.Tick(202), Aims)!.Hands);
    }

    [Theory]
    [InlineData(BodyState.Healthy)]
    [InlineData(BodyState.Downed)]
    public void WhereTheyAreMovedToIsNeverSent(BodyState there)
    {
        var cell = NewCell();
        Join(cell, Looks, 0);
        cell.Tick(1);
        cell.SetShadows(2, [Person(500)], 2);
        cell.Tick(2);
        cell.SetShadows(2, [Person(FarCm, BodyState.Downed)], 3);
        Assert.NotNull(Of(cell.Tick(3), Looks));

        Assert.Null(Of(Later(cell, 3, 1, Person(80_000, there)), Looks));

        // And it is over: not in the first place again either.
        Assert.Null(Of(Later(cell, 3, 2, Person(FarCm, BodyState.Downed)), Looks));
    }

    [Fact]
    public void ItHoldsForOneWhoFallsOnAnotherServer()
    {
        var west = NewCell();
        var east = NewCell();
        Join(west, Aims, 0);
        Join(east, Falls, 500, AlmostDown);
        Both(west, east, 1);
        Assert.Equal(Falls, west.Mark(Aims, west.Turn));
        Move(east, Falls, FarCm);
        for (uint turn = 2; turn <= 200; turn++)
        {
            Both(west, east, turn);
        }

        // The shot goes with the copies, and what became of it comes back with them.
        Assert.NotNull(west.Fire(Aims));
        List<(uint Turn, Other? Of)> told = [];
        for (uint turn = 201; turn < 280; turn++)
        {
            told.Add((turn, Of(Both(west, east, turn), Aims)));
        }

        var fell = told.First(t => t.Of?.Body == (byte)BodyState.Downed).Turn;
        Assert.InRange(fell, 201u, 204u);
        Assert.All(told, t => Assert.Equal(t.Turn < fell + 50, t.Of is not null));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(220)]
    public void ItGoesWithTheOneWhoSawToAnotherServer(int crosses)
    {
        var west = NewCell();
        var east = NewCell();
        Join(west, Aims, 0);
        Join(west, Falls, 500, AlmostDown);
        west.Tick(1);
        Move(west, Falls, FarCm);
        Assert.Equal(Falls, west.Mark(Aims, west.Turn));
        for (uint turn = 2; turn <= 200; turn++)
        {
            west.Tick(turn);
            east.Tick(turn);
        }

        Assert.NotNull(west.Fire(Aims));
        List<int> seen = [];
        for (var turn = 201; turn < 280; turn++)
        {
            if (turn == crosses + 1)
            {
                east.Adopt(Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(west.Release(Aims)!)));
            }

            east.SetShadows(1, [.. west.Copies], (uint)turn);
            var (inWest, inEast) = (west.Tick((uint)turn), east.Tick((uint)turn));
            if (Of(turn > crosses ? inEast : inWest, Aims) is not null)
            {
                seen.Add(turn);
            }
        }

        Assert.Equal(Enumerable.Range(201, 50), seen);
    }

    [Fact]
    public void WhatStandsBetweenHidesTheFallen()
    {
        var cell = new Cell { Distress = true, Outpost = true, Silo = true };
        var (west, east) = (Silo.XCm - 4_000, Silo.XCm + 4_500);
        Join(cell, Looks, west, northCm: Silo.ZCm);
        cell.Tick(1);
        cell.SetShadows(2, [Person(west + 500, northCm: Silo.ZCm)], 2);
        Assert.NotNull(Of(cell.Tick(2), Looks));
        var fallen = Person(east, BodyState.Downed, Silo.ZCm);

        Assert.Null(Of(Later(cell, 2, 1, fallen), Looks));

        // One step aside, and there is nothing between.
        cell.Update(Looks, PlayerState.Of(10, new State(west, Silo.ZCm + 2_000, 0), false, false, 0));
        Assert.NotNull(Of(Later(cell, 2, 2, fallen), Looks));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void WithoutTheSignalAllIsAsBefore(bool distress, bool outpost)
    {
        var cell = new Cell { Distress = distress, Outpost = outpost };
        Join(cell, Looks, 0);
        cell.Tick(1);
        cell.SetShadows(2, [Person(500)], 2);
        Assert.NotNull(Of(cell.Tick(2), Looks));

        Assert.Null(Of(Later(cell, 2, 1, Person(FarCm, BodyState.Downed)), Looks));
    }

    private static Cell NewCell() => new() { Distress = true, Outpost = true };

    private static void Join(Cell cell, int player, int eastCm, Condition? condition = null, int northCm = 0) =>
        cell.Join(player, new State(eastCm, northCm, 0), "abc", condition: condition);

    // There is no ground, so a body goes anywhere in a turn, and stands still there.
    private static void Move(Cell cell, int player, int eastCm) =>
        Assert.Equal(UpdateResult.Updated, cell.Update(player, PlayerState.Of(1, new State(eastCm, 0, 0), false, false, 0)));

    // Marked near by, and then 87 m away for so long that only the lock keeps it in sight.
    private static void AimFar(Cell cell)
    {
        Join(cell, Aims, 0);
        Join(cell, Falls, 500, AlmostDown);
        cell.Tick(1);
        Assert.Equal(Falls, cell.Mark(Aims, cell.Turn));
        Move(cell, Falls, FarCm);
        for (uint turn = 2; turn <= 200; turn++)
        {
            Assert.True(Of(cell.Tick(turn), Aims)!.Marked);
        }
    }

    private static Other Person(int eastCm, BodyState body = BodyState.Healthy, int northCm = 0) =>
        new(Falls, new State(eastCm, northCm, 0), Suit: body == BodyState.Downed ? (byte)0 : (byte)100, Body: (byte)body);

    private static IReadOnlyList<(int PlayerId, WorldState Message)> Later(Cell cell, uint turn, uint after, Other person)
    {
        cell.SetShadows(2, [person], turn + after);
        return cell.Tick(turn + after);
    }

    private static List<(int Turn, Other Of)> SeenTurns(Cell cell, int player, int from, int turns)
    {
        List<(int Turn, Other Of)> seen = [];
        for (var turn = from; turn < from + turns; turn++)
        {
            if (Of(cell.Tick((uint)turn), player) is { } other)
            {
                seen.Add((turn, other));
            }
        }

        return seen;
    }

    // A turn of both servers, each with the other's copies from the turn before; what the west one tells its players.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> Both(Cell west, Cell east, uint turn)
    {
        var fromWest = west.Copies.ToArray();
        west.SetShadows(2, [.. east.Copies], turn);
        east.SetShadows(1, fromWest, turn);
        east.Tick(turn);
        return west.Tick(turn);
    }

    // The one that falls, as this player is told of it, or null when it is not told of it.
    private static Other? Of(IReadOnlyList<(int PlayerId, WorldState Message)> told, int player) =>
        told.Single(t => t.PlayerId == player).Message.Others.SingleOrDefault(o => o.PlayerId == Falls);
}
