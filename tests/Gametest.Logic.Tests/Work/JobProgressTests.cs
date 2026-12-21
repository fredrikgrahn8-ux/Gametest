using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class JobProgressTests
{
    private const int Tps = 10;

    private static JobProgress Job(WorkWay way)
    {
        var job = new JobProgress(Silo.Steps);
        job.ChooseWay(way, Tps);
        return job;
    }

    private static void Work(JobProgress job, int turns)
    {
        for (var i = 0; i < turns; i++)
        {
            job.WorkOneTurn(Tps);
        }
    }

    [Fact]
    public void AJobStartsSafe()
    {
        var job = new JobProgress(Silo.Steps);
        Assert.Equal(WorkWay.Safe, job.Way);
        Assert.Same(Silo.Steps[0].Safe, job.Current);
        Assert.Equal(120, job.Current!.Seconds);
    }

    [Fact]
    public void TheCasingTakesFourHundredTurnsFast()
    {
        var job = Job(WorkWay.Fast);
        for (var i = 0; i < 399; i++)
        {
            Assert.Null(job.WorkOneTurn(Tps));
        }

        Assert.Equal(399, job.TurnsIntoStep);
        Assert.Equal(0, job.StepsDone);
        Assert.Same(Silo.Steps[0].Fast, job.Current);
        Assert.Same(Silo.Steps[0].Fast, job.WorkOneTurn(Tps));
        Assert.Equal(1, job.StepsDone);
        Assert.Equal(0, job.TurnsIntoStep);
        Assert.Same(Silo.Steps[1].Fast, job.Current);
        Assert.False(job.Done);
    }

    [Fact]
    public void TheCasingTakesTwentyTwoHundredTurnsQuiet()
    {
        var job = Job(WorkWay.Quiet);
        Work(job, 2199);
        Assert.Equal(0, job.StepsDone);
        Assert.Same(Silo.Steps[0].Quiet, job.WorkOneTurn(Tps));
        Assert.Equal(1, job.StepsDone);
    }

    [Fact]
    public void TheWayHoldsForTheNextSteps()
    {
        var job = Job(WorkWay.Fast);
        Work(job, 400);
        Assert.Same(Silo.Steps[1].Fast, job.Current);
        Assert.Equal(30, job.Current!.Seconds);
        Work(job, 299);
        Assert.Equal(1, job.StepsDone);
        Assert.Same(Silo.Steps[1].Fast, job.WorkOneTurn(Tps));
    }

    [Fact]
    public void ChangingTheWayKeepsTheShare()
    {
        var job = Job(WorkWay.Quiet);
        Work(job, 220);
        job.ChooseWay(WorkWay.Fast, Tps);
        Assert.Equal(40, job.TurnsIntoStep);
        Assert.Same(Silo.Steps[0].Fast, job.Current);
        job.ChooseWay(WorkWay.Quiet, Tps);
        Assert.Equal(220, job.TurnsIntoStep);
    }

    [Fact]
    public void FlippingTheWayNeverGains()
    {
        var job = Job(WorkWay.Quiet);
        Work(job, 1);
        job.ChooseWay(WorkWay.Fast, Tps);
        Assert.Equal(0, job.TurnsIntoStep);
        job.ChooseWay(WorkWay.Quiet, Tps);
        Assert.Equal(0, job.TurnsIntoStep);

        var safe = Job(WorkWay.Safe);
        Work(safe, 7);
        safe.ChooseWay(WorkWay.Fast, Tps);
        Assert.Equal(2, safe.TurnsIntoStep);
        safe.ChooseWay(WorkWay.Safe, Tps);
        Assert.Equal(6, safe.TurnsIntoStep);
    }

    [Fact]
    public void ChoosingTheSameWayChangesNothing()
    {
        var job = Job(WorkWay.Fast);
        Work(job, 100);
        job.ChooseWay(WorkWay.Fast, Tps);
        Assert.Equal(100, job.TurnsIntoStep);
    }

    [Fact]
    public void ADoneJobTakesAWayAndStaysDone()
    {
        var job = Job(WorkWay.Fast);
        Work(job, 1200);
        job.ChooseWay(WorkWay.Quiet, Tps);
        Assert.Equal(WorkWay.Quiet, job.Way);
        Assert.Equal(4, job.StepsDone);
        Assert.Equal(0, job.TurnsIntoStep);
        Assert.Null(job.Current);
    }

    [Fact]
    public void ANotAWayThrows()
    {
        var job = new JobProgress(Silo.Steps);
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => job.ChooseWay((WorkWay)3, Tps));
        Assert.Contains("not a way", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFourStepsTakeTwelveHundredTurns()
    {
        var job = Job(WorkWay.Fast);
        var finished = new List<WorkStep>();
        for (var i = 0; i < 1200; i++)
        {
            var step = job.WorkOneTurn(Tps);
            if (step is not null)
            {
                finished.Add(step);
            }
        }

        Assert.Equal(Silo.Steps.Select(s => s.Fast), finished);
        Assert.True(job.Done);
        Assert.Null(job.Current);
    }

    [Fact]
    public void ADoneJobChangesNothing()
    {
        var job = Job(WorkWay.Fast);
        Work(job, 1200);
        Assert.Null(job.WorkOneTurn(Tps));
        Assert.Equal(4, job.StepsDone);
        Assert.Equal(0, job.TurnsIntoStep);
    }

    [Fact]
    public void StartingOverKeepsTheStepAndTheWay()
    {
        var job = Job(WorkWay.Fast);
        Work(job, 450);
        Assert.Equal(50, job.TurnsIntoStep);

        job.StartStepOver();

        Assert.Equal(0, job.TurnsIntoStep);
        Assert.Equal(1, job.StepsDone);
        Assert.Equal(WorkWay.Fast, job.Way);
        Assert.False(job.Done);
        Assert.Same(Silo.Steps[1].Fast, job.Current);
        Work(job, 299);
        Assert.Equal(1, job.StepsDone);
        Assert.Same(Silo.Steps[1].Fast, job.WorkOneTurn(Tps));

        Work(job, 1000);
        job.StartStepOver();
        Assert.True(job.Done);
        Assert.Equal(4, job.StepsDone);
        Assert.Equal(0, job.TurnsIntoStep);
    }

    [Fact]
    public void AnEmptyJobThrows() =>
        Assert.Throws<ArgumentException>(() => new JobProgress([]));

    [Fact]
    public void ANullJobThrows() =>
        Assert.ThrowsAny<ArgumentException>(() => new JobProgress(null!));

    [Fact]
    public void CompleteMarksEveryStepDone()
    {
        var job = new JobProgress([Silo.Steps[0]]);
        Work(job, 5);
        Assert.Equal(5, job.TurnsIntoStep);
        job.ChooseWay(WorkWay.Fast, Tps);
        job.Complete();
        Assert.True(job.Done);
        Assert.Equal(1, job.StepsDone);
        Assert.Equal(0, job.TurnsIntoStep);
        Assert.Null(job.Current);
        Assert.Null(job.WorkOneTurn(Tps));
        Assert.Equal(WorkWay.Fast, job.Way);
    }

    [Fact]
    public void CompleteMarksAllOfSeveralStepsDone()
    {
        var job = new JobProgress(Silo.Steps);
        job.Complete();
        Assert.Equal(Silo.Steps.Count, job.StepsDone);
        Assert.True(job.Done);
    }
}
