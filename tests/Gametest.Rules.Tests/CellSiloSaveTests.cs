using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// What the cell saves of its silo and takes back on a fresh one (Cell.SiloSave, Cell.TakeSiloSave). Member 1 stands
// at the silo, member 2 two metres east of its centre, both within reach, as in CellRepairTests; the server turn is
// the only clock.
public class CellSiloSaveTests
{
    private const int AtX = Silo.XCm;

    private static readonly (int X, int Z)[] Places = [(AtX, 0), (AtX + 200, Silo.ZCm)];

    private static Cell Build(bool repairs = true, bool silo = true, bool sideBySide = true)
    {
        var cell = new Cell
        {
            Silo = silo,
            Disturbs = true,
            SideBySide = sideBySide,
            TwoHands = true,
            TakesOre = true,
            Repairs = repairs,
            SiloNumbers = new SiloNumbers(30, 9),
        };
        foreach (var id in new[] { 1, 2 })
        {
            cell.Join(id, new State(Places[id - 1].X, Places[id - 1].Z, 0), "abc");
        }

        return cell;
    }

    // From one turn to another, both included; each member holds F in the way given, or lets go (null).
    private static List<(uint Turn, (int PlayerId, int Step, WorkWay Way, int OreLost)[] Finished)> Run(
        Cell cell, uint from, uint to, WorkWay? one, WorkWay? two)
    {
        List<(uint, (int, int, WorkWay, int)[])> seen = [];
        WorkWay?[] ways = [one, two];
        for (var turn = from; turn <= to; turn++)
        {
            for (var i = 0; i < 2; i++)
            {
                cell.Update(i + 1, PlayerState.Of(turn, new State(Places[i].X, Places[i].Z, 0), false, ways[i] is not null, (byte)(ways[i] ?? WorkWay.Fast)));
            }

            cell.Work(turn);
            seen.Add((turn, [.. cell.Finished]));
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        return seen;
    }

    private static Cell Silo900() => Worked(900);

    private static Cell Worked(uint to)
    {
        var cell = Build();
        Run(cell, 1, to, WorkWay.Fast, WorkWay.Fast);
        return cell;
    }

    private static SavedSilo Through(SavedSilo saved) => Codec.DecodeInternal<SavedSilo>(Codec.EncodeInternal(saved));

    [Fact]
    public void AFreshSiloSavesNothingDone()
    {
        var saved = Build().SiloSave()!;

        Assert.Empty(saved.Done);
        Assert.Equal(Silo.Ore, saved.Ore);
        Assert.Equal(70, saved.LockNow);
        Assert.Equal(100, saved.LockMax);
        Assert.Equal(0, saved.LockLowered);
        Assert.False(saved.LockBroke);
        Assert.Equal(0, saved.RepairDone);
        Assert.Empty(saved.Holders);
        Assert.Empty(saved.HeldOre);
        Assert.Empty(saved.OneAnchor);
        Assert.Null(Build(silo: false).SiloSave());
    }

    // Member 1 has both tools in the backpack and the ore tank is freed safely: 475 and 500 are taken, and 25 are left.
    [Fact]
    public void ALiftThatLeavesSomeSavesWhatIsLeftAndWhatEachTook()
    {
        var cell = Build();
        CellTakeOreTests.Give(cell, (1, GearThings.TestTool), (1, GearThings.CuttingTorch));
        for (var turn = 1u; turn < 5_000 && cell.Taken.Count == 0; turn++)
        {
            Run(cell, turn, turn, WorkWay.Safe, WorkWay.Safe);
        }

        var saved = cell.SiloSave()!;

        Assert.Equal(4, saved.Done.Length);
        Assert.Equal(25, saved.Ore);
        Assert.Equal([1, 2], saved.Holders);
        Assert.Equal([475, 500], saved.HeldOre);
        Assert.True(saved.IsValid());
        var next = Build();
        Assert.True(next.TakeSiloSave(Through(saved)));
        Assert.Equal((25, 475, 500), (next.SiloOre, next.OreCarried(1), next.OreCarried(2)));
        Assert.Equal(Codec.EncodeInternal(saved), Codec.EncodeInternal(next.SiloSave()!));
    }

    [Fact]
    public void AskingForASaveMakesNoJob()
    {
        var cell = Build();
        var before = cell.JobOf(1);

        Assert.NotNull(cell.SiloSave());

        Assert.Equal(before, cell.JobOf(1));
        Assert.Equal(0, cell.SiloHand);
    }

    [Fact]
    public void ASaveHoldsTheStepsTheLockAndTheOre()
    {
        var cell = Worked(400);
        Run(cell, 401, 700, WorkWay.Fast, null);
        Run(cell, 701, 750, null, WorkWay.Fast);

        var saved = cell.SiloSave()!;

        Assert.Equal([(byte)0, (byte)1], saved.Done);
        Assert.Equal(Silo.Ore, saved.Ore);
        Assert.Equal(0, saved.LockNow);
        Assert.Equal(100, saved.LockMax);
        Assert.True(saved.LockBroke);
        Assert.Equal(0, saved.RepairDone);
        Assert.Empty(saved.Holders);
    }

    [Fact]
    public void ATakeOverOfTheCellKeepsTheWork()
    {
        var a = Silo900();
        Run(a, 901, 1400, WorkWay.Fast, null);
        Assert.Equal(20, a.SiloLockLowered);
        var saved = Through(a.SiloSave()!);
        var b = Build();

        Assert.True(b.TakeSiloSave(saved));

        Assert.Equal(a.SiloOre, b.SiloOre);
        Assert.Equal(a.SiloLock, b.SiloLock);
        Assert.Equal(a.SiloLockLowered, b.SiloLockLowered);
        Assert.Equal(450, b.OreCarried(1));
        Assert.Equal(450, b.OreCarried(2));
        Assert.Equal(a.OreCarried(1), b.OreCarried(1));
        Assert.Equal(a.OreCarried(2), b.OreCarried(2));
        foreach (var id in new[] { 1, 2 })
        {
            var job = b.JobOf(id)!;
            Assert.Equal((byte)JobKind.Repair, job.Job);
            Assert.Equal(2, job.StepsDone);
            Assert.True(job.OneAnchor);
        }

        var seen = Run(b, 1, 250, null, WorkWay.Fast);

        Assert.Equal([(250u, (2, 3, WorkWay.Fast, 0))], seen.Where(s => s.Finished.Length > 0).Select(s => (s.Turn, s.Finished[0])));
        Assert.Equal(LockRepair.Mended(a.SiloLockLowered + 10), b.LockMended);
    }

    [Fact]
    public void AHalfStepIsDoneOverAfterATakeOver()
    {
        var a = Worked(500);
        var b = Build();
        Assert.True(b.TakeSiloSave(a.SiloSave()!));

        var seen = Run(b, 1, 300, WorkWay.Fast, WorkWay.Fast);

        Assert.All(seen.Where(s => s.Turn < 300), s => Assert.Empty(s.Finished));
        Assert.Equal(2, seen.Single(s => s.Turn == 300).Finished.Length);
    }

    [Fact]
    public void ASaveIsNotTakenOverWorkDoneHere()
    {
        var a = Worked(500);
        var b = Build();
        Run(b, 1, 400, WorkWay.Fast, WorkWay.Fast);
        var mine = b.SiloSave()!;

        Assert.False(b.TakeSiloSave(a.SiloSave()!));

        Assert.Equal(mine.Done, b.SiloSave()!.Done);
        Assert.Equal(mine.LockNow, b.SiloSave()!.LockNow);
        var c = Build();
        Assert.True(c.TakeSiloSave(a.SiloSave()!));
        Assert.False(c.TakeSiloSave(a.SiloSave()!));
    }

    [Fact]
    public void ARepairDoneHereBlocksATakeOver()
    {
        var a = Silo900();
        Run(a, 901, 1100, WorkWay.Fast, null);
        var b = Silo900();
        Run(b, 901, 1100, WorkWay.Fast, null);

        Assert.False(b.TakeSiloSave(a.SiloSave()!));
    }

    [Fact]
    public void AnInvalidSaveLeavesTheSiloFresh()
    {
        var cell = Build();
        var fresh = cell.SiloSave()!;
        var bad = fresh with { Done = [3] };

        Assert.False(cell.TakeSiloSave(bad));
        Assert.False(cell.TakeSiloSave(fresh with { LockMax = 0, LockNow = 0 }));
        Assert.False(cell.TakeSiloSave(fresh with { Ore = -1 }));

        var after = cell.SiloSave()!;
        Assert.Empty(after.Done);
        Assert.Equal(fresh.Ore, after.Ore);
        Assert.Equal(70, after.LockNow);
        Assert.Equal(100, after.LockMax);
        Assert.False(Build(silo: false).TakeSiloSave(fresh));
    }

    [Fact]
    public void WithoutTheRepairTheLockIsWhole()
    {
        var cell = Build(repairs: false);
        var saved = cell.SiloSave()!;

        Assert.Equal(70, saved.LockNow);
        Assert.Equal(100, saved.LockMax);
        Assert.False(saved.LockBroke);
        Assert.True(Build(repairs: false).TakeSiloSave(saved));
        Assert.Null(cell.JobOf(1)!.LockNow);

        var worked = Build(repairs: false);
        Run(worked, 1, 900, WorkWay.Fast, WorkWay.Fast);
        var taken = Build(repairs: false);
        Assert.True(taken.TakeSiloSave(worked.SiloSave()!));
        Assert.Null(taken.JobOf(1)!.LockNow);
        Assert.Equal(70, taken.SiloLock.Now);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(500)]
    [InlineData(900)]
    [InlineData(1100)]
    [InlineData(1400)]
    [InlineData(1650)]
    public void WhatTheCellSavesIsAlwaysValid(int turn)
    {
        var cell = Build();
        Run(cell, 1, Math.Min((uint)turn, 900), WorkWay.Fast, WorkWay.Fast);
        if (turn > 900)
        {
            Run(cell, 901, (uint)turn, WorkWay.Fast, null);
        }

        var saved = cell.SiloSave()!;

        Assert.True(saved.IsValid());
        Assert.True(Through(saved).IsValid());
        Assert.True(Build().TakeSiloSave(saved));
    }

    [Fact]
    public void AMendedLockSavesAsMended()
    {
        var cell = Silo900();
        Run(cell, 901, 1650, WorkWay.Fast, null);

        var saved = cell.SiloSave()!;

        Assert.Equal(3, saved.RepairDone);
        Assert.Equal(50, saved.LockNow);
        Assert.Equal(50, saved.LockMax);
        Assert.Equal(30, saved.LockLowered);
        Assert.True(saved.LockBroke);
        Assert.True(saved.IsValid());
        var b = Build();
        Assert.True(b.TakeSiloSave(saved));
        Assert.Equal(new Durability(50, 50), b.SiloLock);
        Assert.Equal(3, b.JobOf(1)!.StepsDone);
    }

    [Fact]
    public void TheHandsHoldTheirOreInAscendingIdWhateverTheJoinOrder()
    {
        var cell = new Cell { Silo = true, SideBySide = true, TwoHands = true, TakesOre = true, Repairs = true, Disturbs = true, SiloNumbers = new SiloNumbers(30, 9) };
        cell.Join(2, new State(Places[1].X, Places[1].Z, 0), "abc");
        cell.Join(1, new State(Places[0].X, Places[0].Z, 0), "abc");
        Run(cell, 1, 900, WorkWay.Fast, WorkWay.Fast);

        var saved = cell.SiloSave()!;

        Assert.Equal([1, 2], saved.Holders);
        Assert.Equal([450, 450], saved.HeldOre);
        Assert.Equal([true, true], saved.OneAnchor);
    }

    [Fact]
    public void AHalfStepHereIsDoneOverWhenASaveIsTaken()
    {
        var saved = Worked(500).SiloSave()!;
        Assert.NotEmpty(saved.Done);
        var b = Build();
        Run(b, 1, 100, WorkWay.Fast, null);
        Assert.False(b.SiloTakeDidOver);

        Assert.Equal(SiloTake.Taken, b.TryTakeSiloSave(saved));

        Assert.True(b.SiloTakeDidOver);
        Assert.Equal(0, b.JobOf(1)!.TurnsIntoStep);
        var seen = Run(b, 101, 400, WorkWay.Fast, WorkWay.Fast);
        Assert.All(seen.Where(s => s.Turn < 400), s => Assert.Empty(s.Finished));
        Assert.Equal(2, seen.Single(s => s.Turn == 400).Finished.Length);
    }

    [Fact]
    public void TheRefusalReasonsTellApart()
    {
        var worked = Worked(500).SiloSave()!;
        var cell = Build();

        Assert.Equal(SiloTake.DoesNotFit, cell.TryTakeSiloSave(worked with { Done = [3] }));
        Assert.Equal(SiloTake.DoesNotFit, cell.TryTakeSiloSave(worked with { LockMax = 0, LockNow = 0 }));
        Assert.Equal(SiloTake.DoesNotFit, Build(silo: false).TryTakeSiloSave(worked));
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(worked));
        Assert.Equal(SiloTake.WorkedHere, cell.TryTakeSiloSave(worked));
    }

