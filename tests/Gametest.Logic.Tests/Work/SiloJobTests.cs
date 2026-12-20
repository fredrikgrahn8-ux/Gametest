using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class SiloJobTests
{
    private const int Tps = 10;

    private static readonly Disturbance Casing = Disturbances.ForSilo(0, WorkWay.Fast)!;

    private static SiloJob Fast()
    {
        var job = new SiloJob(Silo.Steps);
        job.Progress.ChooseWay(WorkWay.Fast, Tps);
        return job;
    }

    private static void Work(SiloJob job, int turns)
    {
        for (var i = 0; i < turns; i++)
        {
            job.Progress.WorkOneTurn(Tps);
        }
    }

    [Fact]
    public void ANewSiloHasNoHand()
    {
        var job = new SiloJob(Silo.Steps);
        Assert.Equal(0, job.Hand);
        Assert.Equal(0, job.Progress.StepsDone);
        Assert.False(job.InOtherHands(1));
    }

    [Fact]
    public void TheFirstHandLosesNothing()
    {
        var job = new SiloJob(Silo.Steps);
        Assert.Equal(new HandChange(0, 1, 1, 0), job.TakeHand(1));
        Assert.Equal(1, job.Hand);
    }

    [Fact]
    public void TheSameHandIsNoChange()
    {
        var job = new SiloJob(Silo.Steps);
        job.TakeHand(1);
        Work(job, 50);
        Assert.Null(job.TakeHand(1));
        Assert.Equal(50, job.Progress.TurnsIntoStep);
        Assert.Equal(1, job.Hand);
    }

    [Fact]
    public void AnotherHandMidStepDoesItOver()
    {
        var job = Fast();
        job.TakeHand(1);
        Work(job, 120);
        job.Watch.See(Casing, 120, 40, Tps);
        Assert.Equal(DisturbancePhase.Counting, job.Watch.Phase);

        Assert.Equal(new HandChange(1, 2, 1, 120), job.TakeHand(2));
        Assert.Equal(0, job.Progress.TurnsIntoStep);
        Assert.Equal(0, job.Progress.StepsDone);
        Assert.Equal(DisturbancePhase.Ahead, job.Watch.Phase);
        Assert.Equal(DisturbanceKind.None, job.Watch.Kind);
        Assert.Equal(2, job.Hand);
    }

    [Fact]
    public void AnotherHandAtACheckpointLosesNothing()
    {
        var job = Fast();
        job.TakeHand(1);
        Work(job, 400);
        Assert.Equal(1, job.Progress.StepsDone);

        Assert.Equal(new HandChange(1, 2, 2, 0), job.TakeHand(2));
        Assert.Equal(1, job.Progress.StepsDone);
        Assert.Equal(0, job.Progress.TurnsIntoStep);
        Assert.Equal(2, job.Hand);
    }

    [Fact]
    public void ACheckpointKeepsASettledWatch()
    {
        var job = Fast();
        job.TakeHand(1);
        Work(job, 200);
        job.Watch.See(Casing, 120, 40, Tps);
        Assert.Equal(DisturbanceChange.WentOff, job.Watch.See(Casing, 200, 40, Tps));
        job.Progress.StartStepOver();

        Assert.Equal(new HandChange(1, 2, 1, 0), job.TakeHand(2));
        Assert.Equal(DisturbancePhase.WentOff, job.Watch.Phase);
        Assert.Equal(DisturbanceKind.CasingBinds, job.Watch.Kind);
    }

    [Fact]
    public void InOtherHandsIsAboutTheTurns()
    {
        var job = Fast();
        job.TakeHand(1);
        Assert.False(job.InOtherHands(2));
        Work(job, 1);
        Assert.True(job.InOtherHands(2));
        Assert.False(job.InOtherHands(1));
        Work(job, (Silo.TotalSeconds(WorkWay.Fast) * Tps) - 1);
        Assert.True(job.Progress.Done);
        Assert.False(job.InOtherHands(1));
        Assert.False(job.InOtherHands(2));
    }

    [Fact]
    public void ADoneSiloChangesNoHand()
    {
        var job = Fast();
        job.TakeHand(1);
        Work(job, Silo.TotalSeconds(WorkWay.Fast) * Tps);
        Assert.Equal(4, job.Progress.StepsDone);
        Assert.True(job.Progress.Done);
        Assert.Null(job.TakeHand(2));
        Assert.Equal(1, job.Hand);
    }

    [Fact]
    public void NoPlayerThrows()
    {
        var job = new SiloJob(Silo.Steps);
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHand(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHand(-1));
        Assert.Equal(0, job.Hand);
        Assert.Throws<ArgumentException>(() => new SiloJob([]));
    }
}
