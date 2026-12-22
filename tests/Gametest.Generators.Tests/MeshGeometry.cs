using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>Whether closed meshes meet, for forms that are lists of parts which overlap instead of being welded.</summary>
internal static class MeshGeometry
{
    // Faces closer than this, in metres, are the same to a depth buffer seen from some way off.
    private const float FightingDistance = 0.00015f;

    // Less common area than this, in square metres, is a touching edge. It is a tenth of a square millimetre.
    private const float FightingArea = 1e-7f;

    /// <summary>The closed surfaces that a mesh is made of, each by itself. Vertices at one position are one point.</summary>
    public static Mesh[] Pieces(Mesh mesh)
    {
        var positions = MeshAssert.Positions(mesh).ToArray();
        var first = new Dictionary<Vector3, int>();
        var parent = Enumerable.Range(0, positions.Length).ToArray();
        int Root(int i)
        {
            while (parent[i] != i)
            {
                i = parent[i] = parent[parent[i]];
            }

            return i;
        }

        for (var i = 0; i < positions.Length; i++)
        {
            if (!first.TryAdd(positions[i], i))
            {
                parent[Root(i)] = Root(first[positions[i]]);
            }
        }

        for (var t = 0; t < mesh.Indices.Length; t += 3)
        {
            parent[Root(mesh.Indices[t + 1])] = Root(mesh.Indices[t]);
            parent[Root(mesh.Indices[t + 2])] = Root(mesh.Indices[t]);
        }

        return [.. mesh.Indices.Chunk(3).GroupBy(t => Root(t[0])).Select(g => mesh with { Indices = [.. g.SelectMany(t => t)] })];
    }

    /// <summary>The distances from a point along a direction, of length one, at which the surface is crossed, nearest first.</summary>
    public static float[] Crossings(Solid solid, Vector3 from, Vector3 direction)
    {
        if (!solid.MayBeMet(from, direction))
        {
            return [];
        }

        // It is asked some million times: hence no query.
        var ways = new List<float>();
        foreach (var t in solid.Triangles)
        {
            if (Hit(t, from, direction) is { } way && way > 0)
            {
                ways.Add(way);
            }
        }

        ways.Sort();
        return [.. ways];
    }

    /// <summary>Whether the surfaces cross, or one mesh is inside the other.</summary>
    public static bool Meet(Solid a, Solid b)
    {
        var common = Common(a.Box, b.Box, 0);
        if (common is null)
        {
            return false;
        }

        return EdgesCross(a, b, common.Value)
            || EdgesCross(b, a, common.Value)
            || Inside(b, a.Triangles[0].A)
            || Inside(a, b.Triangles[0].A);
    }

    /// <summary>Whether all of a surface, which may be an open one, is inside a closed mesh.</summary>
    public static bool Holds(Solid closed, Solid surface) =>
        Common(closed.Box, surface.Box, 0) is { } common
        && !EdgesCross(closed, surface, common)
        && !EdgesCross(surface, closed, common)
        && surface.Triangles.All(t => Inside(closed, t.A) && Inside(closed, t.B) && Inside(closed, t.C));