    [Fact]
    public void AnOrderThatDoesNotFitTheCellIsRefused()
    {
        var sideBySide = Build().SiloSave()! with { Done = [0, 2] };
        Assert.True(sideBySide.IsValid());
        var cell = Build(sideBySide: false);

        Assert.Equal(SiloTake.DoesNotFit, cell.TryTakeSiloSave(sideBySide));
        Assert.Empty(cell.SiloSave()!.Done);
    }

    [Fact]
    public void AWholeLockOfNoMaximumIsNotValid() =>
        Assert.False((Build().SiloSave()! with { LockNow = 0, LockMax = 0 }).IsValid());

    [Fact]
    public void WithoutTheRepairTheLockFieldsOfASaveAreIgnored()
    {
        var broken = Worked(400);
        Run(broken, 401, 700, WorkWay.Fast, null);
        var saved = broken.SiloSave()! with { LockLowered = 10 };
        Assert.True(saved.LockBroke);
        var cell = Build(repairs: false);

        Assert.True(cell.TakeSiloSave(saved));

        Assert.Equal(new Durability(70, 100), cell.SiloLock);
        Assert.Equal(0, cell.SiloLockLowered);
        var again = cell.SiloSave()!;
        Assert.False(again.LockBroke);
        Assert.Equal(0, again.RepairDone);
        Assert.Equal(saved.Done, again.Done);
        Assert.Equal(saved.Ore, again.Ore);
    }

