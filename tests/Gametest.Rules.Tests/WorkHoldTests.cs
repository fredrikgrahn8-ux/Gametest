using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class WorkHoldTests
{
    private static readonly JobNow OnTheLock = new(1, 30, true, 0, DoneSteps: 1);
    private static readonly JobNow Lifting = new(3, 30, true, 0, DoneSteps: 7);
    private static readonly JobNow Open = new(4, 0, false, 0, DoneSteps: 15);
    private static readonly JobNow Repairing = new(0, 0, false, 0, Job: (byte)JobKind.Repair, LockNow: 0, LockMax: 80);
    private static readonly JobNow Mended = new(3, 0, false, 0, DoneSteps: 7, Job: (byte)JobKind.Repair, LockNow: 70, LockMax: 80);

    // A window of a test match with the controls, beside the silo, F down, on the lock's step.
    private static readonly WorkSeen Working =
        new(Partner: true, Controls: true, KeyDown: true, Beside: true, Downed: false, Connected: true, OnTheLock);

    // The same window left behind: no controls, and Godot has let go of the key.
    private static readonly WorkSeen Left = Working with { Controls = false, KeyDown = false };

    private static WorkHold HeldAtZero(WorkSeen seen)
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
        hold.Look(Working, 0);
        Assert.True(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Working with { KeyDown = false }, 16);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void AwayFromTheSiloTheKeyHoldsNothing()
    {
        var hold = HeldAtZero(Working with { Beside = false });
        Assert.False(hold.Held);
        hold.Look(Left, 16);
        Assert.False(hold.Held);
    }

    [Fact]
    public void AWindowLeftWithTheKeyHeldGoesOnHoldingIt()
    {
        var hold = HeldAtZero(Working);
        hold.Look(Left, 16);
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
        hold.Look(Left, 600_000);
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void TheKeyStillReportedDownWhenTheControlsLeaveIsTheSame()
    {
        var hold = HeldAtZero(Working);
        hold.Look(Left with { KeyDown = true }, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Left, 32);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void TheKeyReportedReleasedJustBeforeTheControlsLeaveIsTheSame()
    {
        var hold = HeldAtZero(Working);
        hold.Look(Working with { KeyDown = false }, 1_000);
        Assert.False(hold.Held);
        hold.Look(Working with { KeyDown = false }, 1_050);
        hold.Look(Left, 1_000 + WorkHold.JustLetGoMs - 1);
        Assert.True(hold.Held);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void AKeyLetGoBeforeThatStaysLetGo()
    {
        var hold = HeldAtZero(Working);
        hold.Look(Working with { KeyDown = false }, 1_000);
        hold.Look(Working with { KeyDown = false }, 1_050);
        hold.Look(Left, 1_000 + WorkHold.JustLetGoMs);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void ALongFrameWhileTheWindowsChangeLosesNothing()
    {
        var hold = HeldAtZero(Working);
        hold.Look(Left, 5_000);
        Assert.True(hold.HoldsOn);
    }

    [Fact]
    public void AWindowLeftWithTheKeyUpHoldsNothing()
    {
        var hold = HeldAtZero(Working with { KeyDown = false });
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
        var hold = HeldAtZero(Left with { KeyDown = true });
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void ASingleClientNeverHoldsOn()
    {
        var hold = HeldAtZero(Working with { Partner = false });
        Assert.True(hold.Held);
        hold.Look(Left with { Partner = false }, 16);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BackInTheWindowTheKeyDecidesAtOnce(bool stillPressed)
    {
        var hold = HeldAtZero(Working);
        hold.Look(Left, 16);
        hold.Look(Working with { KeyDown = stillPressed }, 5_000);
        Assert.Equal(stillPressed, hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Fact]
    public void LeavingAgainAtOnceAfterLettingGoHoldsNothing()
    {
        var hold = HeldAtZero(Working);
        hold.Look(Left, 16);
        hold.Look(Working with { KeyDown = false }, 5_000);
        hold.Look(Left, 5_000 + WorkHold.JustLetGoMs);
        Assert.False(hold.Held);
    }

    public static TheoryData<string> Endings => ["downed", "not beside the silo", "the connection gone", "the silo done", "the repair opened"];

    private static WorkSeen Ended(string ending) => ending switch
    {
        "downed" => Left with { Downed = true },
        "not beside the silo" => Left with { Beside = false },
        "the connection gone" => Left with { Connected = false },
        "the silo done" => Left with { Job = Open },
        "the repair opened" => Left with { Job = Repairing },
        _ => throw new ArgumentOutOfRangeException(nameof(ending), ending, "not an ending"),
    };

    [Theory]
    [MemberData(nameof(Endings))]
    public void HoldingOnEndsByItselfAndDoesNotComeBack(string ending)
    {
        var hold = HeldAtZero(Working);
        hold.Look(Left, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Ended(ending), 1_000);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
        hold.Look(Left, 1_016);
        Assert.False(hold.Held);
        Assert.False(hold.HoldsOn);
    }

    [Theory]
    [MemberData(nameof(Endings))]
    public void AWindowLeftWithNothingToHoldForDoesNotBegin(string ending)
    {
        var hold = HeldAtZero(Working);
        hold.Look(Ended(ending), 16);
        Assert.False(hold.Held);
        hold.Look(Left, 32);
        Assert.False(hold.Held);
    }

    [Fact]
    public void ItGoesOnFromStepToStepButNotIntoTheRepair()
    {
        var hold = HeldAtZero(Working);
        hold.Look(Left, 16);
        hold.Look(Left with { Job = Lifting }, 1_000);
        Assert.True(hold.HoldsOn);
        hold.Look(Left with { Job = Repairing }, 2_000);
        Assert.False(hold.Held);
    }

    [Fact]
    public void TheRepairIsHeldOnToWhenItIsTheRepairThatWasHeld()
    {
        var hold = HeldAtZero(Working with { Job = Repairing });
        hold.Look(Left with { Job = Repairing }, 16);
        Assert.True(hold.HoldsOn);
        hold.Look(Left with { Job = Mended }, 1_000);
        Assert.False(hold.Held);
    }

    [Fact]
    public void BeforeTheServerHasToldTheJobItIsTheSilos()
    {
        var hold = HeldAtZero(Working with { Job = null });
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
