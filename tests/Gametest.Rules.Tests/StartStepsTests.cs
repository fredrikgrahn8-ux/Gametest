namespace Gametest.Rules.Tests;

public class StartStepsTests
{
    private const double Quick = 1 / 60.0;

    // A machine and a match: how long its frames take, and from when on what is waited for has come. The processor is at work until RestsFrom.
    private sealed record Machine
    {
        public double Frame { get; init; } = Quick;

        public double RestsFrom { get; init; }

        public double ReadyFrom { get; init; }

        public double MetFrom { get; init; }

        public bool HasParts { get; init; } = true;

        public StartStep? StruckIn { get; init; }

        public (double From, double To) Minimised { get; init; } = (-1, -1);
    }

    private sealed record Run(StartSteps Steps, IReadOnlyList<(double At, StartTurn Turn)> Turns)
    {
        public (double At, StartTurn Turn) Last => Turns[^1];

        public double At(StartTurn turn) => Turns.First(t => t.Turn == turn).At;
    }

    private static Run Play(Machine on, bool isKnown = false, params StartStep[] before)
    {
        var steps = new StartSteps();
        steps.Remember(isKnown, before);
        var turns = new List<(double, StartTurn)>();
        var (now, used, parts) = (0.0, 0.0, 0);
        while (steps.Step != StartStep.Over && now < 1_000)
        {
            now += on.Frame;
            used += on.Frame * (now < on.RestsFrom ? 3 : 0.1);
            var isDrawn = now < on.Minimised.From || now > on.Minimised.To;
            var turn = steps.Look(new StartSeen(now, on.Frame, isDrawn, used, IsRead: now > 0.3, IsMet: now >= on.MetFrom, parts, IsReady: parts == StartSteps.AllParts && now >= on.ReadyFrom, steps.Step == on.StruckIn));
            if (turn == StartTurn.NextPart && on.HasParts)
            {
                parts = Math.Min(parts + 1, StartSteps.AllParts);
            }

            if (turn is not (StartTurn.None or StartTurn.NextPart))
            {
                turns.Add((now, turn));
            }
        }

        return new Run(steps, turns);
    }

    [Fact]
    public void AMachineThatRestsGoesThroughAllStepsInOrder()
    {
        var run = Play(new Machine());
        Assert.Equal([StartTurn.Makes, StartTurn.GivesBack, StartTurn.Draws, StartTurn.Lights, StartTurn.Settles, StartTurn.Ends], run.Turns.Select(t => t.Turn));
        Assert.Empty(run.Steps.GaveUp);
        Assert.InRange(run.Last.At, 0.3, 5);
    }

    // To give memory back stops the program for some tenths of a second, which nobody may see.
    [Theory]
    [InlineData(false, 0, 0)]
    [InlineData(true, 0, 0)]
    [InlineData(false, 12, 8)]
    [InlineData(true, 0, double.PositiveInfinity)]
    public void WhatTheWorkLeftIsGivenBackOnceWhenAllIsThereAndBeforeAnyOfItIsSeen(bool isKnown, double restsFrom, double readyFrom)
    {
        var run = Play(new Machine { RestsFrom = restsFrom, ReadyFrom = readyFrom }, isKnown);
        Assert.Single(run.Turns, t => t.Turn == StartTurn.GivesBack);
        Assert.InRange(run.At(StartTurn.GivesBack), run.At(StartTurn.Makes), run.At(StartTurn.Draws));
        Assert.True(run.At(StartTurn.GivesBack) >= Math.Min(readyFrom, StartSteps.WorkSeconds));
    }

    [Theory]
    [InlineData(StartStep.Reads)]
    [InlineData(StartStep.Works)]
    public void ButNotWhenSomebodyIsStruckBeforeThatForThenTheGameGoesOn(StartStep struckIn)
    {
        Assert.DoesNotContain(Play(new Machine { StruckIn = struckIn }).Turns, t => t.Turn == StartTurn.GivesBack);
        // In the very frame that all of it is there, too.
        var steps = new StartSteps();
        steps.Remember(true, []);
        var seen = new StartSeen(1, Quick, true, 0, true, true, StartSteps.AllParts, true, false);
        Assert.Equal(StartTurn.Makes, steps.Look(seen));
        Assert.Equal(StartTurn.ShowsHit, steps.Look(seen with { Seconds = 1.1, IsStruck = true }));
        Assert.NotEqual(StartTurn.GivesBack, steps.Look(seen with { Seconds = 1.2 }));
    }

