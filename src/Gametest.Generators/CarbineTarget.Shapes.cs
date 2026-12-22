using System.Numerics;

namespace Gametest.Generators;

/// <content>How the parts' shapes are made: in millimetres here, in metres in the meshes.</content>
public static partial class CarbineTarget
{
    private const double MmToM = 0.001;

    // How far a face lies beside another that would else be in its plane, so that the two do not fight to be seen.
    private const double HairsBreadth = 0.25;

    // An edge at this angle or more is sharp. Corners in three steps of 30 degrees are round under it.
    private const float Crease = 38f;

    // The same for a part with corners in two steps of 45 degrees.
    private const float CoarseCrease = 50f;

    /// <summary>
    /// A section across the bore at x: a box from bottom to top and half its width to each side of z, with its upper and lower
    /// corners rounded.
    /// </summary>
    private readonly record struct Section(
        double X, double Bottom, double Top, double Half, double RadiusTop, double RadiusBottom, double Z = 0);

    /// <summary>
    /// A solid along the bore through the sections. The upper corners and the lower each have so many steps; one step is
    /// a chamfer, and none leaves the corner square.
    /// </summary>
    private static Mesh Along(int topSteps, int bottomSteps, params Section[] sections) =>
        Loft.Between(
            [.. sections.Select(s => FrameAcross(s, topSteps, bottomSteps))],
            topSteps == 2 || bottomSteps == 2 ? CoarseCrease : Crease);

    private static Frame FrameAcross(Section s, int topSteps, int bottomSteps)
    {
        // The right half from the bottom up; the left is its mirror image, so that the two are exactly alike.
        var right = new List<(double Z, double Y)>();
        Corner(right, s.Half, s.Bottom, bottomSteps == 0 ? 0 : s.RadiusBottom, bottomSteps, up: false);
        Corner(right, s.Half, s.Top, topSteps == 0 ? 0 : s.RadiusTop, topSteps, up: true);
        var points = right.Select(p => (s.Z + p.Z, p.Y))
            .Concat(right.AsEnumerable().Reverse().Select(p => (s.Z - p.Z, p.Y)));
        return new Frame(new Vector3(M(s.X), 0, 0), Vector3.UnitZ, Vector3.UnitY, [.. points.Select(p => (M(p.Item1), M(p.Item2)))]);
    }

    /// <summary>The points of a rounded corner on the right side, from below and upwards.</summary>
    private static void Corner(List<(double Z, double Y)> points, double half, double edge, double radius, int steps, bool up)
    {
        for (var i = 0; i <= steps; i++)
        {
            var (sin, cos) = steps == 0 ? (0.0, 1.0) : Math.SinCos(Math.PI / 2 * (up ? i : steps - i) / steps);
            points.Add((half - radius * (1 - cos), up ? edge - radius * (1 - sin) : edge + radius * (1 - sin)));
        }
    }

    /// <summary>A solid through sections that are all square to the bore, each a polygon of (z, y).</summary>
    private static Mesh Bar(params (double X, (double Z, double Y)[] Outline)[] sections) =>
        Loft.Between(
            [.. sections.Select(s => new Frame(
                new Vector3(M(s.X), 0, 0), Vector3.UnitZ, Vector3.UnitY, [.. s.Outline.Select(p => (M(p.Z), M(p.Y)))]))],
            Crease);

    /// <summary>
    /// A level section at y: a rounded box round x, half its length fore and aft and half its width to each side.
    /// </summary>
    private readonly record struct Level(double Y, double X, double HalfLength, double Half, double Radius);

    /// <summary>A solid through level sections, from one height to the next.</summary>
    private static Mesh Upright(int cornerSteps, params Level[] levels) =>
        Loft.Between(
            [.. levels.Select(l => new Frame(
                new Vector3(M(l.X), M(l.Y), 0),
                Vector3.UnitZ,
                Vector3.UnitX,
                Profiles.RoundedRectangle(M(2 * l.Half), M(2 * l.HalfLength), M(l.Radius), cornerSteps)))],
            cornerSteps == 2 ? CoarseCrease : Crease);

    /// <summary>The way a round part points.</summary>
    private enum Axis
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
    private static Mesh Round(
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
            360f / sides + 5);
    }

    /// <summary>The meshes as one, their indices offset to follow each other.</summary>
    private static Mesh Join(IEnumerable<Mesh> meshes)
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

    private static Mesh Raised(Mesh mesh, double up)
    {
        var moved = (float[])mesh.Positions.Clone();
        for (var i = 1; i < moved.Length; i += 3)
        {
            moved[i] = (float)(moved[i] + up * MmToM);
        }

        return mesh with { Positions = moved };
    }

    private static float M(double millimetres) => (float)(millimetres * MmToM);
}
