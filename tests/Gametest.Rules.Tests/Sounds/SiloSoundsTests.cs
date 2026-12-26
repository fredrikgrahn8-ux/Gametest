using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Hearing;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class SiloSoundsTests
{
    private static readonly SoundPlace AtSilo = new(3, 4);

    // All from beside one to 375 m is told as 250.
    private static readonly SoundPlace Roughly = new(0, 250);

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

    // The server tells who hears an alarm only roughly from where, and everybody of a job, also of one that is not theirs.
    [Fact]
    public void WhoIsToldThatAnAlarmIsHeardHearsItFromTheSilo()
    {
        var heard = SiloSounds.Of(Told with { AlarmFrom = Roughly })!;

        Assert.True(heard.Alarm);
        Assert.Equal(AtSilo, heard.Place);
        Assert.Equal(heard, SiloSounds.Of(Told with { Job = null, AlarmFrom = Roughly }));
        Assert.False(SiloSounds.Of(Told)!.Alarm);
    }

    [Fact]
    public void WhoHearsTheAlarmHearsTheOwnWorkBesideIt()
    {
        var vessel = LockCounts with { Step = 2, OthersOn = 2, DisturbanceElsewhere = true };

        Assert.Equal(SiloSounds.Of(Told with { Job = vessel })! with { Alarm = true }, SiloSounds.Of(Told with { Job = vessel, AlarmFrom = Roughly }));
    }

    [Fact]
    public void WhoWorksIsToldOfTheAlarmTwiceAndHearsItOnce()
    {
        var own = Told with { Job = LockCounts with { DisturbancePhase = (byte)DisturbancePhase.WentOff, Alarm = true } };

        Assert.Equal(SiloSounds.Of(own), SiloSounds.Of(own with { AlarmFrom = Roughly }));
        Assert.Single(Hear(own with { AlarmFrom = Roughly }).Loops, l => l.Key == "alarm");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(100)]
    [InlineData(1_000)]
    public void TheAlarmIsAsLoudForTheOneWhoHearsItAsForTheOneWhoWorks(double metres)
    {
        var at = Told with { Place = new SoundPlace(0, metres) };
        double Alarm(SiloTold told) => Hear(told).Loops.Single(l => l.Key == "alarm").Lufs;

        Assert.Equal(Alarm(at with { Job = Untouched with { Alarm = true } }), Alarm(at with { AlarmFrom = Roughly }));
        Assert.True(Alarm(at with { AlarmFrom = Roughly }) > Alarm(at with { AlarmFrom = Roughly, Place = new SoundPlace(0, metres * 2) }) + 2);
    }

    [Fact]
    public void AnAlarmInAWorldWithNoSiloIsHeardFromWhereItIsSaidToBe() =>
        Assert.Equal(new SiloHeard { Place = Roughly, Alarm = true }, SiloSounds.Of(Told with { Place = null, AlarmFrom = Roughly }));

    // The whole way from the server to the ear: the one works and lets the lock count to its end, the other stands by with a hand in nothing.
    [Fact]
    public void TheTwoAtTheSiloHearTheAlarmFromTheSameTurnToTheSame()
    {
        var cell = new Cell { Silo = true, Disturbs = true, SideBySide = true, TakesOre = true, SiloNumbers = new SiloNumbers(30, 1) };
        cell.Join(1, new State(Silo.XCm, 0, 0), "abc");
        cell.Join(2, new State(Silo.XCm + 250, 0, 0), "abc");
        var jobs = new Dictionary<int, JobNow>();
        var ears = new Dictionary<int, HeardSounds> { [1] = new(), [2] = new() };
        var heard = new Dictionary<int, List<uint>> { [1] = [], [2] = [] };
        for (var turn = 1u; turn <= 1_400; turn++)
        {
            cell.Update(1, PlayerState.Of(turn, new State(Silo.XCm, 0, 0), false, true, (byte)WorkWay.Fast));
            foreach (var (id, job) in cell.Work(turn))
            {
                jobs[id] = job;
            }

            cell.Tick(turn);
            cell.FinishMoves(turn);
            foreach (var (id, message) in cell.HeardToSend(turn))
            {
                ears[id].Take(message, turn * TurnClock.TurnMilliseconds);
            }

            foreach (var (id, turns) in heard)
            {
                var from = ears[id].AlarmNow(turn * TurnClock.TurnMilliseconds) is null ? (SoundPlace?)null : Roughly;
                if (SiloSounds.Of(Told with { Job = jobs[id], AlarmFrom = from })!.Alarm)
                {
                    turns.Add(turn);
                }
            }
        }

        Assert.False(jobs[2].Alarm);
        Assert.Equal(650u, heard[1][0]);
        Assert.InRange(heard[1].Count, Disturbances.AlarmSeconds * 10, (Disturbances.AlarmSeconds * 10) + 5);
        Assert.Equal(heard[1], heard[2]);
    }

    private static SoundFrame Hear(SiloTold told) => new Soundscape().Hear(new SoundSeen { Work = SiloSounds.Of(told) });
}
