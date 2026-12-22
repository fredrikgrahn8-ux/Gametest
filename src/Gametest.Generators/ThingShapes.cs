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

    /// <summary>The meshes as one, their indices offset to follow each other.</summary>
    internal static Mesh Join(params IEnumerable<Mesh> meshes)
    {
        var positions = new List<float>();
        var normals = new List<float>();
        var indices = new List<int>();
        foreach (var mesh in meshes)
        {
            var offset = positions.Count / 3;
            positions.AddRange(mesh.Positions);
            normals.AddRange(mesh.Normals);
            indices.AddRange(mesh.Indices.Select(i => i + offset));
        }

        return new Mesh([.. positions], [.. normals], [.. indices]);
    }

    /// <summary>A convex outline with every side moved so far in.</summary>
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
