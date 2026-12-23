using System.Numerics;

namespace Gametest.Generators;

/// <summary>A hole in a wall: from where along it and how high up, how wide and how high.</summary>
internal readonly record struct OutpostHole(float Along, float Up, float Wide, float High);

/// <summary>
/// Builds a piece of the outpost out of a few kinds of bodies: boxes with edges that are not sharp, beams, tubes, walls with holes in them, sheets of roof. Each is placed in the frame that is set at the time.
/// </summary>
/// <param name="level">How much is left out: 0 has everything, 1 what is seen from across the yard, 2 what is seen from the silo.</param>
/// <param name="ground">The ground's height at a point.</param>
internal sealed partial class OutpostShell(int level, Func<double, double, double> ground)
{
    // Edges are this broad where nothing else is said.
    private const float Edge = 0.012f;

    private static readonly Vector3[] Axes = [Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ];

    private readonly List<float> positions = [];
    private readonly List<float> normals = [];
    private readonly List<float> along = [];
    private readonly List<float> laid = [];
    private readonly List<float> weather = [];
    private readonly List<byte> traits = [];
    private readonly List<int> indices = [];
    private int bodies;

    /// <summary>How much is left out.</summary>
    public int Level => level;

    /// <summary>Whether everything is there.</summary>
    public bool IsFine => level == 0;

    /// <summary>Where what is built now is placed: from its own metres to the outpost's.</summary>
    public Matrix4x4 Frame { get; set; } = Matrix4x4.Identity;

    /// <summary>Which of the lamps lights what is built now, or 0.</summary>
    public byte Lamp { get; set; }

    /// <summary>How worn it is, 0 to 1.</summary>
    public float Worn { get; set; }

    /// <summary>The number of chance that round things built now have, or less than nothing for one of their own.</summary>
    public float Coat { get; set; } = -1;

    /// <summary>The ground's height at a point.</summary>
    public float GroundAt(double x, double z) => (float)ground(x, z);

    /// <summary>All of it.</summary>
    public OutpostMesh Build() => new(new Mesh([.. positions], [.. normals], [.. indices]), [.. along], [.. laid], [.. weather], [.. traits]);

    /// <summary>A number of chance from 0 to 1 for what is built next, always the same.</summary>
    public float Chance(int row = 0) => (float)HighlandStone.Chance((bodies * 16) + row, 6_107);

    /// <summary>A box from one corner to the opposite.</summary>
    /// <param name="from">Its least corner.</param>
    /// <param name="to">Its greatest.</param>
    /// <param name="stuff">What it is made of.</param>
    /// <param name="edge">How broad its edges are; 0 is sharp.</param>
    /// <param name="grain">Which way U goes: 0, 1 or 2 for x, y or z; its longest side when it is not said.</param>
    /// <param name="chance">Its number of chance.</param>
    public void Box(Vector3 from, Vector3 to, OutpostStuff stuff, float edge = Edge, int grain = -1, float chance = -1)
    {
        var size = to - from;
        grain = grain < 0 ? Longest(size) : grain;
        var own = chance >= 0 ? chance : Chance();
        edge = level == 0 ? Math.Min(edge, 0.3f * Math.Min(size.X, Math.Min(size.Y, size.Z))) : 0;
        // A slab's own metres go from its corner: the shader draws its rim and its cracks by them.
        var start = stuff == OutpostStuff.Slab ? default : new Vector2(7 * Chance(1), 5 * Chance(2));
        bodies++;
        // A corner has a point on each of the three sides that meet there.
        var points = new int[24];
        for (var i = 0; i < 24; i++)
        {
            var (corner, axis) = (i / 3, i % 3);
            // On its own side it is all the way out, and drawn in along the two others.
            var share = new Vector3(corner & 1, corner >> 1 & 1, corner >> 2 & 1);
            var drawnIn = edge * (Vector3.One - Axes[axis]) * (Vector3.One - (2 * share));
            var at = from + (share * size) + drawnIn;
            var normal = Axes[axis] * ((2 * share[axis]) - 1);
            var u = axis == grain ? (axis + 1) % 3 : grain;
            var v = 3 - axis - u;
            points[i] = Point(at, normal, Axes[u], start + new Vector2(at[u] - from[u], at[v] - from[v]), stuff, own, to.Y - at.Y);
        }

        for (var side = 0; side < 6; side++)
        {
            var axis = side / 2;
            var (first, a, b) = (side % 2 << axis, 1 << ((axis + 1) % 3), 1 << ((axis + 2) % 3));
            Four(points[(3 * first) + axis], points[(3 * (first | a)) + axis], points[(3 * (first | a | b)) + axis], points[(3 * (first | b)) + axis], side % 2 == 0);
        }

        if (edge > 0)
        {
            Edges(points);
        }
    }

