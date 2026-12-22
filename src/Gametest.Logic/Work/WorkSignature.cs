namespace Gametest.Logic.Work;

/// <summary>What a body gives off while it works a step.</summary>
public static class WorkSignature
{
    /// <summary>The feet's signature with a step's noise on top.</summary>
    /// <param name="feet">What the feet give off.</param>
    /// <param name="step">The step being worked, or null for none.</param>
    /// <returns>The feet when there is no step; otherwise the feet's heat and light and the larger of the feet's and the step's sound and vibration.</returns>
    public static ChannelStrengths With(ChannelStrengths feet, WorkStep? step) => With(feet, step, 0);

    /// <summary>The feet's signature with a step's noise and an alarm on top.</summary>
    /// <param name="feet">What the feet give off.</param>
    /// <param name="step">The step being worked, or null for none.</param>
    /// <param name="alarmSound">The sound of an alarm going, 0 or more.</param>
    /// <returns>The feet's heat and light; the sound the largest of the feet's, the step's and the alarm's; the vibration the larger of the feet's and the step's.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="alarmSound"/> is negative.</exception>
    public static ChannelStrengths With(ChannelStrengths feet, WorkStep? step, int alarmSound)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(alarmSound);
        return new ChannelStrengths(
            feet.Heat,
            Math.Max(Math.Max(feet.Sound, step?.Sound ?? 0), alarmSound),
            Math.Max(feet.Vibration, step?.Vibration ?? 0),
            feet.Light);
    }
}
