using Gametest.Logic;

namespace Gametest.Rules;

/// <summary>
/// The client's prediction of the server's step check: before the own body moves, the line from the last state sent
/// to where it would stand is sampled as the server samples it (<see cref="StepCheck"/>), so an honest player stops at
/// water and at a cliff instead of being put back. Speed is the server's to judge; the guard asks only about the ground
/// and the volumes.
/// </summary>
public static class StepGuard
{
    /// <summary>Whether <paramref name="ground"/> lets a body go from (<paramref name="fromXCm"/>, <paramref name="fromZCm"/>) to (<paramref name="toXCm"/>, <paramref name="toZCm"/>).</summary>
    public static bool Allows(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm) => Allows(ground, fromXCm, fromZCm, toXCm, toZCm, []);

    /// <summary>As the other, with the solid things the server stops at.</summary>
    public static bool Allows(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm, IReadOnlyList<Obstacle> solids)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var verdict = StepCheck.Check(
            ground, fromXCm, fromZCm, toXCm, toZCm, StepCheck.MaxStepClientTurns, Protocol.Protocol.ClientTurnsPerSecond, StepCheck.TopSpeedCmPerSecond, solids);
        return verdict is not (StepVerdict.Impassable or StepVerdict.Blocked);
    }
}
