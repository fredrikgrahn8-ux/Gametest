using System.Numerics;

namespace Gametest.Generators;

/// <summary>One cross-section of a loft: an outline laid in the plane through its centre that its axes span.</summary>
/// <param name="Centre">Where the outline's (0, 0) is, in metres.</param>
/// <param name="Right">The direction of u, of length one.</param>
/// <param name="Up">The direction of v, of length one and perpendicular to <paramref name="Right"/>. The loft runs along up × right: with z to the right and y up, along x.</param>
/// <param name="Outline">A convex polygon, in either winding, in metres.</param>
public sealed record Frame(Vector3 Centre, Vector3 Right, Vector3 Up, (float U, float V)[] Outline);

/// <summary>Joins cross-sections into a solid.</summary>
/// <remarks>
/// The arithmetic is in doubles written out, not in <see cref="Vector3"/>'s own operations, whose order and rounding
/// differ between processors: the same frames give the same mesh everywhere.
/// </remarks>
public static class Loft
{
    // How far an axis may be from length one, and the two from perpendicular.
    private const double AxisTolerance = 1e-5;

    // An angle this close under the crease, in degrees, counts as at it. The outlines are rounded to floats, so that
    // without it a profile whose steps are meant to be at the crease would be sharp at some points and smooth at others.
    private const double CreaseRounding = 0.05;

    // How much shorter the second diagonal must be to be chosen: on a rectangle the two differ only by rounding.
    private const double DiagonalRounding = 1e-5;

    /// <summary>
    /// The solid through the frames in their order, which may run either way along up × right, closed by a flat cap at
    /// each end. The frames' outlines have the same number of points in the same winding, and are joined point by point.
    /// Each frame is checked against the one before it only: whether frames further apart cross is the caller's to see to.
    /// <para>
    /// Two sides that meet at less than <paramref name="creaseDegrees"/>, round the outline or from frame to frame,
    /// share their vertices and look round; others each have their own. An edge at or over the crease is split at both
    /// its ends, always: where a single such edge ends inside the surface, the flatter edge that runs on from it is
    /// split too, at that one end. The caps always have their own vertices.
    /// </para>
    /// <para>
    /// A shared normal is the sides' mean weighted by their area, so that a flat side next to a fine corner looks flat.
    /// Weighted by angle they would count alike, for every side has about a right angle at each of its corners, and the
    /// flat one would be shaded as if it bulged. On a small part with coarse corners it still leans: on a square of
    /// 10 mm with a radius of 3 mm in two segments, by 8 degrees where the corner begins.
    /// </para>
    /// </summary>
    /// <param name="frames">At least two, each wholly ahead of the one before.</param>
    /// <param name="creaseDegrees">
    /// The angle from which an edge is sharp, 0 to 180. One large enough to round off a big bend made in a single step
    /// shades it badly, as a smear over both sides: give the bend more steps instead.
    /// </param>
    /// <param name="capsFromMiddle">
    /// Whether the flat ends are divided from a point in their middle, at two triangles more each, and not from one of their
    /// corners. A round end of many sides gets no slivers then, and each triangle is near few edges, which
    /// <see cref="EdgedMesh"/> needs.
    /// </param>
    /// <exception cref="ArgumentException">
    /// There are fewer than two frames; an outline is not a convex polygon, or an edge of it is turned a right angle or
    /// more from its own in the one before; the axes are not perpendicular unit vectors; or a frame does not lie wholly
    /// ahead of the one before.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">The crease is not from 0 to 180 degrees.</exception>
    public static Mesh Between(IReadOnlyList<Frame> frames, float creaseDegrees, bool capsFromMiddle = false)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if (!(creaseDegrees is >= 0 and <= 180))
        {
            throw new ArgumentOutOfRangeException(nameof(creaseDegrees), creaseDegrees, "A crease is from 0 to 180 degrees.");
        }

        if (frames.Count < 2)
        {
            throw new ArgumentException("A loft needs at least two frames.", nameof(frames));
        }

