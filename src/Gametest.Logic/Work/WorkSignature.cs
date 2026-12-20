namespace Gametest.Logic.Work;

/// <summary>What a body gives off while it works a step.</summary>
public static class WorkSignature
{
    /// <summary>The feet's signature with a step's noise on top.</summary>
    /// <param name="feet">What the feet give off.</param>
    /// <param name="step">The step being worked, or null for none.</param>
    /// <returns>The feet when there is no step; otherwise the feet's heat and light and the larger of the feet's and the step's sound and vibration.</returns>
    public static ChannelStrengths With(ChannelStrengths feet, WorkStep? step) =>
        step is null
            ? feet
            : new ChannelStrengths(
                feet.Heat,
                Math.Max(feet.Sound, step.Sound),
                Math.Max(feet.Vibration, step.Vibration),
                feet.Light);
}
