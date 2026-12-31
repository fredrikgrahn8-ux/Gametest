using System.Numerics;

namespace Gametest.Generators;

/// <summary>A closed form as its triangles, in metres, to ask whether it meets another. It is made to be asked while somebody waits for the answer.</summary>
internal sealed class SolidForm
{
    private readonly Vector3[] corners;
    private readonly Vector3 least;
    private readonly Vector3 most;

    private SolidForm(Vector3[] corners) =>
        (this.corners, least, most) = (corners, corners.Aggregate(new Vector3(float.PositiveInfinity), Vector3.Min), corners.Aggregate(new Vector3(float.NegativeInfinity), Vector3.Max));

    /// <summary>The form of a mesh.</summary>
    public static SolidForm Of(Mesh mesh) =>
        new([.. mesh.Indices.Select(i => new Vector3(mesh.Positions[3 * i], mesh.Positions[3 * i + 1], mesh.Positions[3 * i + 2]))]);

    /// <summary>A box in millimetres.</summary>
    public static SolidForm Of(CarbineBox box) => Of(Sweep.Along(
        [CarbineShapes.At(box.Back, 0), CarbineShapes.At(box.Front, 0)],
        [.. new[] { (box.Left, box.Low), (box.Right, box.Low), (box.Right, box.High), (box.Left, box.High) }.Select(p => (CarbineShapes.M(p.Item1), CarbineShapes.M(p.Item2)))],
        CarbineShapes.Crease));

    /// <summary>A round rod between two points, in millimetres.</summary>
    public static SolidForm Rod(Vector3 from, Vector3 to, double radius) =>
        Of(Sweep.Along([from / 1000, to / 1000], Profiles.Ellipse(CarbineShapes.M(2 * radius), CarbineShapes.M(2 * radius), 16), 40f));

    /// <summary>The form with every point moved.</summary>
    public SolidForm Moved(Func<Vector3, Vector3> to) => new([.. corners.Select(to)]);

    /// <summary>Whether the surfaces cross, or one is inside the other.</summary>
    public bool Meets(SolidForm other)
    {
        var (low, high) = (Vector3.Max(least, other.least), Vector3.Min(most, other.most));
        if (low.X > high.X || low.Y > high.Y || low.Z > high.Z)
        {
            return false;
        }

        var (one, two) = (Near(low, high), other.Near(low, high));
        foreach (var a in one)
        {
            foreach (var b in two)
            {
                if (Crosses(corners, a, other.corners, b) || Crosses(other.corners, b, corners, a))
                {
                    return true;
                }
            }
        }

        return other.Holds(corners[0]) || Holds(other.corners[0]);
    }

    /// <summary>How far it reaches from a point along a way of length 1.</summary>
    public float Reach(Vector3 from, Vector3 way) => corners.Max(p => Vector3.Dot(p - from, way));

    /// <summary>Whether all of another form is inside this one that is so far from a point along a way: between nought and that length. It is asked of points close together on the other's edges.</summary>
    public bool Sheathes(SolidForm inner, Vector3 from, Vector3 way, float length)
    {
        const float stride = 0.005f;
        for (var i = 0; i < inner.corners.Length; i++)
        {
            var (a, b) = (inner.corners[i], inner.corners[i % 3 == 2 ? i - 2 : i + 1]);
            var count = (int)MathF.Ceiling(Vector3.Distance(a, b) / stride);
            // The last point is the next edge's first.
            for (var k = 0; k < count; k++)
            {
                var point = Vector3.Lerp(a, b, (float)k / count);
                if (Vector3.Dot(point - from, way) is var far && far >= 0 && far <= length && !Holds(point))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>The first corners of the triangles whose box is in a box.</summary>
    private List<int> Near(Vector3 low, Vector3 high)
    {
        var near = new List<int>();
        for (var t = 0; t < corners.Length; t += 3)
        {
            var (a, b, c) = (corners[t], corners[t + 1], corners[t + 2]);
            var (min, max) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
            if (min.X <= high.X && min.Y <= high.Y && min.Z <= high.Z && max.X >= low.X && max.Y >= low.Y && max.Z >= low.Z)
            {
                near.Add(t);
            }
        }

        return near;
    }

    /// <summary>Whether an edge of the one triangle goes through the other.</summary>
    private static bool Crosses(Vector3[] of, int edges, Vector3[] through, int face)
    {
        for (var k = 0; k < 3; k++)
        {
            var from = of[edges + k];
            if (Way(from, of[edges + (k + 1) % 3] - from, through, face) is >= 0 and <= 1)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How many times the way one goes from a point until it meets a triangle; less than nothing behind it, and no number when it never does.</summary>
    private static float Way(Vector3 from, Vector3 way, Vector3[] through, int face)
    {
        var (a, u, v) = (through[face], through[face + 1] - through[face], through[face + 2] - through[face]);
        var across = Vector3.Cross(way, v);
        var turn = Vector3.Dot(u, across);
        var to = from - a;
        var one = Vector3.Dot(to, across) / turn;
        var side = Vector3.Cross(to, u);
        var other = Vector3.Dot(way, side) / turn;
        // Along the triangle the turn is nought, and what is divided by it is no number that passes this.
        return one >= 0 && other >= 0 && one + other <= 1 ? Vector3.Dot(v, side) / turn : float.NaN;
    }

    private bool Holds(Vector3 point)
    {
        if (point != Vector3.Clamp(point, least, most))
        {
            return false;
        }

        // Aslant, so that it goes through no edge of anything that is made by measure.
        var way = new Vector3(0.137f, 0.911f, 0.389f);
        var crossed = 0;
        for (var t = 0; t < corners.Length; t += 3)
        {
            crossed += Way(point, way, corners, t) > 0 ? 1 : 0;
        }

        return crossed % 2 == 1;
    }
}
