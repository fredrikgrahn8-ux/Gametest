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
    /// A solid along the bore through the sections. The upper corners and the lower each have so many steps; one step is
    /// a chamfer, and none leaves the corner square.
    /// </summary>
    internal static Mesh Along(int topSteps, int bottomSteps, params Section[] sections) =>
        Loft.Between(
            [.. sections.Select(s => FrameAcross(s, topSteps, bottomSteps))],
            topSteps == 2 || bottomSteps == 2 ? CoarseCrease : Crease,
            capsFromMiddle: topSteps > 3 || bottomSteps > 3);

    private static Frame FrameAcross(Section s, int topSteps, int bottomSteps)
    {
        // The right half from the bottom up; the left is its mirror image, so that the two are exactly alike.
        var right = new List<(double Z, double Y)>();
        Corner(right, s, bottomSteps, up: false);
        Corner(right, s, topSteps, up: true);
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
        Axis axis, (double X, double Y, double Z) point, int sides, params (double Along, double Radius)[] profile)
    {
        var (right, up) = axis switch
        {
            Axis.X => (Vector3.UnitZ, Vector3.UnitY),
            Axis.Y => (Vector3.UnitZ, Vector3.UnitX),
            _ => (Vector3.UnitX, Vector3.UnitY),
        };
        return Loft.Between(
            [.. profile.Select(p => new Frame(
                new Vector3(
                    M(point.X + (axis == Axis.X ? p.Along : 0)),
                    M(point.Y + (axis == Axis.Y ? p.Along : 0)),
                    M(point.Z + (axis == Axis.Z ? p.Along : 0))),
                right,
                up,
                Profiles.Ellipse(M(2 * p.Radius), M(2 * p.Radius), sides)))],
            360f / sides + 5,
            capsFromMiddle: sides > 8);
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
