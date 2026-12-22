using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// A flat side to build on: a point on it, the way to the right for one who looks at it from outside, and the way up.
/// Points on it are given as (right, up) and how far out, in millimetres.
/// </summary>
internal readonly record struct Side(Vec Origin, Vec Right, Vec Up)
{
    /// <summary>The way out of the side.</summary>
    public Vec Out => Right.Cross(Up);

    /// <summary>The point so far to the right, up and out.</summary>
    public Vec At(double right, double up, double @out = 0) => Origin + Right * right + Up * up + Out * @out;

    /// <summary>An outline's points, so far out.</summary>
    public Vec[] On((double U, double V)[] outline, double @out)
    {
        var side = this;
        return [.. outline.Select(p => side.At(p.U, p.V, @out))];
    }

    /// <summary>The side moved so far to the right, up and out.</summary>
    public Side Moved(double right, double up, double @out = 0) => this with { Origin = At(right, up, @out) };

    /// <summary>The side turned in its own plane about its point, counter-clockwise seen from outside.</summary>
    public Side Turned(double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        return this with { Right = Right * cos + Up * sin, Up = Up * cos - Right * sin };
    }

    /// <summary>The side tipped about its line to the right: its upper part goes outwards by so many degrees.</summary>
    public Side Tipped(double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        return this with { Up = Up * cos + Out * sin };
    }

    /// <summary>The side swung about its line upwards: its right part goes outwards by so many degrees.</summary>
    public Side Swung(double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        return this with { Right = Right * cos + Out * sin };
    }

    /// <summary>The upright side that looks a way along the ground.</summary>
    public static Side Facing(Vec origin, Vec way) => new(origin, new Vec(0, 1, 0).Cross(way), new Vec(0, 1, 0));

    /// <summary>The level side that looks up, with a way to the right.</summary>
    public static Side Level(Vec origin, Vec right) => new(origin, right, new Vec(0, 1, 0).Cross(right));
}

/// <summary>How the parts of things on the ground are shaped: in millimetres here, in metres in the meshes.</summary>
internal static class ThingShapes
{
    // An edge at this angle or more is sharp.
    internal const float Crease = 38f;

    /// <summary>The way up.</summary>
    internal static readonly Vec Up = new(0, 1, 0);

    /// <summary>A rectangle, by its left, right, lower and upper sides.</summary>
    internal static (double U, double V)[] Rectangle(double left, double right, double low, double high) =>
        [(right, high), (left, high), (left, low), (right, low)];

    /// <summary>The same with its corners cut off, so far along each side.</summary>
    internal static (double U, double V)[] CutRectangle(double left, double right, double low, double high, double cut) =>
        [
            (right, high - cut), (right - cut, high), (left + cut, high), (left, high - cut),
            (left, low + cut), (left + cut, low), (right - cut, low), (right, low + cut),
        ];

    /// <summary>
    /// A plate on a side, with a convex outline, from one distance out to another. Its outer edges are broken by a bevel;
    /// what lies against the side is not.
    /// </summary>
    internal static Mesh Plate(Side side, double from, double to, double bevel, params (double U, double V)[] outline) =>
        bevel > 0
            ? Stack(side, (from, outline), (to - bevel, outline), (to, Inside(outline, bevel)))
            : Stack(side, (from, outline), (to, outline));

    /// <summary>A solid on a side through convex outlines, each at its distance out, from the innermost.</summary>
    internal static Mesh Stack(Side side, params (double Out, (double U, double V)[] Outline)[] levels) =>
        Loft.Between(
            [.. levels.Select(l => new Frame(
                Metres(side.At(0, 0, l.Out)), side.Right.ToVector3(), side.Up.ToVector3(), [.. l.Outline.Select(p => (M(p.U), M(p.V)))]))],
            Crease);

    /// <summary>A straight bar between two points, so wide and so high, with its four long edges cut by so much.</summary>
    /// <param name="from">The one end's middle.</param>
    /// <param name="to">The other's.</param>
    /// <param name="up">The way of its height; only its part across the bar counts.</param>
    /// <param name="width">Across, to the side.</param>
    /// <param name="height">Along <paramref name="up"/>.</param>
    /// <param name="cut">How much is cut off each long edge; none leaves them square.</param>
    internal static Mesh Bar(Vec from, Vec to, Vec up, double width, double height, double cut = 0)
    {
        var way = (to - from).Unit();
        var high = (up - way * up.Dot(way)).Unit();
        var side = new Side(from, high.Cross(way), high);
        var (w, h) = (width / 2, height / 2);
        return Plate(side, 0, (to - from).Length(), 0, cut > 0 ? CutRectangle(-w, w, -h, h, cut) : Rectangle(-w, w, -h, h));
    }

