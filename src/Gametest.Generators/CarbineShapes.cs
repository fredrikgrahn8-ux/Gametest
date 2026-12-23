using System.Numerics;

namespace Gametest.Generators;

/// <summary>How the carbine's parts are shaped: in millimetres here, in metres in the meshes. Also points for their wear.</summary>
internal static class CarbineShapes
{
    private const double MmToM = 0.001;

    // How far a face lies beside another that would else be in its plane, so that the two do not fight to be seen.
    internal const double HairsBreadth = 0.25;

    // An edge at this angle or more is sharp. Corners in three steps of 30 degrees are round under it.
    internal const float Crease = 38f;

    // The same for a part with corners in two steps of 45 degrees.
    internal const float CoarseCrease = 50f;

    /// <summary>
    /// A section across the bore at x, from bottom to top: half its width to each side of z at its foot and at its head,
    /// with straight sides between, and its upper and lower corners rounded.
    /// </summary>
    internal readonly record struct Section(
        double X, double Bottom, double Top, double HalfBottom, double HalfTop, double RadiusTop, double RadiusBottom, double Z = 0)
    {
        /// <summary>A section with upright sides.</summary>
        public Section(double x, double bottom, double top, double half, double radiusTop, double radiusBottom, double z = 0)
            : this(x, bottom, top, half, half, radiusTop, radiusBottom, z)
        {
        }
    }

    /// <summary>
    /// A soft line through points in the order of their x, for an outline that is calm: it is level where it turns, and is
    /// never beyond two points that it runs between. Before the first and after the last it goes on level.
    /// </summary>
    internal static double Follow(double x, params (double X, double Y)[] points)
    {
        double Slope(int i) => (points[i + 1].Y - points[i].Y) / (points[i + 1].X - points[i].X);
        double Lean(int i)
        {
            if (i == 0 || i == points.Length - 1)
            {
                return Slope(Math.Min(i, points.Length - 2));
            }

            // Between two slopes the less steep has the most to say, and where they go opposite ways there is a top or a bottom.
            var (before, after) = (Slope(i - 1), Slope(i));
            return before * after > 0 ? 2 * before * after / (before + after) : 0;
        }

        if (x <= points[0].X || x >= points[^1].X)
        {
            return x <= points[0].X ? points[0].Y : points[^1].Y;
        }

        var k = Array.FindLastIndex(points, p => p.X <= x);
        var length = points[k + 1].X - points[k].X;
        var t = (x - points[k].X) / length;
        var (one, other) = (points[k].Y + Lean(k) * length * t, points[k + 1].Y - Lean(k + 1) * length * (1 - t));
        return one + (other - one) * t * t * (3 - 2 * t);
    }

    /// <summary>
    /// A bow from 0 to 1: level at first, and then steeper and steeper, as a quarter of an ellipse is. It stops so far along
    /// the quarter, short of its end, where it would be upright.
    /// </summary>
    internal static double Bow(double t, double most)
    {
        var x = most * Math.Clamp(t, 0, 1);
        return (1 - Math.Sqrt(1 - x * x)) / (1 - Math.Sqrt(1 - most * most));
    }

    /// <summary>
    /// A solid along the bore through the sections. The upper corners and the lower each have so many steps; one step is
    /// a chamfer, and none leaves the corner square.
    /// </summary>
    internal static Mesh Along(int topSteps, int bottomSteps, params Section[] sections) =>
        Loft.Between(
            [.. sections.Select(s => FrameAcross(s, topSteps, bottomSteps))],
            topSteps == 2 || bottomSteps == 2 ? CoarseCrease : Crease,
            capsFromMiddle: topSteps > 3 || bottomSteps > 3);

    /// <summary>
    /// A solid along the bore whose lower half is as one section and whose upper half is as another: the two meet where the lower ends
    /// and the upper begins, at one height and as wide. The rounded corners have three steps.
    /// </summary>
    internal static Mesh AlongHalves(params (Section Lower, Section Upper)[] sections) =>
        Loft.Between(
            [.. sections.Select(s =>
            {
                var right = new List<(double Z, double Y)>();
                Corner(right, s.Lower, 3, up: false);
                right.Add((s.Lower.HalfTop, s.Lower.Top));
                Corner(right, s.Upper, 3, up: true);
                return FrameAcross(s.Lower, right);
            })],
            Crease,
            capsFromMiddle: true);

    private static Frame FrameAcross(Section s, int topSteps, int bottomSteps)
    {
        var right = new List<(double Z, double Y)>();
        Corner(right, s, bottomSteps, up: false);
        Corner(right, s, topSteps, up: true);
        return FrameAcross(s, right);
    }

