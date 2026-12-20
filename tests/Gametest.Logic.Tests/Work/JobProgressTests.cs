using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class JobProgressTests
{
    private const int Tps = 10;

    [Fact]
    public void TheCasingTakesFourHundredTurns()
    {
        var job = new JobProgress(Silo.Steps);
        for (var i = 0; i < 399; i++)
        {
            Assert.Null(job.WorkOneTurn(Tps));
        }

        Assert.Equal(399, job.TurnsIntoStep);
        Assert.Equal(0, job.StepsDone);
        Assert.Same(Silo.Steps[0], job.Current);
        Assert.Same(Silo.Steps[0], job.WorkOneTurn(Tps));
        Assert.Equal(1, job.StepsDone);
        Assert.Equal(0, job.TurnsIntoStep);
        Assert.Same(Silo.Steps[1], job.Current);
        Assert.False(job.Done);
    }

    [Fact]
    public void TheFourStepsTakeTwelveHundredTurns()
    {
        var job = new JobProgress(Silo.Steps);
        var finished = new List<WorkStep>();
        for (var i = 0; i < 1200; i++)
        {
            var step = job.WorkOneTurn(Tps);
            if (step is not null)
            {
                finished.Add(step);
            }
        }

        Assert.Equal(Silo.Steps, finished);
        Assert.True(job.Done);
        Assert.Null(job.Current);
    }

    [Fact]
    public void ADoneJobChangesNothing()
    {
        var job = new JobProgress(Silo.Steps);
        for (var i = 0; i < 1200; i++)
        {
            job.WorkOneTurn(Tps);
        }

        Assert.Null(job.WorkOneTurn(Tps));
        Assert.Equal(4, job.StepsDone);
        Assert.Equal(0, job.TurnsIntoStep);
    }

    [Fact]
    public void AnEmptyJobThrows() =>
        Assert.Throws<ArgumentException>(() => new JobProgress([]));

    [Fact]
    public void ANullJobThrows() =>
        Assert.ThrowsAny<ArgumentException>(() => new JobProgress(null!));
}
