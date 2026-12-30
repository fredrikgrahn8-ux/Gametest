using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests;

// A cell without ground: every line is clear and every ground firm. A person hears a runner to 270 m and feels the heat
// of a creeper to 88 m and of a standing other to 80 m, so 200 m apart a creeper or a standing other is not perceived
// and a runner is.
public class CellFilterTests
{
    private const int Far = 20_000;

    // A client turn at 15 a second: 10 cm is 150 cm/s, a creep; 53 cm is 795 cm/s, a run.
    private const int CreepStep = 10;
    private const int RunStep = 53;

    private static int[] OthersOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver) =>
        [.. StateOf(tick, receiver).Others.Select(o => o.PlayerId)];

    private static WorldState StateOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver) =>
        tick.Single(t => t.PlayerId == receiver).Message;

    // Ticks each server turn up to toTurn; each mover sends a state every turn, one client turn per server turn, stepCm
    // east of its last (0 for standing). Returns the last tick.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> Go(Cell cell, uint toTurn, params (int Id, int StepCm)[] movers)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> tick = [];
        for (var turn = cell.Turn + 1; turn <= toTurn; turn++)
        {
            foreach (var (id, step) in movers)
            {
                var state = cell.Members.Single(m => m.PlayerId == id).State;
                cell.Update(id, new PlayerState(turn, state with { XCm = state.XCm + step }));
            }

            tick = cell.Tick(turn);
        }

        return tick;
    }

    private static Cell TwoAt(int otherX, HelmetKind receiverHelmet = HelmetKind.Simple)
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc", helmet: receiverHelmet);
        cell.Join(2, new State(otherX, 0, 0), "abc");
        return cell;
    }

    [Fact]
    public void ACreeperTwoHundredMetresAwayIsNotInTheReceiversState()
    {
        var cell = TwoAt(Far);

        Assert.DoesNotContain(2, OthersOf(Go(cell, 5, (2, CreepStep)), 1));
    }

    [Fact]
    public void ARunnerTwoHundredMetresAwayIsPresentFromTheNextDecision()
    {
        var cell = TwoAt(Far);
        Assert.DoesNotContain(2, OthersOf(Go(cell, 5, (2, CreepStep)), 1));

        // Between decisions the last verdict holds: not yet at turn 9, present at the decision of turn 10.
        Assert.DoesNotContain(2, OthersOf(Go(cell, 9, (2, RunStep)), 1));
        Assert.Contains(2, OthersOf(Go(cell, 10, (2, RunStep)), 1));
    }

    [Fact]
    public void ARunnerThatStopsStaysForTwentyTurnsThenIsGone()
    {
        var cell = TwoAt(Far);
        Assert.Contains(2, OthersOf(Go(cell, 10, (2, RunStep)), 1));

        // Last noticed at the decision of turn 10: held through turn 29, gone at the decision of turn 30.
        for (var turn = 11u; turn <= 29; turn++)
        {
            Assert.Contains(2, OthersOf(Go(cell, turn, (2, 0)), 1));
        }

        Assert.DoesNotContain(2, OthersOf(Go(cell, 30, (2, 0)), 1));
    }

    [Fact]
    public void PerceptionIsPerReceiverAndOneWay()
    {
        var cell = TwoAt(Far);

        var tick = Go(cell, 5, (1, RunStep));

        Assert.Contains(1, OthersOf(tick, 2));
        Assert.DoesNotContain(2, OthersOf(tick, 1));
    }

    [Theory]
    [InlineData(Perceiving.NearCm, true)]
    [InlineData(Perceiving.NearCm + 1, false)]
    public void AnOtherWithinTenMetresIsPerceivedOnEveryTurnNotOnlyAtADecision(int distanceCm, bool present)
    {
        var cell = TwoAt(Far);
        Assert.DoesNotContain(2, OthersOf(Go(cell, 5, (2, CreepStep)), 1));

        // Turn 6 is not a decision: only the near rule can bring it in at once.
        cell.Update(2, new PlayerState(6, new State(distanceCm, 0, 0)));
        var tick = cell.Tick(6);

        Assert.Equal(present, OthersOf(tick, 1).Contains(2));
    }

    [Fact]
    public void AnOtherTheMarkerDoesNotPerceiveCannotBeMarkedButARunnerCan()
    {
        // 90 m: within the mark range, beyond a creeper's heat (88 m) and a still other's (80 m).
        var cell = TwoAt(9000);
        Assert.DoesNotContain(2, OthersOf(Go(cell, 5, (2, 0)), 1));
        Assert.Null(cell.Mark(1, cell.Turn));

        Assert.Contains(2, OthersOf(Go(cell, 10, (2, RunStep)), 1));
        Assert.Equal(2, cell.Mark(1, cell.Turn));
    }

    [Fact]
    public void TheOtherTheReceiverHasMarkedStaysWhileCreeping()
    {
        // About 95 m once it has run: within the mark range (100 m), beyond a creeper's heat (88 m); perceived while it runs.
        var cell = TwoAt(9000);
        Assert.Contains(2, OthersOf(Go(cell, 10, (2, RunStep)), 1));

        Assert.Equal(2, cell.Mark(1, cell.Turn));
        var tick = Go(cell, 11, (2, CreepStep));

        Assert.True(StateOf(tick, 1).Others.Single(o => o.PlayerId == 2).Marked);
        Assert.Contains(2, OthersOf(Go(cell, 30, (2, CreepStep)), 1));
    }

    [Fact]
    public void AnOtherWhoseLockWarnsTheReceiverStaysWhileCreeping()
    {
        // The receiver stands in a sensor helmet: a lock on it climbs 7 tenths a turn to 400 and warns from 300, at turn
        // 53 after the receiver, who first ran 10 turns west to be perceived, has been marked. The locker creeps toward it from about
        // 95 m to 90 m, beyond a creeper's heat (88 m), within the mark range.
        var cell = TwoAt(9000, HelmetKind.Sensor);
        Assert.Contains(1, OthersOf(Go(cell, 10, (1, -RunStep)), 2));
        Assert.Equal(1, cell.Mark(2, cell.Turn));

        Assert.DoesNotContain(2, OthersOf(Go(cell, 50, (1, 0), (2, -CreepStep)), 1));

        var tick = Go(cell, 53, (1, 0), (2, -CreepStep));
        Assert.True(StateOf(tick, 1).Others.Single(o => o.PlayerId == 2).WarnPercent > 0);
        Assert.Contains(2, OthersOf(Go(cell, 60, (1, 0), (2, -CreepStep)), 1));
    }

    // Who is shown to somebody can be clicked by them: a mark that names them asks what decides who is sent, and Tab only what one perceives.
    [Fact]
    public void WhoIsShownOnlyForAimingAtTheReceiverIsMarkedByNameAndPassedOverByTab()
    {
        var cell = TwoAt(9000, HelmetKind.Sensor);
        Go(cell, 10, (1, -RunStep));
        Assert.Equal(1, cell.Mark(2, cell.Turn));

        // The lock on them does not warn yet: they are not shown who aims, and can name nobody.
        Assert.DoesNotContain(2, OthersOf(Go(cell, 50, (1, 0), (2, -CreepStep)), 1));
        Assert.Null(cell.Mark(1, cell.Turn, 2));

        Assert.Contains(2, OthersOf(Go(cell, 53, (1, 0), (2, -CreepStep)), 1));
        Assert.Null(cell.Mark(1, cell.Turn));
        Assert.Equal(2, cell.Mark(1, cell.Turn, 2));
        Assert.True(StateOf(Go(cell, 54, (1, 0), (2, -CreepStep)), 1).Others.Single(o => o.PlayerId == 2).Marked);
    }

    [Fact]
    public void WhoIsShownOnlyForBeingNearIsMarkedByNameAsByTab()
    {
        // Just come, so that nobody has decided yet what anybody perceives.
        foreach (var whom in new[] { 0, 2 })
        {
            var cell = TwoAt(Perceiving.NearCm);
            Assert.Equal(2, cell.Mark(1, cell.Turn, whom));
        }
    }

    [Theory]
    [InlineData(Pace.Run, true)]
    [InlineData(Pace.Creep, false)]
    public void AShadowTwoHundredMetresAwayIsPerceivedByItsPace(Pace pace, bool present)
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.SetShadows(7, [new Other(5, new State(Far, 0, 0), Pace: (byte)pace)], 0);

        var tick = Go(cell, 5);

        Assert.Equal(present, OthersOf(tick, 1).Contains(5));
    }

    [Fact]
    public void ACopyCarriesThePaceAndGroundAndAClientAlwaysGetsZero()
    {
        // On the valley floor near the test buoy: soft ground. The two stand 5 m apart, so each perceives the other.
        var x = Buoy.Test.XCm + 2000;
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(x, 0, 0), "abc");
        cell.Join(2, new State(x + 500, 0, 0), "abc");
        cell.SetShadows(7, [new Other(5, new State(x - 500, 0, 0), Pace: (byte)Pace.Run, Ground: (byte)GroundKind.Soft)], 0);

        var tick = Go(cell, 5, (1, RunStep));

        var copy = cell.Copies.Single(o => o.PlayerId == 1);
        Assert.Equal((byte)Pace.Run, copy.Pace);
        Assert.Equal((byte)GroundKind.Soft, copy.Ground);
        var received = tick.SelectMany(t => t.Message.Others).ToList();
        Assert.Equal(4, received.Count);
        Assert.All(received, o => Assert.Equal((0, 0), (o.Pace, o.Ground)));
    }

    [Fact]
    public void AnOtherThatLeftIsForgottenAndComesBackUnperceived()
    {
        var cell = TwoAt(Far);
        Assert.Contains(2, OthersOf(Go(cell, 5, (2, RunStep)), 1));

        // Gone at the decision of turn 10: its memory goes with it, so standing 200 m away again it is not held.
        cell.Leave(2);
        Go(cell, 10);
        cell.Join(2, new State(Far, 0, 0), "abc");

        Assert.DoesNotContain(2, OthersOf(Go(cell, 11), 1));
    }

    [Fact]
    public void AnOtherBeyondTheSendingRangeIsForgotten()
    {
        var cell = TwoAt(Far);
        Assert.Contains(2, OthersOf(Go(cell, 5, (2, RunStep)), 1));

        // Beyond 1 km at the decision of turn 10, then back 200 m away standing: the run of turn 5 is not held.
        cell.Update(2, new PlayerState(6, new State(Outbox.RangeCm + 10_000, 0, 0)));
        Go(cell, 10);
        cell.Update(2, new PlayerState(11, new State(Far, 0, 0)));

        Assert.DoesNotContain(2, OthersOf(Go(cell, 15, (2, 0)), 1));
    }

    [Fact]
    public void ACreeperThatFiresIsPerceivedUntilTheShotAndTheMemoryHaveAgedOut()
    {
        // The shooter creeps 150 m from the receiver, beyond a creeper's heat (88 m), and fires at a target 50 m from it.
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(15_000, 0, 0), "abc");
        cell.Join(3, new State(20_000, 0, 0), "abc");
        Assert.Equal(3, cell.Mark(2, cell.Turn));
        Assert.DoesNotContain(2, OthersOf(Go(cell, 5, (2, CreepStep)), 1));

        Assert.NotNull(cell.Fire(2));
        Assert.Equal(6u, cell.Copies.Single(o => o.PlayerId == 2).ShotTurn);

        // Shown as running for 50 turns from turn 6: perceived from the decision of turn 10 to that of turn 55, then
        // held by the memory through turn 74, and gone at the decision of turn 75.
        Assert.DoesNotContain(2, OthersOf(Go(cell, 9, (2, CreepStep)), 1));
        Assert.Contains(2, OthersOf(Go(cell, 10, (2, CreepStep)), 1));
        Assert.Contains(2, OthersOf(Go(cell, 74, (2, CreepStep)), 1));
        Assert.DoesNotContain(2, OthersOf(Go(cell, 75, (2, CreepStep)), 1));
    }

    [Fact]
    public void ALeaverIsForgottenAtOnceAndComesBackUnperceived()
    {
        var cell = TwoAt(Far);
        Assert.Contains(2, OthersOf(Go(cell, 5, (2, RunStep)), 1));
        cell.Tick(6);

        // No decision between the leave and the return: only the leave itself can drop the memory of turn 5.
        cell.Leave(2);
        cell.Tick(7);
        cell.Join(2, new State(Far, 0, 0), "abc");

        Assert.DoesNotContain(2, OthersOf(Go(cell, 8, (2, CreepStep)), 1));
        Assert.DoesNotContain(2, OthersOf(Go(cell, 10, (2, CreepStep)), 1));
    }

    [Fact]
    public void ABridgeTwoHundredMetresAwayIsStillAndNotPerceived()
    {
        // It runs, but is released before any decision has heard it: as a bridge it counts as standing.
        var cell = TwoAt(Far);
        Go(cell, 4, (2, RunStep));
        Assert.NotNull(cell.Release(2));

        Assert.DoesNotContain(2, OthersOf(cell.Tick(5), 1));
    }

    [Fact]
    public void ABridgeSeventyMetresAwayIsPerceivedAtTheNextDecision()
    {
        var cell = TwoAt(Far);
        cell.Update(2, new PlayerState(1, new State(7000, 0, 0)));
        cell.Tick(1);
        Assert.NotNull(cell.Release(2));

        Assert.DoesNotContain(2, OthersOf(Go(cell, 4), 1));
        Assert.Contains(2, OthersOf(Go(cell, 5), 1));
    }

    [Fact]
    public void AShadowAndABridgeJustOutsideTheWorldStandOnFirmGroundWithAClearLine()
    {
        // The member stands 10 m inside the east edge; the shadow 15 m east of it, 5 m outside the small world.
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(CoarseMap.HalfSizeCm - 1000, 0, 0), "abc");
        cell.SetShadows(7, [new Other(5, new State(CoarseMap.HalfSizeCm + 500, 0, 0))], 0);

        Assert.Contains(5, OthersOf(Go(cell, 5), 1));

        // Dropped for a replaced server: a bridge there, whose ground is asked for, until it goes.
        cell.DropShadowsOf(7);
        Assert.Contains(5, OthersOf(Go(cell, 10), 1));
    }
}