    /// <summary>A beam between two points, so wide across and so high.</summary>
    public void Beam(Vector3 from, Vector3 to, float wide, float high, OutpostStuff stuff, float edge = Edge, Vector3? up = null, float chance = -1)
    {
        var length = Vector3.Distance(from, to);
        if (length < 1e-4f)
        {
            return;
        }

        var before = Frame;
        Frame = Between(from, to, up ?? Vector3.UnitY) * before;
        Box(new Vector3(0, -high / 2, -wide / 2), new Vector3(length, high / 2, wide / 2), stuff, edge, 0, chance);
        Frame = before;
    }

    /// <summary>A round rod between two points.</summary>
    public void Rod(Vector3 from, Vector3 to, float radius, OutpostStuff stuff, int sides = 10, bool isOpen = false) => Tube([from, to], radius, stuff, sides, isOpen);

    /// <summary>A tube along a line of points.</summary>
    public void Tube(IReadOnlyList<Vector3> line, float radius, OutpostStuff stuff, int sides = 8, bool isOpen = false) => Lathed(line, [.. line.Select(_ => radius)], stuff, sides, isOpen);

    /// <summary>The same, of its own thickness at each point. It can be seen from its inside instead, as a dish or a bowl is.</summary>
    public void Lathed(IReadOnlyList<Vector3> line, IReadOnlyList<float> radii, OutpostStuff stuff, int sides = 8, bool isOpen = false, bool isInside = false)
    {
        sides = level == 0 ? sides : Math.Max(3, sides / (level + 1));
        var own = Coat < 0 ? Chance() : Coat;
        LathedSides(line, radii, stuff, sides, own, isInside);
        if (!isOpen)
        {
            Cap(line[0], -Vector3.Normalize(line[1] - line[0]), radii[0], stuff, sides, own);
            Cap(line[^1], Vector3.Normalize(line[^1] - line[^2]), radii[^1], stuff, sides, own);
        }
    }

    /// <summary>The rings of something lathed, one at each point of its line, and what is between them.</summary>
    private void LathedSides(IReadOnlyList<Vector3> line, IReadOnlyList<float> radii, OutpostStuff stuff, int sides, float own, bool isInside)
    {
        bodies++;
        var way = Vector3.Normalize(line[1] - line[0]);
        var right = Vector3.Normalize(Vector3.Cross(Math.Abs(way.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY, way));
        var gone = 0f;
        var before = -1;
        for (var i = 0; i < line.Count; i++)
        {
            var next = Vector3.Normalize(line[Math.Min(i + 1, line.Count - 1)] - line[Math.Max(i - 1, 0)]);
            right = Vector3.Normalize(right - (Vector3.Dot(right, next) * next));
            var over = Vector3.Cross(next, right);
            gone += i > 0 ? Vector3.Distance(line[i], line[i - 1]) : 0;
            // Where it grows wider its side faces back, and where it narrows, ahead.
            var (last, ahead) = (Math.Max(i - 1, 0), Math.Min(i + 1, line.Count - 1));
            var (goes, grows) = (Vector3.Distance(line[last], line[ahead]), radii[ahead] - radii[last]);
            var ring = Ring((line[i], next, right, over), (radii[i], goes, grows, gone), (stuff, own), sides, isInside);

            for (var k = 0; k < sides && before >= 0; k++)
            {
                Four(before + k, before + k + 1, ring + k + 1, ring + k, isInside);
            }

            before = ring;
        }
    }

    /// <summary>One ring of what is lathed: its points, turned as its side is there. What a machine has laid lies in rings, one on the other: there U goes round.</summary>
    /// <returns>The first of them.</returns>
    private int Ring((Vector3 Middle, Vector3 Next, Vector3 Right, Vector3 Over) at, (float Radius, float Goes, float Grows, float Gone) is_, (OutpostStuff Stuff, float Chance) of, int sides, bool isInside)
    {
        var first = positions.Count / 3;
        var isLaid = of.Stuff == OutpostStuff.Printed;
        var facing = isInside ? -1 : 1;
        for (var k = 0; k <= sides; k++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * k / sides);
            var outward = (cos * at.Right) + (sin * at.Over);
            var round = MathF.Tau * is_.Radius * k / sides;
            Point(at.Middle + (is_.Radius * outward), facing * Vector3.Normalize((is_.Goes * outward) - (is_.Grows * at.Next)), isLaid ? Vector3.Cross(at.Next, outward) : at.Next, isLaid ? new Vector2(round, is_.Gone) : new Vector2(is_.Gone, round), of.Stuff, of.Chance, 0.2f);
        }

        return first;
    }

