namespace Gametest.Generators;

/// <summary>Turns a profile about the x axis.</summary>
public static class Lathe
{
    // Below this (in m² or m·m of loop area) an outline or profile encloses nothing.
    private const double AreaTolerance = 1e-12;

    /// <summary>
    /// A solid of revolution. The profile runs along x, at a radius from the x axis; it may run either way. A radius
    /// of 0 at an end closes that end in a point; otherwise the end is closed with a flat cap. Only the ends may have
    /// a radius of 0.
    /// </summary>
    public static Mesh Turn(IReadOnlyList<(float X, float Radius)> profile, int segments)
    {
        Validate(profile, segments);
        return Build(profile, segments, 0f);
    }

    /// <summary>
    /// A tube: the profile turned as by <see cref="Turn(IReadOnlyList{ValueTuple{float, float}}, int)"/>, with an
    /// inner wall at <paramref name="boreRadius"/> from end to end, and the ends closed by annular caps. Every radius of
    /// the profile must be greater than the bore's.
    /// </summary>
    public static Mesh Turn(IReadOnlyList<(float X, float Radius)> profile, int segments, float boreRadius)
    {
        Validate(profile, segments);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(boreRadius);
        if (profile.Any(p => p.Radius <= boreRadius))
        {
            throw new ArgumentException("Every radius of a tube's profile must be greater than its bore's.", nameof(boreRadius));
        }

        return Build(profile, segments, boreRadius);
    }

    private static void Validate(IReadOnlyList<(float X, float Radius)> profile, int segments)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentOutOfRangeException.ThrowIfLessThan(segments, 3);
        if (profile.Count < 2)
        {
            throw new ArgumentException("A profile needs at least two points.", nameof(profile));
        }

        for (var i = 0; i < profile.Count; i++)
        {
            var end = i == 0 || i == profile.Count - 1;
            if (profile[i].Radius < 0 || (!end && profile[i].Radius <= 0))
            {
                throw new ArgumentException("A profile's radius is positive, and only an end's may be 0.", nameof(profile));
            }

            if (i > 0 && profile[i] == profile[i - 1])
            {
                throw new ArgumentException("A profile may not repeat a point.", nameof(profile));
            }
        }
    }

    /// <summary>
    /// The solid is the turned (x, radius) polygon made of the profile and its closing edges: down to the axis (or
    /// the bore) at the last point, back along it, and up to the first point. Each edge of the polygon turns into a
    /// band of triangles; an edge ending on the axis turns into a fan, and an edge along the axis into nothing.
    /// </summary>
    private static Mesh Build(IReadOnlyList<(float X, float Radius)> profile, int segments, float boreRadius)
    {
        var points = profile.ToArray();

        // The polygon is made clockwise in the (x, radius) plane: then the outside is to the left of every edge.
        var area = LoopArea(points, boreRadius);
        if (Math.Abs(area) < AreaTolerance)
        {
            throw new ArgumentException("A profile must enclose an area.", nameof(profile));
        }

        if (area > 0)
        {
            Array.Reverse(points);
        }

        var cos = new float[segments];
        var sin = new float[segments];
        for (var j = 0; j < segments; j++)
        {
            var phi = 2 * Math.PI * j / segments;
            cos[j] = (float)Math.Cos(phi);
            sin[j] = (float)Math.Sin(phi);
        }

        var mesh = new MeshBuilder();

        // The profile: its normals are the turned surface's own, the mean of the two edges' at an inner point.
        var edgeNormals = new (float X, float R)[points.Length - 1];
        for (var i = 0; i < edgeNormals.Length; i++)
        {
            edgeNormals[i] = EdgeNormal(points[i], points[i + 1]);
        }

        for (var i = 0; i < edgeNormals.Length; i++)
        {
            Band(mesh, points[i], points[i + 1], PointNormal(edgeNormals, i), PointNormal(edgeNormals, i + 1), cos, sin);
        }

        // The closing edges, each flat: an end cap, the bore (or the axis, which gives nothing) and the other cap.
        var last = points[^1];
        var first = points[0];
        (float X, float Radius)[] closing = [last, (last.X, boreRadius), (first.X, boreRadius), first];
        for (var i = 0; i < closing.Length - 1; i++)
        {
            var (p, q) = (closing[i], closing[i + 1]);
            if (p == q || (p.Radius <= 0 && q.Radius <= 0))
            {
                continue;
            }

            var n = EdgeNormal(p, q);
            Band(mesh, p, q, n, n, cos, sin);
        }

        return mesh.Build();
    }

    /// <summary>Twice the signed area of the closed (x, radius) polygon; negative when it is clockwise.</summary>
    private static double LoopArea((float X, float Radius)[] points, float closingRadius)
    {
        var loop = points.Append((points[^1].X, closingRadius)).Append((points[0].X, closingRadius)).ToArray();
        var area = 0.0;
        for (var i = 0; i < loop.Length; i++)
        {
            var (x0, r0) = loop[i];
            var (x1, r1) = loop[(i + 1) % loop.Length];
            area += (double)x0 * r1 - (double)x1 * r0;
        }

        return area;
    }

    /// <summary>The outward normal of a clockwise polygon's edge: to the left of its direction.</summary>
    private static (float X, float R) EdgeNormal((float X, float Radius) p, (float X, float Radius) q)
    {
        var dx = (double)q.X - p.X;
        var dr = (double)q.Radius - p.Radius;
        var length = Math.Sqrt(dx * dx + dr * dr);
        return ((float)(-dr / length), (float)(dx / length));
    }

    private static (float X, float R) PointNormal((float X, float R)[] edgeNormals, int i)
    {
        if (i == 0)
        {
            return edgeNormals[0];
        }

        if (i == edgeNormals.Length)
        {
            return edgeNormals[^1];
        }

        var x = edgeNormals[i - 1].X + edgeNormals[i].X;
        var r = edgeNormals[i - 1].R + edgeNormals[i].R;
        var length = MathF.Sqrt(x * x + r * r);
        return length < 1e-6f ? edgeNormals[i] : (x / length, r / length);
    }

    /// <summary>
    /// Turns one edge from p to q. Each edge has its own vertices, so that a cap's normals stay flat; the closure
    /// check joins them by position. A point on the axis drops the triangle that would have no area there.
    /// </summary>
    private static void Band(
        MeshBuilder mesh,
        (float X, float Radius) p,
        (float X, float Radius) q,
        (float X, float R) np,
        (float X, float R) nq,
        float[] cos,
        float[] sin)
    {
        var segments = cos.Length;
        var ringP = new int[segments];
        var ringQ = new int[segments];
        for (var j = 0; j < segments; j++)
        {
            ringP[j] = mesh.Vertex(p.X, p.Radius * cos[j], p.Radius * sin[j], np.X, np.R * cos[j], np.R * sin[j]);
            ringQ[j] = mesh.Vertex(q.X, q.Radius * cos[j], q.Radius * sin[j], nq.X, nq.R * cos[j], nq.R * sin[j]);
        }

        for (var j = 0; j < segments; j++)
        {
            var next = (j + 1) % segments;
            if (p.Radius > 0)
            {
                mesh.Triangle(ringP[j], ringP[next], ringQ[j]);
            }

            if (q.Radius > 0)
            {
                mesh.Triangle(ringQ[j], ringP[next], ringQ[next]);
            }
        }
    }
}