    // The way a member wants is its own input, not the silo's, so JobNow is compared without it.
    [Fact]
    public void AForgottenSiloIsANewCellsSilo()
    {
        var cell = Worked(400);
        Run(cell, 401, 700, WorkWay.Fast, null);
        Run(cell, 701, 750, null, WorkWay.Fast);
        Assert.True(cell.SiloWorthSaving);
        Assert.True(cell.SiloSave()!.LockBroke);
        Assert.True(cell.SiloSave()!.Done.Length >= 2);

        cell.ForgetSilo();

        var fresh = Build();
        Assert.False(cell.SiloWorthSaving);
        Assert.Equal(Codec.EncodeInternal(fresh.SiloSave()!), Codec.EncodeInternal(cell.SiloSave()!));
        Assert.Equal(fresh.SiloOre, cell.SiloOre);
        Assert.Equal(fresh.SiloLock, cell.SiloLock);
        Assert.Equal(fresh.SiloLockLowered, cell.SiloLockLowered);
        Assert.Equal(fresh.SiloHand, cell.SiloHand);
        Assert.Equal(fresh.SafelyHand, cell.SafelyHand);
        Assert.False(cell.SiloTakeDidOver);
        foreach (var id in new[] { 1, 2 })
        {
            Assert.Equal(Codec.Encode(fresh.JobOf(id)! with { Way = 0 }), Codec.Encode(cell.JobOf(id)! with { Way = 0 }));
            Assert.Equal(fresh.OreCarried(id), cell.OreCarried(id));
        }
    }

