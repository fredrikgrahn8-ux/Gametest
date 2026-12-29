using Gametest.Logic.Things;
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
                "silo: 4 steps, safe, 360 s in all, loses no ore",
                "1. break the casing · 120 s · heard to 60 m, felt to 20 m · next",
                "2. bypass the lock · 90 s · heard to 10 m, felt to 3 m",
                "3. free the ore tank · 90 s · heard to 50 m, felt to 40 m",
                "4. lift aboard · 60 s · heard to 30 m, felt to 50 m",
                "ways of step 1 (Q changes):",
                "fast · 40 s · heard to 150 m, felt to 40 m · loses no ore",
                "quiet · 220 s · heard to 20 m, felt to 5 m · loses no ore",
                "safe · 120 s · heard to 60 m, felt to 20 m · loses no ore · chosen",
                "ore in the silo: 1000 of 1000",
            ],
            JobText.Steps(0, WorkWay.Safe, 1000));

    [Theory]
    [InlineData(2, 1, 2)]
    [InlineData(-1, 3, 3)]
    [InlineData(9, 0, 4)]
    public void StepOfIsTheStepElseTheStepsDone(int step, int stepsDone, int expected) =>
        Assert.Equal(expected, JobText.StepOf(new JobNow((byte)stepsDone, 0, false, 0, Step: step < 0 ? null : (byte)step)));

    [Theory]
    [InlineData(0b0101, 0, 0b0101)]
    [InlineData(-1, 2, 0b0011)]
    [InlineData(-1, 4, 0b1111)]
    public void DoneOfIsTheMaskElseThePrefix(int mask, int stepsDone, int expected) =>
        Assert.Equal(expected, JobText.DoneOf(new JobNow((byte)stepsDone, 0, false, 0, DoneSteps: mask < 0 ? null : (byte)mask)));

    [Fact]
    public void ThePanelMarksEachStepSideBySide()
    {
        var working = JobText.Steps(1, 0b0001, 0b0100, true, WorkWay.Safe, 1000);
        Assert.EndsWith(" · done", working[1], StringComparison.Ordinal);
        Assert.EndsWith(" · working", working[2], StringComparison.Ordinal);
        Assert.EndsWith(" · another hand", working[3], StringComparison.Ordinal);
        Assert.EndsWith("felt to 50 m", working[4], StringComparison.Ordinal);
        Assert.Equal("ways of step 2 (Q changes):", working[5]);

        var idle = JobText.Steps(1, 0b0001, 0b0100, false, WorkWay.Safe, 1000);
        Assert.EndsWith(" · next", idle[2], StringComparison.Ordinal);

        var free = JobText.Steps(1, 0b0001, 0, true, WorkWay.Safe, 1000);
        Assert.EndsWith(" · open", free[3], StringComparison.Ordinal);
    }

    [Fact]
    public void AWaitingPlayersStepKeptByAnotherIsAnotherHands()
    {
        var kept = JobText.Steps(0, 0, 0b0001, false, WorkWay.Fast, 1000);
        Assert.EndsWith(" · another hand", kept[1], StringComparison.Ordinal);

        var free = JobText.Steps(0, 0, 0, false, WorkWay.Fast, 1000);
        Assert.EndsWith(" · next", free[1], StringComparison.Ordinal);
    }

    [Fact]
    public void ThePanelOfTheOlderCallIsUnchanged()
    {
        Assert.Equal([
            "silo: 4 steps, quiet, 660 s in all, loses no ore",
            "1. break the casing · 220 s · heard to 20 m, felt to 5 m · done",
            "2. bypass the lock · 165 s · heard to 5 m, felt to 1 m · next",
            "3. free the ore tank · 165 s · heard to 15 m, felt to 10 m",
            "4. lift aboard · 110 s · heard to 10 m, felt to 15 m",
            "ways of step 2 (Q changes):",
            "fast · 30 s · heard to 20 m, felt to 5 m · loses no ore",
            "quiet · 165 s · heard to 5 m, felt to 1 m · loses no ore · chosen",
            "safe · 90 s · heard to 10 m, felt to 3 m · loses no ore",
            "ore in the silo: 1000 of 1000",
        ], JobText.Steps(1, WorkWay.Quiet, 1000));
        Assert.Equal([
            "silo: 4 steps, fast, 120 s in all, loses 100 ore, a tenth",
            "1. break the casing · 40 s · heard to 150 m, felt to 40 m · done",
            "2. bypass the lock · 30 s · heard to 20 m, felt to 5 m · done",
            "3. free the ore tank · 30 s · heard to 120 m, felt to 100 m · loses 100 ore, a tenth · done",
            "4. lift aboard · 20 s · heard to 60 m, felt to 120 m · one anchor point · next",
            "ways of step 4 (Q changes):",
            "fast · 20 s · heard to 60 m, felt to 120 m · loses no ore, one anchor point · chosen",
            "quiet · 110 s · heard to 10 m, felt to 15 m · loses no ore",
            "safe · 60 s · heard to 30 m, felt to 50 m · loses no ore",
            "ore in the silo: 900 of 1000",
        ], JobText.Steps(3, WorkWay.Fast, 900));
    }

    // The limit, 100 characters, is the width of the client panel: it draws a line of that length whole.
    [Fact]
    public void EveryPanelLineFits()
    {
        const int Limit = 100;
        var longest = string.Empty;
        foreach (var way in new[] { WorkWay.Safe, WorkWay.Quiet, WorkWay.Fast })
        {
            for (var step = 0; step <= 4; step++)
            {
                for (var mask = 0; mask < 16; mask++)
                {
                    foreach (var line in JobText.Steps(step, mask, 0b1111 & ~mask, true, way, 1000)
                        .Concat(JobText.Steps(step, mask, 0, false, way, 1000))
                        .Concat(JobText.Steps(step, mask, 0b1111 & ~mask, false, way, 1000))
                        .Concat(JobText.Steps(step, mask, 0, true, way, 1000)))
                    {
                        if (line.Length > longest.Length)
                        {
                            longest = line;
                        }
                    }
                }
            }
        }

        Assert.True(longest.Length <= Limit, $"{longest.Length}: {longest}");
        Assert.Equal("3. free the ore tank · 30 s · heard to 120 m, felt to 100 m · loses 100 ore, a tenth · another hand", longest);
    }

    [Fact]
    public void FastAndQuietHeadTheirTimes()
    {
        var fast = JobText.Steps(0, WorkWay.Fast, 1000);
        Assert.Equal("silo: 4 steps, fast, 120 s in all, loses 100 ore, a tenth", fast[0]);
        Assert.Equal("1. break the casing · 40 s · heard to 150 m, felt to 40 m · next", fast[1]);
        Assert.Equal("fast · 40 s · heard to 150 m, felt to 40 m · loses no ore · chosen", fast[6]);
        Assert.Equal("silo: 4 steps, quiet, 660 s in all, loses no ore", JobText.Steps(0, WorkWay.Quiet, 1000)[0]);
    }

    [Fact]
    public void TheWaysAreOfTheNextStep()
    {
        var lines = JobText.Steps(2, WorkWay.Quiet, 1000);
        Assert.Equal("ways of step 3 (Q changes):", lines[5]);
        Assert.Equal("quiet · 165 s · heard to 15 m, felt to 10 m · loses no ore · chosen", lines[7]);
    }

    [Fact]
    public void DoneStepsAreMarked()
    {
        var two = JobText.Steps(2, WorkWay.Safe, 1000);
        Assert.EndsWith(" · done", two[1]);
        Assert.EndsWith(" · done", two[2]);
        Assert.EndsWith(" · next", two[3]);
        Assert.DoesNotContain(" · next", two[4]);
        Assert.DoesNotContain(" · done", two[4]);

        var all = JobText.Steps(4, WorkWay.Fast, 1000);
        Assert.Equal(6, all.Count);
        Assert.All(all.Skip(1).Take(4), l => Assert.EndsWith(" · done", l));
        Assert.DoesNotContain(all, l => l.StartsWith("ways of", StringComparison.Ordinal));

        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.Steps(5, WorkWay.Safe, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.Steps(-1, WorkWay.Safe, 1000));
    }

    [Fact]
    public void FastNamesItsPriceBeforeTheChoice()
    {
        var fast = JobText.Steps(0, WorkWay.Fast, 1000);
        Assert.Equal("silo: 4 steps, fast, 120 s in all, loses 100 ore, a tenth", fast[0]);
        Assert.Equal("3. free the ore tank · 30 s · heard to 120 m, felt to 100 m · loses 100 ore, a tenth", fast[3]);
    }

    [Fact]
    public void TheVesselsWaysNameTheirPrices()
    {
        var lines = JobText.Steps(2, WorkWay.Safe, 1000);
        Assert.Equal("fast · 30 s · heard to 120 m, felt to 100 m · loses 100 ore, a tenth", lines[6]);
        Assert.Equal("quiet · 165 s · heard to 15 m, felt to 10 m · loses no ore", lines[7]);
        Assert.Equal("safe · 90 s · heard to 50 m, felt to 40 m · loses no ore · chosen", lines[8]);
    }

    [Fact]
    public void TheOreLineFollowsTheSilo()
    {
        Assert.Equal("ore in the silo: 900 of 1000", JobText.Steps(3, WorkWay.Fast, 900)[^1]);
        Assert.Equal(6, JobText.Steps(4, WorkWay.Fast, 900).Count);
        Assert.Equal("ore in the silo: 0 of 1000", JobText.Steps(0, WorkWay.Safe, -1)[^1]);
        Assert.Equal("ore in the silo: 1000 of 1000", JobText.Steps(0, WorkWay.Safe, 1200)[^1]);
    }

    [Fact]
    public void PriceWords()
    {
        Assert.Equal("loses no ore", JobText.Price(0));
        Assert.Equal("loses 100 ore, a tenth", JobText.Price(100));
        Assert.Equal("loses 50 ore", JobText.Price(50));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.Price(-1));
    }

    [Fact]
    public void TheOpenSiloSaysWhatIsInside() =>
        Assert.Equal(
            "the silo is open: all 4 steps done, 900 ore inside",
            JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 900));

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
        Assert.Equal("working: break the casing, fast, 12 of 40 s", JobText.Work(0, 12, true, JobPause.None, true, WorkWay.Fast, 1000));
        Assert.Equal("let go: break the casing, quiet, stays at 12 of 220 s", JobText.Work(0, 12, false, JobPause.None, false, WorkWay.Quiet, 1000));
        Assert.Equal("hold F to bypass the lock, safe", JobText.Work(1, 0, false, JobPause.None, false, WorkWay.Safe, 1000));
        Assert.Equal("too far from the silo to work", JobText.Work(0, 0, false, JobPause.OutOfReach, true, WorkWay.Safe, 1000));
        Assert.Equal("stand still to work", JobText.Work(0, 3, false, JobPause.NotStill, true, WorkWay.Safe, 1000));
        Assert.Equal("the silo is open: all 4 steps done, 1000 ore inside", JobText.Work(4, 0, false, JobPause.None, true, WorkWay.Safe, 1000));
    }

    [Fact]
    public void ASwapMakesTheWorkWait()
    {
        Assert.Equal("swapping tools: the work waits", JobText.Work(0, 3, false, JobPause.HandsBusy, true, WorkWay.Safe, 1000));
        Assert.Equal("let go: break the casing, quiet, stays at 12 of 220 s", JobText.Work(0, 12, false, JobPause.HandsBusy, false, WorkWay.Quiet, 1000));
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

    [Fact]
    public void AnotherHandMakesTheWorkWait()
    {
        Assert.Equal("another hand is on the silo: the work waits", JobText.Work(1, 0, false, JobPause.OtherHand, true, WorkWay.Fast, 1000));
        Assert.NotEqual("another hand is on the silo: the work waits", JobText.Work(1, 0, false, JobPause.OtherHand, false, WorkWay.Fast, 1000));
    }

    [Fact]
    public void AStepBegunByAnotherSaysItStartsOver()
    {
        Assert.Equal("hold F to bypass the lock, fast: begun by another hand, it starts over", JobText.Work(1, 0, false, JobPause.None, false, WorkWay.Fast, 1000, true));
        Assert.Equal("hold F to bypass the lock, fast: begun by another hand, it starts over", JobText.Work(1, 12, false, JobPause.None, false, WorkWay.Fast, 1000, true));
        Assert.Equal("working: bypass the lock, fast, 12 of 30 s", JobText.Work(1, 12, true, JobPause.None, true, WorkWay.Fast, 1000, true));
    }

    [Fact]
    public void ADoneSiloIgnoresAnotherHand() =>
        Assert.Equal(JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 900), JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 900, true));

    [Fact]
    public void EveryNewWorkLineFits()
    {
        for (var done = 0; done < Silo.Steps.Count; done++)
        {
            foreach (var way in WorkWays.Shown)
            {
                Assert.True(JobText.Work(done, 0, false, JobPause.None, false, way, 1000, true).Length <= 74);
                Assert.True(JobText.Work(done, 0, false, JobPause.OtherHand, true, way, 1000).Length <= 74);
            }
        }

        Assert.Equal(
            "hold F to free the ore tank, quiet: begun by another hand, it starts over",
            JobText.Work(2, 0, false, JobPause.None, false, WorkWay.Quiet, 1000, true));
    }

    [Fact]
    public void HandLineSaysWhatWasDoneOver()
    {
        Assert.Equal("work: player 2 takes over step 2 of the silo from player 1: 10 s done over", JobText.HandLine(new HandChange(1, 2, 2, 105), 10));
        Assert.Equal("work: player 2 goes on with step 2 of the silo after player 1", JobText.HandLine(new HandChange(1, 2, 2, 0), 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.HandLine(new HandChange(0, 2, 1, 0), 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.HandLine(new HandChange(1, 2, 1, 0), 0));
    }

    [Fact]
    public void ARunSaysSoWithItsSeconds() =>
        Assert.Equal(
            "doing it all safely, K stops: break the casing, 12 of 120 s",
            JobText.Work(0, 12, true, JobPause.None, false, WorkWay.Safe, 1000, false, true));

    [Fact]
    public void AStopOrRefusalSaysWhy()
    {
        Assert.Equal(
            "not doing it all safely: someone within 180 m can hear",
            JobText.Work(0, 0, false, JobPause.None, false, WorkWay.Fast, 1000, false, false, SafelyReason.Heard));
        Assert.Equal(
            "not doing it all safely: a disturbance counts",
            JobText.Work(0, 0, false, JobPause.None, false, WorkWay.Fast, 1000, false, false, SafelyReason.Disturbance));
        Assert.Equal(
            "working: break the casing, fast, 12 of 40 s",
            JobText.Work(0, 12, true, JobPause.None, true, WorkWay.Fast, 1000, false, false, SafelyReason.Heard));
        Assert.Equal(
            "too far from the silo to work",
            JobText.Work(0, 0, false, JobPause.OutOfReach, true, WorkWay.Fast, 1000, false, false, SafelyReason.Heard));
    }

    [Fact]
    public void SafelyWhyNamesEachReason()
    {
        Assert.Equal("not at the silo", JobText.SafelyWhy(SafelyReason.NotAtSilo, 0));
        Assert.Equal("another hand is on the silo", JobText.SafelyWhy(SafelyReason.OtherHand, 0));
        Assert.Equal("a clock is running", JobText.SafelyWhy(SafelyReason.Clock, 0));
        Assert.Equal("someone within 180 m can hear", JobText.SafelyWhy(SafelyReason.Heard, 0));
        Assert.Equal("someone within 30 m can hear", JobText.SafelyWhy(SafelyReason.Heard, 1));
        Assert.Equal("someone within 150 m can hear", JobText.SafelyWhy(SafelyReason.Heard, 2));
        Assert.Equal("someone within 90 m can hear", JobText.SafelyWhy(SafelyReason.Heard, 3));
        Assert.Equal("a disturbance counts", JobText.SafelyWhy(SafelyReason.Disturbance, 0));
        Assert.Equal("K pressed", JobText.SafelyWhy(SafelyReason.Pressed, 0));
        Assert.Equal("worked by hand", JobText.SafelyWhy(SafelyReason.ByHand, 0));
        Assert.Equal("the job is done", JobText.SafelyWhy(SafelyReason.Done, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SafelyWhy(SafelyReason.None, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SafelyWhy((SafelyReason)11, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SafelyWhy(SafelyReason.Heard, 4));
    }

    [Fact]
    public void SafelyLineSaysEachChange()
    {
        Assert.Equal("work: player 1 does it all safely from step 1", JobText.SafelyLine(new SafelyChange(1, SafelyChangeKind.Started, 1, SafelyReason.None)));
        Assert.Equal(
            "work: player 1 stopped doing it all safely: someone within 30 m can hear",
            JobText.SafelyLine(new SafelyChange(1, SafelyChangeKind.Stopped, 2, SafelyReason.Heard)));
        Assert.Equal(
            "work: player 2 may not do it all safely: a clock is running",
            JobText.SafelyLine(new SafelyChange(2, SafelyChangeKind.Refused, 1, SafelyReason.Clock)));
        Assert.Equal(
            "work: player 1 stopped doing it all safely: the job is done",
            JobText.SafelyLine(new SafelyChange(1, SafelyChangeKind.Stopped, 5, SafelyReason.Done)));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SafelyLine(new SafelyChange(0, SafelyChangeKind.Started, 1, SafelyReason.None)));
    }

    [Fact]
    public void EveryNewSafelyLineFits()
    {
        for (var done = 0; done < Silo.Steps.Count; done++)
        {
            var seconds = Silo.Steps[done].Safe.Seconds;
            Assert.True(JobText.Work(done, seconds, true, JobPause.None, false, WorkWay.Safe, 1000, false, true).Length <= 72);
            foreach (var why in new[] { SafelyReason.NotAtSilo, SafelyReason.OtherHand, SafelyReason.Clock, SafelyReason.Heard, SafelyReason.Disturbance, SafelyReason.Pressed, SafelyReason.ByHand, SafelyReason.Done })
            {
                Assert.True(JobText.Work(done, 0, false, JobPause.None, false, WorkWay.Safe, 1000, false, false, why).Length <= 72);
            }
        }

        Assert.Equal(
            "doing it all safely, K stops: break the casing, 120 of 120 s",
            JobText.Work(0, 120, true, JobPause.None, false, WorkWay.Safe, 1000, false, true));
        Assert.Equal(
            "doing it all safely, K stops: free the ore tank, 90 of 90 s",
            JobText.Work(2, 90, true, JobPause.None, false, WorkWay.Safe, 1000, false, true));
    }

    [Fact]
    public void ADoneSiloIgnoresARun() =>
        Assert.Equal(
            JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 900),
            JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 900, false, true, SafelyReason.Done));

    [Fact]
    public void TheSecondHandWords()
    {
        var waits = JobText.Work(3, 0, false, JobPause.SecondHand, true, WorkWay.Fast, 900);
        Assert.Equal("a second hand is needed to lift aboard: the work waits", waits);
        Assert.NotEqual(waits, JobText.Work(3, 0, false, JobPause.SecondHand, false, WorkWay.Fast, 900));
        Assert.Equal("too far from the silo to work", JobText.Work(3, 0, false, JobPause.OutOfReach, true, WorkWay.Fast, 900));

        var joins = JobText.HandLine(new HandChange(1, 2, 4, 0, Beside: true), 10);
        Assert.Equal("work: player 2 joins player 1 at step 4 of the silo", joins);

        var why = JobText.Work(3, 0, false, JobPause.None, false, WorkWay.Safe, 900, false, false, SafelyReason.NeedsTwo);
        Assert.Equal("not doing it all safely: a second hand is needed to lift aboard", why);
        Assert.Equal("a second hand is needed to break the casing", JobText.SafelyWhy(SafelyReason.NeedsTwo, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SafelyWhy(SafelyReason.NeedsTwo, 4));

        const string Two = " · working, two hands";
        const string Needs = " · another hand, needs two";
        var both = JobText.Steps(3, 0b0111, 0b1000, true, WorkWay.Safe, 900);
        Assert.Equal("4. lift aboard · 60 s · heard to 30 m, felt to 50 m" + Two, both[4]);
        Assert.EndsWith(" · working", JobText.Steps(3, 0b0111, 0, true, WorkWay.Safe, 900)[4], StringComparison.Ordinal);
        Assert.EndsWith(" · working", JobText.Steps(2, 0b0001, 0b0100, true, WorkWay.Safe, 900)[3], StringComparison.Ordinal);
        var waiting = JobText.Steps(1, 0b0001, 0b1000, true, WorkWay.Safe, 900);
        Assert.Equal("4. lift aboard · 60 s · heard to 30 m, felt to 50 m" + Needs, waiting[4]);
        Assert.EndsWith(" · another hand", JobText.Steps(1, 0b0001, 0b0100, true, WorkWay.Safe, 900)[3], StringComparison.Ordinal);

        foreach (var line in new[] { waits, joins, why, Two, Needs })
        {
            Assert.True(line.Length <= 72, $"{line.Length}: {line}");
        }
    }

    [Fact]
    public void TheFastLiftNamesItsAnchorBeforeTheChoice()
    {
        var fast = JobText.Steps(3, WorkWay.Fast, 900);
        Assert.Equal("4. lift aboard · 20 s · heard to 60 m, felt to 120 m · one anchor point · next", fast[4]);
        Assert.Equal("fast · 20 s · heard to 60 m, felt to 120 m · loses no ore, one anchor point · chosen", fast[6]);

        var safe = JobText.Steps(3, WorkWay.Safe, 900);
        Assert.DoesNotContain("anchor", safe[4], StringComparison.Ordinal);
        Assert.Equal("fast · 20 s · heard to 60 m, felt to 120 m · loses no ore, one anchor point", safe[6]);
    }

    [Fact]
    public void TheQuietLiftsPanelLinesCarryNoAnchorWords()
    {
        // The lift's own line and the quiet way's line, with the quiet way chosen or not.
        var quiet = JobText.Steps(3, WorkWay.Quiet, 900);
        var fast = JobText.Steps(3, WorkWay.Fast, 900);
        Assert.DoesNotContain("anchor", quiet[4], StringComparison.Ordinal);
        Assert.DoesNotContain("anchor", quiet[7], StringComparison.Ordinal);
        Assert.StartsWith("quiet", quiet[7], StringComparison.Ordinal);
        Assert.DoesNotContain("anchor", fast[7], StringComparison.Ordinal);
    }

    [Fact]
    public void TheTakeIsLoggedWithItsAnchor()
    {
        Assert.Equal("ore: player 1 takes 450 ore from the silo, on one anchor point", JobText.TakeLine(1, 450, true));
        Assert.Equal("ore: player 2 takes 500 ore from the silo, on two anchor points", JobText.TakeLine(2, 500, false));
        Assert.Equal("ore: 450 ore taken from the silo booked", JobText.TakeBookedLine(450));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.TakeLine(0, 450, true));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.TakeLine(1, 0, true));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.TakeBookedLine(0));

        // The widest: a nine-digit player id and the silo's whole ore, on two anchor points.
        string[] widest = [JobText.TakeLine(999_999_999, Silo.Ore, false), JobText.TakeLine(999_999_999, Silo.Ore, true), JobText.TakeBookedLine(Silo.Ore)];
        foreach (var line in widest)
        {
            Assert.True(line.Length <= 72, $"{line.Length}: {line}");
        }
    }

    [Fact]
    public void TheVesselAboardSaysWhatYouHold()
    {
        var one = JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 0, carried: 450, oneAnchor: true);
        var two = JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 0, carried: 450, oneAnchor: false);
        var none = JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 0, carried: 0);
        Assert.Equal("the ore tank is aboard: you hold 450 ore, on one anchor point", one);
        Assert.Equal("the ore tank is aboard: you hold 450 ore, on two anchor points", two);
        Assert.Equal("the ore tank is aboard: the hands that lifted it hold its ore", none);
        Assert.Equal("the silo is open: all 4 steps done, 0 ore inside", JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 0, carried: null));
        foreach (var line in new[] { one, two, none })
        {
            Assert.True(line.Length <= 72, $"{line.Length}: {line}");
        }
    }

    [Fact]
    public void AFetchOfTheRestIsLogged()
    {
        Assert.Equal("ore: player 1 fetched 25 ore from the silo, 0 left", JobText.FetchLine(1, new((byte)EmptiedWhat.Took, 25)));
        Assert.Equal("ore: player 2 fetched 10 ore from the silo, 15 left", JobText.FetchLine(2, new((byte)EmptiedWhat.Took, 10, OreLeft: 15, Stays: (byte)EmptiedStays.Room)));
        Assert.Equal("ore: player 3 fetched nothing from the silo: SomebodyWasFirst", JobText.FetchLine(3, new((byte)EmptiedWhat.SomebodyWasFirst)));
    }

    [Fact]
    public void ThrownOreIsLogged()
    {
        Assert.Equal("ore: player 1 threw 50 ore away for good", JobText.OreLine(new(1, OreGoes.Away, new((byte)EmptiedWhat.Took, 50))));
        Assert.Equal("ore: player 2 threw nothing away: OneAtATime", JobText.OreLine(new(2, OreGoes.Away, new((byte)EmptiedWhat.OneAtATime))));
    }

    // Read in a row the lines add up, also when somebody has put ore back in between.
    [Fact]
    public void OrePutBackIsLogged()
    {
        Assert.Equal("ore: player 1 fetched 25 ore from the silo, 0 left", JobText.OreLine(new(1, OreGoes.FromSilo, new((byte)EmptiedWhat.Took, 25))));
        Assert.Equal("ore: player 2 put 50 ore back in the silo, 75 there", JobText.OreLine(new(2, OreGoes.ToSilo, new((byte)EmptiedWhat.Took, 50, OreLeft: 75))));
        Assert.Equal("ore: player 3 put nothing back in the silo: SomebodyWasFirst", JobText.OreLine(new(3, OreGoes.ToSilo, new((byte)EmptiedWhat.SomebodyWasFirst))));
    }

    [Fact]
    public void TheVesselAboardSaysWhatIsLeftInTheSilo()
    {
        static string Line(int left, int hold, bool oneAnchor = true) =>
            JobText.Work(4, 0, false, JobPause.None, false, WorkWay.Fast, left, carried: hold, oneAnchor: oneAnchor);

        Assert.Equal("aboard: you hold 475 ore, on one anchor point, 25 left in the silo", Line(25, 475));
        Assert.Equal("the ore tank is aboard: 25 ore left in the silo", Line(25, 0));
        Assert.Equal("the ore tank is aboard: you hold 475 ore, on one anchor point", Line(0, 475));
        foreach (var line in new[] { Line(1000, 1000, false), Line(1000, 0) })
        {
            Assert.True(line.Length <= 72, $"{line.Length}: {line}");
        }
    }

    [Fact]
    public void AJobIsDoneWithItsLastStep()
    {
        Assert.False(JobText.Done(null));
        Assert.False(JobText.Done(new JobNow(3, 0, false, 0)));
        Assert.True(JobText.Done(new JobNow(4, 0, false, 0)));
        Assert.False(JobText.Done(new JobNow(2, 0, false, 0, Job: (byte)JobKind.Repair)));
        Assert.True(JobText.Done(new JobNow(3, 0, false, 0, Job: (byte)JobKind.Repair)));
    }

    [Fact]
    public void KAsksOnlyWithoutF()
    {
        Assert.True(JobText.AsksSafely(true, false));
        Assert.False(JobText.AsksSafely(true, true));
        Assert.False(JobText.AsksSafely(false, false));
    }

    [Fact]
    public void TheFastLockSaysItBreaksBeforeTheChoice()
    {
        var fast = JobText.Steps(1, 1, 0, false, WorkWay.Fast, 1000, lockBreaks: true);
        Assert.Contains("2. bypass the lock · 30 s · heard to 20 m, felt to 5 m · breaks the lock · next", fast);
        Assert.Contains("fast · 30 s · heard to 20 m, felt to 5 m · loses no ore, breaks the lock · chosen", fast);

        var safe = JobText.Steps(1, 1, 0, false, WorkWay.Safe, 1000, lockBreaks: true);
        Assert.DoesNotContain(safe, l => l.StartsWith("2. bypass", StringComparison.Ordinal) && l.Contains("breaks", StringComparison.Ordinal));
        Assert.Contains(safe, l => l.StartsWith("fast", StringComparison.Ordinal) && l.Contains("loses no ore, breaks the lock", StringComparison.Ordinal));

        Assert.Equal(JobText.Steps(1, 1, 0, false, WorkWay.Fast, 1000), JobText.Steps(1, 1, 0, false, WorkWay.Fast, 1000, lockBreaks: false));
        Assert.Equal(JobText.Steps(1, WorkWay.Fast, 1000), JobText.Steps(1, WorkWay.Fast, 1000, lockBreaks: false));
        Assert.Contains("2. bypass the lock · 30 s · heard to 20 m, felt to 5 m · breaks the lock · next", JobText.Steps(1, WorkWay.Fast, 1000, lockBreaks: true));
    }

    [Fact]
    public void TheRepairsPanelShowsItsPriceAndTheLock()
    {
        Assert.Equal(
            [
                "the lock's repair: 3 steps, fast, 75 s in all; its maximum 100 to 50",
                "1. open the cover · 20 s · heard to 60 m, felt to 20 m · its maximum 10 lower · working",
                "2. mend the springs · 30 s · heard to 40 m, felt to 10 m · its maximum 10 lower",
                "3. set and test it · 25 s · heard to 30 m, felt to 5 m · its maximum 10 lower",
                "ways of step 1 (Q changes):",
                "fast · 20 s · heard to 60 m, felt to 20 m · lowers its maximum 10 more · chosen",
                "quiet · 90 s · heard to 5 m, felt to 2 m · spares the lock",
                "safe · 50 s · heard to 20 m, felt to 5 m · spares the lock",
                "the lock: broken, 0 of at most 100",
                "you hold 450 ore, on one anchor point",
            ],
            JobText.RepairSteps(0, 0, 0, true, WorkWay.Fast, new Durability(0, 100), 0, 450, true));
        Assert.EndsWith("its maximum 100 to 80", JobText.RepairSteps(0, 0, 0, true, WorkWay.Quiet, new Durability(0, 100), 0)[0]);
        Assert.EndsWith("100 to 70", JobText.RepairSteps(1, 1, 0, true, WorkWay.Quiet, new Durability(0, 100), 10)[0]);
        Assert.Equal("you hold 450 ore, on two anchor points", JobText.RepairSteps(0, 0, 0, true, WorkWay.Fast, new Durability(0, 100), 0, 450)[^1]);
        Assert.Equal("the lock: 30 of at most 100; it was at most 100", JobText.RepairSteps(0, 0, 0, true, WorkWay.Fast, new Durability(30, 100), 0)[^1]);
    }

    [Fact]
    public void TheMendedLockIsNotWhatItWas()
    {
        var lines = JobText.RepairSteps(3, 7, 0, false, WorkWay.Safe, new Durability(70, 80), 0);
        Assert.DoesNotContain(lines, l => l.StartsWith("ways of", StringComparison.Ordinal));
        Assert.Equal("the lock: 70 of at most 80; it was at most 100", lines[^1]);
        Assert.Equal(
            "the lock is mended: 70 of at most 80, it was at most 100",
            JobText.RepairWork(3, 0, false, JobPause.None, false, WorkWay.Safe, new Durability(70, 80)));
        Assert.Equal(
            "the lock is mended: 50 of at most 50, it was at most 100",
            JobText.RepairWork(3, 0, false, JobPause.None, false, WorkWay.Safe, new Durability(50, 50)));
    }

    [Fact]
    public void TheRepairsWorkLinesUseItsSteps()
    {
        var lock0 = new Durability(0, 100);
        Assert.Equal("working: mend the springs, quiet, 12 of 150 s", JobText.RepairWork(1, 12, true, JobPause.None, true, WorkWay.Quiet, lock0));
        Assert.Equal("too far from the silo to work", JobText.RepairWork(1, 12, true, JobPause.OutOfReach, true, WorkWay.Quiet, lock0));
        Assert.Equal("hold F to mend the springs, quiet: begun by another hand, it starts over", JobText.RepairWork(1, 0, false, JobPause.None, false, WorkWay.Quiet, lock0, true));
        Assert.Equal("hold F to open the cover, fast", JobText.RepairWork(0, 0, false, JobPause.None, false, WorkWay.Fast, lock0));
        Assert.Equal("let go: open the cover, fast, stays at 5 of 20 s", JobText.RepairWork(0, 5, false, JobPause.None, false, WorkWay.Fast, lock0));
        Assert.Equal("doing it all safely, K stops: set and test it, 3 of 40 s", JobText.RepairWork(2, 3, true, JobPause.None, false, WorkWay.Safe, lock0, false, true));
        Assert.Equal("not doing it all safely: someone within 60 m can hear", JobText.RepairWork(0, 0, false, JobPause.None, false, WorkWay.Fast, lock0, false, false, SafelyReason.Heard));
    }

    [Fact]
    public void TheRepairsLogLinesSayRepairStep()
    {
        Assert.Equal("work: player 1 takes over repair step 2 from player 2: 12 s done over", JobText.HandLine(new HandChange(2, 1, 2, 120), 10, JobKind.Repair));
        Assert.Equal("work: player 1 joins player 2 at repair step 2", JobText.HandLine(new HandChange(2, 1, 2, 0, Beside: true), 10, JobKind.Repair));
        Assert.Equal("work: player 1 goes on with repair step 2 after player 2", JobText.HandLine(new HandChange(2, 1, 2, 0), 10, JobKind.Repair));
        Assert.Equal("work: player 1 does it all safely from repair step 1", JobText.SafelyLine(new SafelyChange(1, SafelyChangeKind.Started, 1, SafelyReason.None), JobKind.Repair));
        Assert.Equal("work: player 1 stopped doing it all safely: someone within 60 m can hear", JobText.SafelyLine(new SafelyChange(1, SafelyChangeKind.Stopped, 1, SafelyReason.Heard), JobKind.Repair));
        Assert.Equal("someone within 60 m can hear", JobText.SafelyWhy(SafelyReason.Heard, 0, JobKind.Repair));
        Assert.Equal("a second hand is needed to open the cover", JobText.SafelyWhy(SafelyReason.NeedsTwo, 0, JobKind.Repair));
        Assert.Equal("work: player 1 done repair step 2, fast; its maximum 10 lower", JobText.RepairDoneLine(1, 2, WorkWay.Fast));
        Assert.Equal("work: player 1 done repair step 2, safe", JobText.RepairDoneLine(1, 2, WorkWay.Safe));
        Assert.Equal("lock: player 1 broke the silo's lock, fast", JobText.LockBrokeLine(1));
        Assert.Equal("lock: mended, 70 of at most 80; it was at most 100", JobText.LockMendedLine(new Durability(70, 80)));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.RepairDoneLine(0, 1, WorkWay.Fast));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.LockBrokeLine(0));
        Assert.Equal("work: player 1 does it all safely from step 1", JobText.SafelyLine(new SafelyChange(1, SafelyChangeKind.Started, 1, SafelyReason.None), JobKind.Breaching));
    }

    [Fact]
    public void EveryRepairLineFits()
    {
        var lock0 = new Durability(0, 100);
        for (var done = 0; done < LockRepair.Steps.Count; done++)
        {
            foreach (var way in WorkWays.Shown)
            {
                var seconds = LockRepair.Steps[done].In(way).Seconds;
                Assert.True(JobText.RepairWork(done, seconds, true, JobPause.None, false, way, lock0, false, true).Length <= 72);
                Assert.True(JobText.RepairWork(done, seconds, true, JobPause.None, true, way, lock0).Length <= 72);
                Assert.True(JobText.RepairWork(done, 1, false, JobPause.None, false, way, lock0, true).Length <= 72);
                foreach (var pause in new[] { JobPause.OutOfReach, JobPause.NotStill, JobPause.HandsBusy, JobPause.OtherHand, JobPause.SecondHand })
                {
                    Assert.True(JobText.RepairWork(done, 0, false, pause, true, way, lock0).Length <= 72);
                }

                foreach (var why in new[] { SafelyReason.NotAtSilo, SafelyReason.OtherHand, SafelyReason.Clock, SafelyReason.Heard, SafelyReason.Disturbance, SafelyReason.Pressed, SafelyReason.ByHand, SafelyReason.NeedsTwo })
                {
                    Assert.True(JobText.RepairWork(done, 0, false, JobPause.None, false, way, lock0, false, false, why).Length <= 72);
                }

                Assert.True(JobText.RepairDoneLine(99, done + 1, way).Length <= 72);
                foreach (var done2 in new[] { 0, 1, 2, 3 })
                {
                    foreach (var line in JobText.RepairSteps(done, done2 == 3 ? 7 : (1 << done2) - 1, 2, true, way, lock0, 20, 450, true))
                    {
                        Assert.True(line.Length <= 100, line);
                    }
                }
            }

            Assert.True(JobText.HandLine(new HandChange(98, 99, done + 1, 1500), 10, JobKind.Repair).Length <= 72);
            Assert.True(JobText.HandLine(new HandChange(98, 99, done + 1, 0, Beside: true), 10, JobKind.Repair).Length <= 72);
            Assert.True(JobText.HandLine(new HandChange(98, 99, done + 1, 0), 10, JobKind.Repair).Length <= 72);
            Assert.True(JobText.SafelyLine(new SafelyChange(99, SafelyChangeKind.Started, done + 1, SafelyReason.None), JobKind.Repair).Length <= 72);
        }

        foreach (var whole in new[] { new Durability(70, 80), new Durability(50, 50), new Durability(100, 100) })
        {
            foreach (var way in WorkWays.Shown)
            {
                var last = JobText.RepairSteps(0, 0, 0, false, way, whole, 30)[^1];
                Assert.Contains("it was at most", last, StringComparison.Ordinal);
                Assert.True(last.Length <= 100, last);
            }
        }

        Assert.True(JobText.LockBrokeLine(99).Length <= 72);
        Assert.True(JobText.LockMendedLine(new Durability(100, 100)).Length <= 72);
    }

    [Fact]
    public void TheRepairsJobClampsToItsThreeSteps()
    {
        var silo = new JobNow(9, 0, false, 0, Step: 9, DoneSteps: null);
        var repair = silo with { Job = 1 };
        Assert.Equal(4, JobText.StepOf(silo));
        Assert.Equal(3, JobText.StepOf(repair));
        Assert.Equal(15, JobText.DoneOf(silo));
        Assert.Equal(7, JobText.DoneOf(repair));
    }

    private static SavedSilo Saved(byte[] done, int ore, int now, int max, byte repair = 0) =>
        new(done, ore, now, max, 0, false, repair, [], [], []);

    [Fact]
    public void TheSiloLoadLinesFit()
    {
        Assert.Equal(
            "loads the silo of cell server 1: 2 of 4 steps done, 900 ore",
            JobText.SiloLoadedLine(1, Saved([0, 1], 900, 0, 100)));
        Assert.Equal(
            "loads the lock of cell server 1: 0 of at most 100, repair 0 of 3",
            JobText.LockLoadedLine(1, Saved([0, 1], 900, 0, 100)));
        Assert.Equal("does not load the silo of cell server 1: it was worked here", JobText.SiloNotLoadedLine(1));

        var most = Saved([0, 1, 2, 3], 1000, 100, 100, 3);
        Assert.True(JobText.SiloLoadedLine(99, most).Length <= 72);
        Assert.True(JobText.LockLoadedLine(99, most).Length <= 72);
        Assert.True(JobText.SiloNotLoadedLine(99).Length <= 72);
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SiloLoadedLine(0, most));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.LockLoadedLine(0, most));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SiloNotLoadedLine(0));
    }

    [Fact]
    public void TheSiloThatDoesNotFitLineFits()
    {
        Assert.Equal("does not load the silo of cell server 1: it does not fit", JobText.SiloDoesNotFitLine(1));
        Assert.True(JobText.SiloDoesNotFitLine(99).Length <= 72);
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SiloDoesNotFitLine(0));
    }

    [Fact]
    public void TheHalfStepDoneOverLineFits()
    {
        Assert.Equal(
            "loads the silo of cell server 1: a half step here is done over",
            JobText.SiloHalfStepDoneOverLine(1));
        Assert.True(JobText.SiloHalfStepDoneOverLine(99).Length <= 72);
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SiloHalfStepDoneOverLine(0));
    }

    [Fact]
    public void TheSiloForgottenLineFits()
    {
        Assert.Equal("forgets the silo: its place went to cell server 2", JobText.SiloForgottenLine(2));
        Assert.True(JobText.SiloForgottenLine(99).Length <= 72);
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SiloForgottenLine(0));
    }

    [Fact]
    public void TheSiloAskedLineFits()
    {
        Assert.Equal("asks for the silo: its place came from cell server 2", JobText.SiloAskedLine(2));
        Assert.True(JobText.SiloAskedLine(99).Length <= 72);
        Assert.Throws<ArgumentOutOfRangeException>(() => JobText.SiloAskedLine(0));
    }

    [Fact]
    public void TheSiloMovedFreshLineFits()
    {
        Assert.Equal("the silo moved here has no save; it starts fresh", JobText.SiloMovedFreshLine());
        Assert.True(JobText.SiloMovedFreshLine().Length <= 72);
    }
}
