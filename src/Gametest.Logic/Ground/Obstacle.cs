namespace Gametest.Logic;

/// <summary>An axis-aligned box on the ground plane, in centimetres. Its edges count as inside.</summary>
/// <param name="MinXCm">The west edge.</param>
/// <param name="MinZCm">The south edge.</param>
/// <param name="MaxXCm">The east edge.</param>
/// <param name="MaxZCm">The north edge.</param>
public readonly record struct Obstacle(int MinXCm, int MinZCm, int MaxXCm, int MaxZCm)
{
    /// <summary>Whether a point lies inside the box, edges included.</summary>
    public bool Contains(int xCm, int zCm) =>
        xCm >= MinXCm && xCm <= MaxXCm && zCm >= MinZCm && zCm <= MaxZCm;
}
