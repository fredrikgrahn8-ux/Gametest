using Gametest.Logic.Work;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class SiloSoundsTests
{
    private static readonly SoundPlace AtSilo = new(3, 4);

    // What every member is told of the silo in its first turn, whether it has a hand in the job or not.
    private static readonly JobNow Untouched = new(0, 0, false, 0, Step: 0, DoneSteps: 0, Carried: 0);

    private static readonly JobNow LockCounts = new(
        1, 160, true, 0, (byte)WorkWay.Fast, Disturbance: (byte)DisturbanceKind.LockCountdown, DisturbancePhase: (byte)DisturbancePhase.Counting, OthersOn: 4, Step: 1, DoneSteps: 1);

    private static readonly SiloTold Told = new() { Place = AtSilo, Job = Untouched };

    [Fact]
    public void WhoWorksHearsTheWorkTheLockAndTheAlarmFromTheSilo()
    {
        var heard = SiloSounds.Of(Told with { Job = LockCounts })!;

        Assert.Equal((AtSilo, JobKind.Breaching, 1, WorkWay.Fast), (heard.Place, heard.Job, heard.Step, heard.Way));
        Assert.Equal((true, 1, 4, false, false, false), (heard.Working, heard.Done, heard.Others, heard.Binds, heard.Answered, heard.Alarm));
        Assert.True(SiloSounds.Of(Told with { Job = LockCounts with { Alarm = true } })!.Alarm);
    }

    [Fact]
    public void TheLocksSecondsAreCountedOnWhileOneWorksAndNoFurtherThanToTheAlarm()
    {
        double? Left(JobNow job, long ageMs) => SiloSounds.Of(Told with { Job = job, JobAgeMs = ageMs })!.LockSeconds;

        // Fast, the lock counts from half way through its 30 seconds; here it is 16 seconds in.
        Assert.Equal(Disturbances.CountdownSeconds - 1, Left(LockCounts, 0));
        Assert.Equal(Disturbances.CountdownSeconds - 3.5, Left(LockCounts, 2_500));
        Assert.Equal(0, Left(LockCounts, 60_000));
        Assert.Equal(Disturbances.CountdownSeconds - 1, Left(LockCounts with { Working = false }, 60_000));
        Assert.Null(Left(LockCounts with { DisturbanceElsewhere = true }, 0));
        Assert.Null(Left(LockCounts with { DisturbancePhase = (byte)DisturbancePhase.Answered }, 0));
    }

    [Fact]
    public void NothingIsHeardOfASiloThatIsNotThereOrIsTooFarAway()
    {
        Assert.Null(SiloSounds.Of(Told with { Place = null }));
        Assert.Null(SiloSounds.Of(Told with { Place = new SoundPlace(SiloSounds.HeardMetres + 1, 0) }));
        Assert.Equal(new SiloHeard { Place = AtSilo }, SiloSounds.Of(Told with { Job = null }));
    }
}
