using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules;

/// <summary>
/// What is solid in the world (<see cref="SolidWorld"/>). Nobody steps into it (<see cref="StepCheck"/>), and it stops sight
/// and shots as high as it stands. What is loud is still heard round it, as behind a hill. In a world with a fight one rule says
/// what stands between two, things and ground (<see cref="CoverRule"/>), and what they see, lock and hit goes by its answer.
/// </summary>
public sealed partial class Cell
{
    private readonly HiddenPairs hiddenPairs = new();
    private SolidWorld? solidWorld;
    private Func<State, State, bool>? asksTheRule;

    /// <summary>How many lines between two were reckoned for the last tick, however often they were asked about: for the tests and the log. None without <see cref="Fight"/>.</summary>
    public int LinesReckoned { get; private set; }

    // The world has the silo, the outpost and the car from the start, or never.
    private SolidWorld Solids => solidWorld ??= SolidWorld.Of(Silo, Outpost, Car);

    // Whether something solid stands in the straight line between a player and a place, higher than the line.
    private bool Behind(State from, int xCm, int zCm) =>
        Solids.Between(GroundFor(from, new State(xCm, zCm, 0)), from.XCm, from.ZCm, xCm, zCm);

    // What covers the one who is shot at. Only in a world with a fight.
    private Covered CoveredFrom(State from, State at) =>
        Solids.Between(GroundFor(from, at), from.XCm, from.ZCm, at.XCm, at.ZCm, Fight!.Figures.Reach).By;

    // Whether two are hidden from each other. In a fight that is the rule's answer, the ground's too; without one it is asked of what is
    // solid alone, from the first of them, and the ground is asked beside it (IsOverLand).
    private bool IsHidden(State one, State other) => Fight is null
        ? Behind(one, other.XCm, other.ZCm)
        : hiddenPairs.Ask(one, other, asksTheRule ??= (from, to) =>
            Solids.Hides(GroundFor(from, to), from.XCm, from.ZCm, to.XCm, to.ZCm, Fight.Figures.Reach));

    // The ground between two places, which is known within the small world.
    private Ground? GroundFor(State one, State other) => InWorld(one) && InWorld(other) ? ground : null;

    // The tick is over: what stands between two is asked anew in the next.
    private void ForgetWhoIsHidden()
    {
        LinesReckoned = hiddenPairs.Reckoned;
        hiddenPairs.Forget();
    }

    // Whether the other is so near that it is perceived whatever it does; not through something solid.
    private bool IsNear(State from, State other) =>
        DistanceCm(from, other) <= Perceiving.NearCm && !IsHidden(from, other);

    // Whether a take-up from a save ends in a solid it did not start in. The line between is not the way that was walked.
    private bool EndsInSolid(State from, State to) =>
        Solids.Obstacles.Any(o => o.Contains(to.XCm, to.ZCm) && !o.Contains(from.XCm, from.ZCm));
}
