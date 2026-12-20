using Gametest.Logic.Things;

namespace Gametest.Logic.Work;

/// <summary>
/// The table of disturbances: the AI's first draft. The lock of the silo's second step counts down to an alarm,
/// half way through the step in the fast and the safe way, unless the lock is worn past the alarm.
/// </summary>
public static class Disturbances
{
    /// <summary>How long the lock counts, in seconds.</summary>
    public const int CountdownSeconds = 10;

    /// <summary>How long an alarm sounds, in seconds.</summary>
    public const int AlarmSeconds = 60;

    /// <summary>The sound an alarm gives off.</summary>
    public const int AlarmSound = 1000;

    /// <summary>The wear, in percent, from which the lock's alarm is dead.</summary>
    public const int LockAlarmDeadFromWearPercent = 50;

    private static readonly WorkWay[] LockWays = [WorkWay.Fast, WorkWay.Safe];

    /// <summary>The disturbances of a silo.</summary>
    /// <param name="numbers">The silo's figures.</param>
    /// <returns>The lock's countdown, or none when the lock is worn past its alarm.</returns>
    public static IReadOnlyList<Disturbance> Of(SiloNumbers numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        return numbers.LockWearPercent < LockAlarmDeadFromWearPercent
            ? [new Disturbance(
                DisturbanceKind.LockCountdown, 1, LockWays, 50, CountdownSeconds, ToolAbility.FreezeTheCounter)]
            : [];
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
}
