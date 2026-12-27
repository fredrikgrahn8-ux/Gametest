using System.Numerics;
using Gametest.Logic.Outposts;

namespace Gametest.Generators;

/// <summary>
/// How far one sees from a place at the outpost, at the silo or at the fallen car, before something is in the way: for the camera, which is to be on the player's side of it. It is worked out once from the houses' plainest form and from the plan, and asked for the few metres
/// between a player and the camera. Only what the plan has as a post is not in the way; all else is, however thin it is.
/// </summary>
public sealed class OutpostSight
{
    // The triangles are kept by the square of ground that they are over.
    private const float Cell = 1.5f;

    // A smaller triangle than this, in square metres, is no wall.
    private const float LeastArea = 0.05f;

    // What the plan has that is no broader than this either way is a post.
    private const int PostCm = 60;

    // And so far outside it, in metres, goes what it is dressed in: a foot, a ring, a pipe up along it.
    private const float DressMetres = 0.45f;

    // So much farther from one the camera stands, in metres.
    private const float PostMetres = 0.15f;

    private readonly Dictionary<(int X, int Z), List<int>> over = [];
    private readonly List<(Vector3 At, Vector3 One, Vector3 Other, Vector3 Least, Vector3 Most)> sides = [];
    private readonly List<(Vector3 Least, Vector3 Most)> solids = [];
    private readonly List<(Vector3 Least, Vector3 Most)> posts = [];

    private OutpostSight()
    {
    }

    /// <summary>Works it out.</summary>
    /// <param name="form">The houses, as plain as they get.</param>
    public static OutpostSight Of(OutpostForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        // The ground has its own rule, and what hangs in the air and the mast that one sees through hide nobody.
        var sight = new OutpostSight();
        sight.posts.AddRange(OutpostPlan.Solids.Where(IsPost).Select(s => Box(s, form)));
        foreach (var piece in form.Pieces.Where(p => p.Key is not ("lines" or "mast" or "yard")))
        {
            sight.Add(piece.Mesh.Mesh);
        }

        // What stops a body is solid all through, as the plan has it: a camera does not look out between a low wall's stones, and does not go in at the counter's hatch or a door that stands open.
        foreach (var solid in OutpostPlan.Solids.Where(s => s.Of != "mast"))
        {
            var box = Box(solid, form);
            // A post is drawn a little thicker than it stops a body.
            var by = IsPost(solid) ? new Vector3(PostMetres, 0, PostMetres) : Vector3.Zero;
            sight.solids.Add((box.Least - by, box.Most + by));
            if (!IsPost(solid))
            {
                sight.Add(box);
            }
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

    /// <summary>Works it out for plain boxes, solid all through.</summary>
    /// <param name="boxes">The two corners of each, in any one place's metres.</param>
    public static OutpostSight Of(IReadOnlyList<(Vector3 Least, Vector3 Most)> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        var sight = new OutpostSight();
        foreach (var box in boxes)
        {
            sight.solids.Add(box);
            sight.Add(box);
        }

        return sight;
    }

    /// <summary>How much of the way from one place to another is free, 0 to 1.</summary>
    /// <param name="from">The one, in metres from the outpost's middle.</param>
    /// <param name="to">The other.</param>
    public float Free(Vector3 from, Vector3 to) => Reaches(from, to - from);

    /// <summary>Whether a place is inside something that the plan has, a post too.</summary>
    /// <param name="at">The place, in metres from the outpost's middle.</param>
    public bool IsIn(Vector3 at) => solids.Exists(s => Vector3.Clamp(at, s.Least, s.Most) == at);

    // A wall that goes aslant is in the plan as many small pieces, close to each other.
    private static bool IsPost(OutpostSolid solid) => solid.Of != "wall" && Math.Max(solid.On.WideCm, solid.On.DeepCm) <= PostCm;

    // Where it is and how high over the ground, where that is highest; and it goes down into the ground, where that falls under it.
    private static (Vector3 Least, Vector3 Most) Box(OutpostSolid solid, OutpostForm form)
    {
        var its = solid.On;
        var ground = (from x in new[] { its.WestCm, its.EastCm } from z in new[] { its.SouthCm, its.NorthCm } select (float)form.GroundAt(x / 100.0, z / 100.0)).ToArray();
        return (new(its.WestCm / 100f, ground.Min() - 1, its.SouthCm / 100f), new(its.EastCm / 100f, ground.Max() + (solid.HighCm / 100f), its.NorthCm / 100f));
    }

    // Its four sides and its top.
    private void Add((Vector3 Least, Vector3 Most) box)
    {
        var (least, most) = box;
        Vector3[] low = [least, least with { X = most.X }, most with { Y = least.Y }, least with { Z = most.Z }];
        var high = Array.ConvertAll(low, c => c with { Y = most.Y });
        for (var i = 0; i < 4; i++)
        {
            var next = (i + 1) % 4;
            Keep(low[i], low[next], high[next]);
            Keep(low[i], high[next], high[i]);
        }

        Keep(high[0], high[1], high[2]);
        Keep(high[0], high[2], high[3]);
    }

    private void Add(Mesh wall)
    {
        Vector3 Point(int i) => new(wall.Positions[3 * i], wall.Positions[(3 * i) + 1], wall.Positions[(3 * i) + 2]);
        for (var i = 0; i < wall.Indices.Length; i += 3)
        {
            var (a, b, c) = (Point(wall.Indices[i]), Point(wall.Indices[i + 1]), Point(wall.Indices[i + 2]));
            if (Vector3.Cross(b - a, c - a).Length() / 2 >= LeastArea && !posts.Exists(p => Dresses(p, a) && Dresses(p, b) && Dresses(p, c)))
            {
                Keep(a, b, c);
            }
        }
    }

    private void Keep(Vector3 a, Vector3 b, Vector3 c)
    {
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

    private static bool Dresses((Vector3 Least, Vector3 Most) post, Vector3 at) =>
        at.X > post.Least.X - DressMetres && at.X < post.Most.X + DressMetres && at.Z > post.Least.Z - DressMetres && at.Z < post.Most.Z + DressMetres;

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