    /// <summary>The frame whose right half goes through these points from the bottom up; the left is its mirror image, so that the two are exactly alike.</summary>
    private static Frame FrameAcross(Section s, List<(double Z, double Y)> right)
    {
        var points = right.Select(p => (s.Z + p.Z, p.Y))
            .Concat(right.AsEnumerable().Reverse().Select(p => (s.Z - p.Z, p.Y)));
        return new Frame(new Vector3(M(s.X), 0, 0), Vector3.UnitZ, Vector3.UnitY, [.. points.Select(p => (M(p.Item1), M(p.Item2)))]);
    }

    /// <summary>
    /// The points of a rounded corner on the right side, from below and upwards. The arc begins, or ends, square to the
    /// side, which may lean.
    /// </summary>
    private static void Corner(List<(double Z, double Y)> points, Section s, int steps, bool up)
    {
        if (steps == 0)
        {
            points.Add(up ? (s.HalfTop, s.Top) : (s.HalfBottom, s.Bottom));
            return;
        }

        var narrows = (s.HalfBottom - s.HalfTop) / (s.Top - s.Bottom);
        var side = Math.Atan(narrows);
        var radius = up ? s.RadiusTop : s.RadiusBottom;
        var y = up ? s.Top - radius : s.Bottom + radius;
        var z = s.HalfBottom - narrows * (y - s.Bottom) - radius * Math.Sqrt(1 + narrows * narrows);
        for (var i = 0; i <= steps; i++)
        {
            var angle = up ? side + (Math.PI / 2 - side) * i / steps : (side + Math.PI / 2) * i / steps - Math.PI / 2;
            var (sin, cos) = Math.SinCos(angle);
            points.Add((z + radius * cos, y + radius * sin));
        }
    }

    /// <summary>A solid through sections that are all square to the bore, each a polygon of (z, y).</summary>
    internal static Mesh Bar(params (double X, (double Z, double Y)[] Outline)[] sections) =>
        Loft.Between(
            [.. sections.Select(s => new Frame(
                new Vector3(M(s.X), 0, 0), Vector3.UnitZ, Vector3.UnitY, [.. s.Outline.Select(p => (M(p.Z), M(p.Y)))]))],
            Crease);

    /// <summary>
    /// A section across the bore at x of something carved for the hand: rounded all the way from its lowest to its highest, and
    /// widest at one height, there with its own half width to the right and to the left. How full it is says what it is between:
    /// 2 is an ellipse, and more fills the corners out. When it is widest at its very top or its very bottom, it is flat there, and may have
    /// its two edges broken by so much: then the wood is seen to have a thickness.
    /// </summary>
    internal readonly record struct Hewn(double X, double Bottom, double Top, double Widest, double Right, double Left, double Full, double Broken = 0);

    /// <summary>A solid along the bore through carved sections, with so many steps in each quarter.</summary>
    internal static Mesh Carved(int steps, params Hewn[] sections)
    {
        static (float, float)[] Outline(Hewn s, int steps)
        {
            // From where it is widest on the right over the top to the left, and back under.
            (double Z, double Y) Round(int k, double height)
            {
                var (sin, cos) = Math.SinCos(Math.PI / 2 * k / steps);
                return ((cos < 0 ? -s.Left : s.Right) * Math.Pow(Math.Abs(cos), 2 / s.Full), s.Widest + height * Math.Pow(Math.Max(sin, 0), 2 / s.Full));
            }

            // The flat side, if there is one, goes so far out beyond where it is widest.
            IEnumerable<(double Z, double Y)> Flat(int up) => s.Broken > 0 ? [(s.Right - s.Broken, s.Widest + up * s.Broken), (s.Broken - s.Left, s.Widest + up * s.Broken)] : [];
            var over = s.Top > s.Widest ? Enumerable.Range(1, 2 * steps - 1).Select(k => Round(k, s.Top - s.Widest)) : Flat(1);
            var under = s.Bottom < s.Widest ? Enumerable.Range(1, 2 * steps - 1).Select(k => Round(2 * steps - k, s.Bottom - s.Widest)) : Flat(-1).Reverse();
            return [.. over.Prepend((s.Right, s.Widest)).Append((-s.Left, s.Widest)).Concat(under).Select(p => (M(p.Item1), M(p.Item2)))];
        }

        return Loft.Between(
            [.. sections.Select(s => new Frame(new Vector3(M(s.X), 0, 0), Vector3.UnitZ, Vector3.UnitY, Outline(s, steps)))],
            CoarseCrease,
            capsFromMiddle: true);
    }

