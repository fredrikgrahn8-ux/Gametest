using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The words for the silo's steps, their times and hearing, and the work under way.
public class JobTextTests
{
    [Fact]
    public void TheStepsAreShownWithTheirTimesAndHearing() =>
        Assert.Equal(
            [
                "silo: 4 steps, 120 s in all",
                "1. break the casing · 40 s · heard to 150 m, felt to 40 m · next",
                "2. bypass the lock · 30 s · heard to 20 m, felt to 5 m",
                "3. release the vessel · 30 s · heard to 120 m, felt to 100 m",
                "4. lift aboard · 20 s · heard to 60 m, felt to 120 m",
            ],
            JobText.Steps(0));

    [Fact]
    public void DoneStepsAreMarked()
    {
        var two = JobText.Steps(2);
        Assert.EndsWith(" · done", two[1]);
        Assert.EndsWith(" · done", two[2]);
        Assert.EndsWith(" · next", two[3]);
        Assert.DoesNotContain(" · next", two[4]);
        Assert.DoesNotContain(" · done", two[4]);

        var all = JobText.Steps(4);
        Assert.All(all.Skip(1), l => Assert.EndsWith(" · done", l));
        Assert.DoesNotContain(all, l => l.EndsWith(" · next", StringComparison.Ordinal));

        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.Steps(5));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.Steps(-1));
    }

    [Fact]
    public void SecondsDoneCountTurnsAndTheTimeSince()
    {
        Assert.Equal(10, JobText.SecondsDone(100, true, 0, 40));
        Assert.Equal(10, JobText.SecondsDone(100, true, 999, 40));
        Assert.Equal(11, JobText.SecondsDone(100, true, 1000, 40));
        Assert.Equal(0, JobText.SecondsDone(0, true, 0, 40));
    }

    [Fact]
    public void SecondsDoNotRunWhileNotWorking() =>
        Assert.Equal(10, JobText.SecondsDone(100, false, 5000, 40));

    [Fact]
    public void SecondsDoneNeverPassTheStep() =>
        Assert.Equal(40, JobText.SecondsDone(395, true, 9000, 40));

    [Fact]
    public void TheWorkLineSaysWhatHappens()
    {
        Assert.Equal("working: break the casing, 12 of 40 s", JobText.Work(0, 12, true, JobPause.None, true));
        Assert.Equal("let go: break the casing stays at 12 of 40 s", JobText.Work(0, 12, false, JobPause.None, false));
        Assert.Equal("hold F to bypass the lock", JobText.Work(1, 0, false, JobPause.None, false));
        Assert.Equal("too far from the silo to work", JobText.Work(0, 0, false, JobPause.OutOfReach, true));
        Assert.Equal("stand still to work", JobText.Work(0, 3, false, JobPause.NotStill, true));
        Assert.Equal("the silo is open: all 4 steps done", JobText.Work(4, 0, false, JobPause.None, true));
    }

    [Fact]
    public void ShowsWithinTenMetresOfTheSilo()
    {
        Assert.True(JobText.Shows(true, -110000, 0));
        Assert.True(JobText.Shows(true, -110000, 700));
        Assert.False(JobText.Shows(true, -110000, 701));
        Assert.False(JobText.Shows(false, -110000, 0));
    }
}
