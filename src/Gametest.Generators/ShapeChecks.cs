namespace Gametest.Generators;

/// <summary>Checks of a mesh's shape, for the tests of every generated form.</summary>
public static class ShapeChecks
{
    /// <summary>Positions within this distance of each other, in metres, are one point to <see cref="IsClosed"/>.</summary>
    internal const double WeldMetres = 1e-6;

    /// <summary>
    /// Whether the mesh is a closed surface: every edge is used by exactly two triangles, once in each direction.
    /// Vertices at the same position are one point, so a part may give a cap its own vertices for flat normals. A
    /// triangle with two corners at one point makes the mesh not closed.
    /// </summary>
    public static bool IsClosed(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var vertexCount = mesh.Positions.Length / 3;
        if (mesh.Indices.Length == 0 || mesh.Indices.Length % 3 != 0 || mesh.Indices.Any(i => i < 0 || i >= vertexCount))
        {
            return false;
        }

        var welded = Weld(mesh);
        var edges = new HashSet<(int From, int To)>();
        for (var t = 0; t < mesh.Indices.Length; t += 3)
        {
            var a = welded[mesh.Indices[t]];
            var b = welded[mesh.Indices[t + 1]];
            var c = welded[mesh.Indices[t + 2]];
            if (a == b || b == c || c == a || !edges.Add((a, b)) || !edges.Add((b, c)) || !edges.Add((c, a)))
            {
                return false;
            }
        }

        return edges.All(e => edges.Contains((e.To, e.From)));
    }

    /// <summary>Which point each vertex is at: vertices at the same position have the same number.</summary>
    internal static int[] Weld(Mesh mesh)
    {
        var points = new Dictionary<(long, long, long), int>();
        var welded = new int[mesh.Positions.Length / 3];
        for (var i = 0; i < welded.Length; i++)
        {
            var key = (Snap(mesh.Positions[i * 3]), Snap(mesh.Positions[i * 3 + 1]), Snap(mesh.Positions[i * 3 + 2]));
            if (!points.TryGetValue(key, out var id))
            {
                id = points.Count;
                points.Add(key, id);
            }

            welded[i] = id;
        }

        return welded;
    }

    /// <summary>The signed volume enclosed, in cubic metres; positive when the triangles wind outward.</summary>
    public static double SignedVolume(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var p = mesh.Positions;
        var sum = 0.0;
        for (var t = 0; t + 2 < mesh.Indices.Length; t += 3)
        {
            var a = mesh.Indices[t] * 3;
            var b = mesh.Indices[t + 1] * 3;
            var c = mesh.Indices[t + 2] * 3;
            double ax = p[a], ay = p[a + 1], az = p[a + 2];
            double bx = p[b], by = p[b + 1], bz = p[b + 2];
            double cx = p[c], cy = p[c + 1], cz = p[c + 2];
            sum += ax * (by * cz - bz * cy) - ay * (bx * cz - bz * cx) + az * (bx * cy - by * cx);
        }

        return sum / 6;
    }

    /// <summary>The area of all the triangles, in square metres.</summary>
    public static double Surface(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var p = mesh.Positions;
        var sum = 0.0;
        for (var t = 0; t + 2 < mesh.Indices.Length; t += 3)
        {
            var a = mesh.Indices[t] * 3;
            var b = mesh.Indices[t + 1] * 3;
            var c = mesh.Indices[t + 2] * 3;
            double ux = (double)p[b] - p[a], uy = (double)p[b + 1] - p[a + 1], uz = (double)p[b + 2] - p[a + 2];
            double vx = (double)p[c] - p[a], vy = (double)p[c + 1] - p[a + 1], vz = (double)p[c + 2] - p[a + 2];
            double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
            sum += Math.Sqrt(nx * nx + ny * ny + nz * nz);
        }

        return sum / 2;
    }

    /// <summary>
    /// Whether the two meshes' bounding boxes overlap or meet, with gaps of up to <paramref name="tolerance"/> metres
    /// along each axis forgiven. An empty mesh touches nothing.
    /// </summary>
    public static bool Touches(Mesh a, Mesh b, float tolerance)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Positions.Length < 3 || b.Positions.Length < 3)
        {
            return false;
        }

        for (var axis = 0; axis < 3; axis++)
        {
            var (aMin, aMax) = Extent(a, axis);
            var (bMin, bMax) = Extent(b, axis);
            if (aMin > bMax + tolerance || bMin > aMax + tolerance)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The least and greatest x of the mesh's positions.</summary>
    public static (float Min, float Max) ExtentX(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        if (mesh.Positions.Length < 3)
        {
            throw new ArgumentException("An empty mesh has no extent.", nameof(mesh));
        }

        return Extent(mesh, 0);
    }

    private static (float Min, float Max) Extent(Mesh mesh, int axis)
    {
        var min = float.PositiveInfinity;
        var max = float.NegativeInfinity;
        for (var i = axis; i < mesh.Positions.Length; i += 3)
        {
            min = Math.Min(min, mesh.Positions[i]);
            max = Math.Max(max, mesh.Positions[i]);
        }

        return (min, max);
    }

    /// <summary>The coordinate in whole steps of the distance under which two positions are one.</summary>
    internal static long Snap(float value) => (long)Math.Round(value / WeldMetres);
}