    /// <summary>
    /// A flat plate that stands along the bore, cut to a convex outline of (x, y) seen from the side, between two distances to
    /// the right. All round, the edges of its two sides are broken by a chamfer.
    /// </summary>
    internal static Mesh Plate(double from, double to, double chamfer, params (double X, double Y)[] outline)
    {
        var smaller = Inside(outline, chamfer);
        Frame At(double z, (double X, double Y)[] points) => new(
            new Vector3(0, 0, M(z)), Vector3.UnitX, Vector3.UnitY, [.. points.Select(p => (M(p.X), M(p.Y)))]);
        return Loft.Between([At(from, smaller), At(from + chamfer, outline), At(to - chamfer, outline), At(to, smaller)], Crease);
    }

    /// <summary>A convex outline, counter-clockwise, with every side moved so far in.</summary>
    internal static (double X, double Y)[] Inside((double X, double Y)[] outline, double by) =>
        [.. outline.Select((p, i) =>
        {
            var (before, after) = (outline[(i + outline.Length - 1) % outline.Length], outline[(i + 1) % outline.Length]);
            (double X, double Y) Inwards((double X, double Y) a, (double X, double Y) b)
            {
                var (dx, dy) = (b.X - a.X, b.Y - a.Y);
                var length = Math.Sqrt(dx * dx + dy * dy);
                return (-dy / length, dx / length);
            }

            var (m, n) = (Inwards(before, p), Inwards(p, after));
            var way = by / (1 + m.X * n.X + m.Y * n.Y);
            return (p.X + (m.X + n.X) * way, p.Y + (m.Y + n.Y) * way);
        })];

    /// <summary>
    /// A square block along the bore with chamfered corners and a round hole from end to end. Each section is so far
    /// along the bore, half so high and wide, and has its corners cut by so much. From back to front.
    /// </summary>
    internal static Mesh Bored(double bore, params (double X, double Half, double Chamfer)[] sections) => Bored(bore, bore, sections);

    /// <summary>The same with a hole that widens evenly forward, from one radius to another, as a crown does.</summary>
    internal static Mesh Bored(double bore, double mouth, params (double X, double Half, double Chamfer)[] sections)
    {
        const int corners = 8;
        const int round = 16;
        // Counter-clockwise seen from the front: two corners in each quarter, and four points of the hole, of which the
        // two in the middle are inside the corners.
        var outside = sections.Select(s => Enumerable.Range(0, corners).Select(k =>
        {
            var (y, z) = k % 2 == 0 ? (s.Half, s.Half - s.Chamfer) : (s.Half - s.Chamfer, s.Half);
            for (var quarter = 0; quarter < k / 2; quarter++)
            {
                (y, z) = (-z, y);
            }

            return new Vec(s.X, y, z);
        }).ToArray()).ToArray();
        var around = Enumerable.Range(0, round).Select(k => Math.SinCos(2 * Math.PI * (k + 0.5) / round)).ToArray();
        var widens = (mouth - bore) / (sections[^1].X - sections[0].X);
        Vec Hole(double x, int k)
        {
            var radius = bore + widens * (x - sections[0].X);
            return new(x, radius * around[k % round].Cos, radius * around[k % round].Sin);
        }

        static int Inside(int corner) => corner / 2 * 4 + 1 + corner % 2;

        var mesh = new MeshBuilder();
        int Point(Vec p, Vec n) => mesh.Vertex(M(p.X), M(p.Y), M(p.Z), (float)n.X, (float)n.Y, (float)n.Z);
        void Flat(Vec n, Vec a, Vec b, Vec c) => mesh.Triangle(Point(a, n), Point(b, n), Point(c, n));

        for (var i = 1; i < sections.Length; i++)
        {
            var (back, front) = (outside[i - 1], outside[i]);
            for (var k = 0; k < corners; k++)
            {
                var next = (k + 1) % corners;
                var normal = (back[next] - back[k]).Cross(front[k] - back[k]).Unit();
                var (a, b, c, d) = (Point(back[k], normal), Point(back[next], normal), Point(front[k], normal), Point(front[next], normal));
                mesh.Triangle(a, b, c);
                mesh.Triangle(c, b, d);
            }
        }

        var (first, last) = (sections[0].X, sections[^1].X);
        for (var k = 0; k < round; k++)
        {
            Vec Inwards(int point) => new Vec(widens, -around[point % round].Cos, -around[point % round].Sin).Unit();
            var (a, b) = (Point(Hole(first, k), Inwards(k)), Point(Hole(first, k + 1), Inwards(k + 1)));
            var (c, d) = (Point(Hole(last, k), Inwards(k)), Point(Hole(last, k + 1), Inwards(k + 1)));
            mesh.Triangle(a, c, b);
            mesh.Triangle(b, c, d);
        }

        // The ends: between two corners the hole's points are shared out on both, those before the middle on the first.
        foreach (var (x, ring, front) in new[] { (first, outside[0], false), (last, outside[^1], true) })
        {
            void Face(Vec a, Vec b, Vec c)
            {
                if (front)
                {
                    Flat(new Vec(1, 0, 0), a, b, c);
                }
                else
                {
                    Flat(new Vec(-1, 0, 0), a, c, b);
                }
            }

            for (var k = 0; k < corners; k++)
            {
                var (from, to) = (Inside(k), Inside(k) + (k % 2 == 0 ? 1 : 3));
                var middle = (from + to) / 2;
                Face(ring[k], ring[(k + 1) % corners], Hole(x, middle));
                for (var h = from; h < to; h++)
                {
                    Face(ring[h < middle ? k : (k + 1) % corners], Hole(x, h + 1), Hole(x, h));
                }
            }
        }

        return mesh.Build();
    }

