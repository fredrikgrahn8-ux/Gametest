using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Work;

namespace Gametest.Rules.Solids;

/// <summary>
/// All that is solid in a world: the silo, the outpost's walls (<see cref="OutpostPlan"/>) and the fallen car's things
/// (<see cref="TheCar"/>), when it has them. The server judges steps, sight and shots by it, and the client its own body's
/// way (<see cref="SolidGuard"/>), both by what the welcome says the world has. What is narrower than a body
/// (<see cref="HidesCm"/>) and stands alone, such as a post, stops steps alone: a body shows on both sides of it, so it hides
/// no one and stops no shot.
/// </summary>
public sealed class SolidWorld
{
    /// <summary>What is at least this wide in x or z hides what is behind it: as wide as a body, in centimetres.</summary>
    public const int HidesCm = 2 * (int)SolidGuard.BodyRadiusCm;

    // One for each world there can be, shared by all who ask: the silo is 1, the outpost 2 and the car 4.
    private static readonly SolidWorld[] Worlds = [.. Enumerable.Range(0, 8).Select(has => new SolidWorld(
        (has & 1) == 0 ? [] : [new Solid(Silo.Solid, Silo.HeightCm)],
        (has & 2) == 0 ? [] : [.. OutpostSolids.All],
        (has & 4) == 0 ? [] : [.. TheCar.Place.Things.Select(t => t.Solid)]))];

    // What hides, and the same by where it stands.
    private readonly Solid[] hides;
    private readonly SolidGrid[] stands;

    private SolidWorld(params Solid[][] places)
    {
        Obstacles = [.. places.SelectMany(p => p).Select(s => s.On)];
        Solid[][] hiding = [.. places.Select(p => p.Where(s => Hides(s, p)).ToArray()).Where(p => p.Length > 0)];
        hides = [.. hiding.SelectMany(p => p)];
        stands = [.. hiding.Select((p, i) => new SolidGrid(p, hiding[..i].Sum(before => before.Length)))];
    }

    /// <summary>The ground each of them takes.</summary>
    public IReadOnlyList<Obstacle> Obstacles { get; }

    /// <summary>What is solid in a world with the silo, the outpost and the fallen car, or without them.</summary>
    /// <param name="silo">Whether the world has the silo (<see cref="Protocol.Welcome.Silo"/>).</param>
    /// <param name="outpost">Whether it has the outpost (<see cref="Protocol.Welcome.Outpost"/>).</param>
    /// <param name="car">Whether it has the fallen car (<see cref="Protocol.Welcome.Car"/>).</param>
    public static SolidWorld Of(bool silo, bool outpost, bool car = false) =>
        Worlds[(silo ? 1 : 0) + (outpost ? 2 : 0) + (car ? 4 : 0)];

