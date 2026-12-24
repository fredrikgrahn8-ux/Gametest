using System.Numerics;
using Gametest.Logic.Outposts;

namespace Gametest.Generators;

/// <summary>
/// How far one sees from a place at the outpost, or at the silo, before a house or a roof is in the way: for the camera, which is to be on the player's side of it. It is worked out once from the houses' plainest form, and asked for the few metres
/// between a player and the camera.
/// </summary>
public sealed class OutpostSight
{
    // The triangles are kept by the square of ground that they are over.
    private const float Cell = 1.5f;

    // What has less than so much on each side of the middle is a post or a pipe: one sees past it. By the rules too what is as broad as a body, twice this, hides who stands behind it.
    private const float PastMetres = 0.3f;

    // A smaller triangle than this, in square metres, is no wall.
    private const float LeastArea = 0.05f;

    // What is narrower than this is no house, but a post or a thing.
    private const int HouseCm = 200;

    // And what is no broader than this either way is a post.
    private const int PostCm = 60;

    private readonly Dictionary<(int X, int Z), List<int>> over = [];
    private readonly List<(Vector3 At, Vector3 One, Vector3 Other, Vector3 Least, Vector3 Most)> sides = [];
    private readonly List<(Vector3 Least, Vector3 Most)> solids = [];

    private OutpostSight()
    {
    }

    /// <summary>Works it out.</summary>
    /// <param name="form">The houses, as plain as they get.</param>
    public static OutpostSight Of(OutpostForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        // The ground has its own rule, and what hangs in the air and the mast that one sees through hide nobody.
        var sight = Of(form.Pieces.Where(p => p.Key is not ("lines" or "mast" or "yard")).Select(p => p.Mesh.Mesh));
        // One sees past a post, and so meets no side of it from inside.
        foreach (var post in OutpostPlan.Solids.Where(s => Math.Max(s.On.WideCm, s.On.DeepCm) <= PostCm))
        {
            sight.AddSolid(post, (float)form.GroundAt((post.On.WestCm + post.On.EastCm) / 200.0, (post.On.SouthCm + post.On.NorthCm) / 200.0));
        }

        // A house is solid all through by the rules: a camera does not go in at the counter's hatch or a door that stands open.
        foreach (var house in OutpostPlan.Solids.Where(s => Math.Min(s.On.WideCm, s.On.DeepCm) >= HouseCm && OutpostPlan.Roofs.Any(r => r.Of == s.Of)))
        {
            var plot = OutpostPlan.Plot(house.Of);
            var floor = (float)form.GroundAt(plot.AtXCm / 100.0, plot.AtZCm / 100.0);
            sight.AddHouse(house.On, floor, house.HighCm / 100f);
            sight.AddSolid(house, floor);
        }

        return sight;
    }

    /// <summary>Works it out for any forms.</summary>
    /// <param name="walls">Their triangles.</param>
    public static OutpostSight Of(IEnumerable<Mesh> walls)
    {
        ArgumentNullException.ThrowIfNull(walls);
        var sight = new OutpostSight();
        foreach (var wall in walls)
        {
            sight.Add(wall);
        }

        return sight;
    }

    /// <summary>How much of the way from one place to another is free, 0 to 1. What is thin does not count.</summary>
    /// <param name="from">The one, in metres from the outpost's middle.</param>
    /// <param name="to">The other.</param>
    public float Free(Vector3 from, Vector3 to)
    {
        var way = to - from;
        var free = Reaches(from, way);
        if (free >= 1)
        {
            return 1;
        }

        // Each side starts at the same place, so that nobody who stands close to a wall looks through it.
        var aside = Vector3.Cross(way, Vector3.UnitY);
        aside = aside.LengthSquared() < 1e-6f ? Vector3.UnitX * PastMetres : Vector3.Normalize(aside) * PastMetres;
        // A post lets both of them by; at the edge of a wall only one gets by, and the place itself is behind the wall, or in it.
        return Math.Max(free, Math.Min(Reaches(from, way + aside), Reaches(from, way - aside)));
    }

