using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellStepTests
{
    private static readonly Ground World = Ground.SmallWorld;

    // A point with a passable run of 2000 cm east of it, and a place where the ground drops out between two passable points.
    private static readonly (int X, int Z) Run = FindRun();

    private static readonly (int X, int Z, int ToX) Cliff = FindCliff();

    private static State At(int x, int z) => new(x, z, 0);

    private static (int X, int Z) FindRun()
    {
        for (var x = -190_000; x < 190_000; x += 997)
        {
            for (var z = -110_000; z < 190_000; z += 991)
            {
                if (Enumerable.Range(0, 201).All(i => World.Passable(x + (i * 10), z)))
                {
                    return (x, z);
                }
            }
        }

        throw new InvalidOperationException("no passable run in the small world");
    }

    private static (int X, int Z, int ToX) FindCliff()
    {
        for (var x = -143_100; x < 190_000; x += 53)
        {
            for (var z = -67_000; z < 190_000; z += 59)
            {
                if (!World.Passable(x, z) || World.Passable(x + 100, z))
                {
                    continue;
                }

                for (var d = 200; d <= 300; d += 100)
                {
                    if (World.Passable(x + d, z))
                    {
                        return (x, z, x + d);
                    }
                }
            }
        }

        throw new InvalidOperationException("no crossing in the small world");
    }

    private static Cell Joined(State place, out int playerId)
    {
        playerId = 1;
        var cell = new Cell(World);
        cell.Join(1, place, "abc");
        return cell;
    }

    [Fact]
    public void AnHonestStepIsTakenFromTheJoinPlace()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);

        var result = cell.Update(id, new PlayerState(3, At(Run.X + 400, Run.Z)), out var refusal);

        Assert.Equal(UpdateResult.Updated, result);
        Assert.Null(refusal);
        Assert.Equal([(1, At(Run.X + 400, Run.Z))], cell.Members);
    }

    [Fact]
    public void ATooFastStepIsNotAppliedAndThePlayerIsPutBack()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        cell.Update(id, new PlayerState(10, At(Run.X + 100, Run.Z)));

        var result = cell.Update(id, new PlayerState(11, At(Run.X + 2000, Run.Z)), out var refusal);

        Assert.Equal(UpdateResult.Refused, result);
        Assert.Equal(StepVerdict.TooFast, refusal!.Verdict);
        Assert.Equal(new PutBack(10, At(Run.X + 100, Run.Z)), refusal.PutBack);
        Assert.Equal([(1, At(Run.X + 100, Run.Z))], cell.Members);
    }

    [Fact]
    public void AStepAcrossTheCliffIsNotApplied()
    {
        var cell = Joined(At(Cliff.X, Cliff.Z), out var id);

        var result = cell.Update(id, new PlayerState(40, At(Cliff.ToX, Cliff.Z)), out var refusal);

        Assert.Equal(UpdateResult.Refused, result);
        Assert.Equal(StepVerdict.Impassable, refusal!.Verdict);
        Assert.Equal([(1, At(Cliff.X, Cliff.Z))], cell.Members);
    }

    [Fact]
    public void PutBackIsSentAtMostEveryOtherTurn()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        var sent = new List<uint>();
        for (uint turn = 1; turn <= 6; turn++)
        {
            cell.Tick(turn);
            cell.Update(id, new PlayerState(turn, At(Run.X + 5000, Run.Z)), out var refusal);
            cell.Update(id, new PlayerState(turn, At(Run.X + 5000, Run.Z)), out var again);
            Assert.Null(again!.PutBack);
            if (refusal!.PutBack is not null)
            {
                sent.Add(turn);
            }
        }

        Assert.Equal<uint>([1, 3, 5], sent);
    }

    [Fact]
    public void TheFirstStepAfterAHandOverIsCheckedFromTheHandedOverState()
    {
        var from = new Cell(World);
        from.Join(1, At(Run.X, Run.Z), "abc");
        from.Update(1, new PlayerState(20, At(Run.X + 1000, Run.Z)));
        var to = new Cell(World);
        to.Adopt(from.Release(1)!);

        var honest = to.Update(1, new PlayerState(30, At(Run.X + 1500, Run.Z)), out var none);
        var wild = to.Update(1, new PlayerState(31, At(Run.X + 1500 + 5000, Run.Z)), out var refusal);

        Assert.Equal(UpdateResult.Updated, honest);
        Assert.Null(none);
        Assert.Equal(UpdateResult.Refused, wild);
        Assert.Equal(new PutBack(30, At(Run.X + 1500, Run.Z)), refusal!.PutBack);
    }

    [Fact]
    public void TheFirstStepAfterAJoinIsNeverRefusedForLackOfAnEarlierState()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);

        Assert.Equal(UpdateResult.Updated, cell.Update(id, new PlayerState(900_000, At(Run.X + 1000, Run.Z))));
    }

    [Fact]
    public void ALongStepOverManyTurnsIsNotRefusedForSpeed()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        cell.Update(id, new PlayerState(10, At(Run.X, Run.Z)));

        Assert.Equal(UpdateResult.Updated, cell.Update(id, new PlayerState(40, At(Run.X + 1500, Run.Z))));
    }

    [Fact]
    public void ATurnThatDoesNotAdvanceIsRefusedAsStaleUnlessItIsAtTheSamePlace()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        cell.Update(id, new PlayerState(10, At(Run.X + 100, Run.Z)));

        Assert.Equal(UpdateResult.Updated, cell.Update(id, new PlayerState(10, new State(Run.X + 100, Run.Z, 500))));
        Assert.Equal(UpdateResult.Refused, cell.Update(id, new PlayerState(10, At(Run.X + 300, Run.Z)), out var refusal));
        Assert.Equal(StepVerdict.Stale, refusal!.Verdict);
    }

    [Fact]
    public void TheLogLineComesAtTheThirdRefusalWithinAHundredTurnsAndThenAtMostOnceAHundredTurns()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        var logged = new List<(uint Turn, int Count)>();
        for (uint turn = 1; turn <= 250; turn++)
        {
            cell.Tick(turn);
            cell.Update(id, new PlayerState(turn, At(Run.X + 5000, Run.Z)), out var refusal);
            if (refusal!.LogCount is { } count)
            {
                logged.Add((turn, count));
            }
        }

        Assert.Equal(3, logged.Count);
        Assert.Equal(3u, logged[0].Turn);
        Assert.Equal(3, logged[0].Count);
        Assert.Equal(103u, logged[1].Turn);
        Assert.Equal(203u, logged[2].Turn);
    }

    [Fact]
    public void TwoRefusalsFarApartAreNotLogged()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        for (uint turn = 1; turn <= 400; turn += 60)
        {
            cell.Tick(turn);
            cell.Update(id, new PlayerState(turn, At(Run.X + 9000, Run.Z)), out var refusal);
            Assert.Null(refusal!.LogCount);
        }
    }

    [Fact]
    public void AStateSentDuringTheHandOverIsCheckedToo()
    {
        var from = new Cell(World);
        from.Join(1, At(Run.X, Run.Z), "abc");
        from.Update(1, new PlayerState(20, At(Run.X + 1000, Run.Z)));
        from.Release(1);

        var teleport = from.UpdateBridge(1, new PlayerState(21, At(Run.X + 9000, Run.Z)), out var refusal);
        var honest = from.UpdateBridge(1, new PlayerState(30, At(Run.X + 1500, Run.Z)), out var none);

        Assert.Equal(UpdateResult.Refused, teleport);
        Assert.Equal(new PutBack(20, At(Run.X + 1000, Run.Z)), refusal!.PutBack);
        Assert.Equal(UpdateResult.Updated, honest);
        Assert.Null(none);
        var to = new Cell(World);
        to.Adopt(from.Latest(new HandOver(1, At(Run.X + 1000, Run.Z), 20)));
        Assert.Equal([(1, At(Run.X + 1500, Run.Z))], to.Members);
    }

    [Fact]
    public void ARefusedBridgeStateIsNeverHandedOver()
    {
        var from = new Cell(World);
        from.Join(1, At(Run.X, Run.Z), "abc");
        from.Update(1, new PlayerState(20, At(Run.X + 1000, Run.Z)));
        var handOver = from.Release(1)!;
        from.UpdateBridge(1, new PlayerState(21, At(Run.X + 9000, Run.Z)));

        var to = new Cell(World);
        to.Adopt(from.Latest(handOver));

        Assert.Equal([(1, At(Run.X + 1000, Run.Z))], to.Members);
    }

    [Fact]
    public void AnExpectedPlayersFirstStateIsCheckedFromItsBridgeWhenThereIsOne()
    {
        var cell = new Cell(World);
        cell.Join(1, At(Run.X, Run.Z), "abc");
        cell.Update(1, new PlayerState(20, At(Run.X + 1000, Run.Z)));
        cell.Release(1);
        cell.Expect(1);

        var wild = cell.Update(1, new PlayerState(21, At(Run.X + 9000, Run.Z)), out var refusal);
        var honest = cell.Update(1, new PlayerState(30, At(Run.X + 1500, Run.Z)));

        Assert.Equal(UpdateResult.Refused, wild);
        Assert.Equal(new PutBack(20, At(Run.X + 1000, Run.Z)), refusal!.PutBack);
        Assert.Equal(UpdateResult.TakenUp, honest);
    }

    [Fact]
    public void AnExpectedPlayerWithoutABridgeIsTakenUpAsItIs()
    {
        var cell = new Cell(World);
        cell.Expect(5);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(5, new PlayerState(9, At(Run.X + 1000, Run.Z))));
    }

    [Fact]
    public void ATurnThatRunsAheadOfTheServerClockBuysNoLongerStep()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        cell.Tick(1);
        cell.Update(id, new PlayerState(1, At(Run.X, Run.Z)));

        // Each server turn the cheat claims 50 client turns, which would allow some 33 m, and goes 20 m.
        var results = new List<UpdateResult>();
        var turn = 1u;
        var east = true;
        for (uint server = 2; server <= 6; server++)
        {
            cell.Tick(server);
            turn += 50;
            var result = cell.Update(id, new PlayerState(turn, At(east ? Run.X + 2000 : Run.X, Run.Z)), out var refusal);
            results.Add(result);
            if (result == UpdateResult.Updated)
            {
                east = !east;
            }
            else
            {
                Assert.Equal(StepVerdict.TooFast, refusal!.Verdict);
            }
        }

        // The slack lets the first through; then the credit grows only with the server's clock.
        Assert.Equal(UpdateResult.Updated, results[0]);
        Assert.Equal([UpdateResult.Refused, UpdateResult.Refused, UpdateResult.Refused, UpdateResult.Refused], results.Skip(1));
    }

    [Fact]
    public void HonestStatesThatComeBunchedAfterAGapAreStillTaken()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        cell.Tick(1);
        cell.Update(id, new PlayerState(1, At(Run.X + 50, Run.Z)));

        // The client counts 15 turns a second to the server's 10 and walks at 7.5 m/s, back and forth along the run.
        // Its states come together: a server turn with none, then a few at once, and once nothing for 2 s.
        var sent = 1u;
        for (uint server = 2; server <= 120; server++)
        {
            cell.Tick(server);
            var delivered = server % 4 == 0 && server is < 40 or > 60 ? server * 3 / 2 : sent;
            for (var clientTurn = sent + 1; clientTurn <= delivered; clientTurn++)
            {
                var leg = (int)(clientTurn % 80);
                var x = Run.X + (leg < 40 ? leg * 50 : (80 - leg) * 50);
                Assert.Equal(UpdateResult.Updated, cell.Update(id, new PlayerState(clientTurn, At(x, Run.Z)), out var refusal));
                Assert.Null(refusal);
            }

            sent = delivered;
        }

        Assert.True(sent >= 170);
    }

    [Fact]
    public void ABridgeStateThatRunsAheadOfTheServerClockIsRefused()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        cell.Tick(1);
        cell.Update(id, new PlayerState(1, At(Run.X, Run.Z)));
        cell.Release(id);

        cell.Tick(2);
        var first = cell.UpdateBridge(id, new PlayerState(51, At(Run.X + 2000, Run.Z)));
        cell.Tick(3);
        var second = cell.UpdateBridge(id, new PlayerState(101, At(Run.X, Run.Z)), out var refusal);

        Assert.Equal(UpdateResult.Updated, first);
        Assert.Equal(UpdateResult.Refused, second);
        Assert.Equal(StepVerdict.TooFast, refusal!.Verdict);
    }

    [Fact]
    public void AnExpectedPlayersStateThatRunsAheadOfTheServerClockIsRefused()
    {
        var cell = Joined(At(Run.X, Run.Z), out var id);
        cell.Tick(1);
        cell.Update(id, new PlayerState(1, At(Run.X, Run.Z)));
        cell.Release(id);
        cell.Tick(2);
        cell.UpdateBridge(id, new PlayerState(51, At(Run.X + 2000, Run.Z)));
        cell.Expect(id);

        cell.Tick(3);
        var result = cell.Update(id, new PlayerState(101, At(Run.X, Run.Z)), out var refusal);

        Assert.Equal(UpdateResult.Refused, result);
        Assert.Equal(StepVerdict.TooFast, refusal!.Verdict);
    }

    [Fact]
    public void AnExpectedPlayersOlderTurnThanItsBridgeIsIgnored()
    {
        var cell = new Cell(World);
        cell.Join(1, At(Run.X, Run.Z), "abc");
        cell.Update(1, new PlayerState(20, At(Run.X + 1000, Run.Z)));
        cell.Release(1);
        cell.Expect(1);

        Assert.Equal(UpdateResult.Ignored, cell.Update(1, new PlayerState(19, At(Run.X + 1000, Run.Z)), out var refusal));
        Assert.Null(refusal);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(1, new PlayerState(21, At(Run.X + 1050, Run.Z))));
    }

    [Fact]
    public void AnExpectedPlayerWithoutABridgeIsNotTakenUpOnGroundNobodyCanStandOn()
    {
        var cell = new Cell(World);
        cell.Expect(5);

        var result = cell.Update(5, new PlayerState(9, At(Cliff.X + 100, Cliff.Z)), out var refusal);

        Assert.Equal(UpdateResult.Refused, result);
        Assert.Equal(StepVerdict.Impassable, refusal!.Verdict);
        Assert.Null(refusal.PutBack);
        Assert.Empty(cell.Members);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(5, new PlayerState(10, At(Run.X, Run.Z))));
    }

    [Fact]
    public void ACellWithoutGroundTakesEveryState()
    {
        var cell = new Cell();
        cell.Join(1, At(0, 0), "abc");

        Assert.Equal(UpdateResult.Updated, cell.Update(1, new PlayerState(1, At(900_000, 0))));
    }
}
