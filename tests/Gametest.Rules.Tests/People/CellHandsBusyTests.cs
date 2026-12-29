using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.People;

// Whether one's hands are at work, and what today's shot makes of it, in a world without a fight. Player 1 stands at the silo's
// west side and has marked player 2, who stands further west; places are given from the silo's centre.
public class CellHandsBusyTests
{
    private const int TwentyMetres = 2_000;

    // Beyond the hearing of the safe way at the lock (30 m), and within the reach of a shot. The casing's safe way is heard at 180 m.
    private const int FortyMetres = 4_000;

    private static readonly State AtIt = At(-200);

    private static State At(int x) => new(Silo.XCm + x, Silo.ZCm, 0);

    private static Cell World(int apartCm = TwentyMetres, bool silo = true, bool twoHands = true)
    {
        var cell = new Cell(Ground.SmallWorld) { Silo = silo, SideBySide = true, TwoHands = twoHands };
        cell.Join(1, AtIt, "abc");
        cell.Join(2, At(AtIt.XCm - Silo.XCm - apartCm), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        return cell;
    }

    private static void Says(Cell cell, uint turn, bool holds, State? at = null) =>
        Assert.Equal(UpdateResult.Updated, cell.Update(1, PlayerState.Of(turn, at ?? AtIt, false, holds, (byte)WorkWay.Fast)));

    // One turn in which player 1 says whether he holds, and how far his lock on player 2 has come after it.
    private static byte Turn(Cell cell, uint turn, bool holds)
    {
        Says(cell, turn, holds);
        cell.Work(turn);
        var sees = cell.Tick(turn).Single(t => t.PlayerId == 1).Message.Others.Single(o => o.PlayerId == 2);
        cell.FinishMoves(turn);
        return sees.YourLock;
    }

    // What player 2 is told of player 1 after a turn in which he does not hold: the step, counted from 1, and what he has in the hands.
    private static (int Step, HandsHold Hands) SeenBy2(Cell cell, uint turn)
    {
        Says(cell, turn, holds: false);
        cell.Work(turn);
        var one = cell.Tick(turn).Single(t => t.PlayerId == 2).Message.Others.Single(o => o.PlayerId == 1);
        cell.FinishMoves(turn);
        return (one.WorkStep, (HandsHold)one.Hands);
    }

    // From one turn to another, both included.
    private static List<byte> Turns(Cell cell, uint from, uint to, bool holds)
    {
        List<byte> locks = [];
        for (var turn = from; turn <= to; turn++)
        {
            locks.Add(Turn(cell, turn, holds));
        }

        return locks;
    }

    [Fact]
    public void TodaysShotAsksTheSame()
    {
        var cell = World();
        Assert.Equal(100, Turns(cell, 1, 200, holds: false)[^1]);
        Turn(cell, 201, holds: true);
        Assert.True(cell.HandsAreBusy(1));
        Assert.Null(cell.Fire(1));

        // The next state says that it is let go.
        Says(cell, 202, holds: false);
        Assert.False(cell.HandsAreBusy(1));
        Assert.NotNull(cell.Fire(1));
    }

    // The state that lets go is sent another way than the rest, and can come before one that was sent earlier and says work.
    [Fact]
    public void AnOlderStateThatComesLateDoesNotPutTheHandsBackToWork()
    {
        var cell = World();
        Turns(cell, 1, 200, holds: false);
        Turn(cell, 201, holds: true);
        Says(cell, 203, holds: false);
        Assert.Equal(UpdateResult.Ignored, cell.Update(1, PlayerState.Of(202, AtIt, false, true, (byte)WorkWay.Fast)));
        Assert.False(cell.HandsAreBusy(1));
        Assert.NotNull(cell.Fire(1));
    }

    // It is held a step too far away, where the card says to step closer.
    [Fact]
    public void HeldOutOfReachIsNoWork()
    {
        var cell = World();
        Says(cell, 1, holds: true, At(-Silo.ReachCm - 1));
        cell.Work(1);
        cell.Tick(1);
        Assert.Equal((byte)JobPause.OutOfReach, cell.JobOf(1)!.Pause);

        Assert.False(cell.HandsAreBusy(1));
        Assert.NotNull(cell.Fire(1));
    }

    // His line goes silent with the work held. He is no longer at it when the silo has stopped to count it.
    [Fact]
    public void WhoIsNotHeardIsNotAtWork()
    {
        var cell = World();
        cell.Tick(1);
        Says(cell, 1, holds: true);
        for (var turn = 2u; turn <= 1 + Cell.WorkHeardTurns; turn++)
        {
            cell.Tick(turn);
        }

        Assert.True(cell.HandsAreBusy(1));
        cell.Tick(2 + Cell.WorkHeardTurns);
        Assert.False(cell.HandsAreBusy(1));
    }

    [Fact]
    public void ARunByItselfIsWorkUntilItStops()
    {
        Assert.InRange(FortyMetres, Safely.HearingCm(Silo.Steps[1]) + Silo.ReachCm, AimedShot.RangeCm);
        var cell = World(FortyMetres);
        Turns(cell, 1, 400, holds: true);
        Turn(cell, 401, holds: false);
        Assert.Equal((byte)1, cell.JobOf(1)!.StepsDone);
        Assert.False(cell.HandsAreBusy(1));

        Assert.True(cell.AskSafely(1, true));
        Turn(cell, 402, holds: false);
        Assert.Equal(1, cell.SafelyHand);
        Assert.True(cell.HandsAreBusy(1));
        Assert.False(cell.HandsAreBusy(2));
        Assert.Null(cell.Fire(1));

        // He is seen at it as one who holds it is: with nothing in his hands.
        Assert.Equal((2, HandsHold.Nothing), SeenBy2(cell, 403));

        Assert.True(cell.AskSafely(1, false));
        Turn(cell, 404, holds: false);
        Assert.False(cell.HandsAreBusy(1));
        Assert.NotNull(cell.Fire(1));
    }

    // Alone at the lift the silo counts nothing, and he stands there with his hands on it all the same.
    [Fact]
    public void WaitingForASecondHandIsWork()
    {
        var cell = World();
        var turn = 0u;
        while (cell.JobOf(1)!.Pause != (byte)JobPause.SecondHand)
        {
            Assert.True(turn < 1_500, "he never came to the lift");
            Turn(cell, ++turn, holds: true);
        }

        Assert.False(cell.JobOf(1)!.Working);
        Assert.True(cell.HandsAreBusy(1));
        Assert.Null(cell.Fire(1));
    }

    // It is done, and he holds on. That is meant: the work must be let go, and until it is nothing is fired.
    [Fact]
    public void HeldAtASiloThatIsFinishedIsWorkUntilItIsLetGo()
    {
        var cell = World(twoHands: false);
        var turn = 0u;
        while (cell.JobOf(1)!.StepsDone < Silo.Steps.Count)
        {
            Assert.True(turn < 3_000, "he never finished it");
            Turn(cell, ++turn, holds: true);
        }

        Turn(cell, ++turn, holds: true);
        Assert.False(cell.JobOf(1)!.Working);
        Assert.True(cell.HandsAreBusy(1));
        Assert.Null(cell.Fire(1));

        Turn(cell, ++turn, holds: false);
        Assert.False(cell.HandsAreBusy(1));
        Assert.NotNull(cell.Fire(1));
    }

    [Fact]
    public void TheMarkAndTheLockStandThroughTheWork()
    {
        var (atTheSilo, noSilo) = (World(), World(silo: false));

        var locks = Turns(atTheSilo, 1, 100, holds: true);

        Assert.True(atTheSilo.HandsAreBusy(1));
        Assert.False(noSilo.HandsAreBusy(1));
        Assert.True(locks[0] < locks[^1], "it did not grow, so this says nothing");
        Assert.Equal(Turns(noSilo, 1, 100, holds: true), locks);
    }

    // Nor the one with number 0, by which a silo that nobody runs by itself is known.
    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void WhoIsNoMemberHasNoHandsAtWork(int player) => Assert.False(World().HandsAreBusy(player));
}
