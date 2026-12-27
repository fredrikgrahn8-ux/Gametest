using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules;

/// <summary>
/// What is solid in the world (<see cref="SolidWorld"/>). Nobody steps into it (<see cref="StepCheck"/>), and it stops sight
/// and shots as high as it stands. What is loud is still heard round it, as behind a hill.
/// </summary>
public sealed partial class Cell
{
    private SolidWorld? solidWorld;

    // The world has the silo, the outpost and the car from the start, or never.
    private SolidWorld Solids => solidWorld ??= SolidWorld.Of(Silo, Outpost, Car);

    // Whether something solid stands in the straight line between a player and a place, higher than the line.
    private bool Behind(State from, int xCm, int zCm)
    {
        var heights = InWorld(from) && InWorld(new State(xCm, zCm, 0)) ? ground : null;
        return Solids.Between(heights, from.XCm, from.ZCm, xCm, zCm);
    }

    // Whether the other is so near that it is perceived whatever it does; not through something solid.
    private bool IsNear(State from, State other) =>
        DistanceCm(from, other) <= Perceiving.NearCm && !Behind(from, other.XCm, other.ZCm);

    // Whether a take-up from a save ends in a solid it did not start in. The line between is not the way that was walked.
    private bool EndsInSolid(State from, State to) =>
        Solids.Obstacles.Any(o => o.Contains(to.XCm, to.ZCm) && !o.Contains(from.XCm, from.ZCm));
}