    [Fact]
    public void NorWhenTheHighlandNeverCame() =>
        Assert.DoesNotContain(Play(new Machine { MetFrom = double.PositiveInfinity, HasParts = false }).Turns, t => t.Turn == StartTurn.GivesBack);

    [Fact]
    public void NothingIsDrawnWhileTheProcessorIsAtWork()
    {
        var run = Play(new Machine { RestsFrom = 12 });
        Assert.InRange(run.At(StartTurn.Makes), 12, 14);
        Assert.Empty(run.Steps.GaveUp);
    }

    [Fact]
    public void WhatIsKnownIsPutThereAtOnce() =>
        Assert.InRange(Play(new Machine { RestsFrom = 5 }, isKnown: true).At(StartTurn.Makes), 0.3, 0.4);

    // Half a second for each frame, for ever: the last three steps go on after ten seconds each.
    [Fact]
    public void AMachineWithSlowFramesIsLetInAfterTenSecondsForEachOfTheLastSteps()
    {
        var run = Play(new Machine { Frame = 0.5 });
        Assert.Equal(StartTurn.Ends, run.Last.Turn);
        Assert.InRange(run.Last.At - run.At(StartTurn.Draws), 30, 34);
        Assert.Equal([StartStep.Draws, StartStep.Lights, StartStep.Settles], run.Steps.GaveUp.Order());
    }

    [Fact]
    public void AndIsNotHeldForSoLongAtTheNextStart()
    {
        var run = Play(new Machine { Frame = 0.5 }, true, StartStep.Draws, StartStep.Lights, StartStep.Settles);
        Assert.Equal(StartTurn.Ends, run.Last.Turn);
        Assert.InRange(run.Last.At - run.At(StartTurn.Draws), 6, 10);
        Assert.Equal([StartStep.Draws, StartStep.Lights, StartStep.Settles], run.Steps.GaveUp.Order());
    }

    [Fact]
    public void AStepThatGoesWellAgainIsNotedNoMore() =>
        Assert.Empty(Play(new Machine(), true, StartStep.Works, StartStep.Compiles, StartStep.Draws, StartStep.Settles).Steps.GaveUp);

    [Fact]
    public void AThingThatNeverComesHoldsNobodyForLongerThanItsStepMay()
    {
        var run = Play(new Machine { ReadyFrom = double.PositiveInfinity });
        Assert.Equal(StartTurn.Ends, run.Last.Turn);
        Assert.InRange(run.Last.At, StartSteps.WorkSeconds, StartSteps.WorkSeconds + 5);
        Assert.Equal([StartStep.Works], run.Steps.GaveUp);
        Assert.InRange(Play(new Machine { ReadyFrom = double.PositiveInfinity }, true, StartStep.Works).Last.At, StartSteps.WorkAgainSeconds, StartSteps.WorkAgainSeconds + 5);
    }

    // Three cores for ever, as if something else in the program never came to rest.
    [Fact]
    public void WhereAllIsKnownAProcessorThatNeverRestsIsWaitedForOnlyOnce()
    {
        var run = Play(new Machine { RestsFrom = double.PositiveInfinity }, isKnown: true);
        Assert.Equal(StartTurn.Ends, run.Last.Turn);
        Assert.Equal([StartStep.Compiles], run.Steps.GaveUp);
        Assert.InRange(run.Last.At, StartSteps.WorkSeconds, StartSteps.WorkSeconds + 3);
        Assert.InRange(Play(new Machine { RestsFrom = double.PositiveInfinity }, true, StartStep.Works).Last.At, StartSteps.WorkAgainSeconds, StartSteps.WorkAgainSeconds + 3);
    }

    [Fact]
    public void NobodyIsEverHeldForLongerThanTheMostThereIs()
    {
        var run = Play(new Machine { RestsFrom = double.PositiveInfinity, HasParts = false });
        Assert.Equal(StartTurn.GivesUp, run.Last.Turn);
        Assert.InRange(run.Last.At, StartSteps.MostSeconds, StartSteps.MostSeconds + 0.1);
    }

    // Three cores for ever and nothing known: parts at 80 and 120 seconds, and the third is never put there.
    [Fact]
    public void WhatWasNeverPutThereIsNotReadyAtTheNextStart()
    {
        var run = Play(new Machine { RestsFrom = double.PositiveInfinity });
        Assert.Equal(StartTurn.GivesUp, run.Last.Turn);
        Assert.Equal([StartStep.Reads, StartStep.Works], run.Steps.GaveUp.Order());
        Assert.False(run.Steps.IsAllReady);
        var next = Play(new Machine { RestsFrom = double.PositiveInfinity }, run.Steps.IsAllReady, [.. run.Steps.GaveUp]);
        Assert.Equal(StartTurn.Ends, next.Last.Turn);
        Assert.True(next.Steps.IsAllReady);
        Assert.InRange(next.Last.At, 4 * StartSteps.WorkAgainSeconds, 7 * StartSteps.WorkAgainSeconds);
    }