    /// <summary>A round solid along a way from a point: at each distance along it, a radius. The distances grow.</summary>
    internal static Mesh Round(Vec from, Vec way, int sides, params (double Along, double Radius)[] profile)
    {
        var along = way.Unit();
        var up = (Math.Abs(along.Y) > 0.9 ? new Vec(0, 0, 1) : Up) is var u ? (u - along * u.Dot(along)).Unit() : default;
        var right = up.Cross(along);
        return Loft.Between(
            [.. profile.Select(p => new Frame(
                Metres(from + along * p.Along), right.ToVector3(), up.ToVector3(), Profiles.Ellipse(M(2 * p.Radius), M(2 * p.Radius), sides)))],
            Math.Max(Crease, 360f / sides + 5),
            capsFromMiddle: sides > 8);
    }

    /// <summary>
    /// A bolt's head on a side, a little narrower at its top, going a little into what it holds: square, as on heavy plate, or
    /// with six sides where one stands close to it. <paramref name="radius"/> is half its width over the flats.
    /// </summary>
    internal static Mesh Bolt(Side side, double u, double v, double radius, double height, bool square = true)
    {
        (double U, double V)[] Head(double r) => square
            ? Rectangle(u - r, u + r, v - r, v + r)
            : [.. Enumerable.Range(0, 6).Select(i => Math.SinCos(Math.PI / 3 * i)).Select(a => (u + 1.155 * r * a.Cos, v + 1.155 * r * a.Sin))];
        return Stack(side, (-2, Head(radius)), (height, Head(0.86 * radius)));
    }

    /// <summary>A rivet's round head on a side: what is never to be opened is riveted, and what is taken off again is bolted.</summary>
    internal static Mesh Rivet(Side side, double u, double v, double radius, double height)
    {
        const int sides = 6;
        var mesh = new MeshBuilder();
        int Point(Vec p, Vec n) => mesh.Vertex(M(p.X), M(p.Y), M(p.Z), (float)n.X, (float)n.Y, (float)n.Z);
        var way = Enumerable.Range(0, sides).Select(i => Math.SinCos(2 * Math.PI * i / sides)).Select(a => side.Right * a.Cos + side.Up * a.Sin).ToArray();
        // Its light is that of a dome, though its form is a low cone.
        var ring = way.Select(w => Point(side.At(u, v, -2) + w * radius, (w * 0.9 + side.Out * 0.44).Unit())).ToArray();
        var under = way.Select(w => Point(side.At(u, v, -2) + w * radius, side.Out * -1)).ToArray();
        var top = Point(side.At(u, v, height), side.Out);
        for (var i = 0; i < sides; i++)
        {
            mesh.Triangle(top, ring[i], ring[(i + 1) % sides]);
        }

        for (var i = 1; i + 1 < sides; i++)
        {
            mesh.Triangle(under[0], under[i + 1], under[i]);
        }

        return mesh.Build();
    }

    /// <summary>
    /// A closed band round a hole: loops with the same number of points, each in the same turn, joined to the next and the last to the first.
    /// The loops go once round the band's own section. Every face is flat.
    /// </summary>
    internal static Mesh Band(params Vec[][] loops)
    {
        var mesh = new MeshBuilder();
        var count = loops[0].Length;
        var turn = Volume(loops) > 0 ? 1 : -1;
        for (var i = 0; i < loops.Length; i++)
        {
            var (one, other) = (loops[i], loops[(i + 1) % loops.Length]);
            for (var j = 0; j < count; j++)
            {
                var next = (j + 1) % count;
                Face(one[j], one[next], other[next]);
                Face(one[j], other[next], other[j]);
            }
        }

        return mesh.Build();

        void Face(Vec a, Vec b, Vec c)
        {
            if (turn < 0)
            {
                (b, c) = (c, b);
            }

            var n = (b - a).Cross(c - a).Unit();
            int Point(Vec p) => mesh.Vertex(M(p.X), M(p.Y), M(p.Z), (float)n.X, (float)n.Y, (float)n.Z);
            mesh.Triangle(Point(a), Point(b), Point(c));
        }
    }

