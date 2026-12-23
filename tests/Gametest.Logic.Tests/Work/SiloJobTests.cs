using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class SiloJobTests
{
    private const int Tps = 10;

    private static readonly Disturbance Casing = Disturbances.ForSilo(0, WorkWay.Fast)!;

    private static SiloJob Fast(IReadOnlyList<IReadOnlyList<int>>? before = null, bool twoHands = false)
    {
        var job = new SiloJob(Silo.Steps, before, twoHands);
        foreach (var step in job.Steps)
        {
            step.Progress.ChooseWay(WorkWay.Fast, Tps);
        }

        return job;
    }

    private static void Work(SiloJob job, int step, int turns)
    {
        for (var i = 0; i < turns; i++)
        {
            job.Steps[step].Progress.WorkOneTurn(Tps);
        }
    }

    private static int Turns(int step) => Silo.Steps[step].Fast.Seconds * Tps;

    // A side-by-side job whose casing a player (1 unless named) has finished.
    private static SiloJob CasingDone(int hand = 1)
    {
        var job = Fast(Silo.Before);
        job.TakeHand(0, hand);
        Work(job, 0, Turns(0));
        return job;
    }

    // The one keeper of a step, 0 for none.
    private static int Keeper(SiloStep step) => step.Keepers.Count == 0 ? 0 : step.Keepers.Single();

    // A side-by-side job whose lock and vessel are done, the lock by player 1 and the vessel by the vessel's hand.
    private static SiloJob LiftNext(bool twoHands = true, int vesselHand = 1)
    {
        var job = Fast(Silo.Before, twoHands);
        job.TakeHand(0, 1);
        Work(job, 0, Turns(0));
        job.TakeHand(1, 1);
        Work(job, 1, Turns(1));
        job.TakeHand(2, vesselHand);
        Work(job, 2, Turns(2));
        return job;
    }

    [Fact]
    public void ANewSiloHasNoHand()
    {
        var job = new SiloJob(Silo.Steps);
        Assert.Equal(0, job.Hand);
        Assert.Equal(0, job.StepsDone);
        Assert.Equal(0, job.DoneSteps);
        Assert.False(job.Done);
        Assert.Equal(4, job.Steps.Count);
        Assert.Equal([0, 1, 2, 3], job.Steps.Select(s => s.Index));
        Assert.Equal(Silo.Steps, job.Steps.Select(s => s.Step));
        Assert.All(job.Steps, s => Assert.Equal(0, s.Hand));
        Assert.All(job.Steps, s => Assert.Equal(0, s.SecondHand));
        Assert.All(job.Steps, s => Assert.Empty(s.Keepers));
        Assert.All(job.Steps, s => Assert.Equal(1, s.Needs));
        Assert.All(job.Steps, s => Assert.False(s.Done));
        Assert.False(job.InOtherHands(0, 1));
    }

    [Fact]
    public void TheFirstHandLosesNothing()
    {
        var job = new SiloJob(Silo.Steps);
        Assert.Equal(new HandChange(0, 1, 1, 0), job.TakeHand(0, 1));
        Assert.Equal(1, job.Hand);
        Assert.Equal(1, job.Steps[0].Hand);
    }

    [Fact]
    public void TheSameHandIsNoChange()
    {
        var job = new SiloJob(Silo.Steps);
        job.TakeHand(0, 1);
        Work(job, 0, 50);
        Assert.Null(job.TakeHand(0, 1));
        Assert.Equal(50, job.Steps[0].Progress.TurnsIntoStep);
        Assert.Equal(1, job.Hand);
    }

    [Fact]
    public void AnotherHandMidStepDoesItOver()
    {
        var job = Fast();
        job.TakeHand(0, 1);
        Work(job, 0, 120);
        var watch = job.Steps[0].Watch;
        watch.See(Casing, 120, 40, Tps);
        Assert.Equal(DisturbancePhase.Counting, watch.Phase);

        Assert.Equal(new HandChange(1, 2, 1, 120), job.TakeHand(0, 2));
        Assert.Equal(0, job.Steps[0].Progress.TurnsIntoStep);
        Assert.Equal(0, job.StepsDone);
        Assert.Equal(DisturbancePhase.Ahead, watch.Phase);
        Assert.Equal(DisturbanceKind.None, watch.Kind);
        Assert.Equal(2, job.Hand);
        Assert.Equal(2, job.Steps[0].Hand);
    }

    [Fact]
    public void AnotherHandAtACheckpointLosesNothing()
    {
        var job = Fast();
        job.TakeHand(0, 1);
        Work(job, 0, Turns(0));
        Assert.Equal(1, job.StepsDone);
        Assert.True(job.Steps[0].Done);

        Assert.Equal(new HandChange(1, 2, 2, 0), job.TakeHand(1, 2));
        Assert.Equal(1, job.StepsDone);
        Assert.Equal(0, job.Steps[1].Progress.TurnsIntoStep);
        Assert.Equal(2, job.Hand);
        Assert.Equal(1, job.Steps[0].Hand);
        Assert.Equal(2, job.Steps[1].Hand);
    }

    [Fact]
    public void ACheckpointKeepsASettledWatch()
    {
        var job = Fast();
        job.TakeHand(0, 1);
        Work(job, 0, 200);
        var watch = job.Steps[0].Watch;
        watch.See(Casing, 120, 40, Tps);
        Assert.Equal(DisturbanceChange.WentOff, watch.See(Casing, 200, 40, Tps));
        job.Steps[0].Progress.StartStepOver();

        Assert.Equal(new HandChange(1, 2, 1, 0), job.TakeHand(0, 2));
        Assert.Equal(DisturbancePhase.WentOff, watch.Phase);
        Assert.Equal(DisturbanceKind.CasingBinds, watch.Kind);
    }

    [Fact]
    public void InOtherHandsIsAboutTheTurns()
    {
        var job = Fast();
        job.TakeHand(0, 1);
        Assert.False(job.InOtherHands(0, 2));
        Work(job, 0, 1);
        Assert.True(job.InOtherHands(0, 2));
        Assert.False(job.InOtherHands(0, 1));
        Assert.False(job.InOtherHands(1, 2));
        Work(job, 0, Turns(0) - 1);
        Assert.True(job.Steps[0].Done);
        Assert.False(job.InOtherHands(0, 1));
        Assert.False(job.InOtherHands(0, 2));
    }

    [Fact]
    public void ADoneSiloChangesNoHand()
    {
        var job = Fast();
        for (var step = 0; step < 4; step++)
        {
            job.TakeHand(step, 1);
            Work(job, step, Turns(step));
        }

        Assert.Equal(4, job.StepsDone);
        Assert.True(job.Done);
        Assert.Equal(0b1111, job.DoneSteps);
        Assert.Null(job.TakeHand(3, 2));
        Assert.Equal(1, job.Hand);
        Assert.Equal(1, job.Steps[3].Hand);
    }

    [Fact]
    public void NoPlayerThrows()
    {
        var job = new SiloJob(Silo.Steps);
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHand(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHand(0, -1));
        Assert.Equal(0, job.Hand);
        Assert.Equal(0, job.Steps[0].Hand);
        Assert.Throws<ArgumentException>(() => new SiloJob([]));
        Assert.Throws<ArgumentException>(() => new SiloJob(null!));
    }

    [Fact]
    public void AfterTheCasingTheLockAndTheVesselAreAvailable()
    {
        var job = Fast(Silo.Before);
        Assert.True(job.Available(0));
        Assert.False(job.Available(1));
        Assert.False(job.Available(2));
        Assert.False(job.Available(3));

        Work(job, 0, Turns(0));
        Assert.False(job.Available(0));
        Assert.True(job.Available(1));
        Assert.True(job.Available(2));
        Assert.False(job.Available(3));
        Assert.Equal(0b0001, job.DoneSteps);
        Assert.Equal(1, job.StepsDone);

        Work(job, 1, Turns(1));
        Assert.False(job.Available(1));
        Assert.True(job.Available(2));
        Assert.False(job.Available(3));
        Assert.Equal(0b0011, job.DoneSteps);

        Work(job, 2, Turns(2));
        Assert.True(job.Available(3));
        Assert.Equal(0b0111, job.DoneSteps);
        Assert.Equal(3, job.StepsDone);
        Assert.False(job.Done);
    }

    [Fact]
    public void WithoutBeforeEachStepWaitsForTheOneBefore()
    {
        var job = Fast();
        Work(job, 0, Turns(0));
        Assert.True(job.Available(1));
        Assert.False(job.Available(2));
        Assert.False(job.Available(3));
        Work(job, 1, Turns(1));
        Assert.True(job.Available(2));
        Assert.False(job.Available(3));
    }

    [Fact]
    public void AssignGivesEachHolderItsOwnStep()
    {
        var job = CasingDone();
        Assert.Equal([(1, 1), (2, 2)], job.Assign([1, 2], [1, 2]));
        Assert.Equal([0, 1, 2, 0], job.Steps.Select(Keeper));

        Assert.Equal([(1, 1), (2, 2)], job.Assign([2, 1, 3], [3, 2, 1]));
        Assert.Equal([0, 1, 2, 0], job.Steps.Select(Keeper));
    }

    [Fact]
    public void AssignClearsTheKeepersFirst()
    {
        var job = CasingDone();
        job.Assign([1, 2], [1, 2]);
        Assert.Empty(job.Assign([], []));
        Assert.All(job.Steps, s => Assert.Empty(s.Keepers));
    }

    [Fact]
    public void AHandKeepsItsStepAgainstALowerId()
    {
        var job = CasingDone();
        job.TakeHand(1, 2);
        Work(job, 1, 50);
        Assert.Equal([(2, 1), (1, 2)], job.Assign([1, 2], [1, 2]));
        Assert.Equal(50, job.Steps[1].Progress.TurnsIntoStep);
    }

    [Fact]
    public void AHandKeepsOnlyOneStep()
    {
        var job = CasingDone();
        job.TakeHand(1, 2);
        job.TakeHand(2, 2);
        Assert.Equal([(2, 1), (1, 2)], job.Assign([1, 2], [1, 2]));
    }

    [Fact]
    public void AFreshStepBelongsToItsBeforeStepsHand()
    {
        var job = Fast();
        job.TakeHand(0, 2);
        Work(job, 0, Turns(0));
        Assert.Equal(0, job.Steps[1].Hand);
        Assert.Equal([(2, 1)], job.Assign([1, 2], [1, 2]));
        Assert.Equal([(2, 1)], job.Assign([1, 2], [1]));
        Assert.Equal(-1, job.StepFor(1, [2]));
        Assert.Equal(1, job.StepFor(1, []));
        Assert.Equal(1, job.ShownStep(2));

        var side = CasingDone();
        Assert.Equal([(1, 1), (2, 2)], side.Assign([2, 1], [2, 1]));
        Assert.Equal([(1, 1)], side.Assign([1], []));
    }

    [Fact]
    public void AHolderThatCannotWorkStillKeepsItsStep()
    {
        var job = Fast();
        job.TakeHand(0, 1);
        Assert.Equal([(1, 0)], job.Assign([1, 2], [2]));
        Assert.Empty(job.Steps[1].Keepers);
    }

    [Fact]
    public void AHandThatDoesNotHoldKeepsNothing()
    {
        var job = Fast();
        job.TakeHand(0, 1);
        Assert.Equal([(2, 0)], job.Assign([2], [2]));
    }

    [Fact]
    public void TheRunsHandComesFirst()
    {
        var job = CasingDone(9);
        Assert.Equal([(2, 1), (1, 2)], job.Assign([1], [1], first: 2));
        Assert.Equal([(1, 1), (2, 2)], job.Assign([1, 2], [1, 2], first: 1));
    }

    [Fact]
    public void TheRunsHandKeepsItsStepBeforeTheHolders()
    {
        var job = CasingDone();
        job.TakeHand(1, 2);
        Assert.Equal([(2, 1), (1, 2)], job.Assign([1, 2], [1], first: 2));
        Assert.Equal([(1, 0)], new SiloJob(Silo.Steps).Assign([], [], first: 1));
    }

    [Fact]
    public void TheOthersFollowTheRunsHandInAscendingId()
    {
        var job = CasingDone(9);
        Assert.Equal([(2, 1), (1, 2)], job.Assign([3, 1], [3, 1], first: 2));
    }

    [Fact]
    public void AKeeperTakesNoSecondStep()
    {
        var job = Fast([[], [], [], []]);
        job.TakeHand(0, 1);
        Assert.Equal([(1, 0), (2, 1)], job.Assign([1, 2], [1, 2]));
    }

    [Fact]
    public void NoListThrows()
    {
        var job = new SiloJob(Silo.Steps);
        Assert.Throws<ArgumentNullException>(() => job.Assign(null!, []));
        Assert.Throws<ArgumentNullException>(() => job.Assign([], null!));
        Assert.Throws<ArgumentNullException>(() => job.StepFor(1, null!));
    }

    [Fact]
    public void ADoneSiloAssignsNothing()
    {
        var job = new SiloJob([Silo.Steps[3]]);
        job.Steps[0].Progress.ChooseWay(WorkWay.Fast, Tps);
        Work(job, 0, Turns(3));
        Assert.True(job.Done);
        Assert.Empty(job.Assign([1], [1], first: 2));
    }

    [Fact]
    public void StepForTellsWithoutChanging()
    {
        var job = CasingDone();
        job.TakeHand(1, 1);
        job.Assign([1], [1]);
        Assert.Equal(2, job.StepFor(2, [1]));
        Assert.Equal(1, job.StepFor(2, []));
        Assert.Equal(1, job.StepFor(1, []));
        Assert.Equal(1, job.StepFor(1, [2]));
        Assert.Equal([0, 1, 0, 0], job.Steps.Select(Keeper));
        Assert.Equal(0, job.Steps[2].Hand);

        var casing = Fast();
        casing.TakeHand(0, 1);
        Assert.Equal(-1, casing.StepFor(2, [1]));
        Assert.Equal(0, casing.StepFor(2, [3]));
        Assert.Equal(0, casing.StepFor(1, [2]));

        var done = new SiloJob([Silo.Steps[3]]);
        done.Steps[0].Progress.ChooseWay(WorkWay.Fast, Tps);
        Work(done, 0, Turns(3));
        Assert.Equal(1, done.StepFor(2, []));
        for (var step = 1; step < 4; step++)
        {
            Work(job, step, Turns(step));
        }

        Assert.Equal(4, job.StepFor(2, []));
    }

    [Fact]
    public void StepForLetsAHigherHandKeepItsOwn()
    {
        var job = CasingDone();
        job.TakeHand(1, 3);
        Assert.Equal(2, job.StepFor(2, [3]));
        job.TakeHand(2, 2);
        Assert.Equal(2, job.StepFor(2, [3]));
        Assert.Equal(2, job.StepFor(2, [1, 3]));
    }

    [Fact]
    public void ShownStepIsKeptElseNextElseWaiting()
    {
        var job = CasingDone();
        job.TakeHand(1, 1);
        job.Assign([1], [1]);
        Assert.Equal(1, job.ShownStep(1));
        Assert.Equal(2, job.ShownStep(2));

        job.Assign([1, 2], [1, 2]);
        Assert.Equal(1, job.ShownStep(1));
        Assert.Equal(2, job.ShownStep(2));
        Assert.Equal(1, job.ShownStep(3));

        job.TakeHand(2, 2);
        job.Assign([1], [1]);
        Assert.Equal(2, job.ShownStep(2));
        Assert.Equal(2, job.ShownStep(3));

        for (var step = 1; step < 4; step++)
        {
            Work(job, step, Turns(step));
        }

        Assert.Equal(4, job.ShownStep(1));
    }

    [Fact]
    public void ShownStepPrefersTheStepItIsHandOf()
    {
        var job = CasingDone();
        job.TakeHand(2, 2);
        job.Assign([], []);
        Assert.Equal(2, job.ShownStep(2));
        Assert.Equal(1, job.ShownStep(3));
    }

    [Fact]
    public void AFreshStepIsTakenAfterItsBeforeStepsHand()
    {
        var job = CasingDone();
        Assert.Equal(new HandChange(1, 2, 3, 0), job.TakeHand(2, 2));
        Assert.Equal(2, job.Hand);
        Assert.Null(job.TakeHand(1, 1));
        Assert.Equal(1, job.Hand);
        Assert.Equal(1, job.Steps[1].Hand);
        Assert.Null(job.TakeHand(1, 1));

        Work(job, 1, Turns(1));
        Work(job, 2, Turns(2));
        Assert.Equal(new HandChange(2, 3, 4, 0), job.TakeHand(3, 3));
    }

    [Fact]
    public void ABadBeforeThrows()
    {
        Assert.Throws<ArgumentException>(() => new SiloJob(Silo.Steps, [[], [0], [0]]));
        Assert.Throws<ArgumentException>(() => new SiloJob(Silo.Steps, [[], [0], [0], [1, 2], [3]]));
        Assert.Throws<ArgumentException>(() => new SiloJob(Silo.Steps, [[], [1], [0], [1, 2]]));
        Assert.Throws<ArgumentException>(() => new SiloJob(Silo.Steps, [[], [0], [0], [1, 3]]));
        Assert.Throws<ArgumentException>(() => new SiloJob(Silo.Steps, [[], [0], [-1], [1, 2]]));
        Assert.Throws<ArgumentException>(() => new SiloJob(Silo.Steps, [[0], [0], [0], [1, 2]]));
        Assert.Throws<ArgumentException>(() => new SiloJob(Silo.Steps, [[], null!, [0], [1, 2]]));
        var free = new SiloJob(Silo.Steps, [[], [], [], []]);
        Assert.All(free.Steps, s => Assert.True(free.Available(s.Index)));
    }

    [Fact]
    public void OnlyTheLiftNeedsTwoWithTwoHands()
    {
        Assert.Equal([1, 1, 1, 2], new SiloJob(Silo.Steps, Silo.Before, twoHands: true).Steps.Select(s => s.Needs));
        Assert.Equal([1, 1, 1, 1], new SiloJob(Silo.Steps, Silo.Before).Steps.Select(s => s.Needs));
    }

    [Fact]
    public void TheLiftHasRoomForTwo()
    {
        var job = LiftNext();
        Assert.Equal([(1, 3), (2, 3)], job.Assign([1, 2], [1, 2]));
        Assert.Equal([1, 2], job.Steps[3].Keepers);
        Assert.Equal([(1, 3), (2, 3)], job.Assign([2, 1, 3], [3, 2, 1]));
        Assert.Equal([1, 2], job.Steps[3].Keepers);
        Assert.Equal(3, job.ShownStep(2));
        Assert.Equal(3, job.ShownStep(3));
        Assert.Equal(3, job.StepFor(3, [1, 2]));

        var one = LiftNext(twoHands: false);
        Assert.Equal([(1, 3)], one.Assign([1, 2], [1, 2]));
        Assert.Equal([1], one.Steps[3].Keepers);
        Assert.Equal(-1, one.StepFor(2, [1]));
    }

    [Fact]
    public void ALoneHolderKeepsTheLift()
    {
        var job = LiftNext();
        Assert.Equal([(1, 3)], job.Assign([1], [1]));
        Assert.Equal([1], job.Steps[3].Keepers);
        Assert.Equal(3, job.ShownStep(1));
    }

    [Fact]
    public void TheSecondHandKeepsTheLift()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Assert.Equal([(2, 3)], job.Assign([2], []));
        Assert.Equal([(2, 3)], job.Assign([2, 3], []));
        Assert.Equal([(1, 3), (2, 3)], job.Assign([1, 2, 3], [1, 2, 3]));
        Assert.Equal([(2, 3), (3, 3)], job.Assign([2, 3], [2, 3]));
        Assert.Equal(3, job.StepFor(2, [1, 3]));
        Assert.Equal(-1, job.StepFor(3, [1, 2]));
    }

    [Fact]
    public void TwoNewHandsAreListed()
    {
        var job = LiftNext(vesselHand: 2);
        Assert.Equal([new HandChange(2, 1, 4, 0)], job.TakeHands(3, 1, 2));
        Assert.Equal(1, job.Steps[3].Hand);
        Assert.Equal(2, job.Steps[3].SecondHand);
        Assert.Equal(1, job.Hand);
        Assert.Empty(job.TakeHands(3, 1, 2));
    }

    [Fact]
    public void OneReplacedHandKeepsTheProgress()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Work(job, 3, 50);
        Assert.Equal([new HandChange(2, 3, 4, 0)], job.TakeHands(3, 1, 3));
        Assert.Equal(50, job.Steps[3].Progress.TurnsIntoStep);
        Assert.Equal(1, job.Steps[3].Hand);
        Assert.Equal(3, job.Steps[3].SecondHand);

        Assert.Equal([new HandChange(1, 2, 4, 0)], job.TakeHands(3, 2, 3));
        Assert.Equal(50, job.Steps[3].Progress.TurnsIntoStep);
        Assert.Equal(2, job.Steps[3].Hand);
        Assert.Equal(3, job.Steps[3].SecondHand);
        Assert.Equal(2, job.Hand);
    }

    [Fact]
    public void BothReplacedDoTheLiftOver()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Work(job, 3, 50);
        Assert.Equal([new HandChange(1, 3, 4, 50), new HandChange(2, 4, 4, 0)], job.TakeHands(3, 3, 4));
        Assert.Equal(0, job.Steps[3].Progress.TurnsIntoStep);
        Assert.Equal(3, job.Steps[3].Hand);
        Assert.Equal(4, job.Steps[3].SecondHand);
        Assert.Equal(3, job.Hand);
    }

    [Fact]
    public void BothReplacedAtTheStartLoseNothing()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Assert.Equal([new HandChange(1, 3, 4, 0), new HandChange(2, 4, 4, 0)], job.TakeHands(3, 3, 4));
    }

    [Fact]
    public void BothReplacedStartTheWatchOver()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Work(job, 3, 120);
        var watch = job.Steps[3].Watch;
        watch.See(Casing, 120, 40, Tps);
        Assert.Equal(DisturbancePhase.Counting, watch.Phase);
        job.TakeHands(3, 1, 3);
        Assert.Equal(DisturbancePhase.Counting, watch.Phase);
        job.TakeHands(3, 4, 5);
        Assert.Equal(DisturbancePhase.Ahead, watch.Phase);
    }

    [Fact]
    public void ASecondHandJoining()
    {
        var job = LiftNext();
        Assert.Empty(job.TakeHands(3, 1));
        Assert.Equal(1, job.Steps[3].Hand);
        Assert.Equal(0, job.Steps[3].SecondHand);
        Assert.Equal([new HandChange(1, 2, 4, 0, Beside: true)], job.TakeHands(3, 1, 2));
        Assert.Equal(2, job.Steps[3].SecondHand);

        var lone = LiftNext();
        lone.TakeHands(3, 2);
        Assert.Equal([new HandChange(2, 1, 4, 0, Beside: true)], lone.TakeHands(3, 1, 2));
        Assert.Equal(1, lone.Steps[3].Hand);
        Assert.Equal(2, lone.Steps[3].SecondHand);
    }

    [Fact]
    public void ANewcomerWithNoHandStayingFollowsTheBeforeStep()
    {
        var job = LiftNext(vesselHand: 5);
        job.TakeHands(3, 1);
        Assert.Equal([new HandChange(1, 3, 4, 0), new HandChange(1, 4, 4, 0)], job.TakeHands(3, 3, 4));
        Assert.Equal([new HandChange(4, 5, 4, 0)], job.TakeHands(3, 3, 5));

        // A step with no hand yet: both newcomers follow its before-step's hand.
        var fresh = LiftNext(vesselHand: 5);
        Assert.Equal([new HandChange(5, 3, 4, 0), new HandChange(5, 4, 4, 0)], fresh.TakeHands(3, 3, 4));
    }

    [Fact]
    public void TheSecondHandIsNoOtherHand()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Work(job, 3, 50);
        Assert.False(job.InOtherHands(3, 1));
        Assert.False(job.InOtherHands(3, 2));
        Assert.True(job.InOtherHands(3, 3));
    }

    [Fact]
    public void ALoneKeeperBecomesTheHandOnlyOfAHandlessStep()
    {
        var job = LiftNext();
        Assert.Equal([new HandChange(1, 2, 4, 0)], job.TakeHands(3, 2));
        Assert.Equal(2, job.Steps[3].Hand);
        Assert.Equal(2, job.Hand);
        Work(job, 3, 50);
        Assert.Empty(job.TakeHands(3, 3));
        Assert.Equal(2, job.Steps[3].Hand);
        Assert.Equal(0, job.Steps[3].SecondHand);
        Assert.Equal(50, job.Steps[3].Progress.TurnsIntoStep);
        Assert.Equal(2, job.Hand);
    }

    [Fact]
    public void TakeHandsOfADoneStepChangesNothing()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Work(job, 3, Turns(3));
        Assert.True(job.Done);
        Assert.Empty(job.TakeHands(3, 3, 4));
        Assert.Equal(1, job.Steps[3].Hand);
        Assert.Equal(2, job.Steps[3].SecondHand);
        Assert.Empty(LiftNext().TakeHands(2, 3, 4));
        Assert.Equal(1, job.Hand);
    }

    [Fact]
    public void BadHandsThrow()
    {
        var job = LiftNext();
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHands(3, 0, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHands(3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHands(3, 2, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHands(3, 2, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => job.TakeHands(3, 1, -1));
        Assert.Equal(0, job.Steps[3].Hand);
        Assert.Equal(0, job.Steps[3].SecondHand);
    }

    [Fact]
    public void TwoHandsOnAStepWithNoBeforeStepComeFromNoOne()
    {
        var job = Fast(Silo.Before, twoHands: true);
        Assert.Equal([new HandChange(0, 1, 1, 0), new HandChange(0, 2, 1, 0)], job.TakeHands(0, 1, 2));
    }

    [Fact]
    public void BothReplacedAtACheckpointKeepASettledWatch()
    {
        var job = LiftNext();
        job.TakeHands(3, 1, 2);
        Work(job, 3, 160);
        var watch = job.Steps[3].Watch;
        watch.See(Casing, 120, 40, Tps);
        Assert.Equal(DisturbanceChange.WentOff, watch.See(Casing, 200, 40, Tps));
        job.Steps[3].Progress.StartStepOver();

        Assert.Equal([new HandChange(1, 3, 4, 0), new HandChange(2, 4, 4, 0)], job.TakeHands(3, 3, 4));
        Assert.Equal(DisturbancePhase.WentOff, watch.Phase);
        Assert.Equal(DisturbanceKind.CasingBinds, watch.Kind);
    }

    [Fact]
    public void ARestoredJobHasItsStepsDoneAndNoHand()
    {
        var job = new SiloJob(Silo.Steps, Silo.Before);
        job.Restore([0, 2]);
        Assert.Equal([0, 2], job.DoneIndexes);
        Assert.Equal(2, job.StepsDone);
        Assert.Equal(0b0101, job.DoneSteps);
        Assert.Equal(0, job.Hand);
        Assert.All(job.Steps, s => Assert.Equal(0, s.Hand));
        Assert.All(job.Steps, s => Assert.Equal(0, s.SecondHand));
        Assert.All(job.Steps, s => Assert.Empty(s.Keepers));
        Assert.All(job.Steps, s => Assert.Equal(0, s.Progress.TurnsIntoStep));
        Assert.True(job.Available(1));
        Assert.False(job.Available(3));
        Assert.False(job.Done);
        Assert.Equal(2, job.TakeHand(1, 5)!.Value.Step);

        var all = new SiloJob(Silo.Steps, Silo.Before);
        all.Restore([0, 1, 2, 3]);
        Assert.True(all.Done);
        Assert.Equal([0, 1, 2, 3], all.DoneIndexes);
        Assert.Empty(new SiloJob(Silo.Steps, Silo.Before).DoneIndexes);
    }

    [Fact]
    public void ARestoreAcceptsAnyOrderOfTheNames()
    {
        var job = new SiloJob(Silo.Steps, Silo.Before);
        job.Restore([2, 0]);
        Assert.Equal([0, 2], job.DoneIndexes);
    }

    [Fact]
    public void ARestoreThatDoesNotFitThrows()
    {
        int[][] bad = [[4], [-1], [0, 0], [1], [0, 3]];
        foreach (var done in bad)
        {
            var job = new SiloJob(Silo.Steps, Silo.Before);
            Assert.False(job.CanRestore(done));
            ThrowAssert.Named("done", Assert.Throws<ArgumentException>(() => job.Restore(done)));
            Assert.Equal(0, job.StepsDone);
        }

        var worked = new SiloJob(Silo.Steps, Silo.Before);
        worked.Restore([0]);
        Assert.False(worked.CanRestore([0]));
        ThrowAssert.Named("done", Assert.Throws<ArgumentException>(() => worked.Restore([0, 1])));
        Assert.Equal([0], worked.DoneIndexes);

        var fresh = new SiloJob(Silo.Steps, Silo.Before);
        Assert.All(new int[][] { [], [0], [0, 1], [0, 1, 2, 3] }, d => Assert.True(fresh.CanRestore(d)));
        ThrowAssert.Named("done", Assert.Throws<ArgumentNullException>(() => fresh.Restore(null!)));
        ThrowAssert.Named("done", Assert.Throws<ArgumentNullException>(() => fresh.CanRestore(null!)));
    }

    [Fact]
    public void ARestoreClearsTheHandsAndKeepersOfAJobWithNoStepDone()
    {
        var job = new SiloJob(Silo.Steps, Silo.Before);
        job.TakeHand(0, 3);
        job.Assign([3], [3]);
        Assert.Equal(3, job.Hand);
        Assert.Equal([3], job.Steps[0].Keepers);

        job.Restore([0]);

        Assert.Equal(0, job.Hand);
        Assert.All(job.Steps, s => Assert.Equal(0, s.Hand));
        Assert.All(job.Steps, s => Assert.Equal(0, s.SecondHand));
        Assert.All(job.Steps, s => Assert.Empty(s.Keepers));
        var change = job.TakeHand(1, 5)!.Value;
        Assert.Equal(0, change.From);
        Assert.Equal(2, change.Step);
    }

    [Fact]
    public void ARestoreDoesAHalfStepOver()
    {
        var job = Fast();
        job.TakeHand(0, 1);
        Work(job, 0, 5);
        job.Steps[1].Progress.WorkOneTurn(Tps);
        var watch = job.Steps[1].Watch;
        watch.See(Casing, 120, 40, Tps);
        Assert.Equal(DisturbancePhase.Counting, watch.Phase);

        job.Restore([0]);

        Assert.All(job.Steps, s => Assert.Equal(0, s.Progress.TurnsIntoStep));
        Assert.Equal(DisturbancePhase.Ahead, watch.Phase);
        Assert.Equal(DisturbanceKind.None, watch.Kind);
        Assert.Equal([0], job.DoneIndexes);
    }
}