    [Fact]
    public void WhatWasReadyBeforeIsSoAlsoWhenTheScreenIsTakenAway()
    {
        Assert.True(Play(new Machine { StruckIn = StartStep.Compiles }, isKnown: true).Steps.IsAllReady);
        Assert.False(Play(new Machine { StruckIn = StartStep.Settles }).Steps.IsAllReady);
        Assert.True(Play(new Machine()).Steps.IsAllReady);
    }

    [Fact]
    public void AServerThatDoesNotAnswerIsGivenUp()
    {
        var run = Play(new Machine { MetFrom = double.PositiveInfinity, HasParts = false });
        Assert.Equal(StartTurn.GivesUp, run.Last.Turn);
        Assert.InRange(run.Last.At, StartSteps.AnswerSeconds, StartSteps.AnswerSeconds + 0.1);
        Assert.Empty(run.Steps.GaveUp);
    }

    [Theory]
    [InlineData(StartStep.Reads)]
    [InlineData(StartStep.Works)]
    [InlineData(StartStep.Compiles)]
    [InlineData(StartStep.Draws)]
    [InlineData(StartStep.Lights)]
    [InlineData(StartStep.Settles)]
    public void WhoeverIsStruckInAnyStepSeesItInTheSameFrame(StartStep step)
    {
        var (all, run) = (Play(new Machine()), Play(new Machine { StruckIn = step }));
        Assert.Equal([StartTurn.ShowsHit, StartTurn.GivesUp], run.Turns.TakeLast(2).Select(t => t.Turn));
        // As many turns before as there are steps before, but for the parts, which come without one.
        Assert.Equal(all.Turns.Take(run.Turns.Count - 2), run.Turns.SkipLast(2));
        var began = step == StartStep.Reads ? 0 : step == StartStep.Works ? run.At(StartTurn.Makes) : run.Turns[^3].At;
        Assert.InRange(run.At(StartTurn.ShowsHit) - began, 0, Quick + 0.001);
        // Two frames have been drawn with what is written before the picture is asked for.
        Assert.InRange(run.Last.At - run.At(StartTurn.ShowsHit), (2 * Quick) - 0.001, (2 * Quick) + 0.001);
    }

    [Fact]
    public void TheHitIsReadBeforeThePictureThatMayStandStillForSeconds()
    {
        var steps = new StartSteps();
        var seen = new StartSeen(5, Quick, true, 1, false, true, 0, false, IsStruck: true);
        Assert.Equal(StartTurn.ShowsHit, steps.Look(seen));
        // Frames that are not drawn show nobody anything. A blow that is over is still one.
        Assert.Equal(StartTurn.None, steps.Look(seen with { Seconds = 5.1, IsDrawn = false }));
        Assert.Equal(StartTurn.None, steps.Look(seen with { Seconds = 5.2, IsStruck = false }));
        Assert.Equal(StartTurn.GivesUp, steps.Look(seen with { Seconds = 5.3, IsStruck = false }));
        Assert.Equal(StartStep.Over, steps.Step);
    }

    [Fact]
    public void AndAWindowThatIsNotDrawnIsNotWaitedFor()
    {
        var steps = new StartSteps();
        var seen = new StartSeen(5, Quick, false, 1, false, true, 0, false, IsStruck: true);
        Assert.Equal(StartTurn.ShowsHit, steps.Look(seen));
        Assert.Equal(StartTurn.None, steps.Look(seen with { Seconds = 5.4 }));
        Assert.Equal(StartTurn.GivesUp, steps.Look(seen with { Seconds = 5.6 }));
    }

    [Fact]
    public void TheGroundHasTheHighlandsSurfacesOnlyWhenTheyHaveBeenReadAndTheScreenIsThere()
    {
        // One of them is missing: the screen goes in the first step, and the ground that is then made is the plain one.
        var missing = new StartSteps();
        missing.Look(new StartSeen(0.2, Quick, true, 0, false, true, 0, false, false));
        Assert.False(missing.IsDressed);
        missing.Leave(0.3);
        Assert.False(missing.IsDressed);

        var steps = new StartSteps();
        steps.Remember(new StartNote("made", true, []), "made");
        Assert.Equal(StartTurn.Makes, steps.Look(new StartSeen(0.4, Quick, true, 0, true, true, 0, false, false)));
        Assert.True(steps.IsDressed);
        steps.Look(new StartSeen(0.5, Quick, true, 0, true, true, 0, false, IsStruck: true));
        Assert.False(steps.IsDressed);
        Assert.False(Play(new Machine()).Steps.IsDressed);
    }

