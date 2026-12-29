using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Hearing;

// A shot and a silo's alarm are heard by those within hearing, and only by them, and only as ears would: a direction and a rough
// distance.
public class CellHearingTests
{
    private const byte Shot = (byte)LoudKind.Shot;
    private const byte Alarm = (byte)LoudKind.Alarm;

    // Player 1 shoots at player 2, 9 m east of it, in turn 101; the others stand where they are said to, from 3.
    private static (Cell Cell, IReadOnlyList<(int PlayerId, Heard Message)> Heard) AfterAShot(Cell cell, State shooter, params State[] others)
    {
        cell.Join(1, shooter, "abc");
        cell.Join(2, shooter with { XCm = shooter.XCm + 900 }, "abc");
        for (var i = 0; i < others.Length; i++)
        {
            cell.Join(3 + i, others[i], "abc");
        }

        cell.Tick(100);
        Assert.Empty(cell.HeardToSend(100));
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        Assert.NotNull(cell.Fire(1));
        cell.Tick(101);
        return (cell, cell.HeardToSend(101));
    }

    [Fact]
    public void AShotIsHeardOnceWithinHearingAndByNoOneBeyond()
    {
        var (cell, heard) = AfterAShot(new Cell(), new State(0, 0, 0), new State(0, -140_000, 0), new State(0, 151_000, 0));

        // Nine metres off, and 1.4 km to the north of it; not the one who shot, nor one 1.51 km away.
        Assert.Equal([2, 3], heard.Select(h => h.PlayerId));
        Assert.Equal([new HeardSound(Shot, -9_000, 250)], heard[0].Message.Sounds);
        Assert.Equal([new HeardSound(Shot, 18_000, 1_500)], heard[1].Message.Sounds);
        Assert.Equal(101u, heard[1].Message.Turn);

        cell.Tick(102);
        Assert.Empty(cell.HeardToSend(102));
    }

    [Fact]
    public void RainTakesHalfOfIt()
    {
        var cell = new Cell();
        cell.SetDay(new WorldClock(0, DayClock.NoonMs, true, Weather.Rain), 1);

        var (_, heard) = AfterAShot(cell, new State(0, 0, 0), new State(0, -140_000, 0), new State(0, -74_000, 0));

        Assert.Equal([2, 4], heard.Select(h => h.PlayerId));
    }

    // Round something solid as round a hill: half as far.
    [Fact]
    public void BehindTheSiloItIsHeardHalfAsFar()
    {
        var shooter = new State(Silo.XCm - 500, Silo.ZCm, 0);
        State[] others = [new(Silo.XCm + 70_000, Silo.ZCm, 0), new(Silo.XCm + 90_000, Silo.ZCm, 0), new(Silo.XCm - 500, Silo.ZCm + 90_000, 0)];
        var cell = new Cell { Silo = true };
        cell.Join(1, shooter, "abc");
        cell.Join(2, shooter with { ZCm = shooter.ZCm + 5_000 }, "abc");
        for (var i = 0; i < others.Length; i++)
        {
            cell.Join(3 + i, others[i], "abc");
        }

        cell.Tick(100);
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        Assert.NotNull(cell.Fire(1));
        cell.Tick(101);

        Assert.Equal([2, 3, 5], cell.HeardToSend(101).Select(h => h.PlayerId));
    }

    // Player 1 works at the silo and lets the counter run out; the others stand 2.9 and 3.1 km south of it, and beside it.
    private static List<(uint Turn, int PlayerId, HeardSound Sound)> OverAnAlarm(Cell cell, uint to, uint forgetAt = uint.MaxValue)
    {
        cell.Join(1, new State(Silo.XCm, 0, 0), "abc");
        cell.Join(2, new State(Silo.XCm, Silo.ZCm + 290_000, 0), "abc");
        cell.Join(3, new State(Silo.XCm, Silo.ZCm + 310_000, 0), "abc");
        List<(uint, int, HeardSound)> all = [];
        for (var turn = 1u; turn <= to; turn++)
        {
            cell.Update(1, PlayerState.Of(turn, new State(Silo.XCm, 0, 0), false, true, (byte)WorkWay.Fast));
            cell.Work(turn);
            if (turn == forgetAt)
            {
                cell.ForgetSilo();
            }

            cell.Tick(turn);
            cell.FinishMoves(turn);
            all.AddRange(cell.HeardToSend(turn).Select(h => (turn, h.PlayerId, Assert.Single(h.Message.Sounds))));
        }

        return all;
    }