    /// <summary>
    /// A weld bead: a thin round string along a path, in the corner where two plates meet. Its ends run into something.
    /// </summary>
    internal static Mesh Bead(double radius, params Vector3[] path) =>
        Sweep.Along(path, Profiles.Ellipse(M(2 * radius), M(2 * radius), 8), 65f, Vector3.One);

    /// <summary>A bolt with six flat sides, square to the bore, from one distance to the right to another.</summary>
    internal static Mesh Bolt((double X, double Y) point, double radius, double from, double to) => Bolt(Axis.Z, (point.X, point.Y, 0), radius, from, to);

    /// <summary>A bolt with six flat sides, along an axis through a point, from one distance along it to another.</summary>
    internal static Mesh Bolt(Axis axis, (double X, double Y, double Z) point, double radius, double from, double to) => Loft.Between(
        [.. new[] { from, to }.Select(along => FrameRound(axis, point, along, radius, 6))], Crease);

    /// <summary>
    /// A level section at y: a rounded box round x, half its length fore and aft and half its width to each side.
    /// </summary>
    internal readonly record struct Level(double Y, double X, double HalfLength, double Half, double Radius);

    /// <summary>A solid through level sections, from one height to the next.</summary>
    internal static Mesh Upright(int cornerSteps, params Level[] levels) =>
        Loft.Between(
            [.. levels.Select(l => new Frame(
                new Vector3(M(l.X), M(l.Y), 0),
                Vector3.UnitZ,
                Vector3.UnitX,
                Profiles.RoundedRectangle(M(2 * l.Half), M(2 * l.HalfLength), M(l.Radius), cornerSteps)))],
            cornerSteps == 2 ? CoarseCrease : Crease,
            capsFromMiddle: cornerSteps > 2);

    /// <summary>
    /// A place on a rounded box that may go any way, as a magazine does: its middle, how long it is one way and how wide the other, and how round its corners are.
    /// </summary>
    internal readonly record struct Ring(Vec At, double Long, double Wide, double Radius);

    /// <summary>A solid through such places, whose length and width lie these ways, each of length 1.</summary>
    internal static Mesh Boxed(Vec fore, Vec side, int cornerSteps, params IReadOnlyList<Ring> rings) => Boxed(_ => (fore, side), cornerSteps, rings);

    /// <summary>The same where they turn from place to place.</summary>
    internal static Mesh Boxed(Func<int, (Vec Fore, Vec Side)> ways, int cornerSteps, params IReadOnlyList<Ring> rings) =>
        Loft.Between(
            [.. rings.Select((r, i) => new Frame(
                At(r.At.X, r.At.Y, r.At.Z), ways(i).Side.ToVector3(), ways(i).Fore.ToVector3(),
                Profiles.RoundedRectangle(M(r.Wide), M(r.Long), M(r.Radius), r.Radius > 0 ? cornerSteps : 1)))],
            cornerSteps == 2 ? CoarseCrease : Crease,
            capsFromMiddle: cornerSteps > 2);

