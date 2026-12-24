using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Rules.Solids;

/// <summary>
/// All that is solid in a world: the silo and the outpost's walls (<see cref="OutpostPlan"/>), when it has them. The server judges
/// steps, sight and shots by it, and the client its own body's way (<see cref="SolidGuard"/>), both by what the welcome says
/// the world has.
/// </summary>
public sealed class SolidWorld
{
    private static readonly SolidWorld Empty = new([]);

    private static readonly SolidWorld WithSilo = new([new Solid(Silo.Solid, Silo.HeightCm)]);

    private static readonly SolidWorld WithOutpost = new([.. OutpostSolids.All]);

    private static readonly SolidWorld WithBoth = new([.. WithSilo.solids, .. WithOutpost.solids]);

    private readonly Solid[] solids;

    private SolidWorld(Solid[] solids)
    {
        this.solids = solids;
        Obstacles = [.. solids.Select(s => s.On)];
    }

    /// <summary>The ground each of them takes.</summary>
    public IReadOnlyList<Obstacle> Obstacles { get; }

    /// <summary>What is solid in a world with the silo and the outpost, or without them.</summary>
    /// <param name="silo">Whether the world has the silo (<see cref="Protocol.Welcome.Silo"/>).</param>
    /// <param name="outpost">Whether it has the outpost (<see cref="Protocol.Welcome.Outpost"/>).</param>
    public static SolidWorld Of(bool silo, bool outpost) => (silo, outpost) switch
    {
        (true, true) => WithBoth,
        (true, false) => WithSilo,
        (false, true) => WithOutpost,
        _ => Empty,
    };

    /// <summary>Whether something solid stands in the straight line between two places, higher than the line.</summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The first place's x, in centimetres.</param>
    /// <param name="fromZCm">The first place's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    public bool Between(Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        foreach (var solid in solids)
        {
            if (!Sightline.Passes(ground, fromXCm, fromZCm, toXCm, toZCm, solid.On, solid.HeightCm))
            {
                return true;
            }
        }

        return false;
    }
}
