using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Footsteps in the cell: a runner on any ground but water lays one every fifth turn; the others near it are sent the
// ones within 30 m every tenth turn.
public class CellTraceTests
{
    private const int RunStep = 53;
    private const int CreepStep = 10;
    private const int WalkStep = 33;
    private const long Origin = 1_766_000_000_000;

    private static Cell Two(int observerX)
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(observerX, 0, 0), "abc");
        return cell;
    }

    // Player 1 steps stepCm east each server turn from turn from to turn to; returns the traces sent on the last
    // tenth turn, by player.
    private static Dictionary<int, TracesNear> Go(Cell cell, uint from, uint to, int stepCm)
    {
        var sent = new Dictionary<int, TracesNear>();
        for (var turn = from; turn <= to; turn++)
        {
            var state = cell.Members.Single(m => m.PlayerId == 1).State;
            cell.Update(1, new PlayerState(turn, state with { XCm = state.XCm + stepCm }));
            cell.Tick(turn);
            foreach (var (id, message) in cell.TracesToSend(turn))
            {
                sent[id] = message;
            }
        }

        return sent;
    }

    [Fact]
    public void ARunnerOnFirmGroundForTwoSecondsLaysFourTraces()
    {
        var cell = Two(-1700);

        Go(cell, 1, 20, RunStep);

        Assert.Equal(4, cell.Traces.Count);
    }

    [Theory]
    [InlineData(WalkStep)]
    [InlineData(CreepStep)]
    [InlineData(0)]
    public void AWalkerACreeperAndAStandingPlayerLayNothing(int stepCm)
    {
        var cell = Two(-1700);

        Go(cell, 1, 40, stepCm);

        Assert.Equal(0, cell.Traces.Count);
    }

    [Fact]
    public void ARunnerWhoStopsStopsLaying()
    {
        var cell = Two(-1700);
        Go(cell, 1, 20, RunStep);

        Go(cell, 21, 60, 0);

        Assert.Equal(4, cell.Traces.Count);
    }

    [Fact]
    public void ADownedRunnerLaysNothingMore()
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(2000, 0, 0), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        var x = 2000;
        uint turn = 1;
        for (; turn <= 200; turn++)
        {
            x += turn <= 10 ? RunStep : 0;
            cell.Update(2, new PlayerState(turn, new State(x, 0, 0)));
            cell.Tick(turn);
        }

        var laid = cell.Traces.Count;
        Assert.Equal(2, laid);
        for (var shot = 0; shot < 5; shot++)
        {
            Assert.NotNull(cell.Fire(1));
            for (var end = turn + 30; turn < end; turn++)
            {
                cell.Tick(turn);
            }
        }

        Assert.Equal(2, cell.Tick(turn++).Single(t => t.PlayerId == 2).Message.You!.Body);
        for (var end = turn + 100; turn < end; turn++)
        {
            x += RunStep;
            cell.Update(2, new PlayerState(turn, new State(x, 0, 0)));
            cell.Tick(turn);
        }

        Assert.Equal(laid, cell.Traces.Count);
    }

    [Theory]
    [InlineData(Pace.Run, GroundKind.Firm, true)]
    [InlineData(Pace.Run, GroundKind.Soft, true)]
    [InlineData(Pace.Run, GroundKind.Water, false)]
    [InlineData(Pace.Walk, GroundKind.Firm, false)]
    [InlineData(Pace.Creep, GroundKind.Soft, false)]
    [InlineData(Pace.Still, GroundKind.Firm, false)]
    public void OnlyARunnerNotInWaterLays(Pace pace, GroundKind kind, bool lays) =>
        Assert.Equal(lays, Cell.LaysATrace(pace, kind));

    [Fact]
    public void AMemberTwentyMetresBehindIsSentTheTracesAndOneFortyMetresAwayAnEmptyMessage()
    {
        var near = Go(Two(-1700), 1, 20, RunStep);
        var far = Go(Two(-4500), 1, 20, RunStep);

        var heard = near[2];
        Assert.Equal(20u, heard.Turn);
        Assert.Equal(4, heard.Marks.Length);
        Assert.Equal([99, 99, 99, 100], heard.Marks.Select(m => (int)m.FreshPercent).Order());
        Assert.Equal([265, 530, 795, 1060], heard.Marks.Select(m => m.XCm).Order());
        Assert.Empty(far[2].Marks);
    }

    [Fact]
    public void NothingIsSentOffTheTenthTurn()
    {
        var cell = Two(-1700);
        Go(cell, 1, 9, RunStep);

        Assert.Empty(cell.TracesToSend(9));
        Assert.Equal(2, cell.TracesToSend(10).Count);
    }

    [Fact]
    public void TheMarksAreGoneAfterFifteenClearMinutes()
    {
        var cell = Two(-1700);
        Go(cell, 1, 20, RunStep);
        var stillThere = Go(cell, 21, 6000, 0);
        Assert.Equal(4, stillThere[2].Marks.Length);
        Assert.All(stillThere[2].Marks, m => Assert.Equal(33, m.FreshPercent));

        var gone = Go(cell, 6001, 9030, 0);

        Assert.Empty(gone[2].Marks);
    }

    [Fact]
    public void InRainTheMarksAreGoneAfterThreeMinutes()
    {
        var cell = Two(-1700);
        cell.SetDay(new WorldClock(Origin, DayClock.Parse("10:00"), true, Weather.Rain, false), Origin);
        Assert.Equal(Weather.Rain, cell.Weather);
        Go(cell, 1, 20, RunStep);

        var before = Go(cell, 21, 1700, 0);
        var after = Go(cell, 1701, 1830, 0);

        Assert.Equal(4, before[2].Marks.Length);
        Assert.Empty(after[2].Marks);
    }
}