    [Fact]
    public void AForgottenFinishedSiloIsANewCellsSilo()
    {
        var cell = Silo900();
        Assert.True(cell.SiloOre < Silo.Ore || cell.OreCarried(1) + cell.OreCarried(2) > 0);

        cell.ForgetSilo();

        var fresh = Build();
        Assert.Equal(Silo.Ore, cell.SiloOre);
        Assert.Equal(0, cell.OreCarried(1) + cell.OreCarried(2));
        Assert.Equal(Codec.EncodeInternal(fresh.SiloSave()!), Codec.EncodeInternal(cell.SiloSave()!));
        Assert.Equal(Codec.Encode(fresh.JobOf(1)! with { Way = 0 }), Codec.Encode(cell.JobOf(1)! with { Way = 0, Carried = 0 }));
        Assert.Equal(Codec.Encode(fresh.JobOf(2)! with { Way = 0 }), Codec.Encode(cell.JobOf(2)! with { Way = 0, Carried = 0 }));

        // What was lifted out of it is carried still: it is the players' and not the silo's.
        Assert.True(cell.OreOf(1) > 0 && cell.OreOf(1) == cell.JobOf(1)!.Carried);
    }

    [Fact]
    public void AForgottenSiloTakesTheRowAgain()
    {
        var row = Worked(500).SiloSave()!;
        var cell = Build();
        Run(cell, 1, 700, WorkWay.Fast, WorkWay.Fast);
        Assert.Equal(SiloTake.WorkedHere, cell.TryTakeSiloSave(row));

        cell.ForgetSilo();

        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(row));
    }

    // A member still on the cell is told the fresh silo at the next counting turn, though it no longer works it.
    [Fact]
    public void AMemberStillThereIsToldTheForgottenSilo()
    {
        var cell = Build(repairs: false);
        Run(cell, 1, 500, WorkWay.Fast, WorkWay.Fast);
        Assert.True(cell.SiloWorthSaving);

        cell.ForgetSilo();
        cell.Update(1, PlayerState.Of(501, new State(Places[0].X, Places[0].Z, 0), false, false, (byte)WorkWay.Safe));
        cell.Update(2, PlayerState.Of(501, new State(Places[1].X, Places[1].Z, 0), false, false, (byte)WorkWay.Safe));
        var sent = cell.Work(501);

        Assert.Contains(sent, s => s.PlayerId == 1);
        Assert.Contains(sent, s => s.PlayerId == 2);
        Assert.Equal(Codec.Encode(Build(repairs: false).JobOf(1)! with { Way = 0 }), Codec.Encode(sent.First(s => s.PlayerId == 1).Message with { Way = 0 }));
    }

    // What a member was last sent is kept: a member who already holds the fresh silo is not sent it again.
    [Fact]
    public void AMemberAlreadyToldTheFreshSiloIsNotToldAgain()
    {
        var cell = Build(repairs: false);
        cell.Update(1, PlayerState.Of(1, new State(Places[0].X, Places[0].Z, 0), false, false, (byte)WorkWay.Safe));
        cell.Update(2, PlayerState.Of(1, new State(Places[1].X, Places[1].Z, 0), false, false, (byte)WorkWay.Safe));
        Assert.Equal(2, cell.Work(1).Count);

        cell.ForgetSilo();
        cell.Update(1, PlayerState.Of(2, new State(Places[0].X, Places[0].Z, 0), false, false, (byte)WorkWay.Safe));
        cell.Update(2, PlayerState.Of(2, new State(Places[1].X, Places[1].Z, 0), false, false, (byte)WorkWay.Safe));

        Assert.Empty(cell.Work(2));
    }
}
