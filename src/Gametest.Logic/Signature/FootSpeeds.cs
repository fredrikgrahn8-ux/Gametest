namespace Gametest.Logic;

/// <summary>The speeds of the three paces of a person on foot with nothing carried, in centimetres a second.</summary>
public static class FootSpeeds
{
    /// <summary>The creep.</summary>
    public const int CreepCmPerSecond = 150;

    /// <summary>The walk.</summary>
    public const int WalkCmPerSecond = 500;

    /// <summary>The run, the step check's top speed.</summary>
    public const int RunCmPerSecond = StepCheck.TopSpeedCmPerSecond;
}
