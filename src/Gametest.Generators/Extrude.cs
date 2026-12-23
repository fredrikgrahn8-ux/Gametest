using System.Numerics;

namespace Gametest.Generators;

/// <summary>Extrudes an outline in the xy plane along z.</summary>
public static class Extrude
{
    // Below this (in m² or m·m of loop area) an outline or profile encloses nothing.
    private const double AreaTolerance = 1e-12;

    // What two rims must leave of an edge between them, in metres. A shorter one would weld to a point in
    // ShapeChecks.IsClosed, and give triangles of no area.
    private const double LeastInnerEdge = 1e-5;

    /// <summary>
    /// A prism: a convex polygon in the xy plane, extruded from z = -halfWidth to +halfWidth and closed by flat caps.
    /// The outline may come in either winding. The normals are flat: each side and each cap has its own vertices.
    /// </summary>
    public static Mesh Prism(IReadOnlyList<(float X, float Y)> outline, float halfWidth)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(halfWidth);
        var points = Clean(outline);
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
            var (nx, ny) = SideNormal(points[i], points[(i + 1) % n]);
            var a = mesh.Vertex(ax, ay, -halfWidth, nx, ny, 0);
            var b = mesh.Vertex(bx, by, -halfWidth, nx, ny, 0);
            var c = mesh.Vertex(bx, by, halfWidth, nx, ny, 0);
            var d = mesh.Vertex(ax, ay, halfWidth, nx, ny, 0);
            mesh.Triangle(a, b, c);
            mesh.Triangle(a, c, d);
        }

        return mesh.Build();
    }

    /// <summary>
    /// The same prism with edges that look softened: every cap and side has a band of width <paramref name="rim"/>
    /// along its border, where the normals bend towards the faces it meets. Along an edge the bend is the same all the
    /// way, but for the last rim's width at each corner, where the third face comes in. Only the normals bend: every
    /// point lies in the plain prism's faces, so its outline from any side is the plain prism's.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The rim is not positive, or so wide that a band would fold over itself.</exception>
    public static Mesh RimmedPrism(IReadOnlyList<(float X, float Y)> outline, float halfWidth, float rim)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(halfWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rim);
        var points = Clean(outline);
        if (!Fits(points, halfWidth, rim))
        {
            throw new ArgumentOutOfRangeException(nameof(rim), rim, "The rim is too wide for the prism.");
        }

        var n = points.Length;
        var normals = new Vector3[n];
        for (var i = 0; i < n; i++)
        {
            var (x, y) = SideNormal(points[i], points[(i + 1) % n]);
            normals[i] = new Vector3(x, y, 0);
        }

        // The points where faces meet are made once and used by every face that has them, so that no hole can open
        // between two faces. Those of the front come three a corner: the corner, and the two points on the edge after
        // it that are a rim's width from the edge's ends. Behind, they differ only in the sign of z. The upright edge
        // at each corner has its own two, of which this is the front one.
        var innerZ = halfWidth - rim;
        var front = new Point[3 * n];
        var upright = new Point[n];
        var inset = new Vector3[n];
        for (var i = 0; i < n; i++)
        {
            var next = (i + 1) % n;
            var before = normals[(i + n - 1) % n];
            var after = normals[i];
            var a = new Vector3(points[i].X, points[i].Y, halfWidth);
            var b = new Vector3(points[next].X, points[next].Y, halfWidth);
            // Along the edge, which is the normal turned a quarter counter-clockwise.
            var step = new Vector3(-after.Y, after.X, 0) * rim;
            front[3 * i] = new Point(a, Vector3.Normalize(before + after + Vector3.UnitZ));
            front[3 * i + 1] = new Point(a + step, Vector3.Normalize(after + Vector3.UnitZ));
            front[3 * i + 2] = new Point(b - step, front[3 * i + 1].Normal);
            upright[i] = new Point(a with { Z = innerZ }, Vector3.Normalize(before + after));
            var (x, y) = InsetCorner(points[(i + n - 1) % n], points[i], points[next], rim);
            inset[i] = new Vector3(x, y, halfWidth);
        }

        var mesh = new MeshBuilder();
        Face(mesh, front, inset, Vector3.UnitZ);
        Face(mesh, TurnedRound([.. front.Select(Mirror)]), TurnedRound([.. inset.Select(Mirror)]), -Vector3.UnitZ);
        for (var i = 0; i < n; i++)
        {
            var next = (i + 1) % n;
            var (a, start, end, b) = (front[3 * i], front[3 * i + 1], front[3 * i + 2], front[3 * next]);
            // The border runs forward along the back edge, up the next corner's upright edge, home along the front edge
            // and down this corner's upright edge: each time the corner, then the two points on the edge after it.
            Face(
                mesh,
                [
                    Mirror(a), Mirror(start), Mirror(end),
                    Mirror(b), Mirror(upright[next]), upright[next],
                    b, end, start,
                    a, upright[i], Mirror(upright[i]),
                ],
                [
                    start.Position with { Z = -innerZ }, end.Position with { Z = -innerZ },
                    end.Position with { Z = innerZ }, start.Position with { Z = innerZ },
                ],
                normals[i]);
        }

        return mesh.Build();
    }

    /// <summary>Whether <see cref="RimmedPrism"/> has room for a rim that wide on this prism.</summary>
    internal static bool RimFits(IReadOnlyList<(float X, float Y)> outline, float halfWidth, float rim) =>
        Fits(Clean(outline), halfWidth, rim);

    /// <summary>
    /// The outline counter-clockwise seen from +z, without the points where it goes straight on (or repeats one), so
    /// that neither a cap nor a side gets a triangle of no area. Anything but a convex polygon is refused.
    /// </summary>
    private static (float X, float Y)[] Clean(IReadOnlyList<(float X, float Y)> outline)
    {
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

        return kept.ToArray();
    }

    /// <summary>The unit normal of the side from a to b, which on a counter-clockwise outline points out to the right.</summary>
    private static (float X, float Y) SideNormal((float X, float Y) a, (float X, float Y) b)
    {
        var length = MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
        return ((b.Y - a.Y) / length, -(b.X - a.X) / length);
    }

    /// <summary>
    /// Whether every inner edge keeps its direction and a length. On a side both rims are taken off its length and its
    /// depth, which is also what is left between the two points on each edge of the prism. On a cap a convex outline
    /// moved inwards is still convex, with as many corners, just as long as none of its edges has shrunk to nothing.
    /// </summary>
    private static bool Fits((float X, float Y)[] points, float halfWidth, float rim)
    {
        // Written so that a NaN does not fit.
        if (!(2.0 * halfWidth - 2.0 * rim > LeastInnerEdge))
        {
            return false;
        }

        var n = points.Length;
        for (var i = 0; i < n; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % n];
            var innerA = InsetCorner(points[(i + n - 1) % n], a, b, rim);
            var innerB = InsetCorner(a, b, points[(i + 2) % n], rim);
            var (dx, dy, length) = Edge(a, b);
            var onSide = length - 2.0 * rim;
            var onCap = ((double)innerB.X - innerA.X) * dx + ((double)innerB.Y - innerA.Y) * dy;
            if (!(onSide > LeastInnerEdge && onCap > LeastInnerEdge))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The point a rim's width inside both sides that meet at a corner. In doubles from the points themselves: at a
    /// sharp corner the two normals nearly cancel out, and a rounded one would send the point far off.
    /// </summary>
    private static (float X, float Y) InsetCorner(
        (float X, float Y) previous, (float X, float Y) corner, (float X, float Y) next, float rim)
    {
        var (ax, ay, _) = Edge(previous, corner);
        var (bx, by, _) = Edge(corner, next);
        // Inwards is to the left of an edge: (-y, x).
        var scale = rim / (1.0 + ax * bx + ay * by);
        return ((float)(corner.X - scale * (ay + by)), (float)(corner.Y + scale * (ax + bx)));
    }

    /// <summary>The direction, of length one, and the length of the edge from a to b.</summary>
    private static (double X, double Y, double Length) Edge((float X, float Y) a, (float X, float Y) b)
    {
        var x = (double)b.X - a.X;
        var y = (double)b.Y - a.Y;
        var length = Math.Sqrt(x * x + y * y);
        return (x / length, y / length, length);
    }

    /// <summary>
    /// One flat face: the inner polygon with the face's own normal, a straight strip along each edge, and a patch in
    /// each corner. Both polygons are counter-clockwise seen from outside. The border has three points for each inner
    /// one: the corner, and the two points on the edge after it.
    /// </summary>
    private static void Face(MeshBuilder mesh, Point[] border, Vector3[] inner, Vector3 normal)
    {
        var outside = border.Select(p => Vertex(mesh, p)).ToArray();
        var inside = inner.Select(p => Vertex(mesh, new Point(p, normal))).ToArray();
        var n = inside.Length;
        for (var i = 0; i < n; i++)
        {
            var next = (i + 1) % n;
            var (corner, start, end) = (outside[3 * i], outside[3 * i + 1], outside[3 * i + 2]);
            var endBefore = outside[(3 * i + 3 * n - 1) % (3 * n)];
            mesh.Triangle(inside[i], endBefore, corner);
            mesh.Triangle(inside[i], corner, start);
            mesh.Triangle(start, end, inside[next]);
            mesh.Triangle(start, inside[next], inside[i]);
        }

        for (var i = 1; i < n - 1; i++)
        {
            mesh.Triangle(inside[0], inside[i], inside[i + 1]);
        }
    }

    private static int Vertex(MeshBuilder mesh, Point p) =>
        mesh.Vertex(p.Position.X, p.Position.Y, p.Position.Z, p.Normal.X, p.Normal.Y, p.Normal.Z);

    private static Vector3 Mirror(Vector3 v) => v with { Z = -v.Z };

    private static Point Mirror(Point p) => new(Mirror(p.Position), Mirror(p.Normal));

    /// <summary>The loop the other way round from the same first point: a mirrored face stays counter-clockwise.</summary>
    private static T[] TurnedRound<T>(T[] loop) => [loop[0], .. loop.Skip(1).Reverse()];

    /// <summary>A point of the surface and the normal it is shaded with.</summary>
    private readonly record struct Point(Vector3 Position, Vector3 Normal);
}
