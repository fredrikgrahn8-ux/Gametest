using Gametest.Logic.Work;

namespace Gametest.Rules.Sounds;

/// <summary>The work at the silo: the torch, the lock, the bolts and the lift, as loud as the rules say the step is.</summary>
public sealed class WorkSounds
{
    /// <summary>What a tick, an answer and a hinge give off: no more than the quietest honest work.</summary>
    public const int SmallStrength = 10;

    private const int Casing = 0;
    private const int Lock = 1;
    private const int Vessel = 2;
    private const int Lift = 3;

    private double _nextTick;
    private double _nextBolt;
    private double _nextBind;
    private int _bolts;

    /// <summary>How long until the lock's next tick: a second at first, and a seventh of one at the end.</summary>
    /// <param name="secondsLeft">The seconds left of the count.</param>
    /// <returns>The seconds between two ticks.</returns>
    public static double TickEvery(double secondsLeft) =>
        0.14 + (0.86 * Math.Clamp(secondsLeft / Disturbances.CountdownSeconds, 0, 1));

    /// <summary>The loops of the own work and of the other hand's.</summary>
    /// <param name="seen">What the client knows.</param>
    /// <returns>The loops.</returns>
    public static IEnumerable<SoundLayer> Loops(SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        if (seen.Work is not { } work)
        {
            yield break;
        }

        // A voice plays the recording that it was begun with for as long as the key runs on, so each recording has a key of its own.
        if (work.Working && LoopOf(work.Job, work.Step) is { } own && Heard(seen, work, StrengthOf(work.Job, work.Step, work.Way)) is { } heard)
        {
            yield return At(own, heard, seen, work.Place, PitchOf(work.Way), $"work-{own}");
        }

        // The other hand's window plays its own work. Which way the other works in is not told, so it is played as the safe one.
        for (var step = 0; step < Silo.Steps.Count && !seen.OtherPlaysItsOwn; step++)
        {
            if ((work.Others & (1 << step)) != 0
                && LoopOf(work.Job, step) is { } other
                && Heard(seen, work, StrengthOf(work.Job, step, WorkWay.Safe)) is { } theirs)
            {
                yield return At(other, theirs, seen, work.Place, 0.97, $"work-other-{step}");
            }
        }
    }

    /// <summary>What begins now in the work.</summary>
    /// <param name="before">The last look.</param>
    /// <param name="seen">What the client knows now.</param>
    /// <param name="seconds">How long since the last look.</param>
    /// <returns>What begins now.</returns>
    public IReadOnlyList<SoundLayer> Blows(SoundSeen before, SoundSeen seen, double seconds)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(seen);
        if (seen.Work is not { } work)
        {
            return [];
        }