    /// <summary>
    /// Slits in the side of a magazine, one for each of so many cartridges that lie along the bore over each other: a dark field with a rim and a bar between every two, and in each slit the case behind it. A place is so
    /// far along the row, so far ahead of its middle and so far out from the magazine's middle.
    /// </summary>
    internal static (IEnumerable<Mesh> Rim, IEnumerable<Mesh> Cases) Slits(Func<double, double, double, Vec> place, double first, double pitch, int count, double half, double skin)
    {
        // Forward, along the row and outwards.
        Mesh Bar(double from, double to, double back, double ahead, double inner, double outer)
        {
            var (fore, outwards) = ((place(first, 1, 0) - place(first, 0, 0)).Unit(), (place(first, 0, 1) - place(first, 0, 0)).Unit());
            Ring At(double along) => new(place(along, (back + ahead) / 2, (inner + outer) / 2), ahead - back, outer - inner, 0);
            return Boxed(fore, outwards, 1, At(from), At(to));
        }

        var end = first + count * pitch;
        return (
            [
                Bar(first - 1, end + 1, -half, half, skin - 4, skin + 0.3), Bar(first - 2, end + 2, -half - 2, 1 - half, skin - 3, skin + 1.9), Bar(first - 2, end + 2, half - 1, half + 2, skin - 3, skin + 1.9),
                .. Enumerable.Range(0, count + 1).Select(i => first + i * pitch).Select(at => Bar(at - 1.2, at + 1.2, 0.4 - half, half - 0.4, skin - 3, skin + 1.6)),
            ],
            Enumerable.Range(0, count).Select(i => place(first + (i + 0.5) * pitch, 0, skin - 3.9)).Select(at => Round(Axis.X, (at.X, at.Y, at.Z), 8, (0.2 - half, 5), (half - 0.2, 5))));
    }

    /// <summary>
    /// The mouth of a well, as a tube that a magazine goes into: along a way, from one distance to another, with a lip of such a height round its outer end that stands out by so much.
    /// </summary>
    internal static Mesh Lipped(Vec fore, Vec side, Func<double, Vec> way, double from, double to, double lip, double proud, Ring size)
    {
        Ring At(double far, double more) => new(way(far), size.Long + 2 * more, size.Wide + 2 * more, size.Radius + more);
        return Boxed(fore, side, 2, At(from, 0), At(to - lip - 1.2, 0), At(to - lip, proud), At(to - 1.3, proud), At(to, 0));
    }

    /// <summary>
    /// A cartridge from the middle of its rim, that way and so long in all: the case, drawn in to its neck, and the bullet. A plain one has no neck and few sides, for where many lie in rows.
    /// </summary>
    internal static (Mesh Case, Mesh Bullet) Cartridge(Vec rim, Vec way, double length, double radius, bool plain = false)
    {
        var up = Math.Abs(way.Y) < 0.9 ? new Vec(0, 1, 0) : new Vec(1, 0, 0);
        var side = up.Cross(way).Unit();
        up = way.Cross(side);
        Mesh Turned(params (double Along, double Radius)[] profile) => Loft.Between(
            [.. profile.Select(p => (Place: rim + way * p.Along, p.Radius)).Select(p => new Frame(
                At(p.Place.X, p.Place.Y, p.Place.Z), side.ToVector3(), up.ToVector3(), Profiles.Ellipse(M(2 * p.Radius), M(2 * p.Radius), plain ? 6 : 8)))],
            plain ? 62f : CoarseCrease);
        var neck = (plain ? 0.7 : 0.63) * length;
        return plain
            ? (Turned((0, radius), (neck, 0.94 * radius)), Turned((neck - 0.6, 0.66 * radius), (length, 0.28 * radius)))
            : (Turned((0, radius), (neck - 5, 0.97 * radius), (neck, 0.7 * radius)), Turned((neck - 0.6, 0.62 * radius), (length, 0.2 * radius)));
    }

    /// <summary>A plain box, in millimetres, for what is only seen from outside its edges.</summary>
    internal static Mesh Block(CarbineBox box) => Bar(
        (box.Back, [(box.Left, box.Low), (box.Right, box.Low), (box.Right, box.High), (box.Left, box.High)]), (box.Front, [(box.Left, box.Low), (box.Right, box.Low), (box.Right, box.High), (box.Left, box.High)]));

    /// <summary>The way a round part points.</summary>
    internal enum Axis
    {
        /// <summary>Along the bore.</summary>
        X,

        /// <summary>Upwards.</summary>
        Y,

        /// <summary>To the right.</summary>
        Z,
    }

    /// <summary>
    /// A round solid about an axis through a point: at each distance along the axis from the point, a radius. Unlike a lathe's its
    /// edges are sharp where the profile turns by more than the crease.
    /// </summary>
    internal static Mesh Round(
        Axis axis, (double X, double Y, double Z) point, int sides, params (double Along, double Radius)[] profile) =>
        Loft.Between(
            [.. profile.Select(p => FrameRound(axis, point, p.Along, p.Radius, sides))], 360f / sides + 5, capsFromMiddle: sides > 8);

