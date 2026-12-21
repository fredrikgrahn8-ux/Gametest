using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class SiloJobTests
{
    private const int Tps = 10;

    private static readonly Disturbance Casing = Disturbances.ForSilo(0, WorkWay.Fast)!;

    private static SiloJob Fast(IReadOnlyList<IReadOnlyList<int>>? before = null)
    {
        var job = new SiloJob(Silo.Steps, before);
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
        Assert.All(job.Steps, s => Assert.Equal(0, s.Keeper));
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
        Assert.Equal([0, 1, 2, 0], job.Steps.Select(s => s.Keeper));

        Assert.Equal([(1, 1), (2, 2)], job.Assign([2, 1, 3], [3, 2, 1]));
        Assert.Equal([0, 1, 2, 0], job.Steps.Select(s => s.Keeper));
    }

    [Fact]
    public void AssignClearsTheKeepersFirst()
    {
        var job = CasingDone();
        job.Assign([1, 2], [1, 2]);
        Assert.Empty(job.Assign([], []));
        Assert.All(job.Steps, s => Assert.Equal(0, s.Keeper));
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
        Assert.Equal(0, job.Steps[1].Keeper);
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
        Assert.Equal([0, 1, 0, 0], job.Steps.Select(s => s.Keeper));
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
}
