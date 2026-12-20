using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class DisturbanceWatchTests
{
    private static readonly Disturbance Fast = Disturbances.ForSilo(1, WorkWay.Fast)!;
    private static readonly Disturbance Safe = Disturbances.ForSilo(1, WorkWay.Safe)!;

    private static DisturbanceChange SeeFast(DisturbanceWatch w, int turns) => w.See(Fast, turns, 30, 10);

    [Fact]
    public void ItComesAtTheStart()
    {
        var w = new DisturbanceWatch();
        Assert.Equal(DisturbancePhase.Ahead, w.Phase);
        Assert.Equal(DisturbanceKind.None, w.Kind);
        Assert.Equal(DisturbanceChange.None, SeeFast(w, 149));
        Assert.Equal(DisturbancePhase.Ahead, w.Phase);
        Assert.Equal(DisturbanceKind.None, w.Kind);
        Assert.Equal(DisturbanceChange.Came, SeeFast(w, 150));
        Assert.Equal(DisturbancePhase.Counting, w.Phase);
        Assert.Equal(DisturbanceKind.LockCountdown, w.Kind);
        Assert.Equal(DisturbanceChange.None, SeeFast(w, 151));
        Assert.Equal(DisturbancePhase.Counting, w.Phase);
    }

    [Fact]
    public void ItGoesOffAtTheEnd()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 150);
        Assert.Equal(DisturbanceChange.None, SeeFast(w, 249));
        Assert.Equal(DisturbancePhase.Counting, w.Phase);
        Assert.Equal(DisturbanceChange.WentOff, SeeFast(w, 250));
        Assert.Equal(DisturbancePhase.WentOff, w.Phase);
        Assert.Equal(DisturbanceChange.None, SeeFast(w, 251));
        Assert.Equal(DisturbanceChange.None, w.See(null, 251, 30, 10));
        Assert.Equal(DisturbancePhase.WentOff, w.Phase);
    }

    [Fact]
    public void AnAnswerEndsIt()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 150);
        SeeFast(w, 200);
        Assert.True(w.Answer(ToolAbility.FreezeTheCounter));
        Assert.Equal(DisturbancePhase.Answered, w.Phase);
        Assert.Equal(DisturbanceChange.None, SeeFast(w, 250));
        Assert.Equal(DisturbancePhase.Answered, w.Phase);
        Assert.Equal(DisturbanceChange.None, w.See(null, 250, 30, 10));
        Assert.Equal(DisturbancePhase.Answered, w.Phase);
    }

    [Fact]
    public void OnlyItsAbilityAnswers()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 150);
        foreach (var a in new[] { ToolAbility.ReadTheLock, ToolAbility.CoolTheCut, ToolAbility.Brace, ToolAbility.None })
        {
            Assert.False(w.Answer(a));
            Assert.Equal(DisturbancePhase.Counting, w.Phase);
        }
    }

    [Fact]
    public void APressBeforeItStartsIsNoAnswer()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 100);
        Assert.False(w.Answer(ToolAbility.FreezeTheCounter));
        Assert.Equal(DisturbancePhase.Ahead, w.Phase);
    }

    [Fact]
    public void QuietEndsIt()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 160);
        Assert.Equal(DisturbanceChange.Gone, w.See(null, 160, 30, 10));
        Assert.Equal(DisturbancePhase.Ahead, w.Phase);
        Assert.Equal(DisturbanceKind.None, w.Kind);
        Assert.Equal(DisturbanceChange.None, w.See(null, 161, 30, 10));
    }

    [Fact]
    public void ChangingWayWhileCounting()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 160);
        Assert.Equal(DisturbanceChange.None, w.See(Safe, 480, 90, 10));
        Assert.Equal(DisturbancePhase.Counting, w.Phase);
        Assert.Equal(DisturbanceChange.WentOff, w.See(Safe, 550, 90, 10));
        Assert.Equal(DisturbancePhase.WentOff, w.Phase);
    }

    [Fact]
    public void ChangingWayBeforeItsStartEndsTheCount()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 160);
        Assert.Equal(DisturbanceChange.Gone, w.See(Safe, 300, 90, 10));
        Assert.Equal(DisturbancePhase.Ahead, w.Phase);
    }

    [Fact]
    public void JumpingPastIsNotGoingOff()
    {
        var w = new DisturbanceWatch();
        Assert.Equal(DisturbanceChange.None, SeeFast(w, 100));
        Assert.Equal(DisturbanceChange.None, SeeFast(w, 260));
        Assert.Equal(DisturbancePhase.Ahead, w.Phase);
        Assert.Equal(DisturbanceKind.None, w.Kind);
    }

    [Fact]
    public void JumpingPastWhileCountingIsGoingOff()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 160);
        Assert.Equal(DisturbanceChange.WentOff, SeeFast(w, 300));
    }

    [Fact]
    public void NextStepStartsFresh()
    {
        var w = new DisturbanceWatch();
        SeeFast(w, 150);
        SeeFast(w, 250);
        Assert.Equal(DisturbancePhase.WentOff, w.Phase);
        w.NextStep();
        Assert.Equal(DisturbancePhase.Ahead, w.Phase);
        Assert.Equal(DisturbanceKind.None, w.Kind);
        Assert.Equal(DisturbanceChange.Came, SeeFast(w, 150));
    }
}