        var rings = Rings(frames);
        var count = rings[0].Points.Length;
        // The sides between each ring and the next, a row for each pair.
        var sides = new Side[rings.Length - 1][];
        for (var i = 0; i < sides.Length; i++)
        {
            if (!Correspond(rings[i], rings[i + 1]))
            {
                throw new ArgumentException("The outlines must correspond point by point.", nameof(frames));
            }

            sides[i] = Sides(rings[i], rings[i + 1]);
        }

        var smoothOver = creaseDegrees > CreaseRounding ? Math.Cos((creaseDegrees - CreaseRounding) * Math.PI / 180) : 2;
        var mesh = new MeshBuilder();
        // The vertex of each side at each of its corners: back start, back end, front end and front start.
        var corners = new int[sides.Length][,];
        for (var i = 0; i < sides.Length; i++)
        {
            corners[i] = new int[count, 4];
        }

        for (var i = 0; i < rings.Length; i++)
        {
            for (var j = 0; j < count; j++)
            {
                Point(mesh, rings, sides, corners, smoothOver, i, j);
            }
        }

        for (var i = 0; i < sides.Length; i++)
        {
            for (var j = 0; j < count; j++)
            {
                Quad(mesh, rings[i], rings[i + 1], corners[i], j);
            }
        }

        Cap(mesh, rings[0], front: false, capsFromMiddle);
        Cap(mesh, rings[^1], front: true, capsFromMiddle);
        return mesh.Build();
    }

    /// <summary>
    /// Whether every point of one frame is ahead of the other's plane, and every point of the other behind the first's:
    /// then the sides between them neither fold nor cross. Ahead is along up × right, or against it with a direction of -1.
    /// </summary>
    internal static bool Advances(Frame back, Frame front, double direction)
    {
        var (b, f) = (Forward(back) * direction, Forward(front) * direction);
        // Written so that a NaN does not advance.
        return front.Outline.All(p => (At(front, p) - Vec.From(back.Centre)).Dot(b) > Profiles.LeastLength)
            && back.Outline.All(p => (Vec.From(front.Centre) - At(back, p)).Dot(f) > Profiles.LeastLength);
    }

    /// <summary>
    /// The frames checked and laid out in space, so that the rings run along up × right and each is counter-clockwise
    /// seen from behind.
    /// </summary>
    private static Ring[] Rings(IReadOnlyList<Frame> frames)
    {
        var counterClockwise = new bool[frames.Count];
        for (var i = 0; i < frames.Count; i++)
        {
            var frame = frames[i];
            ArgumentNullException.ThrowIfNull(frame, nameof(frames));
            ArgumentNullException.ThrowIfNull(frame.Outline, nameof(frames));
            var (right, up) = (Vec.From(frame.Right), Vec.From(frame.Up));
            if (!(Math.Abs(right.Length() - 1) <= AxisTolerance
                && Math.Abs(up.Length() - 1) <= AxisTolerance
                && Math.Abs(right.Dot(up)) <= AxisTolerance))
            {
                throw new ArgumentException("A frame's axes must be perpendicular and of length one.", nameof(frames));
            }

            if (!double.IsFinite(Vec.From(frame.Centre).Length()))
            {
                throw new ArgumentException("A frame's centre must be a place.", nameof(frames));
            }

            counterClockwise[i] = Profiles.IsCounterClockwise(frame.Outline, nameof(frames));
            if (frame.Outline.Length != frames[0].Outline.Length || counterClockwise[i] != counterClockwise[0])
            {
                throw new ArgumentException("The outlines must have the same number of points in the same winding.", nameof(frames));
            }
        }

        // From the outline and not from the centre, which may stand still while the outline swings about it. One point
        // is enough: if any other is on the other side of the plane, the frame does not advance.
        var second = At(frames[1], frames[1].Outline[0]);
        var direction = (second - Vec.From(frames[0].Centre)).Dot(Forward(frames[0])) > 0 ? 1 : -1;
        for (var i = 1; i < frames.Count; i++)
        {
            if (!Advances(frames[i - 1], frames[i], direction))
            {
                throw new ArgumentException("A frame must lie wholly ahead of the one before it.", nameof(frames));
            }
        }

        var rings = frames.Select(f => Lay(f, counterClockwise[0])).ToArray();
        if (direction < 0)
        {
            Array.Reverse(rings);
        }

        return rings;
    }

    private static Ring Lay(Frame frame, bool counterClockwise)
    {
        var outline = counterClockwise ? frame.Outline : [.. frame.Outline.Reverse()];
        return new Ring([.. outline.Select(p => At(frame, p))], Forward(frame));
    }

    /// <summary>
    /// Whether each edge of one ring is turned less than a right angle from its own edge of the other, seen along the
    /// line between their middles. That is how a mitred ring is alike the one before it, whatever the angle between them.
    /// </summary>
    private static bool Correspond(Ring back, Ring front)
    {
        var line = (Middle(front.Points) - Middle(back.Points)).Unit();
        return Enumerable.Range(0, back.Points.Length).All(j =>
        {
            var (b, f) = (Edge(back.Points, j), Edge(front.Points, j));
            return b.Dot(f) - b.Dot(line) * f.Dot(line) > 0;
        });
    }

    private static Side[] Sides(Ring back, Ring front)
    {
        var count = back.Points.Length;
        var sides = new Side[count];
        for (var j = 0; j < count; j++)
        {
            var next = (j + 1) % count;
            var (start, end) = (front.Points[j] - back.Points[j], front.Points[next] - back.Points[next]);
            var (behind, ahead) = (Edge(back.Points, j), Edge(front.Points, j));
            sides[j] = new Side(
                (start + end).Cross(behind + ahead).Unit(),
                [start.Cross(behind), end.Cross(behind), end.Cross(ahead), start.Cross(ahead)]);
        }

        return sides;
    }

    /// <summary>
    /// The vertices at point j of ring i: one for each group of sides that look like one surface there. The up to four
    /// sides are taken in turn round the point: the one before and the one after it behind, then after and before ahead.
    /// </summary>
    private static void Point(MeshBuilder mesh, Ring[] rings, Side[][] sides, int[][,] corners, double smoothOver, int i, int j)
    {
        var count = rings[i].Points.Length;
        var before = (j + count - 1) % count;
        (int Row, int Side, int Corner)[] around = [(i - 1, before, 2), (i - 1, j, 3), (i, j, 0), (i, before, 1)];
        bool Exists(int k) => around[k].Row >= 0 && around[k].Row < sides.Length;
        Side SideAt(int k) => sides[around[k].Row][around[k].Side];

        // Whether each side shares its vertex with the next one round the point.
        var joined = new bool[4];
        for (var k = 0; k < 4; k++)
        {
            var next = (k + 1) % 4;
            joined[k] = Exists(k) && Exists(next) && SideAt(k).Mean.Dot(SideAt(next).Mean) > smoothOver;
        }

        // One edge alone cannot part the four sides, so a crease that ends here is led on along the edge opposite.
        if (joined.Count(shared => !shared) == 1)
        {
            joined[(Array.IndexOf(joined, false) + 2) % 4] = false;
        }

        // From just after a split edge, if there is one, and round.
        var first = (Array.IndexOf(joined, false) + 1) % 4;
        for (var k = 0; k < 4;)
        {
            var group = new List<int> { (first + k) % 4 };
            while (++k < 4 && joined[group[^1]])
            {
                group.Add((first + k) % 4);
            }

            if (!Exists(group[0]))
            {
                continue;
            }

            // Never zero: a side's normal in its corner is square to its edge in the ring, and leans outwards.
            var normal = group.Aggregate(default(Vec), (sum, side) => sum + SideAt(side).Corners[around[side].Corner]).Unit();
            var vertex = Vertex(mesh, rings[i].Points[j], normal);
            foreach (var side in group)
            {
                corners[around[side].Row][around[side].Side, around[side].Corner] = vertex;
            }
        }
    }

    /// <summary>The two triangles of one side, split along the shorter diagonal.</summary>
    private static void Quad(MeshBuilder mesh, Ring back, Ring front, int[,] corners, int j)
    {
        var next = (j + 1) % back.Points.Length;
        var (backStart, backEnd, frontEnd, frontStart) = (corners[j, 0], corners[j, 1], corners[j, 2], corners[j, 3]);
        var rising = (front.Points[next] - back.Points[j]).Length();
        var falling = (back.Points[next] - front.Points[j]).Length();
        if (falling < rising * (1 - DiagonalRounding))
        {
            mesh.Triangle(backStart, frontStart, backEnd);
            mesh.Triangle(backEnd, frontStart, frontEnd);
        }
        else
        {
            mesh.Triangle(backStart, frontStart, frontEnd);
            mesh.Triangle(backStart, frontEnd, backEnd);
        }
    }

    /// <summary>
    /// A flat end: a fan from the first point from which no triangle is flat to a line, or from a point in the middle
    /// when that is asked for or the outline goes straight on so often that there is none.
    /// </summary>
    private static void Cap(MeshBuilder mesh, Ring ring, bool front, bool fromMiddle)
    {
        var normal = ring.Forward * (front ? 1 : -1);
        var points = ring.Points;
        var count = points.Length;
        var rim = points.Select(p => Vertex(mesh, p, normal)).ToArray();
        var apex = Enumerable.Range(0, fromMiddle ? 0 : count).Where(a => Enumerable.Range(1, count - 2).All(k =>
        {
            var (p, q) = ((a + k) % count, (a + k + 1) % count);
            var side = points[q] - points[p];
            return (points[a] - points[p]).Cross(side).Length() > Profiles.Rounding * side.Length();
        })).Append(count).First();

        var hub = apex < count
            ? rim[apex]
            : Vertex(mesh, Middle(points), normal);
        for (var j = 0; j < count; j++)
        {
            var next = (j + 1) % count;
            if (j == apex || next == apex)
            {
                continue;
            }

            if (front)
            {
                mesh.Triangle(hub, rim[next], rim[j]);
            }
            else
            {
                mesh.Triangle(hub, rim[j], rim[next]);
            }
        }
    }

    private static Vec Forward(Frame frame) => Vec.From(frame.Up).Cross(Vec.From(frame.Right)).Unit();

    private static Vec At(Frame frame, (float U, float V) point) =>
        Vec.From(frame.Centre) + Vec.From(frame.Right) * point.U + Vec.From(frame.Up) * point.V;

    private static int Vertex(MeshBuilder mesh, Vec position, Vec normal) => mesh.Vertex(
        (float)position.X, (float)position.Y, (float)position.Z, (float)normal.X, (float)normal.Y, (float)normal.Z);

    /// <summary>The edge of a ring from point j to the next.</summary>
    private static Vec Edge(Vec[] points, int j) => points[(j + 1) % points.Length] - points[j];

    private static Vec Middle(Vec[] points) =>
        points.Aggregate(default(Vec), (sum, p) => sum + p) * (1.0 / points.Length);

    /// <summary>A frame's outline in space, and the direction its loft runs in there.</summary>
    private sealed record Ring(Vec[] Points, Vec Forward);

    /// <summary>
    /// The normals of one side: the mean, of length one, which tells whether an edge is a crease, the same at both its
    /// ends; and that in each corner, as long as twice the triangle there. They differ in direction only when the side
    /// is not flat.
    /// </summary>
    private sealed record Side(Vec Mean, Vec[] Corners);
}

/// <summary>A vector in doubles, whose every operation is written out: see <see cref="Loft"/>.</summary>
internal readonly record struct Vec(double X, double Y, double Z)
{
    public static Vec From(Vector3 v) => new(v.X, v.Y, v.Z);

    public static Vec operator +(Vec a, Vec b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Vec operator -(Vec a, Vec b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Vec operator *(Vec a, double scale) => new(a.X * scale, a.Y * scale, a.Z * scale);

    public double Dot(Vec b) => X * b.X + Y * b.Y + Z * b.Z;

    public Vec Cross(Vec b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);

    public double Length() => Math.Sqrt(Dot(this));

    public Vec Unit() => this * (1 / Length());

    public Vector3 ToVector3() => new((float)X, (float)Y, (float)Z);
}