    private static Cell WithAlarm() => new() { Silo = true, Disturbs = true, SiloNumbers = new SiloNumbers(30, 1) };

    [Fact]
    public void AnAlarmIsHeardFromTheTurnItGoesOffEveryTwoSecondsForAMinute()
    {
        var heard = OverAnAlarm(WithAlarm(), 1_400);

        // It goes off in turn 650 (CellDisturbanceTests), for 600 turns.
        Assert.Equal(Enumerable.Range(0, 30).Select(i => 650u + (uint)(i * 20)), heard.Where(h => h.PlayerId == 2).Select(h => h.Turn));
        Assert.All(heard.Where(h => h.PlayerId == 2), h => Assert.Equal(new HeardSound(Alarm, 0, 3_000), h.Sound));
        Assert.Contains(heard, h => h.PlayerId == 1);
        Assert.DoesNotContain(heard, h => h.PlayerId == 3);
    }

    [Fact]
    public void ItEndsWhenTheSiloGoesToAnotherServer() =>
        Assert.Equal([650u, 670u, 690u], OverAnAlarm(WithAlarm(), 900, forgetAt: 700).Where(h => h.PlayerId == 2).Select(h => h.Turn));

    [Fact]
    public void ANeighboursPlayersHearAShotOnceThoughItIsToldForSeveralTurns()
    {
        var (cell, _) = AfterAShot(new Cell(), new State(0, 0, 0));
        var neighbour = new Cell();
        neighbour.Join(9, new State(100_000, 0, 0), "abc");
        List<(int PlayerId, Heard Message)> heard = [];
        for (var turn = 102u; turn < 170; turn++)
        {
            cell.Tick(turn);
            neighbour.HearFrom(1, cell.LoudHere, turn);
            cell.HeardToSend(turn);
            neighbour.Tick(turn);
            heard.AddRange(neighbour.HeardToSend(turn));
        }

        Assert.Equal([new HeardSound(Shot, -9_000, 1_000)], Assert.Single(heard).Message.Sounds);
        Assert.Empty(cell.LoudHere);

        // Told of long after it was fired, it is no news.
        neighbour.HearFrom(1, [new LoudSound(Shot, 0, 0, 101, 1)], 170);
        neighbour.Tick(170);
        Assert.Empty(neighbour.HeardToSend(170));
    }

    [Fact]
    public void ANeighboursPlayersHearAnAlarmForAsLongAsItIsToldOf()
    {
        var neighbour = new Cell();
        neighbour.Join(9, new State(100_000, 0, 0), "abc");
        List<uint> heard = [];
        for (var turn = 1u; turn < 200; turn++)
        {
            neighbour.HearFrom(1, turn is >= 10 and <= 100 ? [new LoudSound(Alarm, 0, 0, 10)] : null, turn);
            neighbour.Tick(turn);
            heard.AddRange(neighbour.HeardToSend(turn).Select(_ => turn));
        }

        Assert.Equal([10u, 30u, 50u, 70u, 90u], heard);

        // From a server that says nothing at all any more it holds as long as its shadows do.
        neighbour.HearFrom(1, [new LoudSound(Alarm, 0, 0, 200)], 200);
        Assert.Single(neighbour.HeardToSend(200));
        Assert.Single(neighbour.HeardToSend(200 + Cell.ShadowLifetimeTurns - 1));
        Assert.Empty(neighbour.HeardToSend(200 + (2 * Cell.ShadowLifetimeTurns)));
    }
}