        var was = before.Work ?? work with { Working = false, LockSeconds = null, Binds = false, Answered = false };
        return
        [
            .. Begun(was, work, seen),
            .. Finished(was, work, seen),
            .. Bolts(work, seen, seconds),
            .. Counting(was, work, seen, seconds),
        ];
    }

    private static int StrengthOf(JobKind job, int step, WorkWay way)
    {
        var steps = job == JobKind.Repair ? LockRepair.Steps : Silo.Steps;
        return step >= 0 && step < steps.Count ? steps[step].In(way).Sound : 0;
    }

    private static Sound? LoopOf(JobKind job, int step) => (job, step) switch
    {
        (JobKind.Repair, _) => Sound.Repair,
        (_, Casing) => Sound.TorchBurn,
        (_, Lock) => Sound.BreachTool,
        (_, Lift) => Sound.LiftStrain,
        _ => null,
    };

    private static double PitchOf(WorkWay way) => way switch
    {
        WorkWay.Fast => 1.08,
        WorkWay.Quiet => 0.92,
        _ => 1,
    };

    private static double? Heard(SoundSeen seen, SiloHeard work, int strength) =>
        Loudness.At(Loudness.ReachMetres(strength, seen.Conditions), work.Place.Metres);

    private static SoundLayer At(Sound sound, double lufs, SoundSeen seen, SoundPlace place, double pitch = 1, string key = "") =>
        new(sound, lufs, place, pitch, Air.CutoffHz(place.Metres, seen.Weather), key.Length > 0 ? 0 : Air.DelayMs(place.Metres), key);

    // The torch is lit and put out; the yoke is swung aside before the bolts.
    private static IEnumerable<SoundLayer> Begun(SiloHeard was, SiloHeard now, SoundSeen seen)
    {
        var step = now.Working ? now.Step : was.Step;
        if (now.Job != JobKind.Breaching || was.Working == now.Working || step is not (Casing or Vessel)
            || Heard(seen, now, StrengthOf(now.Job, step, now.Way)) is not { } heard)
        {
            yield break;
        }

        if (step == Vessel)
        {
            if (now.Working)
            {
                yield return At(Sound.Yoke, heard, seen, now.Place);
            }
        }
        else
        {
            yield return At(now.Working ? Sound.TorchLight : Sound.TorchOut, heard + 1, seen, now.Place);
        }
    }

    // What a finished step leaves to be heard: the hatch swings, the lock gives, the tank comes loose, the load is set down.
    private static IEnumerable<SoundLayer> Finished(SiloHeard was, SiloHeard now, SoundSeen seen)
    {
        var done = was.Job == now.Job ? now.Done & ~was.Done : 0;
        for (var step = 0; step < Silo.Steps.Count; step++)
        {
            if ((done & (1 << step)) == 0)
            {
                continue;
            }

            var sound = (now.Job, step) switch
            {
                (JobKind.Repair, _) or (_, Lock) => Sound.LockAnswer,
                (_, Casing) => Sound.Hatch,
                (_, Vessel) => Sound.TankLoose,
                _ => Sound.SetDown,
            };
            // The step's own way when it was the player's; the safe one, which says nothing, when it was another's.
            var way = was.Step == step ? was.Way : WorkWay.Safe;
            if (Heard(seen, now, StrengthOf(now.Job, step, way)) is { } heard)
            {
                yield return At(sound, heard + 4, seen, now.Place);
            }
        }
    }

    private IEnumerable<SoundLayer> Bolts(SiloHeard now, SoundSeen seen, double seconds)
    {
        var own = now.Working && now.Step == Vessel;
        var way = own ? now.Way : WorkWay.Safe;
        var another = (now.Others & (1 << Vessel)) != 0 && !seen.OtherPlaysItsOwn;
        if (now.Job != JobKind.Breaching || !(own || another) || Heard(seen, now, StrengthOf(now.Job, Vessel, way)) is not { } heard)
        {
            _nextBolt = 1.4;
            yield break;
        }

        _nextBolt -= seconds;
        if (_nextBolt > 0)
        {
            yield break;
        }

        _bolts++;
        _nextBolt = (way == WorkWay.Fast ? 0.9 : way == WorkWay.Quiet ? 3.2 : 1.8) * (1 + (0.2 * Math.Sin(_bolts * 1.9)));
        yield return At(Sound.Bolt, heard, seen, now.Place, PitchOf(way));
        if (_bolts % 4 == 0)
        {
            yield return At(Sound.BoltDrop, heard - 4, seen, now.Place) with { DelayMs = Air.DelayMs(now.Place.Metres) + 650 };
        }
    }

    private IEnumerable<SoundLayer> Counting(SiloHeard was, SiloHeard now, SoundSeen seen, double seconds)
    {
        if (Heard(seen, now, SmallStrength) is not { } small)
        {
            yield break;
        }

        if (now.Answered && !was.Answered)
        {
            yield return At(Sound.LockAnswer, small + 4, seen, now.Place);
        }

        _nextTick = now.LockSeconds is null ? 0 : _nextTick - seconds;
        if (now.LockSeconds is { } left && _nextTick <= 0)
        {
            _nextTick = TickEvery(left);
            yield return At(Sound.LockTick, small - 2 + (4 * (1 - Math.Clamp(left / Disturbances.CountdownSeconds, 0, 1))), seen, now.Place);
        }

        _nextBind = now.Binds ? _nextBind - seconds : 0;
        if (now.Binds && _nextBind <= 0)
        {
            _nextBind = 2.3;
            yield return At(Sound.TorchBind, (Heard(seen, now, StrengthOf(now.Job, now.Step, now.Way)) ?? small) + 1, seen, now.Place);
        }
    }
}
