using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The words for the silo's steps, their times and hearing, and the work under way.
public class JobTextTests
{
    [Fact]
    public void TheStepsAreShownInTheChosenWay() =>
        Assert.Equal(
            [
                "silo: 4 steps, safe, 360 s in all",
                "1. break the casing · 120 s · heard to 60 m, felt to 20 m · next",
                "2. bypass the lock · 90 s · heard to 10 m, felt to 3 m",
                "3. release the vessel · 90 s · heard to 50 m, felt to 40 m",
                "4. lift aboard · 60 s · heard to 30 m, felt to 50 m",
                "ways of step 1 (Q changes):",
                "fast · 40 s · heard to 150 m, felt to 40 m",
                "quiet · 220 s · heard to 20 m, felt to 5 m",
                "safe · 120 s · heard to 60 m, felt to 20 m · chosen",
            ],
            JobText.Steps(0, WorkWay.Safe));

    [Fact]
    public void FastAndQuietHeadTheirTimes()
    {
        var fast = JobText.Steps(0, WorkWay.Fast);
        Assert.Equal("silo: 4 steps, fast, 120 s in all", fast[0]);
        Assert.Equal("1. break the casing · 40 s · heard to 150 m, felt to 40 m · next", fast[1]);
        Assert.Equal("fast · 40 s · heard to 150 m, felt to 40 m · chosen", fast[6]);
        Assert.Equal("silo: 4 steps, quiet, 660 s in all", JobText.Steps(0, WorkWay.Quiet)[0]);
    }

    [Fact]
    public void TheWaysAreOfTheNextStep()
    {
        var lines = JobText.Steps(2, WorkWay.Quiet);
        Assert.Equal("ways of step 3 (Q changes):", lines[5]);
        Assert.Equal("quiet · 165 s · heard to 15 m, felt to 10 m · chosen", lines[7]);
    }

    [Fact]
    public void DoneStepsAreMarked()
    {
        var two = JobText.Steps(2, WorkWay.Safe);
        Assert.EndsWith(" · done", two[1]);
        Assert.EndsWith(" · done", two[2]);
        Assert.EndsWith(" · next", two[3]);
        Assert.DoesNotContain(" · next", two[4]);
        Assert.DoesNotContain(" · done", two[4]);

        var all = JobText.Steps(4, WorkWay.Fast);
        Assert.Equal(5, all.Count);
        Assert.All(all.Skip(1), l => Assert.EndsWith(" · done", l));
        Assert.DoesNotContain(all, l => l.StartsWith("ways of", StringComparison.Ordinal));

        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.Steps(5, WorkWay.Safe));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.Steps(-1, WorkWay.Safe));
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
    public void SecondsDoneNeverPassTheStep()
    {
        Assert.Equal(40, JobText.SecondsDone(395, true, 9000, 40));
        Assert.Equal(220, JobText.SecondsDone(2195, true, 9000, 220));
    }

    [Fact]
    public void TheWorkLineNamesTheWay()
    {
        Assert.Equal("working: break the casing, fast, 12 of 40 s", JobText.Work(0, 12, true, JobPause.None, true, WorkWay.Fast));
        Assert.Equal("let go: break the casing, quiet, stays at 12 of 220 s", JobText.Work(0, 12, false, JobPause.None, false, WorkWay.Quiet));
        Assert.Equal("hold F to bypass the lock, safe", JobText.Work(1, 0, false, JobPause.None, false, WorkWay.Safe));
        Assert.Equal("too far from the silo to work", JobText.Work(0, 0, false, JobPause.OutOfReach, true, WorkWay.Safe));
        Assert.Equal("stand still to work", JobText.Work(0, 3, false, JobPause.NotStill, true, WorkWay.Safe));
        Assert.Equal("the silo is open: all 4 steps done", JobText.Work(4, 0, false, JobPause.None, true, WorkWay.Safe));
    }

    [Fact]
    public void TheWayChangesOnQOrTheStickWhileWorking()
    {
        Assert.True(JobText.ChangesWay(true, false, false));
        Assert.True(JobText.ChangesWay(false, true, true));
        Assert.False(JobText.ChangesWay(false, false, true));
        Assert.False(JobText.ChangesWay(false, true, false));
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
