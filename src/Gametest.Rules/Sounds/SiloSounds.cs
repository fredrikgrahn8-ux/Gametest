using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Sounds;

/// <summary>
/// What the server has told a window of the silo, and what else bears on what is heard of it. All of it must be told: what is left out
/// is not missed by anyone but the player, who hears nothing.
/// </summary>
public sealed record SiloTold
{
    /// <summary>Whether there is a line to the server.</summary>
    public required bool IsUp { get; init; }

    /// <summary>How long ago the world was last heard of, in milliseconds.</summary>
    public required long SilentMs { get; init; }

    /// <summary>Where the silo is; null when the world has none.</summary>
    public required SoundPlace? Place { get; init; }

    /// <summary>The newest job the server told, or null.</summary>
    public required JobNow? Job { get; init; }

    /// <summary>How long ago it came, in milliseconds.</summary>
    public required long JobAgeMs { get; init; }

    /// <summary>Roughly where the server says that an alarm is heard from now; null for none.</summary>
    public required SoundPlace? AlarmFrom { get; init; }
}

/// <summary>What is heard of the silo, from what the server has told of it.</summary>
public static class SiloSounds
{
    /// <summary>No sound of the silo carries farther than this.</summary>
    public const double HeardMetres = 4600;

    private const double TurnsPerSecond = 1000.0 / TurnClock.TurnMilliseconds;

    /// <summary>What is heard of the silo now.</summary>
    /// <param name="told">What the server has told.</param>
    /// <returns>The silo for the ear, or null when nothing of it is heard.</returns>
    public static SiloHeard? Of(SiloTold told)
    {
        ArgumentNullException.ThrowIfNull(told);

        // How the work and the alarm go on when the server is not heard of, no one knows: from the same moment as the screen says so,
        // they are silent.
        var goesOn = told is { IsUp: true, SilentMs: < GameSays.SilentFromMs };

        // Where no silo is known of there is only what the server says of the alarm, and that is rough.
        if (told.Place is not { } place)
        {
            return goesOn && told.AlarmFrom is { } from ? new SiloHeard { Place = from, Alarm = true } : null;
        }

        if (place.Metres > HeardMetres)
        {
            return null;
        }

        // The one who works the step is told of the alarm with the job, and everybody within hearing that they hear it: it is one and
        // the same alarm, and it hangs on the silo.
        var alarm = goesOn && told.AlarmFrom is not null;
        if (told.Job is not { } job)
        {
            return new SiloHeard { Place = place, Alarm = alarm };
        }

        var phase = (DisturbancePhase)job.DisturbancePhase;
        var counts = goesOn && phase == DisturbancePhase.Counting && !job.DisturbanceElsewhere;
        var kind = (DisturbanceKind)job.Disturbance;
        return new SiloHeard
        {
            Place = place,
            Job = job.Job == 1 ? JobKind.Repair : JobKind.Breaching,
            Step = JobText.StepOf(job),
            Way = WayOf(job),
            Working = goesOn && job.Working,
            Done = JobText.DoneOf(job),
            Others = goesOn ? job.OthersOn : 0,
            LockSeconds = counts && kind == DisturbanceKind.LockCountdown ? SecondsLeft(job, told.JobAgeMs) : null,
            Binds = counts && kind == DisturbanceKind.CasingBinds,
            Answered = phase == DisturbancePhase.Answered,
            Alarm = alarm || (goesOn && job.Alarm),
        };
    }

    private static WorkWay WayOf(JobNow job) => WorkWays.IsWay(job.Way) ? (WorkWay)job.Way : WorkWay.Safe;

    private static double SecondsLeft(JobNow job, long ageMs)
    {
        var step = JobText.StepOf(job);
        var way = WayOf(job);
        var steps = job.Job == 1 ? LockRepair.Steps : Silo.Steps;
        var disturbance = job.Job == 1 ? Disturbances.ForLockRepair(step, way) : Disturbances.ForSilo(step, way);
        if (disturbance is null || step >= steps.Count)
        {
            return Disturbances.CountdownSeconds;
        }

        var end = disturbance.EndTurn(steps[step].In(way).Seconds, (int)TurnsPerSecond) / TurnsPerSecond;
        var since = job.Working ? ageMs / 1000.0 : 0;
        return Math.Max(0, end - (job.TurnsIntoStep / TurnsPerSecond) - since);
    }
}
