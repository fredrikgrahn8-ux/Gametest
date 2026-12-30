using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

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

    // One asks for ore out of the open silo, and the ledger says yes. As the server does it, the turn's losses are asked for first.
    private static void Takes(Cell cell, int player, int asked, int gets)
    {
        Assert.Empty(cell.OreLosses(cell.Turn));
        var (booking, _) = cell.TryFetchOre(player, OutpostWorld.By(), cell.Turn, asked);
        Assert.Equal(gets, booking!.Amount);
        Assert.True(cell.SettleFetch(booking.Key, BookOutcome.Booked, cell.Turn));
    }

    // The ore tank is freed safely, and all of it is in the save of the turn of the lift. Then member 1, who has both tools in the
    // backpack, takes 475 and the other 500, and 25 are left. Whose they are is the ledger's to say, and stands in no save.
    [Fact]
    public void AnOpenSiloSavesWhatLiesInItAndNobodysOre()
    {
        var cell = Build();
        CellTakeOreTests.Give(cell, (1, GearThings.TestTool), (1, GearThings.CuttingTorch));
        for (var turn = 1u; turn < 5_000 && cell.SiloSave()!.Done.Length < 4; turn++)
        {
            Run(cell, turn, turn, WorkWay.Safe, WorkWay.Safe);
        }

        Assert.Equal((4, Silo.Ore), (cell.SiloSave()!.Done.Length, cell.SiloSave()!.Ore));
        Takes(cell, 1, 0, 475);
        Takes(cell, 2, 500, 500);
        var saved = cell.SiloSave()!;

        Assert.Equal((4, 25), (saved.Done.Length, saved.Ore));
        Assert.Equal((0, 0, 0), (saved.Holders.Length, saved.HeldOre.Length, saved.OneAnchor.Length));
        Assert.True(saved.IsValid());
        var next = Build();
        Assert.True(next.TakeSiloSave(Through(saved)));
        Assert.Equal((25, 0, 0), (next.SiloOre, next.OreOf(1), next.OreOf(2)));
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
        Assert.Equal((900, 0, 0), (b.SiloOre, b.OreOf(1), b.OreOf(2)));
        Assert.Equal((0, 0), (a.OreOf(1), a.OreOf(2)));
        foreach (var id in new[] { 1, 2 })
        {
            var job = b.JobOf(id)!;
            Assert.Equal((byte)JobKind.Repair, job.Job);
            Assert.Equal(2, job.StepsDone);
            Assert.Equal((0, 900), (job.Carried, job.Ore));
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
    public void ASaveOfTheLiftIsTheSameWhateverTheJoinOrderAndNamesNobody()
    {
        var cell = new Cell { Silo = true, SideBySide = true, TwoHands = true, TakesOre = true, Repairs = true, Disturbs = true, SiloNumbers = new SiloNumbers(30, 9) };
        cell.Join(2, new State(Places[1].X, Places[1].Z, 0), "abc");
        cell.Join(1, new State(Places[0].X, Places[0].Z, 0), "abc");
        Run(cell, 1, 900, WorkWay.Fast, WorkWay.Fast);

        var saved = cell.SiloSave()!;

        Assert.Equal(Codec.EncodeInternal(Silo900().SiloSave()!), Codec.EncodeInternal(saved));
        Assert.Equal((4, 900), (saved.Done.Length, saved.Ore));
        Assert.Empty(saved.Holders);
        Assert.Empty(saved.HeldOre);
        Assert.Empty(saved.OneAnchor);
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
            Assert.Equal((0, 0), (fresh.OreOf(id), cell.OreOf(id)));
        }
    }

    [Fact]
    public void AForgottenFinishedSiloIsANewCellsSilo()
    {
        var cell = Silo900();
        Takes(cell, 1, 450, 450);
        Assert.Equal(450, cell.SiloOre);

        cell.ForgetSilo();

        var fresh = Build();
        Assert.Equal(Silo.Ore, cell.SiloOre);
        Assert.Equal(Codec.EncodeInternal(fresh.SiloSave()!), Codec.EncodeInternal(cell.SiloSave()!));
        Assert.Equal(Codec.Encode(fresh.JobOf(1)! with { Way = 0 }), Codec.Encode(cell.JobOf(1)! with { Way = 0, Carried = 0 }));
        Assert.Equal(Codec.Encode(fresh.JobOf(2)! with { Way = 0 }), Codec.Encode(cell.JobOf(2)! with { Way = 0, Carried = 0 }));

        // What was taken out of it is carried still: it is the player's and not the silo's.
        Assert.Equal((450, 450, 0), (cell.OreOf(1), cell.JobOf(1)!.Carried, cell.OreOf(2)));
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

    // A silo that a preset begins with its first steps done (Cell.BeginSiloAt), here with the lift alone left.
    private static Cell Begun(int steps = 3)
    {
        var cell = Build();
        cell.BeginSiloAt(steps);
        return cell;
    }

    private static readonly byte[] FirstThree = [0, 1, 2];

    // All that a fallen server may have saved, whether more or less than the preset begins with: steps, the lift, or ore alone.
    public static TheoryData<int> SavedAt => [400, 500, 900, 1_100];

    [Fact]
    public void OnlyTheLiftIsLeft()
    {
        var (cell, _) = Freed();

        foreach (var id in new[] { 1, 2 })
        {
            var job = cell.JobOf(id)!;
            Assert.Equal((3, (byte)0b0111, (byte)3, 0, Silo.Ore), (job.StepsDone, job.DoneSteps!.Value, job.Step!.Value, job.TurnsIntoStep, job.Ore));
            Assert.Equal((byte)JobKind.Breaching, job.Job);
        }

        // Nobody has worked it, and what there is of it is what a cell that is not told begins with.
        Assert.Equal(0, cell.SiloHand);
        Assert.Equal((Silo.Ore, LockRepair.Whole, 0), (cell.SiloOre, cell.SiloLock, cell.SiloLockLowered));
        Assert.False(cell.SiloSave()!.LockBroke);
        Assert.True(cell.SiloSave()!.IsValid());
    }

    // By the ledger, before the lift and after it.
    [Fact]
    public void NothingWasLost()
    {
        var (cell, world) = Freed();
        Assert.Equal(Silo.Ore, world.Ore(LedgerAccount.Thing(Silo.ThingId)));

        var keys = LiftFreed(cell, world, WorkWay.Fast);

        Assert.Equal([$"fetch-ore-1000000-1-1-10-{cell.Turn}-1000", $"fetch-ore-1000000-2-1-10-{cell.Turn}-525"], keys);
        Assert.Equal((0, 0), (cell.OreLostBooked, cell.OreLossesRefused));
        Assert.Equal(0, world.Ore(ThingBookings.Lost));
        world.Holds();
    }

    // The first has picked up both tools, 11 kg, and has them in the bag. No way of the lift loses ore.
    [Theory]
    [InlineData(WorkWay.Fast)]
    [InlineData(WorkWay.Quiet)]
    [InlineData(WorkWay.Safe)]
    public void TheTwoTake475And500AfterTheLift(WorkWay way)
    {
        var (cell, world) = Freed();

        LiftFreed(cell, world, way);

        Assert.Equal((475, 500, 25), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        Assert.Equal((475L, 500L, 25L), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2)), world.Ore(LedgerAccount.Thing(Silo.ThingId))));
        Assert.Equal(4, cell.JobOf(1)!.StepsDone);
        Assert.True(cell.SiloWorthSaving);
        Assert.Equal((4, 25), (cell.SiloSave()!.Done.Length, cell.SiloSave()!.Ore));
    }

    // Also over half a lift, and a save with less done in it than the preset begins with: it is what was.
    [Theory]
    [MemberData(nameof(SavedAt))]
    public void ASaveIsTakenOverThePresetsStart(int turn)
    {
        var saved = Worked((uint)turn).SiloSave()!;
        var cell = Begun();
        Run(cell, 1, 100, WorkWay.Safe, WorkWay.Safe);
        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);

        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(Through(saved)));

        Assert.True(cell.SiloTakeDidOver);
        Assert.Equal(Codec.EncodeInternal(saved), Codec.EncodeInternal(cell.SiloSave()!));
        Assert.True(cell.SiloWorthSaving);
        var fresh = Build();
        Assert.Equal(SiloTake.Taken, fresh.TryTakeSiloSave(saved));
        Assert.Equal(Codec.Encode(fresh.JobOf(1)! with { Way = 0 }), Codec.Encode(cell.JobOf(1)! with { Way = 0, Working = false }));

        // It is not the preset's start any more, and there is a step done in it: no other save is taken over it.
        Assert.Equal(SiloTake.WorkedHere, cell.TryTakeSiloSave(saved));
        Assert.Equal(SiloTake.WorkedHere, cell.TryTakeSiloSave(Build().SiloSave()!));
    }

    // The very steps the preset begins with, but by somebody's hands: it is kept, and saved on from here.
    [Fact]
    public void ASaveThatIsAsThePresetBeginsIsASaveAllTheSame()
    {
        var saved = Begun().SiloSave()!;
        Assert.Equal(FirstThree, saved.Done);
        var cell = Begun();

        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(saved));

        Assert.True(cell.SiloWorthSaving);
        Assert.Equal(SiloTake.WorkedHere, cell.TryTakeSiloSave(saved with { Done = [0] }));
        Assert.Equal(FirstThree, cell.SiloSave()!.Done);
    }

    // No step is done in it, but ore is gone: then no step is done here either.
    [Fact]
    public void ASaveWithNoStepDoneIsTakenOverThePresetsStart()
    {
        var cell = Begun();

        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(Build().SiloSave()! with { Ore = 990 }));

        Assert.Equal((0, 990), (cell.SiloSave()!.Done.Length, cell.SiloOre));
        Assert.Equal(0, cell.JobOf(1)!.StepsDone);
        var seen = Run(cell, 1, 400, WorkWay.Fast, null);
        Assert.Equal((1, 1), (seen[^1].Finished.Single().PlayerId, seen[^1].Finished.Single().Step));
    }

    [Fact]
    public void ASaveThatDoesNotFitLeavesThePresetsStart()
    {
        var saved = Worked(500).SiloSave()!;
        var cell = Begun();

        Assert.Equal(SiloTake.DoesNotFit, cell.TryTakeSiloSave(saved with { Done = [3] }));
        Assert.Equal(SiloTake.DoesNotFit, cell.TryTakeSiloSave(saved with { LockMax = 0, LockNow = 0 }));

        Assert.Equal((3, false), (cell.JobOf(1)!.StepsDone, cell.SiloWorthSaving));
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(saved));
    }

    // A run that does the rest all safely goes on over the save, and ends when the silo is done. Nothing disturbs it in this silo.
    // The lock, the tank and the lift are 90, 90 and 60 seconds: 2400 turns, after the 50 that are done over.
    [Fact]
    public void ASafeRunGoesOnOverASaveTakenOverThePresetsStart()
    {
        var saved = Worked(400).SiloSave()!;
        Assert.Equal([(byte)0], saved.Done);
        var cell = new Cell { Silo = true, Disturbs = true, SideBySide = true, SiloNumbers = new SiloNumbers(70, 9) };
        cell.BeginSiloAt(1);
        cell.Join(1, new State(Places[0].X, Places[0].Z, 0), "abc");
        cell.AskSafely(1, true);
        Alone(1, 50);
        Assert.Equal((1, 50), (cell.SafelyHand, cell.JobOf(1)!.TurnsIntoStep));

        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(saved));
        Assert.True(cell.SiloTakeDidOver);
        Alone(51, 2_449);

        Assert.Equal((1, 3), (cell.SafelyHand, cell.JobOf(1)!.StepsDone));
        Alone(2_450, 2_452);
        Assert.Equal((0, 4), (cell.SafelyHand, cell.JobOf(1)!.StepsDone));
        Assert.Equal((byte)SafelyReason.Done, cell.JobOf(1)!.SafelyWhy);

        void Alone(uint from, uint to)
        {
            for (var turn = from; turn <= to; turn++)
            {
                cell.Update(1, PlayerState.Of(turn, new State(Places[0].X, Places[0].Z, 0), false, false, (byte)WorkWay.Safe));
                cell.Work(turn);
                cell.Tick(turn);
            }
        }
    }

    // It could overwrite a better row.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ThePresetsStartIsNotSaved(int steps)
    {
        var cell = Begun(steps);
        Assert.False(cell.SiloWorthSaving);

        // Nor half a step of it: that is done over anyway.
        Run(cell, 1, 100, WorkWay.Fast, WorkWay.Fast);

        Assert.False(cell.SiloWorthSaving);
        Assert.Equal(steps, cell.JobOf(1)!.StepsDone);
    }

    [Fact]
    public void AForgottenSiloBeginsAsThePresetSays()
    {
        var (cell, world) = Freed();
        LiftFreed(cell, world, WorkWay.Fast);
        Assert.True(cell.SiloWorthSaving);

        cell.ForgetSilo();

        Assert.False(cell.SiloWorthSaving);
        Assert.Equal(Codec.EncodeInternal(Begun().SiloSave()!), Codec.EncodeInternal(cell.SiloSave()!));
        Assert.Equal((3, 0, 0), (cell.JobOf(1)!.StepsDone, cell.JobOf(1)!.TurnsIntoStep, cell.SiloHand));

        // And comes back as it was left.
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(Worked(500).SiloSave()!));
        cell.ForgetSilo();
        Assert.Equal(FirstThree, cell.SiloSave()!.Done);
        Assert.False(cell.SiloWorthSaving);
    }

    [Fact]
    public void AStepDoneHereStillRefusesIt()
    {
        var saved = Worked(500).SiloSave()!;
        var cell = Begun(1);
        Run(cell, 1, 299, WorkWay.Fast, null);
        Assert.False(cell.SiloWorthSaving);
        Run(cell, 300, 300, WorkWay.Fast, null);
        Assert.Equal(2, cell.JobOf(1)!.StepsDone);
        var mine = cell.SiloSave()!;

        Assert.True(cell.SiloWorthSaving);
        Assert.Equal(SiloTake.WorkedHere, cell.TryTakeSiloSave(saved));
        Assert.Equal(Codec.EncodeInternal(mine), Codec.EncodeInternal(cell.SiloSave()!));
    }

    [Fact]
    public void ASiloBeginsAtAStepItHasAndOnlyWhereThereIsOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Build().BeginSiloAt(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => Build().BeginSiloAt(-1));
        Assert.Throws<InvalidOperationException>(() => Build(silo: false).BeginSiloAt(1));
        Assert.Throws<InvalidOperationException>(() => Worked(400).BeginSiloAt(3));

        var without = Build(silo: false);
        without.BeginSiloAt(0);
        Assert.Null(without.SiloSave());
    }

    // No other test sees it: without this line the preset says that the steps are done, and the silo has none.
    [Fact]
    public void TheCellServerBeginsItsSiloAsThePresetSays() =>
        Assert.Contains("cell.BeginSiloAt(preset.SiloSteps);", ClientProject.RepoFile("src", "Gametest.CellServer", "Program.cs"), StringComparison.Ordinal);

    // The preset silo-freed as a cell server begins it, with a ledger: two have joined at its places, and the first has
    // picked up both tools and gone the steps to the silo.
    private static (Cell Cell, OutpostWorld World) Freed()
    {
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "silo-freed.json"));
        var world = new OutpostWorld();
        var cell = new Cell { Silo = preset.Silo, Disturbs = preset.Silo, SideBySide = preset.Silo, TwoHands = preset.Silo, TakesOre = preset.Silo, Repairs = preset.Repair, GroundThings = preset.Crates };
        cell.BeginSiloAt(preset.SiloSteps);
        foreach (var thing in preset.Crates)
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.Place(thing.Id, thing.XCm, thing.ZCm)), thing.XCm, thing.ZCm));
        }

        cell.Join(1, preset.PlaceFor(0), "abc");
        cell.Join(2, preset.PlaceFor(1), "abc");
        cell.Tick(1);
        world.Tell(cell, cell.Turn);
        foreach (var thing in preset.Crates)
        {
            Assert.Equal(ThingRefusal.OutOfReach, cell.TryPickUp(2, thing.Id, cell.Turn).Refusal);
            var (booking, refusal) = cell.TryPickUp(1, thing.Id, cell.Turn);
            Assert.Equal(ThingRefusal.None, refusal);
            cell.Settle(booking!.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), cell.Turn);
        }

        Assert.Equal(preset.Crates.Select(c => c.Id), cell.CarriedBy(1).Order());
        cell.Adopt(cell.Release(1)! with { State = preset.PlaceFor(0) with { XCm = Silo.XCm - 200 } });
        return (cell, world);
    }

    // Both hold it to the end in one way, where they stand; then the first takes all it has room for and the other 500. Returns the keys
    // of all that was booked.
    private static List<string> LiftFreed(Cell cell, OutpostWorld world, WorkWay way)
    {
        List<string> keys = [];
        var places = cell.Members.ToDictionary(m => m.PlayerId, m => m.State);
        var turns = (uint)(Silo.Steps[3].In(way).Seconds * 10);
        for (var turn = cell.Turn + 1; turns > 0; turn++, turns--)
        {
            foreach (var (id, at) in places)
            {
                cell.Update(id, PlayerState.Of(turn, at, false, true, (byte)way));
            }

            cell.Work(turn);
            Assert.Empty(cell.OreLosses(turn));
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        Assert.Equal((4, 0, 0, Silo.Ore), (cell.SiloSave()!.Done.Length, cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        foreach (var (player, asked) in new[] { (1, 0), (2, 500) })
        {
            var booking = cell.TryFetchOre(player, OutpostWorld.By(), cell.Turn, asked).Booking!;
            keys.Add(booking.Key);
            var outcome = world.Book.Book(OutpostWorld.ToTransfer(booking));
            Assert.Equal(BookOutcome.Booked, outcome);
            Assert.True(cell.SettleFetch(booking.Key, outcome, cell.Turn));
        }

        world.Tell(cell, cell.Turn + 1);
        return keys;
    }
}