    private void AddSolid(OutpostSolid solid, float floor) => solids.Add((
        new(solid.On.WestCm / 100f, floor, solid.On.SouthCm / 100f), new(solid.On.EastCm / 100f, floor + (solid.HighCm / 100f), solid.On.NorthCm / 100f)));

    /// <summary>Whether a place is inside a house or a post.</summary>
    /// <param name="at">The place, in metres from the outpost's middle.</param>
    public bool IsIn(Vector3 at) => solids.Exists(s => Vector3.Clamp(at, s.Least, s.Most) == at);

    private void AddHouse(OutpostArea on, float floor, float high)
    {
        var (west, east, south, north) = (on.WestCm / 100f, on.EastCm / 100f, on.SouthCm / 100f, on.NorthCm / 100f);
        (float X, float Z)[] corners = [(west, south), (east, south), (east, north), (west, north)];
        for (var i = 0; i < corners.Length; i++)
        {
            var (one, other) = (corners[i], corners[(i + 1) % corners.Length]);
            Add(new Vector3(one.X, floor, one.Z), new Vector3(other.X, floor, other.Z), new Vector3(other.X, floor + high, other.Z));
            Add(new Vector3(one.X, floor, one.Z), new Vector3(other.X, floor + high, other.Z), new Vector3(one.X, floor + high, one.Z));
        }
    }

    private void Add(Mesh wall)
    {
        Vector3 Point(int i) => new(wall.Positions[3 * i], wall.Positions[(3 * i) + 1], wall.Positions[(3 * i) + 2]);
        for (var i = 0; i < wall.Indices.Length; i += 3)
        {
            Add(Point(wall.Indices[i]), Point(wall.Indices[i + 1]), Point(wall.Indices[i + 2]));
        }
    }

    private void Add(Vector3 a, Vector3 b, Vector3 c)
    {
        if (Vector3.Cross(b - a, c - a).Length() / 2 < LeastArea)
        {
            return;
        }

        var (least, most) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
        for (var x = Of(least.X); x <= Of(most.X); x++)
        {
            for (var z = Of(least.Z); z <= Of(most.Z); z++)
            {
                if (!over.TryGetValue((x, z), out var here))
                {
                    over[(x, z)] = here = [];
                }

                here.Add(sides.Count);
            }
        }

        sides.Add((a, b - a, c - a, least, most));
    }

    // The share of the way to the first triangle on it, or 1.
    private float Reaches(Vector3 from, Vector3 way)
    {
        var nearest = 1f;
        var (least, most) = (Vector3.Min(from, from + way), Vector3.Max(from, from + way));
        for (var x = Of(least.X); x <= Of(most.X); x++)
        {
            for (var z = Of(least.Z); z <= Of(most.Z); z++)
            {
                if (!over.TryGetValue((x, z), out var here))
                {
                    continue;
                }

                foreach (var side in here)
                {
                    var one = sides[side];
                    // Most of what stands over the same ground is nowhere near.
                    if (IsApart(least, most, one.Least, one.Most))
                    {
                        continue;
                    }

                    nearest = Math.Min(nearest, Meets(from, way, one));
                }
            }
        }

        return nearest;
    }

    private static bool IsApart(Vector3 least, Vector3 most, Vector3 othersLeast, Vector3 othersMost) =>
        most.X < othersLeast.X || othersMost.X < least.X || most.Y < othersLeast.Y || othersMost.Y < least.Y || most.Z < othersLeast.Z || othersMost.Z < least.Z;

    private static float Meets(Vector3 from, Vector3 way, in (Vector3 At, Vector3 One, Vector3 Other, Vector3 Least, Vector3 Most) side)
    {
        var across = Vector3.Cross(way, side.Other);
        var turned = Vector3.Dot(side.One, across);
        if (Math.Abs(turned) < 1e-9f)
        {
            return 1;
        }

        var off = from - side.At;
        var u = Vector3.Dot(off, across) / turned;
        var up = Vector3.Cross(off, side.One);
        var v = Vector3.Dot(way, up) / turned;
        var share = Vector3.Dot(side.Other, up) / turned;
        return u < 0 || v < 0 || u + v > 1 || share <= 0 ? 1 : share;
    }

    private static int Of(float metres) => (int)MathF.Floor(metres / Cell);
}