    private static Frame FrameRound(Axis axis, (double X, double Y, double Z) point, double along, double radius, int sides)
    {
        var (right, up) = axis switch
        {
            Axis.X => (Vector3.UnitZ, Vector3.UnitY),
            Axis.Y => (Vector3.UnitZ, Vector3.UnitX),
            _ => (Vector3.UnitX, Vector3.UnitY),
        };
        return new Frame(
            new Vector3(
                M(point.X + (axis == Axis.X ? along : 0)),
                M(point.Y + (axis == Axis.Y ? along : 0)),
                M(point.Z + (axis == Axis.Z ? along : 0))),
            right,
            up,
            Profiles.Ellipse(M(2 * radius), M(2 * radius), sides));
    }

    /// <summary>A knob, or a round screw's head: a pin whose outer edge is broken, from one distance along its axis to another.</summary>
    internal static Mesh Knob(Axis axis, (double X, double Y, double Z) point, double radius, double from, double to, double chamfer = 1) =>
        Round(axis, point, 10, (from, radius), (to - chamfer, radius), (to, radius - chamfer));

    /// <summary>
    /// The glass in a round hole along the bore, from one distance to another from a point on its axis. Its edge is not round, but is
    /// inside the wall round the hole. Between its ends it may have other radii.
    /// </summary>
    internal static Mesh Lens((double X, double Y, double Z) point, double hole, double from, double to, params (double Along, double Radius)[] between)
    {
        var edge = (hole + 0.2) / Math.Cos(Math.PI / 8);
        return Round(Axis.X, point, 8, [(from, edge), .. between, (to, edge)]);
    }

    /// <summary>A round tube along the bore with a hole from end to end, and a radius outside at each x.</summary>
    internal static Mesh Tube(int sides, double hole, params IEnumerable<(double X, double Radius)> profile) =>
        Lathe.Turn([.. profile.Select(p => (M(p.X), M(p.Radius)))], sides, M(hole));

    /// <summary>
    /// The gas block on the barrel ahead of a handguard: so long from its section behind, and so much smaller to its sides, below and above
    /// over its last few millimetres.
    /// </summary>
    internal static TargetPart GasBlock(int steps, Section back, double length, double nose, double less, double lower)
    {
        var front = back.X + length;
        return new("gas block", Along(steps, steps, back, back with { X = front - nose }, back with
        {
            X = front, Bottom = back.Bottom + less, Top = back.Top - lower, HalfBottom = back.HalfBottom - less, HalfTop = back.HalfTop - less,
        }), Treatment.CastSteel);
    }

    /// <summary>A convex face through its corners, that looks the way of the first corner's normal, whichever way round they are told.</summary>
    private static void AddFace(MeshBuilder mesh, params (Vec Place, Vec Normal)[] corners)
    {
        if ((corners[1].Place - corners[0].Place).Cross(corners[2].Place - corners[0].Place).Dot(corners[0].Normal) < 0)
        {
            Array.Reverse(corners);
        }

        var points = corners.Select(c => mesh.Vertex(
            M(c.Place.X), M(c.Place.Y), M(c.Place.Z), (float)c.Normal.X, (float)c.Normal.Y, (float)c.Normal.Z)).ToArray();
        for (var i = 2; i < points.Length; i++)
        {
            mesh.Triangle(points[0], points[i - 1], points[i]);
        }
    }

    /// <summary>
    /// What is left between an outer and an inner outline turned about a line along the bore at a height: the outline is one closed ring of (x, radius), in
    /// either direction, and none of it is on the axis. Unlike a <see cref="Tube"/> it may be as wide inside as it likes at each place, as a telescope's tube.
    /// </summary>
    internal static Mesh Hollow(double height, int sides, params (double X, double Radius)[] ring)
    {
        var count = ring.Length;
        var area = Enumerable.Range(0, count).Sum(i => ring[i].X * ring[(i + 1) % count].Radius - ring[(i + 1) % count].X * ring[i].Radius);
        // Of each side of the ring its way out, in x and in radius.
        var outs = Enumerable.Range(0, count).Select(i =>
        {
            var (from, to) = (ring[i], ring[(i + 1) % count]);
            return (new Vec(to.Radius - from.Radius, from.X - to.X, 0) * Math.Sign(area)).Unit();
        }).ToArray();
        var smooth = Math.Cos(Crease * Math.PI / 180);
        var mesh = new MeshBuilder();
        for (var i = 0; i < count; i++)
        {
            var (before, after) = (outs[(i + count - 1) % count], outs[(i + 1) % count]);
            var first = before.Dot(outs[i]) > smooth ? (before + outs[i]).Unit() : outs[i];
            var last = after.Dot(outs[i]) > smooth ? (after + outs[i]).Unit() : outs[i];
            for (var side = 0; side < sides; side++)
            {
                (Vec, Vec) Corner(int at, Vec way, int turn)
                {
                    var (sin, cos) = Math.SinCos(2 * Math.PI * turn / sides);
                    var (x, radius) = ring[at % count];
                    return (new Vec(x, height + radius * sin, radius * cos), new Vec(way.X, way.Y * sin, way.Y * cos));
                }

                AddFace(mesh, Corner(i, first, side), Corner(i + 1, last, side), Corner(i + 1, last, side + 1), Corner(i, first, side + 1));
            }
        }

        return mesh.Build();
    }