    /// <summary>
    /// A closed tube through loops with the same number of points, each in the same turn, with an end on the first and on the last. Unlike a loft's,
    /// its loops need not be flat nor in line, so that it may be bent, torn and uneven. Every face is flat.
    /// </summary>
    internal static Mesh Tube(params Vec[][] loops) => Tube(null, loops);

    /// <summary>The same of a section that is not convex, such as a channel's.</summary>
    /// <param name="section">The section's outline, counter-clockwise, a point for each of a loop's; none for a convex one.</param>
    /// <param name="loops">The loops.</param>
    internal static Mesh Tube((double U, double V)[]? section, params Vec[][] loops)
    {
        var faces = new List<(Vec, Vec, Vec)>();
        var count = loops[0].Length;
        for (var i = 0; i + 1 < loops.Length; i++)
        {
            for (var j = 0; j < count; j++)
            {
                var next = (j + 1) % count;
                var (a, b, c, d) = (loops[i][j], loops[i][next], loops[i + 1][next], loops[i + 1][j]);
                // Of three corners, long and thin between its loops, it would go through itself if its three diagonals ran round it: so each goes on from the first
                // point, or to the second.
                faces.AddRange((count == 3 ? j != 1 : BendsLessAcross(a, b, c, d)) ? [(a, b, c), (a, c, d)] : [(a, b, d), (b, c, d)]);
            }
        }

        End(loops[0], true);
        End(loops[^1], false);
        return Flat(faces);

        void End(Vec[] loop, bool first)
        {
            if (section is not null)
            {
                faces.AddRange(Triangles(section, [.. Enumerable.Range(0, count)]).Select(t => first ? (loop[t.A], loop[t.C], loop[t.B]) : (loop[t.A], loop[t.B], loop[t.C])));
                return;
            }

            if (count == 3)
            {
                faces.Add(first ? (loop[0], loop[2], loop[1]) : (loop[0], loop[1], loop[2]));
                return;
            }

            var middle = loop.Aggregate(default(Vec), (sum, p) => sum + p) * (1.0 / count);
            for (var j = 0; j < count; j++)
            {
                var next = (j + 1) % count;
                faces.Add(first ? (middle, loop[next], loop[j]) : (middle, loop[j], loop[next]));
            }
        }
    }

    /// <summary>A sheet round a hole of any form, whose outer border is sharp and whose inner one is as thick as its last two loops are apart.</summary>
    internal static Mesh Collar(Vec[] outer, Vec[] inner, Vec[] under)
    {
        var faces = new List<(Vec, Vec, Vec)>();
        for (var j = 0; j < outer.Length; j++)
        {
            var next = (j + 1) % outer.Length;
            faces.AddRange([(inner[j], inner[next], under[next]), (inner[j], under[next], under[j])]);
            // Both sides are folded alike, or they would go through each other where they meet.
            faces.AddRange(BendsLessAcross(outer[j], outer[next], inner[next], inner[j])
                ? [(outer[j], outer[next], inner[next]), (outer[j], inner[next], inner[j]), (outer[j], under[next], outer[next]), (outer[j], under[j], under[next])]
                : [(outer[j], outer[next], inner[j]), (outer[next], inner[next], inner[j]), (outer[j], under[j], outer[next]), (outer[next], under[j], under[next])]);
        }

        return Flat(faces);
    }

    /// <summary>Whether four corners that need not be in one plane are bent less along the way from the first to the third than along the other.</summary>
    private static bool BendsLessAcross(Vec a, Vec b, Vec c, Vec d) =>
        (b - a).Cross(c - a).Unit().Dot((c - a).Cross(d - a).Unit()) >= (b - a).Cross(d - a).Unit().Dot((c - b).Cross(d - b).Unit()) - 1e-6;

    /// <summary>
    /// A plate with any outline that does not cross itself, also one that is notched and jagged. Where it has been folded, that is along
    /// a straight line between two of its points.
    /// </summary>
    /// <param name="outline">The outline, counter-clockwise seen from outside.</param>
    /// <param name="front">Where each of its points is on the outside.</param>
    /// <param name="back">The same on the inside.</param>
    /// <param name="folds">The two points of each fold, by their places in the outline; the first is the lesser.</param>
    internal static Mesh Slab((double U, double V)[] outline, Func<int, Vec> front, Func<int, Vec> back, params (int From, int To)[] folds)
    {
        var faces = new List<(Vec, Vec, Vec)>();
        int[] rest = [.. Enumerable.Range(0, outline.Length)];
        foreach (var (from, to) in folds)
        {
            Fill([.. rest.Where(i => i >= from && i <= to)]);
            rest = [.. rest.Where(i => i <= from || i >= to)];
        }

        Fill(rest);
        for (var i = 0; i < outline.Length; i++)
        {
            var next = (i + 1) % outline.Length;
            faces.Add((back(i), back(next), front(next)));
            faces.Add((back(i), front(next), front(i)));
        }

        return Flat(faces);

        void Fill(int[] points)
        {
            foreach (var (a, b, c) in Triangles(outline, points))
            {
                faces.Add((front(a), front(b), front(c)));
                faces.Add((back(a), back(c), back(b)));
            }
        }
    }

