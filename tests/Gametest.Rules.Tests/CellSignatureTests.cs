using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellSignatureTests
{
    private static readonly State Origin = new(0, 0, 0);

    private static Other OtherSeenBy(Cell cell, uint turn, int receiver, int other) =>
        cell.Tick(turn).Single(t => t.PlayerId == receiver).Message.Others.Single(o => o.PlayerId == other);

    private static Perception NoticesYou(Cell cell, uint turn, int receiver, int other) =>
        (Perception)OtherSeenBy(cell, turn, receiver, other).NoticesYou;

    // Moves player 1 from the origin 80 cm a turn, at turns 1 and 2: 1200 cm/s at 15 turns a second, running.
    private static void Run(Cell cell)
    {
        cell.Update(1, new PlayerState(1, Origin));
        cell.Update(1, new PlayerState(2, new State(80, 0, 0)));
    }

    [Fact]
    public void AStillPlayerSixtyMetresAwayIsNotNoticed()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(6000, 0, 0), "abc");

        Assert.Equal(Perception.NotNoticed, NoticesYou(cell, 1, 1, 2));
        Assert.Equal(Perception.NotNoticed, NoticesYou(cell, 1, 2, 1));
    }

    [Fact]
    public void ARunningPlayerIsHeardSixtyMetresAwayAndTheStillOneIsNot()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(6080, 0, 0), "abc");

        Run(cell);

        Assert.Equal(Movement.Running, cell.MovementOf(1));
        Assert.Equal(Perception.Heard, NoticesYou(cell, 3, 1, 2));
        Assert.Equal(Perception.NotNoticed, NoticesYou(cell, 3, 2, 1));
    }

    [Fact]
    public void APlayerNineMetresAwayIsSeen()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(0, 900, 0), "abc");

        Assert.Equal(Perception.Seen, NoticesYou(cell, 1, 1, 2));
        Assert.Equal(Perception.Seen, NoticesYou(cell, 1, 2, 1));
    }

    [Fact]
    public void AShadowSixtyMetresAwayHearsARunningPlayer()
    {
        // The shadow is there before the player joins, so the player's first verdict perceives it (standing, 80 m by heat).
        var cell = new Cell();
        cell.SetShadows(2, [new Other(7, new State(80, 6000, 0), Place: 3)], 1);
        cell.Join(1, Origin, "abc");

        Run(cell);

        var shadow = OtherSeenBy(cell, 2, 1, 7);
        Assert.Equal(Perception.Heard, (Perception)shadow.NoticesYou);
        Assert.Equal(3, shadow.Place);
    }

    [Fact]
    public void ABridgeIsPerceivedByTheSameRule()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(500, 0, 0), "abc", 2);
        cell.Release(2);

        var bridge = OtherSeenBy(cell, 1, 1, 2);
        Assert.Equal(Perception.Seen, (Perception)bridge.NoticesYou);
        Assert.Equal(2, bridge.Place);
    }

    [Fact]
    public void EightMetresASecondInClientTurnsIsRunning()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Update(1, new PlayerState(1, Origin));
        cell.Update(1, new PlayerState(2, new State(53, 0, 0)));

        // 53 cm in one fifteenth of a second is 795 cm/s.
        Assert.Equal(Movement.Running, cell.MovementOf(1));
    }

    [Fact]
    public void FiveMetresASecondInClientTurnsIsWalking()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Update(1, new PlayerState(1, Origin));
        cell.Update(1, new PlayerState(16, new State(500, 0, 0)));

        Assert.Equal(Movement.Walking, cell.MovementOf(1));
    }

    [Fact]
    public void AJoinerAndItsFirstStateAreStill()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        Assert.Equal(Movement.Still, cell.MovementOf(1));

        cell.Update(1, new PlayerState(1, new State(5000, 0, 0)));
        Assert.Equal(Movement.Still, cell.MovementOf(1));
    }

    [Fact]
    public void AJumpOverTwentyMetresASecondIsStill()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Update(1, new PlayerState(1, Origin));
        cell.Update(1, new PlayerState(2, new State(134, 0, 0)));

        Assert.Equal(Movement.Still, cell.MovementOf(1));
    }

    [Fact]
    public void ASpeedIsTakenOverTheTurnsBetweenTheStates()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Update(1, new PlayerState(10, Origin));
        cell.Update(1, new PlayerState(14, new State(0, 80, 0)));

        // 80 cm in 4 turns of a fifteenth of a second is 300 cm/s.
        Assert.Equal(Movement.Walking, cell.MovementOf(1));
    }

    [Fact]
    public void AStateAgainAtTheSameTurnKeepsTheEarlierTurnAsTheStart()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        Run(cell);

        cell.Update(1, new PlayerState(2, new State(80, 0, 0)));

        Assert.Equal(Movement.Running, cell.MovementOf(1));
    }

    [Fact]
    public void AnAdoptedPlayerIsStillUntilItsNextState()
    {
        var cell = new Cell();
        cell.Adopt(new HandOver(1, Origin, 4, Place: 1));
        Assert.Equal(Movement.Still, cell.MovementOf(1));

        cell.Update(1, new PlayerState(5, new State(80, 0, 0)));
        Assert.Equal(Movement.Running, cell.MovementOf(1));
    }

    [Fact]
    public void TheMovementOfAnUnknownPlayerIsRefused() =>
        Assert.Throws<KeyNotFoundException>(() => new Cell().MovementOf(1));

    [Fact]
    public void EachOtherCarriesItsPlaceNumber()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc", 1);
        cell.Join(2, new State(500, 0, 0), "abc", 2);

        Assert.Equal(2, OtherSeenBy(cell, 1, 1, 2).Place);
        Assert.Equal(1, OtherSeenBy(cell, 1, 2, 1).Place);
        Assert.Equal([new Other(1, Origin, 0, 1, Hands: 2), new Other(2, new State(500, 0, 0), 0, 2, Hands: 2)], cell.Copies);
    }

    [Fact]
    public void ThePlaceNumberSurvivesAHandOver()
    {
        var from = new Cell();
        from.Join(2, new State(500, 0, 0), "abc", 2);
        var handOver = from.Release(2);
        Assert.Equal(2, handOver!.Place);
        Assert.Equal(2, from.Latest(handOver).Place);

        var to = new Cell();
        to.Join(1, Origin, "abc", 1);
        to.Adopt(handOver);

        Assert.Equal(2, OtherSeenBy(to, 1, 1, 2).Place);
        Assert.Equal(2, to.Copies.Single(o => o.PlayerId == 2).Place);
    }

    [Fact]
    public void APlayerTakenUpFromAFallenServerKeepsItsShadowsPlaceNumber()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc", 1);
        cell.SetShadows(2, [new Other(7, new State(500, 0, 0), Place: 2)], 1);
        cell.DropShadowsOf(2);
        Assert.Equal(2, OtherSeenBy(cell, 2, 1, 7).Place);

        cell.Expect(7);
        cell.Update(7, new PlayerState(3, new State(500, 0, 0)));

        Assert.Equal(2, OtherSeenBy(cell, 3, 1, 7).Place);
    }

    [Fact]
    public void APlayerTakenUpWithoutABridgeHasNoPlaceNumber()
    {
        var cell = new Cell();
        cell.Expect(7);
        cell.Update(7, new PlayerState(3, Origin));

        Assert.Equal(0, cell.Copies.Single().Place);
    }

    [Fact]
    public void ASpeedIsTheDistanceOverTheTurnsInCentimetresPerSecond()
    {
        Assert.Equal(15, Gametest.Rules.Protocol.Protocol.ClientTurnsPerSecond);
        Assert.Equal(1200, Cell.SpeedCmPerSecond(Origin, new State(80, 0, 0), 1));
        Assert.Equal(750, Cell.SpeedCmPerSecond(Origin, new State(30, 40, 0), 1));
        Assert.Equal(375, Cell.SpeedCmPerSecond(Origin, new State(30, 40, 0), 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => Cell.SpeedCmPerSecond(Origin, Origin, 0));
    }

    [Fact]
    public void AHugeSpeedOrDistanceStopsAtTheLargestInteger()
    {
        var far = new State(int.MaxValue, int.MaxValue, 0);
        var near = new State(int.MinValue, int.MinValue, 0);

        Assert.Equal(int.MaxValue, Cell.SpeedCmPerSecond(near, far, 1));
        Assert.Equal(int.MaxValue, Cell.DistanceCm(near, far));
        Assert.Equal(5, Cell.DistanceCm(Origin, new State(-3, -4, 0)));
    }
}
