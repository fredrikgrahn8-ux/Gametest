using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A member at the silo with the breaching tool in its tool hand and the cutting torch in its backpack asks for the
// torch in the full hand: the two swap in one move of 4 s, and while it lasts the step and its countdown wait. The
// cell has the silo's own numbers, so working fast the casing binds at turn 100 and counts 100 turns.
public class CellSwapTests
{
    private const int AtX = Silo.XCm;
    private const int Tool = 5;
    private const int Torch = 7;
    private const int Ballast = 20;
    private const int Another = 30;

    // 200 by 200 by 150 mm, a 30 mm wall, 900 kg per cubic metre: 3812 g. Six are 22 872 g.
    private static readonly CrateRecipe Small = new(200, 200, 150, 30, 900, 20);

    // 100 by 100 by 100 mm, a 6 mm wall, 4700 kg per cubic metre: 1497 g, which with six small ones is 24 369 g.
    private static readonly CrateRecipe Dense = new(100, 100, 100, 6, 4700, 31);

    // 100 by 100 by 100 mm, a 6 mm wall, 300 kg per cubic metre: 96 g, to take a slot and hardly weigh.
    private static readonly CrateRecipe Tiny = new(100, 100, 100, 6, 300, 30);

    private static readonly (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) CasingCame =
        (1, 1, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbanceChange.Came);

    private static readonly (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) CasingWentOff =
        (1, 1, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbanceChange.WentOff);

    // A disturbing cell with the silo's own numbers, the tool, the torch and these others lying a metre east of member 1.
    private static Cell Disturbing(params (int Id, CrateRecipe Recipe)[] others)
    {
        var cell = new Cell
        {
            Silo = true,
            Disturbs = true,
            SiloNumbers = Silo.Numbers,
            GroundThings =
            [
                (Tool, AtX + 100, 0, GearThings.TestTool),
                (Torch, AtX + 100, 0, GearThings.CuttingTorch),
                .. others.Select(o => (o.Id, AtX + 100, 0, o.Recipe)),
            ],
        };
        cell.Join(1, new State(AtX, 0, 0), "abc");
        cell.TakeThings(new ThingsReply([]), 0);
        return cell;
    }

    // What turns did: the messages to member 1, the disturbance changes and the moves that ended, each with its turn.
    private sealed class Log
    {
        public List<(uint Turn, JobNow Message)> Sent { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) Change)> Disturbed { get; } = [];

        public List<(uint Turn, GearMove Move)> Ended { get; } = [];

        public List<(uint Turn, BackpackNow Message)> Backpacks { get; } = [];