    /// <summary>Whether something solid stands in the straight line between two places, higher than the line.</summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The first place's x, in centimetres.</param>
    /// <param name="fromZCm">The first place's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    public bool Between(Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        foreach (var stand in stands)
        {
            if (stand.Between(ground, fromXCm, fromZCm, toXCm, toZCm))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>What hides here, in the order of its numbers: <see cref="Stood.Thing"/> as <see cref="Between(Ground?, int, int, int, int, CoverReach)"/> tells it is a place in this list.</summary>
    public IReadOnlyList<Solid> Hiding => hides;

    /// <summary>
    /// What covers the one at the second place against the one at the first, by the one rule (<see cref="CoverRule"/>): of all that hides here,
    /// whatever place it belongs to, and of the ground.
    /// </summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The x of the one who shoots, in centimetres.</param>
    /// <param name="fromZCm">His z, in centimetres.</param>
    /// <param name="toXCm">The x of the one who is shot at, in centimetres.</param>
    /// <param name="toZCm">His z, in centimetres.</param>
    /// <param name="reach">How close one stands to have cover.</param>
    /// <returns>The least that anything lets through, what does it (see <see cref="Hiding"/>), and where.</returns>
    /// <exception cref="ArgumentOutOfRangeException">There is a ground, and a place lies outside the small world.</exception>
    public Stood Between(Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm, CoverReach reach)
    {
        // What the line comes near, by number and in their order: of two that do the same the rule says the first.
        Span<int> near = stackalloc int[hides.Length];
        var count = 0;
        foreach (var stand in stands)
        {
            count = stand.Near(fromXCm, fromZCm, toXCm, toZCm, reach.CornerCm, near, count);
        }

        Span<Solid> things = stackalloc Solid[count];
        for (var i = 0; i < count; i++)
        {
            things[i] = hides[near[i]];
        }

        var stood = CoverRule.Between(ground, fromXCm, fromZCm, toXCm, toZCm, things, reach);
        return stood.Thing >= 0 ? stood with { Thing = near[stood.Thing] } : stood;
    }

    /// <summary>
    /// The same for a window, which asks of places that it shows, wherever they are: the ground is asked about when both lie within the small world,
    /// where it is known, and else only what is solid, as the cell does. The words, the pointer and the shots of a fight all ask here.
    /// </summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="from">Where the one who shoots is, in centimetres.</param>
    /// <param name="to">Where the one who is shot at is.</param>
    /// <param name="reach">How close one stands to have cover.</param>
    /// <returns>The least that anything lets through, what does it, and where.</returns>
    public Stood Stands(Ground? ground, (int XCm, int ZCm) from, (int XCm, int ZCm) to, CoverReach reach) =>
        Between(CoarseMap.Reaches(from.XCm, from.ZCm) && CoarseMap.Reaches(to.XCm, to.ZCm) ? ground : null, from.XCm, from.ZCm, to.XCm, to.ZCm, reach);

    /// <summary>Whether the two are hidden from each other: by what stands between them, or by the ground.</summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The first place's x, in centimetres.</param>
    /// <param name="fromZCm">The first place's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    /// <param name="reach">How close one stands to a corner to see past it.</param>
    /// <returns>Whether they are; it is the same from both.</returns>
    /// <exception cref="ArgumentOutOfRangeException">There is a ground, and a place lies outside the small world.</exception>
    public bool Hides(Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm, CoverReach reach) =>
        Between(ground, fromXCm, fromZCm, toXCm, toZCm, reach).By == Covered.Hidden;

    /// <summary>Where the first of what <see cref="Between(Ground?, int, int, int, int)"/> finds begins: that is where a shot along the line ends.</summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The first place's x, in centimetres.</param>
    /// <param name="fromZCm">The first place's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    /// <returns>The share of the line from the first place, 0 to 1; null when nothing stands between.</returns>
    public double? StopsAt(Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm) =>
        !Between(ground, fromXCm, fromZCm, toXCm, toZCm)
            ? null
            : hides.Where(s => !Sightline.Passes(ground, fromXCm, fromZCm, toXCm, toZCm, s.On, s.HeightCm)).Min(s => s.On.Crossed(fromXCm, fromZCm, toXCm, toZCm)?.Enter);

    /// <summary>Whether it hides what is behind it: it is as wide as a body, or a piece of something that is.</summary>
    /// <param name="solid">What stands there.</param>
    /// <param name="all">All that stand in the same place, itself too.</param>
    public static bool Hides(Solid solid, IEnumerable<Solid> all) =>
        solid.On.MaxXCm - solid.On.MinXCm >= HidesCm || solid.On.MaxZCm - solid.On.MinZCm >= HidesCm || all.Any(o => o != solid && Meet(o.On, solid.On));

    private static bool Meet(Obstacle one, Obstacle other) =>
        one.MinXCm <= other.MaxXCm && other.MinXCm <= one.MaxXCm && one.MinZCm <= other.MaxZCm && other.MinZCm <= one.MaxZCm;
}