    /// <summary>A flat piece with these corners, counter-clockwise from its front; its U goes from the first to the second.</summary>
    /// <param name="corners">Three or more, in one plane, bulging nowhere inward.</param>
    /// <param name="stuff">What it is made of.</param>
    /// <param name="start">Where U and V are 0, from its first corner.</param>
    /// <param name="runs">How far under an edge that water runs from its highest corner is.</param>
    /// <param name="chance">Its number of chance.</param>
    /// <param name="way">Which way U goes, when it is not from the first to the second.</param>
    public void Flat(ReadOnlySpan<Vector3> corners, OutpostStuff stuff, Vector2 start = default, float runs = 0, float chance = -1, Vector3 way = default)
    {
        var u = Vector3.Normalize(way == default ? corners[1] - corners[0] : way);
        var normal = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[^1] - corners[0]));
        var v = Vector3.Cross(normal, u);
        var own = chance >= 0 ? chance : Chance();
        bodies++;
        var top = float.NegativeInfinity;
        foreach (var corner in corners)
        {
            top = Math.Max(top, corner.Y);
        }

        var first = positions.Count / 3;
        foreach (var corner in corners)
        {
            var from = corner - corners[0];
            Point(corner, normal, u, start + new Vector2(Vector3.Dot(from, u), Vector3.Dot(from, v)), stuff, own, runs + top - corner.Y);
        }

        for (var i = 2; i < corners.Length; i++)
        {
            Three(first, first + i - 1, first + i);
        }
    }

    /// <summary>A flat piece that is seen from both sides, so thick.</summary>
    public void Plate(ReadOnlySpan<Vector3> corners, float thick, OutpostStuff stuff, OutpostStuff? back = null, float chance = -1)
    {
        var normal = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[^1] - corners[0]));
        var behind = new Vector3[corners.Length];
        for (var i = 0; i < corners.Length; i++)
        {
            behind[i] = corners[corners.Length - 1 - i] - (thick * normal);
        }

        var way = corners[1] - corners[0];
        Flat(corners, stuff, chance: chance);
        Flat(behind, back ?? stuff, chance: chance, way: way);
        for (var i = 0; i < corners.Length; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
            Flat([b, a, a - (thick * normal), b - (thick * normal)], stuff, chance: chance);
        }
    }

    /// <summary>
    /// A wall with holes, from its foot's left end as one sees it from outside: its outer side, its inner side, and the sides of its holes. Its ends and its top are for others.
    /// </summary>
    /// <param name="foot">Its left end's foot.</param>
    /// <param name="way">Which way it goes, of length one.</param>
    /// <param name="length">How long it is.</param>
    /// <param name="high">How high.</param>
    /// <param name="thick">How thick; 0 has no inner side.</param>
    /// <param name="stuff">What its outer side is made of.</param>
    /// <param name="inner">And its inner.</param>
    /// <param name="holes">The holes, none over another.</param>
    /// <param name="start">Where U is 0 along it.</param>
    public void Wall(Vector3 foot, Vector3 way, float length, float high, float thick, OutpostStuff stuff, OutpostStuff inner, IReadOnlyList<OutpostHole> holes, float start = 0)
    {
        var @out = Vector3.Cross(way, Vector3.UnitY);
        var own = Chance(3);
        float[] cuts = [.. holes.SelectMany(h => new[] { h.Along, h.Along + h.Wide }).Append(0).Append(length).Distinct().Order()];
        for (var i = 0; i + 1 < cuts.Length; i++)
        {
            var (left, right) = (cuts[i], cuts[i + 1]);
            var bottom = 0f;
            foreach (var hole in holes.Where(h => h.Along < right - 1e-4f && h.Along + h.Wide > left + 1e-4f).OrderBy(h => h.Up))
            {
                Piece(left, right, bottom, hole.Up);
                bottom = hole.Up + hole.High;
            }

            Piece(left, right, bottom, high);
        }

        foreach (var hole in thick > 0 ? holes : [])
        {
            var (a, b) = (foot + (way * hole.Along) + (Vector3.UnitY * hole.Up), way * hole.Wide);
            var (c, d) = (Vector3.UnitY * hole.High, -@out * thick);
            Flat([a, a + b, a + b + d, a + d], stuff, runs: 1);
            Flat([a + c + b, a + c, a + c + d, a + c + b + d], stuff, runs: 1);
            Flat([a, a + d, a + d + c, a + c], stuff, runs: 0.3f);
            Flat([a + b + d, a + b, a + b + c, a + b + c + d], stuff, runs: 0.3f);
        }

        void Piece(float left, float right, float low, float top)
        {
            if (top - low < 1e-4f)
            {
                return;
            }

            var (a, b) = (foot + (way * left) + (Vector3.UnitY * low), foot + (way * right) + (Vector3.UnitY * low));
            var up = Vector3.UnitY * (top - low);
            // Under a hole the water runs from its sill, and over it from the wall's top.
            Flat([a, b, b + up, a + up], stuff, new Vector2(start + left, low), high - top, own);
            if (thick > 0)
            {
                Flat([b - (thick * @out), a - (thick * @out), a - (thick * @out) + up, b - (thick * @out) + up], inner, new Vector2(start + left, low), high - top, own);
            }
        }
    }

    /// <summary>
    /// A sheet of roof, from its eaves to its ridge: its corners as one sees it from above, the eaves' left end first. The seams run from the eaves up.
    /// </summary>
    public void Roof(Vector3 left, Vector3 right, Vector3 rightUp, Vector3 leftUp, float thick, OutpostStuff under)
    {
        var way = Vector3.Normalize(right - left);
        var normal = Vector3.Normalize(Vector3.Cross(right - left, leftUp - left));
        var down = -thick * normal;
        var own = Chance(3);
        // V is how far it is from the ridge.
        var high = Vector3.Distance(left, leftUp);
        var length = Vector3.Distance(left, right);
        Flat([left, right, rightUp, leftUp], OutpostStuff.Sheet, default, 0, own);
        Flat([right + down, left + down, leftUp + down, rightUp + down], under, way: Vector3.Normalize(leftUp - left));
        Flat([left + down, right + down, right, left], OutpostStuff.Sheet, new Vector2(0, -1), 0, own);
        Flat([right + down, rightUp + down, rightUp, right], OutpostStuff.Sheet, new Vector2(0.1f, 0.1f), 0, own);
        Flat([leftUp + down, left + down, left, leftUp], OutpostStuff.Sheet, new Vector2(0.1f, 0.1f), 0, own);
        if (level > 1)
        {
            return;
        }

        const float seam = 0.45f;
        var up = Vector3.Normalize(leftUp - left);
        for (var at = seam; at < length - 0.1f; at += seam)
        {
            var from = left + (way * at) + (0.012f * normal);
            Beam(from + (0.02f * up), from + (up * (high - 0.02f)), 0.016f, 0.036f, OutpostStuff.Sheet, 0.004f, normal);
        }
    }

    /// <summary>The frame of something that stands at a point of the ground, turned so much round the upright, in degrees.</summary>
    public static Matrix4x4 Standing(Vector3 at, float turnDegrees = 0) => Matrix4x4.CreateRotationY(turnDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);

    /// <summary>The frame whose x goes from one point to another, and whose y goes as nearly up as it can.</summary>
    public static Matrix4x4 Between(Vector3 from, Vector3 to, Vector3 up)
    {
        var x = Vector3.Normalize(to - from);
        if (Math.Abs(Vector3.Dot(x, up)) > 0.999f)
        {
            up = Math.Abs(x.X) < 0.9f ? Vector3.UnitX : Vector3.UnitZ;
        }

        var z = Vector3.Normalize(Vector3.Cross(x, up));
        var y = Vector3.Cross(z, x);
        return new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, from.X, from.Y, from.Z, 1);
    }

    /// <summary>A point of the form, in the frame that is set.</summary>
    public int Point(Vector3 at, Vector3 normal, Vector3 way, Vector2 lies, OutpostStuff stuff, float chance, float runs, float high = float.NaN)
    {
        var (p, n, u) = (Vector3.Transform(at, Frame), Vector3.Normalize(Vector3.TransformNormal(normal, Frame)), Vector3.Normalize(Vector3.TransformNormal(way, Frame)));
        positions.AddRange([p.X, p.Y, p.Z]);
        normals.AddRange([n.X, n.Y, n.Z]);
        along.AddRange([u.X, u.Y, u.Z]);
        laid.AddRange([lies.X, lies.Y]);
        weather.AddRange([float.IsNaN(high) ? Math.Max(p.Y - (float)ground(p.X, p.Z), 0) : high, runs]);
        traits.AddRange([(byte)stuff, Byte(chance), Byte(Worn), Lamp]);
        return (positions.Count / 3) - 1;
    }

    /// <summary>A triangle, counter-clockwise from outside.</summary>
    public void Three(int a, int b, int c) => indices.AddRange([a, b, c]);

    /// <summary>Two triangles; turned over when it is said so.</summary>
    public void Four(int a, int b, int c, int d, bool isTurned)
    {
        if (isTurned)
        {
            indices.AddRange([a, d, c, a, c, b]);
        }
        else
        {
            indices.AddRange([a, b, c, a, c, d]);
        }
    }

    private static int Longest(Vector3 size)
    {
        if (size.X >= size.Y && size.X >= size.Z)
        {
            return 0;
        }

        return size.Y >= size.Z ? 1 : 2;
    }

    private static byte Byte(float share) => (byte)MathF.Round(Math.Clamp(share, 0, 1) * 255);

    /// <summary>The strips along a box's twelve edges, and the small triangles at its eight corners.</summary>
    private void Edges(int[] points)
    {
        for (var axis = 0; axis < 3; axis++)
        {
            var (a, b) = ((axis + 1) % 3, (axis + 2) % 3);
            for (var i = 0; i < 4; i++)
            {
                var near = ((i & 1) << a) | ((i >> 1) << b);
                var far = near | (1 << axis);
                Four(points[(3 * near) + a], points[(3 * far) + a], points[(3 * far) + b], points[(3 * near) + b], i is 0 or 3);
            }
        }

        for (var corner = 0; corner < 8; corner++)
        {
            var isEven = (corner & 1) + (corner >> 1 & 1) + (corner >> 2 & 1) is 1 or 3;
            Three(points[3 * corner], points[(3 * corner) + (isEven ? 1 : 2)], points[(3 * corner) + (isEven ? 2 : 1)]);
        }
    }

    private void Cap(Vector3 at, Vector3 way, float radius, OutpostStuff stuff, int sides, float own)
    {
        var right = Vector3.Normalize(Vector3.Cross(Math.Abs(way.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY, way));
        var over = Vector3.Cross(way, right);
        var first = positions.Count / 3;
        for (var k = 0; k < sides; k++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * k / sides);
            Point(at + (radius * ((cos * right) + (sin * over))), way, right, radius * new Vector2(cos, sin), stuff, own, 0);
        }

        for (var k = 2; k < sides; k++)
        {
            Three(first, first + k - 1, first + k);
        }
    }
}