    /// <summary>A flat outline as triangles: the bluntest ear that holds no other point is cut off, and so on.</summary>
    private static IEnumerable<(int A, int B, int C)> Triangles((double U, double V)[] outline, int[] points)
    {
        var left = points.ToList();
        while (left.Count > 3)
        {
            var (best, least) = (-1, double.NegativeInfinity);
            for (var i = 0; i < left.Count; i++)
            {
                var (a, b, c) = (outline[left[(i + left.Count - 1) % left.Count]], outline[left[i]], outline[left[(i + 1) % left.Count]]);
                var area = Turn(a, b, c);
                if (area <= 0 || left.Any(k => outline[k] != a && outline[k] != b && outline[k] != c && Turn(a, b, outline[k]) >= 0 && Turn(b, c, outline[k]) >= 0 && Turn(c, a, outline[k]) >= 0))
                {
                    continue;
                }

                // How far the ear's point is from its foot, against the foot's length: slivers come last.
                var shape = area / Math.Max(Away(a, b), Math.Max(Away(b, c), Away(c, a)));
                if (shape > least)
                {
                    (best, least) = (i, shape);
                }
            }

            if (best < 0)
            {
                throw new InvalidOperationException("The outline crosses itself.");
            }

            yield return (left[(best + left.Count - 1) % left.Count], left[best], left[(best + 1) % left.Count]);
            left.RemoveAt(best);
        }

        yield return (left[0], left[1], left[2]);

        static double Turn((double U, double V) a, (double U, double V) b, (double U, double V) c) => (b.U - a.U) * (c.V - a.V) - (b.V - a.V) * (c.U - a.U);
        static double Away((double U, double V) a, (double U, double V) b) => (b.U - a.U) * (b.U - a.U) + (b.V - a.V) * (b.V - a.V);
    }

    /// <summary>
    /// A drop of metal that has run and frozen: pointed where it came from, thickest near its other end, and round all over.
    /// </summary>
    internal static Mesh Drop(Vec from, Vec to, double radius) => Drop(5, radius, from, to);

    /// <summary>The same, with so many sides, from the first of the points past the others to the last.</summary>
    internal static Mesh Drop(int sides, double radius, params Vec[] points)
    {
        var (from, to) = (points[^2], points[^1]);
        var way = (to - from).Unit();
        var one = (Math.Abs(way.Y) > 0.8 ? new Vec(1, 0, 0.3) : Up) is var any ? (any - way * any.Dot(way)).Unit() : default;
        var other = way.Cross(one);
        var middle = to - way * Math.Min(0.62 * radius, 0.4 * (to - from).Length());
        var mesh = new MeshBuilder();
        int Point(Vec p, Vec n) => mesh.Vertex(M(p.X), M(p.Y), M(p.Z), (float)n.X, (float)n.Y, (float)n.Z);
        // It is thinner where it only ran past.
        int[][] rings =
        [
            .. points[1..^1].Append(middle).Select((p, k) => Enumerable.Range(0, sides).Select(i => Math.SinCos(2 * Math.PI * i / sides)).Select(a => one * a.Cos + other * a.Sin)
                .Select(n => Point(p + n * (k + 3 > points.Length ? radius : 0.6 * radius), n)).ToArray()),
        ];
        var (first, last) = (Point(points[0], way * -1), Point(to, way));
        for (var i = 0; i < sides; i++)
        {
            var next = (i + 1) % sides;
            mesh.Triangle(first, rings[0][next], rings[0][i]);
            for (var k = 0; k + 1 < rings.Length; k++)
            {
                mesh.Triangle(rings[k][i], rings[k][next], rings[k + 1][next]);
                mesh.Triangle(rings[k][i], rings[k + 1][next], rings[k + 1][i]);
            }

            mesh.Triangle(last, rings[^1][i], rings[^1][next]);
        }

        return mesh.Build();
    }