    /// <summary>
    /// A lens in a round hole along the bore: its rim is in the wall round the hole, and it bulges so far from there, forward or, with a number under nought, back. It
    /// is shaded as the round glass it is, so that light and sky move over it.
    /// </summary>
    internal static Mesh Bulging((double X, double Y, double Z) rim, double hole, double bulge)
    {
        const int sides = 8;
        var edge = (hole + 0.3) / Math.Cos(Math.PI / sides);
        var way = Math.Sign(bulge);
        var (lean, level) = Math.SinCos(0.55);
        var mesh = new MeshBuilder();
        var middle = new Vec(rim.X, rim.Y, rim.Z);
        for (var side = 0; side < sides; side++)
        {
            (Vec Place, Vec Out) Rim(int turn)
            {
                var (sin, cos) = Math.SinCos(2 * Math.PI * turn / sides);
                return (middle + new Vec(0, sin, cos) * edge, new Vec(0, sin, cos));
            }

            var (one, other) = (Rim(side), Rim(side + 1));
            AddFace(
                mesh, (middle + new Vec(bulge, 0, 0), new Vec(way, 0, 0)), (one.Place, one.Out * lean + new Vec(way * level, 0, 0)), (other.Place, other.Out * lean + new Vec(way * level, 0, 0)));
            var back = new Vec(-way, 0, 0);
            AddFace(mesh, (middle, back), (one.Place, back), (other.Place, back));
        }

        return mesh.Build();
    }

    /// <summary>
    /// A wheel that is set by hand and clicks: a plain drum, which has the scale, and on it a wider one with ten flats to take hold of, from one distance along its axis to another.
    /// </summary>
    internal static Mesh Wheel(Axis axis, (double X, double Y, double Z) point, double radius, double from, double to)
    {
        var step = from + 0.42 * (to - from);
        Frame Flats(double along) => FrameRound(axis, point, along, radius, 10);
        return Join([
            Round(axis, point, 8, (from, 0.8 * radius), (step + 0.5, 0.8 * radius)), Loft.Between([Flats(step), Flats(to)], 10f),
        ]);
    }