    /// <summary>
    /// Where two faces that look the same way lie in the same plane over some common area: a point in the middle of
    /// it and the faces' normal. Those that look opposite ways are the two sides of a joint.
    /// </summary>
    public static IEnumerable<(Vector3 Point, Vector3 Normal)> Fights(Solid a, Solid b)
    {
        var common = Common(a.Box, b.Box, FightingDistance);
        if (common is null)
        {
            yield break;
        }

        var near = b.Within(common.Value, FightingDistance);
        foreach (var s in a.Within(common.Value, FightingDistance))
        {
            foreach (var t in near)
            {
                if (Vector3.Dot(s.Normal, t.Normal) > 0.9999f
                    && MathF.Abs(Vector3.Dot(s.Normal, (t.A + t.B + t.C - s.A - s.B - s.C) / 3)) < FightingDistance)
                {
                    var (area, middle) = CommonArea(s, t, s.Normal);
                    if (area > FightingArea)
                    {
                        yield return (middle, s.Normal);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Whether a point on a face is seen from outside: whether from just over it a way out leads past every solid, in
    /// any of 200 directions spread evenly on the side that the face looks to.
    /// </summary>
    public static bool Seen(Vector3 point, Vector3 normal, IReadOnlyList<Solid> solids)
    {
        var from = point + 2 * FightingDistance * normal;
        return !solids.Any(s => Inside(s, from)) && Enumerable.Range(0, 400).Any(i =>
        {
            // A spiral over the sphere, a golden angle a step.
            var up = 1 - (2 * i + 1) / 400f;
            var (sin, cos) = MathF.SinCos(2.3999632f * i);
            var way = new Vector3(cos * MathF.Sqrt(1 - up * up), up, sin * MathF.Sqrt(1 - up * up));
            return Vector3.Dot(way, normal) > 0.02f && !solids.Any(s => s.MayBeMet(from, way) && s.Triangles.Any(t => Hit(t, from, way) > 0));
        });
    }

    /// <summary>How far a place's line is from a part's surface, measured from points spread along the line.</summary>
    public static float Nearest(WearPlace place, Solid part)
    {
        const int steps = 24;
        var nearest = float.PositiveInfinity;
        for (var i = 0; i <= (place.From == place.To ? 0 : steps); i++)
        {
            var point = Vector3.Lerp(place.From, place.To, i / (float)steps);
            foreach (var t in part.Triangles)
            {
                // A triangle whose box is no nearer than what has been found need not be looked at.
                if (Vector3.Distance(point, Vector3.Clamp(point, t.Box.Min, t.Box.Max)) < nearest)
                {
                    nearest = MathF.Min(nearest, Vector3.Distance(point, OnTriangle(point, t)));
                }
            }
        }

        return nearest;
    }

    /// <summary>Whether a point is inside a closed mesh.</summary>
    public static bool Inside(Solid solid, Vector3 point) =>
        // In a direction along no face or edge of a carbine.
        Crossings(solid, point, Vector3.Normalize(new Vector3(0.3713f, 0.7391f, 0.5627f))).Length % 2 == 1;

    private static bool EdgesCross(Solid edges, Solid faces, (Vector3 Min, Vector3 Max) within)
    {
        var near = faces.Within(within, 0);
        foreach (var t in near.Length == 0 ? [] : edges.Within(within, 0))
        {
            if (Crosses(t.A, t.B, near) || Crosses(t.B, t.C, near) || Crosses(t.C, t.A, near))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Crosses(Vector3 from, Vector3 to, Triangle[] faces)
    {
        var length = Vector3.Distance(from, to);
        var direction = (to - from) / length;
        foreach (var f in faces)
        {
            if (Hit(f, from, direction) is { } d && d > 0 && d < length)
            {
                return true;
            }
        }

        return false;
    }

    private static float? Hit(Triangle t, Vector3 from, Vector3 direction)
    {
        var (ab, ac) = (t.B - t.A, t.C - t.A);
        var p = Vector3.Cross(direction, ac);
        var determinant = Vector3.Dot(ab, p);
        if (MathF.Abs(determinant) < 1e-14f)
        {
            return null;
        }

        var offset = from - t.A;
        var u = Vector3.Dot(offset, p) / determinant;
        var q = Vector3.Cross(offset, ab);
        var v = Vector3.Dot(direction, q) / determinant;
        return u >= 0 && v >= 0 && u + v <= 1 ? Vector3.Dot(ac, q) / determinant : null;
    }

    /// <summary>The area that two triangles have in common, seen along the normal, and its middle: one is cut by the other's three sides.</summary>
    private static (float Area, Vector3 Middle) CommonArea(Triangle s, Triangle t, Vector3 normal)
    {
        List<Vector3> left = [t.A, t.B, t.C];
        foreach (var (a, b) in new[] { (s.A, s.B), (s.B, s.C), (s.C, s.A) })
        {
            var inwards = Vector3.Cross(normal, b - a);
            var cut = new List<Vector3>();
            for (var i = 0; i < left.Count; i++)
            {
                var (p, q) = (left[i], left[(i + 1) % left.Count]);
                var (dp, dq) = (Vector3.Dot(p - a, inwards), Vector3.Dot(q - a, inwards));
                if (dp >= 0)
                {
                    cut.Add(p);
                }

                if ((dp > 0 && dq < 0) || (dp < 0 && dq > 0))
                {
                    cut.Add(p + (q - p) * (dp / (dp - dq)));
                }
            }

            left = cut;
        }

        return left.Count < 3
            ? default
            : (MathF.Abs(Enumerable.Range(1, left.Count - 2).Sum(i => Vector3.Dot(normal, Vector3.Cross(left[i] - left[0], left[i + 1] - left[0])))) / 2, left.Aggregate((p, q) => p + q) / left.Count);
    }

    /// <summary>The triangle's point nearest another: straight in on its plane, or on one of its sides.</summary>
    private static Vector3 OnTriangle(Vector3 point, Triangle t)
    {
        var onPlane = point - Vector3.Dot(point - t.A, t.Normal) * t.Normal;
        bool Within(Vector3 from, Vector3 to) => Vector3.Dot(Vector3.Cross(to - from, onPlane - from), t.Normal) >= 0;
        if (Within(t.A, t.B) && Within(t.B, t.C) && Within(t.C, t.A))
        {
            return onPlane;
        }

        Vector3 OnSide(Vector3 from, Vector3 to) =>
            from + Math.Clamp(Vector3.Dot(point - from, to - from) / (to - from).LengthSquared(), 0f, 1f) * (to - from);
        return new[] { OnSide(t.A, t.B), OnSide(t.B, t.C), OnSide(t.C, t.A) }.MinBy(p => Vector3.DistanceSquared(p, point));
    }

    private static (Vector3 Min, Vector3 Max)? Common((Vector3 Min, Vector3 Max) a, (Vector3 Min, Vector3 Max) b, float slack)
    {
        var min = Vector3.Max(a.Min, b.Min) - new Vector3(slack);
        var max = Vector3.Min(a.Max, b.Max) + new Vector3(slack);
        return min.X <= max.X && min.Y <= max.Y && min.Z <= max.Z ? (min, max) : null;
    }

    /// <summary>A triangle with its box and its normal, of length one.</summary>
    internal readonly record struct Triangle(Vector3 A, Vector3 B, Vector3 C)
    {
        public (Vector3 Min, Vector3 Max) Box { get; } = (Vector3.Min(A, Vector3.Min(B, C)), Vector3.Max(A, Vector3.Max(B, C)));

        public Vector3 Normal { get; } = Vector3.Normalize(Vector3.Cross(1000 * (B - A), 1000 * (C - A)));
    }

    /// <summary>A mesh's triangles and their box, worked out once.</summary>
    internal sealed class Solid
    {
        public Solid(Mesh mesh)
            : this(Of(mesh))
        {
        }

        public Solid(IEnumerable<Triangle> triangles)
        {
            Triangles = [.. triangles];
            Box = (Triangles.Select(t => t.Box.Min).Aggregate(Vector3.Min), Triangles.Select(t => t.Box.Max).Aggregate(Vector3.Max));
        }

        private static IEnumerable<Triangle> Of(Mesh mesh)
        {
            var p = MeshAssert.Positions(mesh).ToArray();
            return mesh.Indices.Chunk(3).Select(t => new Triangle(p[t[0]], p[t[1]], p[t[2]]));
        }

        public Triangle[] Triangles { get; }

        public (Vector3 Min, Vector3 Max) Box { get; }

        /// <summary>Whether a ray crosses the box, or runs so near it that rounding cannot tell.</summary>
        public bool MayBeMet(Vector3 from, Vector3 direction)
        {
            var (first, last) = (0f, float.PositiveInfinity);
            for (var axis = 0; axis < 3; axis++)
            {
                var (low, high) = (Box.Min[axis] - 1e-5f - from[axis], Box.Max[axis] + 1e-5f - from[axis]);
                if (MathF.Abs(direction[axis]) < 1e-9f)
                {
                    if (low > 0 || high < 0)
                    {
                        return false;
                    }

                    continue;
                }

                var (a, b) = (low / direction[axis], high / direction[axis]);
                (first, last) = (MathF.Max(first, MathF.Min(a, b)), MathF.Min(last, MathF.Max(a, b)));
            }

            return first <= last;
        }

        public Triangle[] Within((Vector3 Min, Vector3 Max) box, float slack)
        {
            var near = new List<Triangle>();
            foreach (var t in Triangles)
            {
                if (Common(t.Box, box, slack) is not null)
                {
                    near.Add(t);
                }
            }

            return [.. near];
        }
    }
}