    /// <summary>
    /// A heap on the ground, round all over: rings round it, by their height and their points along x and z in millimetres, from its foot up, each going from x towards minus z.
    /// </summary>
    internal static Mesh Mound(params (double Up, (double X, double Z)[] Points)[] rings)
    {
        var count = rings[0].Points.Length;
        Vec[] points = [.. rings.SelectMany(r => r.Points.Select(p => new Vec(p.X, r.Up, p.Z)))];
        points = [.. points, points.TakeLast(count).Aggregate(default(Vec), (sum, p) => sum + p) * (1.0 / count)];
        var faces = new List<(int A, int B, int C)>();
        for (var j = 0; j < count; j++)
        {
            var next = (j + 1) % count;
            for (var i = 0; i + 1 < rings.Length; i++)
            {
                faces.AddRange([(i * count + j, i * count + next, (i + 1) * count + next), (i * count + j, (i + 1) * count + next, (i + 1) * count + j)]);
            }

            faces.Add(((rings.Length - 1) * count + j, (rings.Length - 1) * count + next, points.Length - 1));
        }

        var normals = new Vec[points.Length];
        foreach (var (a, b, c) in faces)
        {
            var n = (points[b] - points[a]).Cross(points[c] - points[a]);
            (normals[a], normals[b], normals[c]) = (normals[a] + n, normals[b] + n, normals[c] + n);
        }

        var mesh = new MeshBuilder();
        int Point(Vec p, Vec n) => mesh.Vertex(M(p.X), M(p.Y), M(p.Z), (float)n.X, (float)n.Y, (float)n.Z);
        int[] over = [.. points.Select((p, i) => Point(p, normals[i].Unit()))];
        foreach (var (a, b, c) in faces)
        {
            mesh.Triangle(over[a], over[b], over[c]);
        }

        int[] under = [.. points.Take(count).Select(p => Point(p, Up * -1))];
        for (var j = 1; j + 1 < count; j++)
        {
            mesh.Triangle(under[0], under[j + 1], under[j]);
        }

        return mesh.Build();
    }

    /// <summary>A closed body of flat faces, turned the right way out.</summary>
    private static Mesh Flat(List<(Vec A, Vec B, Vec C)> faces)
    {
        var mesh = new MeshBuilder();
        var turned = faces.Sum(f => f.A.Dot(f.B.Cross(f.C))) < 0;
        foreach (var (a, second, third) in faces)
        {
            var (b, c) = turned ? (third, second) : (second, third);
            var n = (b - a).Cross(c - a).Unit();
            int Point(Vec p) => mesh.Vertex(M(p.X), M(p.Y), M(p.Z), (float)n.X, (float)n.Y, (float)n.Z);
            mesh.Triangle(Point(a), Point(b), Point(c));
        }

        return mesh.Build();
    }

    private static double Volume(Vec[][] loops)
    {
        var sum = 0.0;
        for (var i = 0; i < loops.Length; i++)
        {
            var (one, other) = (loops[i], loops[(i + 1) % loops.Length]);
            for (var j = 0; j < one.Length; j++)
            {
                var next = (j + 1) % one.Length;
                sum += one[j].Dot(one[next].Cross(other[next])) + one[j].Dot(other[next].Cross(other[j]));
            }
        }

        return sum;
    }

    /// <summary>A convex outline with every side moved so far in.</summary>
    /// <remarks>The same as the private <c>CarbineShapes.Inside</c>, until that is made internal: then this one goes.</remarks>
    internal static (double U, double V)[] Inside((double U, double V)[] outline, double by) =>
        [.. outline.Select((p, i) =>
        {
            var (before, after) = (outline[(i + outline.Length - 1) % outline.Length], outline[(i + 1) % outline.Length]);
            static (double U, double V) Inwards((double U, double V) a, (double U, double V) b)
            {
                var (du, dv) = (b.U - a.U, b.V - a.V);
                var length = Math.Sqrt(du * du + dv * dv);
                return (-dv / length, du / length);
            }

            var (m, n) = (Inwards(before, p), Inwards(p, after));
            var way = by / (1 + m.U * n.U + m.V * n.V);
            return (p.U + (m.U + n.U) * way, p.V + (m.V + n.V) * way);
        })];

    /// <summary>A point in metres, from millimetres.</summary>
    internal static Vector3 Metres(Vec p) => new(M(p.X), M(p.Y), M(p.Z));

    internal static float M(double millimetres) => (float)(millimetres * 0.001);
}
