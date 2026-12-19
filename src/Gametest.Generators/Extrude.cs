namespace Gametest.Generators;

/// <summary>Extrudes an outline in the xy plane along z.</summary>
public static class Extrude
{
    // Below this (in m² or m·m of loop area) an outline or profile encloses nothing.
    private const double AreaTolerance = 1e-12;

    /// <summary>
    /// A prism: a convex polygon in the xy plane, extruded from z = -halfWidth to +halfWidth and closed by flat caps.
    /// The outline may come in either winding. The normals are flat: each side and each cap has its own vertices.
    /// </summary>
    public static Mesh Prism(IReadOnlyList<(float X, float Y)> outline, float halfWidth)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(halfWidth);
        if (outline.Count < 3)
        {
            throw new ArgumentException("An outline needs at least three points.", nameof(outline));
        }

        var area = 0.0;
        for (var i = 0; i < outline.Count; i++)
        {
            var (x0, y0) = outline[i];
            var (x1, y1) = outline[(i + 1) % outline.Count];
            area += (double)x0 * y1 - (double)x1 * y0;
        }

        if (Math.Abs(area) < AreaTolerance)
        {
            throw new ArgumentException("An outline must enclose an area.", nameof(outline));
        }

        // Counter-clockwise seen from +z, without the points where the outline goes straight on (or repeats one),
        // so that neither a cap nor a side gets a triangle of no area.
        var ordered = area > 0 ? outline.ToArray() : outline.Reverse().ToArray();
        var kept = new List<(float X, float Y)>();
        for (var i = 0; i < ordered.Length; i++)
        {
            var (ax, ay) = ordered[(i + ordered.Length - 1) % ordered.Length];
            var (bx, by) = ordered[i];
            var (cx, cy) = ordered[(i + 1) % ordered.Length];
            var turn = ((double)bx - ax) * ((double)cy - by) - ((double)by - ay) * ((double)cx - bx);
            if (turn < 0)
            {
                throw new ArgumentException("Only a convex outline can be extruded in this batch.", nameof(outline));
            }

            if (turn > 0)
            {
                kept.Add(ordered[i]);
            }
        }

        var points = kept.ToArray();
        var n = points.Length;
        var mesh = new MeshBuilder();
        var front = new int[n];
        var back = new int[n];
        for (var i = 0; i < n; i++)
        {
            front[i] = mesh.Vertex(points[i].X, points[i].Y, halfWidth, 0, 0, 1);
            back[i] = mesh.Vertex(points[i].X, points[i].Y, -halfWidth, 0, 0, -1);
        }

        for (var i = 1; i < n - 1; i++)
        {
            mesh.Triangle(front[0], front[i], front[i + 1]);
            mesh.Triangle(back[0], back[i + 1], back[i]);
        }

        for (var i = 0; i < n; i++)
        {
            var (ax, ay) = points[i];
            var (bx, by) = points[(i + 1) % n];
            var length = MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            // To the right of a counter-clockwise edge is outside.
            var nx = (by - ay) / length;
            var ny = -(bx - ax) / length;
            var a = mesh.Vertex(ax, ay, -halfWidth, nx, ny, 0);
            var b = mesh.Vertex(bx, by, -halfWidth, nx, ny, 0);
            var c = mesh.Vertex(bx, by, halfWidth, nx, ny, 0);
            var d = mesh.Vertex(ax, ay, halfWidth, nx, ny, 0);
            mesh.Triangle(a, b, c);
            mesh.Triangle(a, c, d);
        }

        return mesh.Build();
    }
}