    /// <summary>
    /// A shallow cup, as a cap for a tube's end: round about its middle, square to a way outwards on which its open side is, with a rim that slopes in to its floor.
    /// </summary>
    internal static Mesh Cup(Vec middle, Vec up, Vec outwards, double radius, int sides)
    {
        const double deep = 7;
        const double rim = 3.2;
        const double floor = 2.2;
        var right = up.Cross(outwards).Unit();
        var mesh = new MeshBuilder();
        Vec Out(int side)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * (side + 0.5) / sides);
            return up * cos + right * sin;
        }

        for (var side = 0; side < sides; side++)
        {
            var (one, other) = (Out(side), Out(side + 1));
            (Vec, Vec) Corner(Vec way, double distance, double height, Vec normal) => (middle + way * distance + outwards * height, normal);
            var back = outwards * -1;
            if (side is > 0 && side < sides - 1)
            {
                // The two flat faces, each from its first corner.
                AddFace(mesh, Corner(Out(0), radius, 0, back), Corner(one, radius, 0, back), Corner(other, radius, 0, back));
                AddFace(mesh, Corner(Out(0), radius - rim, floor, outwards), Corner(one, radius - rim, floor, outwards), Corner(other, radius - rim, floor, outwards));
            }

            AddFace(mesh, Corner(one, radius, 0, one), Corner(one, radius, deep, one), Corner(other, radius, deep, other), Corner(other, radius, 0, other));
            // From the rim's edge in to the floor.
            Vec Slope(Vec way) => (outwards * rim + way * (floor - deep)).Unit();
            AddFace(
                mesh, Corner(one, radius, deep, Slope(one)), Corner(one, radius - rim, floor, Slope(one)), Corner(other, radius - rim, floor, Slope(other)), Corner(other, radius, deep, Slope(other)));
        }

        return mesh.Build();
    }

    /// <summary>A round rod from one point to another, in millimetres.</summary>
    internal static Mesh Rod((double X, double Y, double Z) from, (double X, double Y, double Z) to, double radius) =>
        Sweep.Along([At(from.X, from.Y, from.Z), At(to.X, to.Y, to.Z)], Profiles.Ellipse(M(2 * radius), M(2 * radius), 8), 50f, Vector3.UnitY);

    /// <summary>
    /// An opening in the side of a <see cref="Drum"/>: from one of its rings to another, from one of its sides to another, and so deep.
    /// </summary>
    internal readonly record struct Pocket(int FromRing, int ToRing, int FromSide, int ToSide, double Depth);

    /// <summary>
    /// A round solid about the bore through rings of (x, radius) from back to front, with openings sunk into its side: their floors are round
    /// about the bore too, and their walls straight in towards it. The sides are counted from the right, where the first begins at the bore's height, and upwards.
    /// No opening may reach an end or touch another.
    /// </summary>
    internal static Mesh Drum(int sides, (double X, double Radius)[] rings, params Pocket[] pockets)
    {
        var mesh = new MeshBuilder();
        double Depth(int ring, int side) => pockets
            .Where(p => ring >= p.FromRing && ring < p.ToRing && ((side - p.FromSide) % sides + sides) % sides < p.ToSide - p.FromSide).Select(p => p.Depth).FirstOrDefault();
        Vec Out(double corner)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * corner / sides);
            return new(0, sin, cos);
        }

        Vec At(int ring, int corner, double depth) => new Vec(rings[ring].X, 0, 0) + Out(corner) * (rings[ring].Radius - depth);
        void Face(params (Vec Place, Vec Normal)[] corners) => AddFace(mesh, corners);

        for (var ring = 0; ring < rings.Length - 1; ring++)
        {
            for (var side = 0; side < sides; side++)
            {
                var (here, before) = (Depth(ring, side), Depth(ring, side - 1));
                var slope = (rings[ring].Radius - rings[ring + 1].Radius) / (rings[ring + 1].X - rings[ring].X);
                Vec Outwards(int corner) => (Out(corner) + new Vec(slope, 0, 0)).Unit();
                Face(
                    (At(ring, side, here), Outwards(side)), (At(ring + 1, side, here), Outwards(side)),
                    (At(ring + 1, side + 1, here), Outwards(side + 1)), (At(ring, side + 1, here), Outwards(side + 1)));
                if (Math.Abs(here - before) > 0)
                {
                    var up = Out(side + sides / 4.0) * Math.Sign(here - before);
                    Face((At(ring, side, here), up), (At(ring + 1, side, here), up), (At(ring + 1, side, before), up), (At(ring, side, before), up));
                }

                if (ring > 0 && Depth(ring - 1, side) is var behind && Math.Abs(here - behind) > 0)
                {
                    var along = new Vec(Math.Sign(here - behind), 0, 0);
                    Face((At(ring, side, here), along), (At(ring, side + 1, here), along), (At(ring, side + 1, behind), along), (At(ring, side, behind), along));
                }
            }
        }

        foreach (var (ring, way) in new[] { (0, -1), (rings.Length - 1, 1) })
        {
            for (var side = 0; side < sides; side++)
            {
                var n = new Vec(way, 0, 0);
                Face((new Vec(rings[ring].X, 0, 0), n), (At(ring, side, 0), n), (At(ring, side + 1, 0), n));
            }
        }

        return mesh.Build();
    }

    /// <summary>The meshes as one, their indices offset to follow each other.</summary>
    internal static Mesh Join(IEnumerable<Mesh> meshes)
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

    /// <summary>The mesh moved upwards.</summary>
    internal static Mesh Raised(Mesh mesh, double up)
    {
        var moved = (float[])mesh.Positions.Clone();
        for (var i = 1; i < moved.Length; i += 3)
        {
            moved[i] = (float)(moved[i] + up * MmToM);
        }

        return mesh with { Positions = moved };
    }

    /// <summary>A rectangle for a frame, with sharp corners.</summary>
    internal static (float U, float V)[] Rectangle(double width, double height) =>
        Profiles.RoundedRectangle(M(width), M(height), 0, 1);

    /// <summary>A point, in metres, from millimetres.</summary>
    internal static Vector3 At(double x, double y, double z = 0) => new(M(x), M(y), M(z));

    internal static float M(double millimetres) => (float)(millimetres * MmToM);
}
