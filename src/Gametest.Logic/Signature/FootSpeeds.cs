namespace Gametest.Logic;

/// <summary>The speeds of the paces of a person on foot with nothing carried, in centimetres a second.</summary>
public static class FootSpeeds
{
    /// <summary>The creep.</summary>
    public const int CreepCmPerSecond = 150;

    /// <summary>The stroll: the calm, upright walk. The AI's first figure of 24 December 2026; the owner changes it by playing.</summary>
    public const int StrollCmPerSecond = 170;

    /// <summary>The walk, which is shown as a jog.</summary>
    public const int WalkCmPerSecond = 500;

    /// <summary>The run, the step check's top speed.</summary>
    public const int RunCmPerSecond = StepCheck.TopSpeedCmPerSecond;

    /// <summary>The speed of a pace, for whoever goes at it: a player by the keys, and one who has none.</summary>
    /// <param name="pace">The pace.</param>
    /// <returns>The speed in centimetres a second; 0 standing still.</returns>
    public static int Of(Pace pace) => pace switch
    {
        Pace.Still => 0,
        Pace.Creep => CreepCmPerSecond,
        Pace.Stroll => StrollCmPerSecond,
        Pace.Walk => WalkCmPerSecond,
        Pace.Run => RunCmPerSecond,
        _ => throw new ArgumentOutOfRangeException(nameof(pace)),
    };
}
