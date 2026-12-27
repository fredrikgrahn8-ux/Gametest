namespace Gametest.Rules.Bodies;

/// <summary>What a gait looks like from the side: how often a foot comes down, how long neither is on the ground, and how far the hips go up and down.</summary>
/// <param name="StepsAMinute">How many times a minute a foot comes down, either of them.</param>
/// <param name="StepMetres">How far one goes from the one to the other.</param>
/// <param name="AirSeconds">How long neither foot is on the ground between two steps.</param>
/// <param name="HipsMetres">How far it is from the hips' lowest to their highest.</param>
public readonly record struct Footfalls(double StepsAMinute, double StepMetres, double AirSeconds, double HipsMetres)
{
    /// <summary>Reads it from both feet and the hips' height, at the same moments, over whole loops of the movement.</summary>
    /// <param name="left">The left foot.</param>
    /// <param name="right">The right foot.</param>
    /// <param name="hips">How high the hips are.</param>
    /// <param name="stepSeconds">The time from one moment to the next.</param>
    /// <param name="speedMetresPerSecond">How fast one goes.</param>
    public static Footfalls Of(IReadOnlyList<FootSample> left, IReadOnlyList<FootSample> right, IReadOnlyList<double> hips, double stepSeconds, double speedMetresPerSecond)
    {
        var (one, other) = (OnGround(left), OnGround(right));
        var falls = Falls(one) + Falls(other);
        var seconds = one.Length * stepSeconds;
        var air = Enumerable.Range(0, one.Length).Count(i => !one[i] && !other[i]) * stepSeconds;
        return falls == 0
            ? new Footfalls(0, 0, 0, 0)
            : new Footfalls(60 * falls / seconds, speedMetresPerSecond * seconds / falls, air / falls, hips.Max() - hips.Min());
    }

    // A foot has the ground by its heel or by its toes.
    private static bool[] OnGround(IReadOnlyList<FootSample> foot)
    {
        var (heel, toe) = (foot.Min(s => s.Heel), foot.Min(s => s.Toe));
        return [.. foot.Select(s => s.Heel < heel + FootDrift.PlantedBand || s.Toe < toe + FootDrift.PlantedBand)];
    }

    // The last moment is followed by the first.
    private static int Falls(bool[] on) => Enumerable.Range(0, on.Length).Count(i => on[i] && !on[(i + on.Length - 1) % on.Length]);
}
