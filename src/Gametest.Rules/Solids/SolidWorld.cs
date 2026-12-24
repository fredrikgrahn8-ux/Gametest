using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Rules.Solids;

/// <summary>
/// All that is solid in a world: the silo and the outpost's walls (<see cref="OutpostPlan"/>), when it has them. The server judges
/// steps, sight and shots by it, and the client its own body's way (<see cref="SolidGuard"/>), both by what the welcome says
/// the world has. What is narrower than a body (<see cref="HidesCm"/>), such as a post, stops steps alone: a body shows on both
/// sides of it, so it hides no one and stops no shot.
/// </summary>
public sealed class SolidWorld
{
    /// <summary>What is at least this wide in x or z hides what is behind it: as wide as a body, in centimetres.</summary>
    public const int HidesCm = 2 * (int)SolidGuard.BodyRadiusCm;

    private static readonly SolidWorld Empty = new();

    private static readonly SolidWorld WithSilo = new([new Solid(Silo.Solid, Silo.HeightCm)]);

    private static readonly SolidWorld WithOutpost = new([.. OutpostSolids.All]);

    private static readonly SolidWorld WithBoth = new([new Solid(Silo.Solid, Silo.HeightCm)], [.. OutpostSolids.All]);

    // What hides, by where it stands: a line that misses the box round them all misses each of them.
    private readonly (Obstacle Round, Solid[] Hiding)[] stands;

    private SolidWorld(params Solid[][] places)
    {
        Obstacles = [.. places.SelectMany(p => p).Select(s => s.On)];
        stands = [.. places.Select(p => p.Where(Hides).ToArray()).Where(p => p.Length > 0).Select(p => (Round(p), p))];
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
        foreach (var (round, hiding) in stands)
        {
            if (round.Crossed(fromXCm, fromZCm, toXCm, toZCm) is not null
                && hiding.Any(s => !Sightline.Passes(ground, fromXCm, fromZCm, toXCm, toZCm, s.On, s.HeightCm)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Hides(Solid solid) => solid.On.MaxXCm - solid.On.MinXCm >= HidesCm || solid.On.MaxZCm - solid.On.MinZCm >= HidesCm;

    private static Obstacle Round(Solid[] solids) =>
        new(solids.Min(s => s.On.MinXCm), solids.Min(s => s.On.MinZCm), solids.Max(s => s.On.MaxXCm), solids.Max(s => s.On.MaxZCm));
}
