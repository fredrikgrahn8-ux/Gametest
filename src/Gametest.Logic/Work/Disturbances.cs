using Gametest.Logic.Things;

namespace Gametest.Logic.Work;

/// <summary>
/// The table of disturbances: the AI's first draft. The casing of the silo's first step binds on the cut a quarter
/// through the step in the fast and the safe way when its wall is thick enough, and unanswered the step is done over;
/// the lock of the second step counts down to an alarm, half way through the step in the fast and the safe way, unless
/// the lock is worn past the alarm.
/// </summary>
public static class Disturbances
{
    /// <summary>How long a disturbance counts, in seconds.</summary>
    public const int CountdownSeconds = 10;

    /// <summary>How long an alarm sounds, in seconds.</summary>
    public const int AlarmSeconds = 60;

    /// <summary>The sound an alarm gives off.</summary>
    public const int AlarmSound = 1000;

    /// <summary>The wear, in percent, from which the lock's alarm is dead.</summary>
    public const int LockAlarmDeadFromWearPercent = 50;

    /// <summary>The casing's wall, in millimetres, from which the casing binds on the cut.</summary>
    public const int CasingBindsFromWallMm = 10;

    private static readonly WorkWay[] FastAndSafe = [WorkWay.Fast, WorkWay.Safe];

    /// <summary>The disturbances of a silo, in step order.</summary>
    /// <param name="numbers">The silo's figures.</param>
    /// <returns>
    /// The casing binding, when its wall is <see cref="CasingBindsFromWallMm"/> or more; the lock's countdown, unless
    /// the lock is worn past its alarm.
    /// </returns>
    public static IReadOnlyList<Disturbance> Of(SiloNumbers numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        List<Disturbance> rows = [];
        if (numbers.CasingWallMm >= CasingBindsFromWallMm)
        {
            rows.Add(new Disturbance(
                DisturbanceKind.CasingBinds, 0, FastAndSafe, 25, CountdownSeconds, ToolAbility.CoolTheCut));
        }

        if (numbers.LockWearPercent < LockAlarmDeadFromWearPercent)
        {
            rows.Add(new Disturbance(
                DisturbanceKind.LockCountdown, 1, FastAndSafe, 50, CountdownSeconds, ToolAbility.FreezeTheCounter));
        }

        return rows;
    }

    /// <summary>The disturbance of a step in a way.</summary>
    /// <param name="stepIndex">The step's index; any number.</param>
    /// <param name="way">The way.</param>
    /// <param name="numbers">The silo's figures.</param>
    /// <returns>The disturbance, or null.</returns>
    public static Disturbance? In(int stepIndex, WorkWay way, SiloNumbers numbers) =>
        Of(numbers).FirstOrDefault(d => d.Step == stepIndex && d.Ways.Contains(way));

    /// <summary>The disturbance of a step of the silo in a way.</summary>
    /// <param name="stepIndex">The step's index; any number.</param>
    /// <param name="way">The way.</param>
    /// <returns>The disturbance, or null.</returns>
    public static Disturbance? ForSilo(int stepIndex, WorkWay way) => In(stepIndex, way, Silo.Numbers);

    /// <summary>The disturbances of the lock's repair: the lock counts down in its last step.</summary>
    /// <param name="numbers">The silo's figures.</param>
    /// <returns>The lock's countdown, in step 2, unless the lock is worn past its alarm; else none.</returns>
    public static IReadOnlyList<Disturbance> OfLockRepair(SiloNumbers numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        List<Disturbance> rows = [];
        if (numbers.LockWearPercent < LockAlarmDeadFromWearPercent)
        {
            rows.Add(new Disturbance(
                DisturbanceKind.LockCountdown, 2, FastAndSafe, 50, CountdownSeconds, ToolAbility.FreezeTheCounter));
        }

        return rows;
    }

    /// <summary>The disturbance of a step of the lock's repair in a way.</summary>
    /// <param name="stepIndex">The step's index; any number.</param>
    /// <param name="way">The way.</param>
    /// <param name="numbers">The silo's figures.</param>
    /// <returns>The disturbance, or null.</returns>
    public static Disturbance? InLockRepair(int stepIndex, WorkWay way, SiloNumbers numbers) =>
        OfLockRepair(numbers).FirstOrDefault(d => d.Step == stepIndex && d.Ways.Contains(way));

    /// <summary>The disturbance of a step of the lock's repair of the silo in a way.</summary>
    /// <param name="stepIndex">The step's index; any number.</param>
    /// <param name="way">The way.</param>
    /// <returns>The disturbance, or null.</returns>
    public static Disturbance? ForLockRepair(int stepIndex, WorkWay way) => InLockRepair(stepIndex, way, Silo.Numbers);
}
