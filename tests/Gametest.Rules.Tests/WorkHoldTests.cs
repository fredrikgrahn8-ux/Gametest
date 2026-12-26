using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class WorkHoldTests
{
    private static readonly JobNow OnTheLock = new(1, 30, true, 0, DoneSteps: 1);
    private static readonly JobNow Lifting = new(3, 30, true, 0, DoneSteps: 7);
    private static readonly JobNow AnotherHand = OnTheLock with { Working = false, Pause = (byte)JobPause.OtherHand };
    private static readonly JobNow Open = new(4, 0, false, 0, DoneSteps: 15);
    private static readonly JobNow Repairing = new(0, 0, false, 0, Job: (byte)JobKind.Repair, LockNow: 0, LockMax: 80);
    private static readonly JobNow Mended = new(3, 0, false, 0, DoneSteps: 7, Job: (byte)JobKind.Repair, LockNow: 70, LockMax: 80);

    // A window of a test match with the controls, beside the silo, F down, on the lock's step.
    private static readonly WorkSeen Working =
        new(Partner: true, Controls: true, KeyDown: true, Beside: true, Downed: false, Connected: true, OnTheLock);

    // The same window left behind: no controls, and Godot has let go of the key.
    private static readonly WorkSeen Left = Working with { Controls = false, KeyDown = false };

    private static WorkHold HeldAtFirst(WorkSeen seen)
    {
        var hold = new WorkHold();
        hold.Look(seen, 0);
        return hold;
    }

    [Fact]
    public void WithTheControlsTheKeyDecides()
    {
        var hold = new WorkHold();
        Assert.False(hold.Held);
        hold.Look(Working, 16);
        Assert.True(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Working with { KeyDown = false }, 32);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    // What the server knows a new press by. Coming back to a window that held on is none, nor is anything but the key.
    [Fact]
    public void OnlyTheKeyGoingDownIsAPress()
    {
        var hold = HeldAtFirst(Working with { Beside = false });
        Assert.Equal(1, hold.Presses);
        hold.Look(Working, 16);
        hold.Look(Left, 32);
        hold.Look(Left with { KeyDown = true }, 48);
        hold.Look(Working, 64);
        Assert.Equal(1, hold.Presses);

        hold.HandOver(64);
        hold.Look(Working with { KeyDown = false }, 80);
        hold.Look(Left, 96);
        hold.Look(Working with { KeyDown = false }, 112);
        Assert.True(hold.Held);
        Assert.Equal(1, hold.Presses);
        hold.Look(Working, 128);
        Assert.Equal(2, hold.Presses);
    }

    // The key E held through a step that is done begins the next by itself: the work goes on, and no finger has moved.
    [Fact]
    public void WorkThatBeginsAgainByItselfIsNoPress()
    {
        var hold = new WorkHold();
        hold.Look(Working with { FingerDown = true }, 0);
        hold.Look(Working with { FingerDown = true, KeyDown = false }, 16);
        hold.Look(Working with { FingerDown = true }, 32);
        Assert.True(hold.Held);
        Assert.Equal(1, hold.Presses);

        hold.Look(Working with { FingerDown = false, KeyDown = false }, 48);
        hold.Look(Working with { FingerDown = true }, 64);
        Assert.Equal(2, hold.Presses);
    }

    [Fact]
    public void AwayFromTheSiloTheKeyHoldsNothing()
    {
        var hold = HeldAtFirst(Working with { Beside = false });
        Assert.False(hold.Held);
        hold.Look(Left, 16);
        Assert.False(hold.Held);
    }

    [Fact]
    public void AWindowLeftWithTheKeyHeldGoesOnHoldingIt()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
        hold.Look(Left, 32);
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void TheKeyStillReportedDownWhenTheControlsLeaveIsTheSame()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left with { KeyDown = true }, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Left, 32);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void AKeyLetGoJustBeforeLeavingStaysLetGo()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Working with { KeyDown = false }, 16);
        hold.Look(Left, 32);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    // Windows lets go of every key a frame before the window says that it lost the focus; a person may do it earlier still.
    [Fact]
    public void HandedOverTheKeyMayGoUpBeforeTheControlsLeave()
    {
        var hold = HeldAtFirst(Working);
        hold.HandOver(16);
        hold.Look(Working with { KeyDown = false }, 16);
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
        hold.Look(Working with { KeyDown = false }, 200);
        Assert.True(hold.HoldsOn);
        hold.Look(Left, 216);
        Assert.True(hold.HoldsOn);
        hold.Look(Left, 16 + (2 * WorkHold.LeavesWithinMs));
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void HandedOverAndComeBackTheKeyDecidesAsBefore()
    {
        var hold = HeldAtFirst(Working);
        hold.HandOver(16);
        hold.Look(Left, 32);
        hold.Look(Working with { KeyDown = false }, 100);
        Assert.True(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Working with { KeyDown = false }, 100 + WorkHold.BackForMs);
        Assert.False(hold.Held);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhenTheControlsDoNotLeaveTheKeyDecidesAgain(bool keyDown)
    {
        var hold = HeldAtFirst(Working);
        hold.HandOver(16);
        hold.Look(Working with { KeyDown = keyDown }, 16 + WorkHold.LeavesWithinMs - 1);
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
        hold.Look(Working with { KeyDown = keyDown }, 16 + WorkHold.LeavesWithinMs);
        Assert.Equal(keyDown, hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void HandedOverWithNothingHeldHoldsNothing()
    {
        var hold = HeldAtFirst(Working with { KeyDown = false });
        hold.HandOver(16);
        hold.Look(Working with { KeyDown = false }, 16);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Left, 32);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Theory]
    [MemberData(nameof(Endings))]
    public void HandedOverTheSameEndsItBeforeTheControlsLeave(string ending)
    {
        var hold = HeldAtFirst(Working);
        hold.HandOver(16);
        hold.Look(Ended(ending) with { Controls = true }, 32);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Left, 48);
        Assert.False(hold.Held);
    }

    [Fact]
    public void HandedOverWhileASecondHandIsNeededItHoldsOn()
    {
        var alone = Working with { Job = Lifting with { Working = false, Pause = (byte)JobPause.SecondHand } };
        var hold = HeldAtFirst(alone);
        hold.HandOver(16);
        hold.Look(alone with { KeyDown = false }, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(alone with { Controls = false, KeyDown = false }, 32);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void HandedOverWhileItWaitsForAnotherHandTheKeyDecides()
    {
        var waiting = Working with { Job = AnotherHand };
        var hold = HeldAtFirst(waiting);
        hold.HandOver(16);
        hold.Look(waiting with { KeyDown = false }, 16);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void ASingleClientHandsNothingOver()
    {
        var hold = HeldAtFirst(Working with { Partner = false });
        hold.HandOver(16);
        hold.Look(Working with { Partner = false, KeyDown = false }, 32);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void AWindowLeftWithTheKeyUpHoldsNothing()
    {
        var hold = HeldAtFirst(Working with { KeyDown = false });
        hold.Look(Left, 16);
        Assert.False(hold.Held);
        // A key it hears without the controls is not its own.
        hold.Look(Left with { KeyDown = true }, 32);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void AWindowThatNeverHadTheControlsHoldsNothing()
    {
        var hold = HeldAtFirst(Left with { KeyDown = true });
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void ASingleClientNeverHoldsOn()
    {
        var hold = HeldAtFirst(Working with { Partner = false });
        Assert.True(hold.Held);
        hold.Look(Left with { Partner = false }, 16);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void BackInTheWindowWithTheKeyDownItGoesOn()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        hold.Look(Working, 5_000);
        Assert.True(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Working with { KeyDown = false }, 5_016);
        Assert.False(hold.Held);
    }

    [Fact]
    public void BackInTheWindowWithTheKeyUpItLetsGoAMomentLater()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        hold.Look(Working with { KeyDown = false }, 5_000);
        Assert.True(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Working with { KeyDown = false }, 5_000 + WorkHold.BackForMs - 1);
        Assert.True(hold.Held);
        hold.Look(Working with { KeyDown = false }, 5_000 + WorkHold.BackForMs);
        Assert.False(hold.Held);
        hold.Look(Left, 6_000);
        Assert.False(hold.Held);
    }

    [Fact]
    public void AKeyPressedInThatMomentGoesOnWithoutAGapAndIsThenTheKeys()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        hold.Look(Working with { KeyDown = false }, 5_000);
        hold.Look(Working, 5_016);
        Assert.True(hold.Held);
        hold.Look(Working with { KeyDown = false }, 5_032);
        Assert.False(hold.Held);
    }

    [Fact]
    public void LeftAgainInThatMomentItHoldsOn()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        hold.Look(Working with { KeyDown = false }, 5_000);
        hold.Look(Left, 5_016);
        Assert.True(hold.HoldsOn);
    }

    [Theory]
    [MemberData(nameof(Endings))]
    public void InThatMomentTheSameEndsIt(string ending)
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        hold.Look(Ended(ending) with { Controls = true }, 5_000);
        Assert.False(hold.Held);
    }

    public static TheoryData<string> Endings => ["downed", "not beside the silo", "the connection gone", "the silo done", "the repair opened", "another hand on the step"];

    private static WorkSeen Ended(string ending) => ending switch
    {
        "downed" => Left with { Downed = true },
        "not beside the silo" => Left with { Beside = false },
        "the connection gone" => Left with { Connected = false },
        "the silo done" => Left with { Job = Open },
        "the repair opened" => Left with { Job = Repairing },
        "another hand on the step" => Left with { Job = AnotherHand },
        _ => throw new ArgumentOutOfRangeException(nameof(ending), ending, "not an ending"),
    };

    [Theory]
    [MemberData(nameof(Endings))]
    public void HoldingOnEndsByItselfAndDoesNotComeBack(string ending)
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Ended(ending), 32);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Left, 48);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Theory]
    [MemberData(nameof(Endings))]
    public void AWindowLeftWithNothingToHoldForDoesNotBegin(string ending)
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Ended(ending), 16);
        Assert.False(hold.Held);
        hold.Look(Left, 32);
        Assert.False(hold.Held);
    }

    // Two windows at a real cell, side by side as the cell server runs it: member 1 the first window, member 2 the second.
    private sealed class TwoWindows
    {
        private readonly Cell cell = new() { Silo = true, SideBySide = true, TwoHands = true };
        private readonly WorkHold[] holds = [new(), new()];
        private readonly Queue<bool>[] onTheWay = [new(), new()];
        private uint turn;

        public TwoWindows()
        {
            foreach (var id in new[] { 1, 2 })
            {
                cell.Join(id, At, "abc");
            }
        }

        // How many turns the second window's word is behind the first's.
        public int SecondLateBy { get; init; }

        public List<HandChange> Hands { get; } = [];

        private static State At => new(Silo.XCm, 0, 0);

        public WorkHold Hold(int id) => holds[id - 1];

        public JobNow Job(int id) => cell.JobOf(id)!;

        // Turns with the controls in one window and F down there or not; the other window hears no key.
        public void Turns(int count, int controls, bool key)
        {
            for (var i = 0; i < count; i++)
            {
                turn++;
                foreach (var id in new[] { 1, 2 })
                {
                    var here = id == controls;
                    Hold(id).Look(Working with { Controls = here, KeyDown = here && key, Job = Job(id) }, turn * TurnClock.TurnMilliseconds);
                    onTheWay[id - 1].Enqueue(Hold(id).Held);
                    if (onTheWay[id - 1].Count > (id == 2 ? SecondLateBy : 0))
                    {
                        cell.Update(id, PlayerState.Of(turn, At, false, onTheWay[id - 1].Dequeue(), (byte)WorkWay.Fast));
                    }
                }

                cell.Work(turn);
                Hands.AddRange(cell.HandsChanged);
                cell.Tick(turn);
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void AWindowThatWaitsForAnotherHandDoesNotTakeOverTheStepWhenLeft(int lateBy)
    {
        var two = new TwoWindows { SecondLateBy = lateBy };
        two.Turns(100, controls: 1, key: true);
        two.Turns(20, controls: 2, key: true);
        Assert.True(two.Hold(1).HoldsOn);
        Assert.Equal((byte)JobPause.OtherHand, two.Job(2).Pause);
        two.Turns(40, controls: 1, key: false);
        Assert.False(two.Hold(1).Held);
        Assert.False(two.Hold(2).Held);
        var stood = two.Job(1).TurnsIntoStep;
        two.Turns(10, controls: 1, key: true);
        Assert.Empty(two.Hands);
        Assert.Equal(stood + 10, two.Job(1).TurnsIntoStep);
    }

    [Fact]
    public void TheLockDoneTheLeftWindowDoesNotTakeTheVesselTheOtherLetsGoOf()
    {
        var two = new TwoWindows();
        two.Turns(400, controls: 1, key: true);
        two.Turns(100, controls: 1, key: true);
        two.Turns(250, controls: 2, key: true);
        Assert.Equal((byte)0b0011, two.Job(1).DoneSteps);
        Assert.False(two.Hold(1).Held);
        var handsThen = two.Hands.Count;
        two.Turns(20, controls: 2, key: false);
        Assert.Equal(handsThen, two.Hands.Count);
        two.Turns(20, controls: 2, key: true);
        Assert.Equal(handsThen, two.Hands.Count);
        Assert.Equal((byte)2, two.Job(2).Step);
        Assert.Equal(270, two.Job(2).TurnsIntoStep);
    }

    [Fact]
    public void ItHoldsOnWhileASecondHandIsNeeded()
    {
        var alone = Lifting with { Working = false, Pause = (byte)JobPause.SecondHand };
        var hold = HeldAtFirst(Working with { Job = alone });
        hold.Look(Left with { Job = alone }, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Left with { Job = Lifting }, 32);
        Assert.True(hold.HoldsOn);
        hold.Look(Left with { Job = alone }, 48);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void ItGoesOnFromStepToStepButNotIntoTheRepair()
    {
        var hold = HeldAtFirst(Working);
        hold.Look(Left, 16);
        hold.Look(Left with { Job = Lifting }, 32);
        Assert.True(hold.HoldsOn);
        hold.Look(Left with { Job = Repairing }, 48);
        Assert.False(hold.Held);
    }

    [Fact]
    public void TheRepairIsHeldOnToWhenItIsTheRepairThatWasHeld()
    {
        var hold = HeldAtFirst(Working with { Job = Repairing });
        hold.Look(Left with { Job = Repairing }, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Left with { Job = Mended }, 32);
        Assert.False(hold.Held);
    }

    [Fact]
    public void BeforeTheServerHasToldTheJobItIsTheSilos()
    {
        var hold = HeldAtFirst(Working with { Job = null });
        hold.Look(Left with { Job = null }, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Left, 32);
        Assert.True(hold.HoldsOn);
        hold.Look(Left with { Job = Repairing }, 48);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void TheWordsSayHowToLetGo() =>
        Assert.Equal("holding F for you: come back to this window to let go", WorkHold.Words);
}
