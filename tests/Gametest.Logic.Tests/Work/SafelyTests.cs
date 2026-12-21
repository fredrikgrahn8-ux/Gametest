using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class SafelyTests
{
    private static readonly SafelyLook Free = new(true, false, false, false, false, false);

    [Fact]
    public void TheHearingIsTheSafeWaysSoundForAPerson()
    {
        Assert.Equal(
            [18_000L, 3_000L, 15_000L, 9_000L],
            Silo.Steps.Select(Safely.HearingCm).ToArray());
    }

    [Fact]
    public void HearsIsUpToTheHearingFromTheSilosCentre()
    {
        var step = Silo.Steps[0];
        Assert.True(Safely.Hears(step, Silo.XCm + 18_000, Silo.ZCm));
        Assert.False(Safely.Hears(step, Silo.XCm + 18_001, Silo.ZCm));
        Assert.True(Safely.Hears(step, Silo.XCm + 12_000, Silo.ZCm + 13_416));
        Assert.False(Safely.Hears(step, Silo.XCm + 12_000, Silo.ZCm + 13_417));
    }

    [Fact]
    public void AFreeLookMayStartAndRunsOn()
    {
        Assert.Equal(SafelyReason.None, Safely.Refusal(Free));
        Assert.Equal(SafelyReason.None, Safely.Stop(Free, false));
    }

    [Fact]
    public void EachRefusalIsTold()
    {
        Assert.Equal(SafelyReason.Done, Safely.Refusal(Free with { Done = true }));
        Assert.Equal(SafelyReason.NotAtSilo, Safely.Refusal(Free with { AtSilo = false }));
        Assert.Equal(SafelyReason.ByHand, Safely.Refusal(Free with { HeldF = true }));
        Assert.Equal(SafelyReason.OtherHand, Safely.Refusal(Free with { OtherHandKeeps = true }));
        Assert.Equal(SafelyReason.Clock, Safely.Refusal(Free with { Clock = true }));
        Assert.Equal(SafelyReason.Heard, Safely.Refusal(Free with { SomeoneHears = true }));
    }

    [Fact]
    public void TheFirstRefusalWins()
    {
        var all = new SafelyLook(false, true, true, true, true, true);
        Assert.Equal(SafelyReason.Done, Safely.Refusal(all));
        all = all with { Done = false };
        Assert.Equal(SafelyReason.NotAtSilo, Safely.Refusal(all));
        all = all with { AtSilo = true };
        Assert.Equal(SafelyReason.ByHand, Safely.Refusal(all));
        all = all with { HeldF = false };
        Assert.Equal(SafelyReason.OtherHand, Safely.Refusal(all));
        all = all with { OtherHandKeeps = false };
        Assert.Equal(SafelyReason.Clock, Safely.Refusal(all));
        all = all with { Clock = false };
        Assert.Equal(SafelyReason.Heard, Safely.Refusal(all));
    }

    [Fact]
    public void EachStopIsTold()
    {
        Assert.Equal(SafelyReason.Done, Safely.Stop(Free with { Done = true }, false));
        Assert.Equal(SafelyReason.Pressed, Safely.Stop(Free, true));
        Assert.Equal(SafelyReason.ByHand, Safely.Stop(Free with { HeldF = true }, false));
        Assert.Equal(SafelyReason.NotAtSilo, Safely.Stop(Free with { AtSilo = false }, false));
        Assert.Equal(SafelyReason.Disturbance, Safely.Stop(Free with { Clock = true }, false));
        Assert.Equal(SafelyReason.Heard, Safely.Stop(Free with { SomeoneHears = true }, false));
        Assert.Equal(SafelyReason.None, Safely.Stop(Free with { OtherHandKeeps = true }, false));
    }

    [Fact]
    public void TheFirstStopWins()
    {
        var all = new SafelyLook(false, true, true, true, true, true);
        Assert.Equal(SafelyReason.Done, Safely.Stop(all, true));
        all = all with { Done = false };
        Assert.Equal(SafelyReason.Pressed, Safely.Stop(all, true));
        Assert.Equal(SafelyReason.ByHand, Safely.Stop(all, false));
        all = all with { HeldF = false };
        Assert.Equal(SafelyReason.NotAtSilo, Safely.Stop(all, false));
        all = all with { AtSilo = true };
        Assert.Equal(SafelyReason.Disturbance, Safely.Stop(all, false));
        all = all with { Clock = false };
        Assert.Equal(SafelyReason.Heard, Safely.Stop(all, false));
    }

    [Fact]
    public void TheReasonsHaveTheirBytes()
    {
        Assert.Equal(0, (byte)SafelyReason.None);
        Assert.Equal(1, (byte)SafelyReason.NotAtSilo);
        Assert.Equal(2, (byte)SafelyReason.OtherHand);
        Assert.Equal(3, (byte)SafelyReason.Clock);
        Assert.Equal(4, (byte)SafelyReason.Heard);
        Assert.Equal(5, (byte)SafelyReason.Disturbance);
        Assert.Equal(6, (byte)SafelyReason.Pressed);
        Assert.Equal(7, (byte)SafelyReason.ByHand);
        Assert.Equal(8, (byte)SafelyReason.Done);
        Assert.Equal(9, (byte)SafelyReason.NeedsTwo);
        Assert.Equal(0, (byte)SafelyChangeKind.Started);
        Assert.Equal(1, (byte)SafelyChangeKind.Stopped);
        Assert.Equal(2, (byte)SafelyChangeKind.Refused);
    }

    [Fact]
    public void NoStepThrows()
    {
        Assert.Throws<ArgumentNullException>(() => Safely.HearingCm(null!));
    }

    [Fact]
    public void NeedsTwoIsTheLastRefusalAndStop()
    {
        var two = Free with { NeedsTwo = true };
        Assert.Equal(SafelyReason.NeedsTwo, Safely.Refusal(two));
        Assert.Equal(SafelyReason.NeedsTwo, Safely.Stop(two, false));
        Assert.Equal(SafelyReason.Heard, Safely.Refusal(two with { SomeoneHears = true }));
        Assert.Equal(SafelyReason.Heard, Safely.Stop(two with { SomeoneHears = true }, false));
        Assert.Equal(SafelyReason.Disturbance, Safely.Stop(two with { Clock = true }, false));
        Assert.Equal(SafelyReason.Clock, Safely.Refusal(two with { Clock = true }));
        Assert.False(Free.NeedsTwo);
    }
}
