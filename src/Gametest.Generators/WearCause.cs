namespace Gametest.Generators;

/// <summary>What wears a thing. The shader has them in this order, and a further cause is added last.</summary>
public enum WearCause
{
    /// <summary>Edges rub against gear, walls and ground, most where the thing sticks out.</summary>
    Edges,

    /// <summary>Hands and a cheek polish what they touch.</summary>
    Hands,

    /// <summary>Metal slides along metal.</summary>
    MovingParts,

    /// <summary>The thing is carried, laid down and picked up: a few scratches, and scuffed sides.</summary>
    Handling,

    /// <summary>Dirt gathers in crevices, and a little dust on what faces up.</summary>
    Dirt,

    /// <summary>Soot from the powder's gas.</summary>
    PowderGas,

    /// <summary>Something hard has struck it, where edges are knocked: a few shallow dents and gouges.</summary>
    Blows,
}

/// <summary>
/// How far one cause has come at a condition from 0, new, to 1, hard used: nothing until <paramref name="Start"/>, and
/// then more and more, all of it at 1.
/// </summary>
/// <param name="Cause">The cause.</param>
/// <param name="Start">The condition at which it begins, 0 to under 1.</param>
/// <param name="Power">The curve's bend: over 1 it is slow at first, under 1 it is quick at first.</param>
public sealed record WearCurve(WearCause Cause, float Start, float Power)
{
    /// <summary>
    /// The curves, one for each cause in the causes' order. The first signs are to be seen at 0.15; the
    /// soot comes last, and is the least until the thing is worn. Blows belong to hard use alone.
    /// </summary>
    public static IReadOnlyList<WearCurve> All { get; } =
    [
        new(WearCause.Edges, 0.02f, 0.65f),
        new(WearCause.Hands, 0.04f, 0.65f),
        new(WearCause.MovingParts, 0.04f, 0.5f),
        new(WearCause.Handling, 0.03f, 0.65f),
        new(WearCause.Dirt, 0.05f, 0.6f),
        new(WearCause.PowderGas, 0.08f, 1f),
        new(WearCause.Blows, 0.4f, 1f),
    ];

    /// <summary>How far the cause has come, 0 to 1. A condition outside 0 to 1 counts as the nearer end.</summary>
    public float Amount(float condition)
    {
        if (float.IsNaN(condition))
        {
            throw new ArgumentOutOfRangeException(nameof(condition), condition, "A condition is a number.");
        }

        return MathF.Pow(Math.Clamp((condition - Start) / (1 - Start), 0f, 1f), Power);
    }
}