        public JobNow SentAt(uint turn) => Sent.Single(s => s.Turn == turn).Message;
    }

    // One server turn: member 1's state with the work as asked, the work, the tick and the moves that end.
    private static void Step(Cell cell, uint turn, Log log, bool working = true)
    {
        cell.Update(1, PlayerState.Of(turn, new State(AtX, 0, 0), false, working, (byte)WorkWay.Fast));
        log.Sent.AddRange(cell.Work(turn).Where(s => s.PlayerId == 1).Select(s => (turn, s.Message)));
        log.Disturbed.AddRange(cell.Disturbed.Select(d => (turn, d)));
        cell.Tick(turn);
        log.Backpacks.AddRange(cell.FinishMoves(turn, out var ended).Where(b => b.PlayerId == 1).Select(b => (turn, b.Message)));
        log.Ended.AddRange(ended.Where(e => e.PlayerId == 1).Select(e => (turn, e.Move)));
    }

    // Steps from one turn to another, both included.
    private static Log Steps(Cell cell, uint from, uint to, Log log, bool working = true)
    {
        for (var turn = from; turn <= to; turn++)
        {
            Step(cell, turn, log, working);
        }

        return log;
    }

    private static void PickUp(Cell cell, int thing, uint turn)
    {
        var action = cell.TryPickUp(1, thing, turn);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, turn);
    }

    // Member 1 has picked up the tool and the torch at turn 1 and put the tool in its tool hand from turn 2, working fast
    // all the while; returns the cell after turn until.
    private static Cell Ready(Log log, uint until = 99, params (int Id, CrateRecipe Recipe)[] others)
    {
        var cell = Disturbing(others);
        Step(cell, 1, log);
        PickUp(cell, Tool, 1);
        PickUp(cell, Torch, 1);
        Step(cell, 2, log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool, (byte)GearPlace.Tool, 2));
        Steps(cell, 3, until, log);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Tool));
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, Torch));
        return cell;
    }

    private static JobNow Job(int turnsIntoStep, bool working, JobPause pause, DisturbancePhase phase) =>
        new(0, turnsIntoStep, working, (byte)pause, (byte)WorkWay.Fast, Silo.Ore, (byte)DisturbanceKind.CasingBinds, (byte)phase, false);

    [Fact]
    public void ATakenToolHandSwaps()
    {
        var log = new Log();
        var cell = Ready(log);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 100));
        var moving = cell.BackpackOf(1)!;
        Assert.Equal(Torch, moving.MovingThingId);
        Assert.Equal((byte)GearPlace.Tool, moving.MovingTo);
        Assert.Equal(GearPlaces.SwapSeconds * 10, moving.MovingTurnsLeft);

        Steps(cell, 100, 139, log);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Tool));
        Assert.DoesNotContain(log.Ended, e => e.Turn >= 100);

        Steps(cell, 140, 140, log);
        var (turn, move) = log.Ended[^1];
        Assert.Equal(140u, turn);
        Assert.True(move.IsSwap);
        Assert.Equal(Torch, move.Thing);
        Assert.Equal(Tool, move.Out);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, Tool));
        Assert.Equal(0, cell.BackpackOf(1)!.MovingThingId);
    }

    [Fact]
    public void ThingZeroSwapsTheFirstTool()
    {
        var log = new Log();
        var cell = Ready(log);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 0, (byte)GearPlace.Tool, 100));
        Assert.Equal(Torch, cell.BackpackOf(1)!.MovingThingId);
        Assert.Equal(GearPlaces.SwapSeconds * 10, cell.BackpackOf(1)!.MovingTurnsLeft);

        Steps(cell, 100, 140, log);
        Assert.True(log.Ended[^1].Move.IsSwap);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, Tool));
    }

    [Fact]
    public void ASwapThatDoesNotFitIsRefused()
    {
        // The torch in hand; the backpack holds the tool and six small crates and a dense one, 29 370 g. Without the tool and
        // with the torch it would hold 30 368 g, more than the 30 000 g a backpack takes.
        var ballast = Enumerable.Range(Ballast, 7).Select(id => (id, id == Ballast + 6 ? Dense : Small)).ToArray();
        Assert.Equal(24_369, ballast.Sum(b => CrateMeasures.Of(b.Item2).WeightG));
        var log = new Log();
        var cell = Disturbing(ballast);
        Step(cell, 1, log);
        PickUp(cell, Torch, 1);
        Step(cell, 2, log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 2));
        Steps(cell, 3, 40, log);
        PickUp(cell, Tool, 40);
        foreach (var (id, _) in ballast)
        {
            PickUp(cell, id, 40);
        }

        Steps(cell, 41, 41, log);

        Assert.Equal(ThingRefusal.TooHeavy, cell.TryPlace(1, Tool, (byte)GearPlace.Tool, 42));
        Assert.Equal(ThingRefusal.TooHeavy, cell.TryPlace(1, 0, (byte)GearPlace.Tool, 42));
        Assert.Equal(0, cell.BackpackOf(1)!.MovingThingId);
        Steps(cell, 42, 100, log);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, Tool));
        Assert.DoesNotContain(log.Ended, e => e.Turn >= 42);
    }

    [Fact]
    public void APendingToolInHandIsNotSwapped()
    {
        var log = new Log();
        var cell = Ready(log);
        Assert.NotNull(cell.TryPutDown(1, Tool, 100).Booking);

        Assert.Equal(ThingRefusal.NotFree, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 100));
        Assert.Equal(0, cell.BackpackOf(1)!.MovingThingId);
    }

    [Fact]
    public void APickUpDuringASwapCountsBoth()
    {
        // Fourteen tiny things beside the tools: with both of them the backpack's sixteen slots are taken, with one there is a slot left.
        var ballast = Enumerable.Range(Ballast + 20, 14).Select(id => (id, Tiny)).ToArray();
        var log = new Log();
        var cell = Ready(log, 99, [(Another, Tiny), .. ballast]);
        foreach (var (id, _) in ballast)
        {
            PickUp(cell, id, 99);
        }

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 100));
        Steps(cell, 100, 110, log);

        Assert.Equal(ThingRefusal.NoSlot, cell.TryPickUp(1, Another, 110).Refusal);
        Assert.False(cell.IsPending(Another));

        Steps(cell, 111, 140, log);
        Assert.Equal(ThingRefusal.None, cell.TryPickUp(1, Another, 140).Refusal);
    }

    [Fact]
    public void DuringASwapTheOldToolIsInHand()
    {
        var log = new Log();
        var cell = Ready(log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 100));
        Steps(cell, 100, 120, log);

        var oldTool = cell.TryUseAbility(1, Tool, 1)!.Value;
        var newTool = cell.TryUseAbility(1, Torch, 1)!.Value;
        Assert.Equal((ThingRefusal.None, ToolAbility.FreezeTheCounter), (oldTool.Refusal, oldTool.Ability));
        Assert.Equal(ThingRefusal.NotInHand, newTool.Refusal);

        Steps(cell, 121, 140, log);
        oldTool = cell.TryUseAbility(1, Tool, 1)!.Value;
        newTool = cell.TryUseAbility(1, Torch, 1)!.Value;
        Assert.Equal(ThingRefusal.NotInHand, oldTool.Refusal);
        Assert.Equal((ThingRefusal.None, ToolAbility.CoolTheCut), (newTool.Refusal, newTool.Ability));
    }

    [Fact]
    public void ASwapPausesTheStepAndTheCountdown()
    {
        var log = new Log();
        var cell = Ready(log, 149);
        Assert.Equal([(100u, CasingCame)], log.Disturbed);
        Assert.Equal(149, cell.JobOf(1)!.TurnsIntoStep);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 150));
        for (var turn = 150u; turn <= 189; turn++)
        {
            Steps(cell, turn, turn, log);
            Assert.Equal(149, cell.JobOf(1)!.TurnsIntoStep);
        }

        Assert.Equal(Job(149, false, JobPause.HandsBusy, DisturbancePhase.Counting), log.SentAt(150));
        Assert.DoesNotContain(log.Sent, s => s.Turn is > 150 and < 190);

        Steps(cell, 190, 190, log);
        Assert.Equal(Job(150, true, JobPause.None, DisturbancePhase.Counting), log.SentAt(190));

        Steps(cell, 191, 300, log);
        Assert.Equal([(100u, CasingCame), (240u, CasingWentOff)], log.Disturbed);
    }

    [Fact]
    public void TheTorchAnswersOnceTheSwapHasEnded()
    {
        var log = new Log();
        var cell = Ready(log, 149);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 150));
        Steps(cell, 150, 195, log);

        var press = cell.TryUseAbility(1, Torch, 1);
        Steps(cell, 196, 400, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Torch, ToolAbility.CoolTheCut, DisturbanceKind.CasingBinds, true), press);
        Assert.Equal([(100u, CasingCame)], log.Disturbed);
    }

    [Fact]
    public void ASingleMoveDoesNotPause()
    {
        var log = new Log();
        var cell = Disturbing();
        Step(cell, 1, log);
        PickUp(cell, Tool, 1);
        Step(cell, 2, log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool, (byte)GearPlace.Tool, 3));
        for (var turn = 3u; turn <= 40; turn++)
        {
            Steps(cell, turn, turn, log);
            var job = cell.JobOf(1)!;
            Assert.Equal((int)turn, job.TurnsIntoStep);
            Assert.True(job.Working);
            Assert.Equal((byte)JobPause.None, job.Pause);
        }

        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Tool));
        Assert.False(log.Ended[^1].Move.IsSwap);
    }

    [Fact]
    public void NotHoldingFIsNotHandsBusy()
    {
        var log = new Log();
        var cell = Ready(log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 100));
        for (var turn = 100u; turn <= 140; turn++)
        {
            Steps(cell, turn, turn, log, working: false);
            Assert.Equal((byte)JobPause.None, cell.JobOf(1)!.Pause);
            Assert.False(cell.JobOf(1)!.Working);
        }

        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
    }

    [Fact]
    public void AReleasedMemberKeepsTheOldTool()
    {
        var log = new Log();
        var cell = Ready(log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 100));
        Steps(cell, 100, 120, log);

        var handOver = cell.Release(1)!;
        var taker = new Cell
        {
            Silo = true,
            Disturbs = true,
            SiloNumbers = Silo.Numbers,
            GroundThings = [(Tool, AtX + 100, 0, GearThings.TestTool), (Torch, AtX + 100, 0, GearThings.CuttingTorch)],
        };
        taker.Adopt(handOver);

        Assert.Equal(GearPlace.Tool, taker.PlaceOf(1, Tool));
        Assert.Equal(GearPlace.None, taker.PlaceOf(1, Torch));
        Assert.Equal(0, taker.BackpackOf(1)!.MovingThingId);
        Assert.Empty(taker.FinishMoves(160));
        Assert.Equal(GearPlace.Tool, taker.PlaceOf(1, Tool));
    }

    [Fact]
    public void ToolWhereOfFollowsTheSwap()
    {
        var log = new Log();
        var cell = Ready(log);
        Assert.Equal((ToolWhere.Packed, ToolWhere.InHand), (cell.ToolWhereOf(1, ThingKind.Torch), cell.ToolWhereOf(1, ThingKind.Tool)));

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 100));
        Steps(cell, 100, 120, log);
        Assert.Equal((ToolWhere.ComingToHand, ToolWhere.InHand), (cell.ToolWhereOf(1, ThingKind.Torch), cell.ToolWhereOf(1, ThingKind.Tool)));

        Steps(cell, 121, 140, log);
        Assert.Equal((ToolWhere.InHand, ToolWhere.Packed), (cell.ToolWhereOf(1, ThingKind.Torch), cell.ToolWhereOf(1, ThingKind.Tool)));

        var onlyTheTool = Disturbing();
        onlyTheTool.Tick(1);
        PickUp(onlyTheTool, Tool, 1);
        Assert.Equal(ToolWhere.NotPacked, onlyTheTool.ToolWhereOf(1, ThingKind.Torch));
        Assert.Equal(ToolWhere.Packed, onlyTheTool.ToolWhereOf(1, ThingKind.Tool));
        Assert.Equal(ToolWhere.NotPacked, onlyTheTool.ToolWhereOf(9, ThingKind.Tool));
    }

    [Fact]
    public void ASingleMoveIntoTheHandIsComingToHand()
    {
        var cell = Disturbing();
        cell.Tick(1);
        PickUp(cell, Tool, 1);
        cell.Tick(2);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool, (byte)GearPlace.Tool, 3));

        Assert.Equal(ToolWhere.ComingToHand, cell.ToolWhereOf(1, ThingKind.Tool));
    }

    [Fact]
    public void TwoCellsSwapAlike()
    {
        var logs = new[] { new Log(), new Log() };
        var presses = new AbilityPress?[2];
        for (var i = 0; i < 2; i++)
        {
            var cell = Ready(logs[i], 149);
            Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 150));
            logs[i].Backpacks.Add((150u, cell.BackpackOf(1)!));
            Steps(cell, 150, 195, logs[i]);
            presses[i] = cell.TryUseAbility(1, Torch, 1);
            Steps(cell, 196, 500, logs[i]);
        }

        Assert.Contains(logs[0].Sent, s => s.Message.Pause == (byte)JobPause.HandsBusy);
        Assert.Equal(logs[0].Sent, logs[1].Sent);
        Assert.Equal(logs[0].Disturbed, logs[1].Disturbed);
        Assert.Equal(logs[0].Ended, logs[1].Ended);
        Assert.Equal(logs[0].Backpacks.Count, logs[1].Backpacks.Count);
        for (var b = 0; b < logs[0].Backpacks.Count; b++)
        {
            Assert.Equal(logs[0].Backpacks[b].Turn, logs[1].Backpacks[b].Turn);
            Assert.Equivalent(logs[0].Backpacks[b].Message, logs[1].Backpacks[b].Message, strict: true);
        }

        Assert.Equal(presses[0], presses[1]);
    }
}