    [Fact]
    public void AStartThatWasBrokenOffIsNotNotedAsReady()
    {
        // Three cores for ever: the third part is never put there.
        var broken = Play(new Machine { RestsFrom = double.PositiveInfinity }).Steps.Note("made");
        Assert.False(broken.IsAll);
        Assert.Equal([StartStep.Reads, StartStep.Works], broken.Without);
        Assert.True(Play(new Machine()).Steps.Note("made").IsAll);

        // The next start waits between the parts again; and one that came to its end puts all of them there at once.
        Assert.False(After(broken).IsAllReady);
        Assert.True(After(Play(new Machine()).Steps.Note("made")).IsAllReady);
        Assert.False(After(Play(new Machine()).Steps.Note("other")).IsAllReady);
        Assert.False(After(null).IsAllReady);

        static StartSteps After(StartNote? note)
        {
            var next = new StartSteps();
            next.Remember(note is null ? null : StartNote.Read(note.Text), "made");
            return next;
        }
    }

    [Fact]
    public void ANoteIsReadAsItWasWritten()
    {
        var note = new StartNote("A1B2", false, [StartStep.Works, StartStep.Settles]);
        var read = StartNote.Read(note.Text);

        Assert.NotNull(read);
        Assert.Equal((note.Made, note.IsAll), (read.Made, read.IsAll));
        Assert.Equal(note.Without, read.Without);
        Assert.Null(StartNote.Read(""));
        Assert.Null(StartNote.Read("A1B2"));
        Assert.Null(StartNote.Read("A1B2 perhaps"));
    }

    [Fact]
    public void WhatIsWrittenIsReadFromWhenThePictureMoves()
    {
        var steps = new StartSteps();
        var seen = new StartSeen(5, Quick, true, 1, false, true, 0, false, IsStruck: true);
        Assert.Equal(StartTurn.ShowsHit, steps.Look(seen));
        steps.Look(seen with { Seconds = 5.02 });
        Assert.Equal(StartTurn.GivesUp, steps.Look(seen with { Seconds = 5.04 }));
        Assert.False(steps.IsSeen);
        // The highland that was not ready is drawn for the first time, and the picture stands still for four seconds.
        steps.Look(seen with { Seconds = 9, FrameSeconds = 4 });
        steps.Look(seen with { Seconds = 9.1, FrameSeconds = 0.1 });
        steps.Look(seen with { Seconds = 9.2, FrameSeconds = 0.1 });
        Assert.False(steps.IsSeen);
        Assert.Equal(StartTurn.None, steps.Look(seen with { Seconds = 9.3, FrameSeconds = 0.1 }));
        Assert.True(steps.IsSeen);
    }

    [Fact]
    public void AndAlsoOnAMachineThatHasNoOtherFrames()
    {
        var steps = new StartSteps();
        steps.Leave(5);
        steps.Look(new StartSeen(24, 0.6, true, 1, false, true, 0, false, false));
        Assert.False(steps.IsSeen);
        steps.Look(new StartSeen(25.6, 0.6, true, 1, false, true, 0, false, false));
        Assert.True(steps.IsSeen);
    }

    // Nothing is drawn while the window is minimised: what goes by then says nothing of how it will go.
    [Fact]
    public void FramesThatNobodyIsShownAreNotCounted()
    {
        var run = Play(new Machine { Minimised = (0.5, 60) });
        Assert.InRange(run.At(StartTurn.Lights), 60, 61);
        Assert.Equal(StartTurn.Ends, run.Last.Turn);
        Assert.Empty(run.Steps.GaveUp);
    }

    [Fact]
    public void TheShareNeverGoesBack()
    {
        var steps = new StartSteps();
        var (now, used, parts, last) = (0.0, 0.0, 0, 0.0);
        while (steps.Step != StartStep.Over)
        {
            (now, used) = (now + Quick, used + (Quick * (now % 9 < 6 ? 2 : 0)));
            parts += steps.Look(new StartSeen(now, Quick, true, used, now > 1, true, parts, parts == StartSteps.AllParts, IsStruck: false)) == StartTurn.NextPart && parts < StartSteps.AllParts ? 1 : 0;
            Assert.InRange(steps.Share, last, 1);
            last = steps.Share;
        }
    }
}
