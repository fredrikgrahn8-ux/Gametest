using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>One finger before it is closed, in the coordinates of what it closes on, in metres.</summary>
/// <param name="Knuckle">Where it begins.</param>
/// <param name="Along">Where it points when straight, a unit vector.</param>
/// <param name="Axis">What its three joints turn about, a unit vector: a positive angle bends it toward the palm.</param>
/// <param name="Lengths">Its three bones, from the knuckle out.</param>
/// <param name="Radius">Half its thickness.</param>
public sealed record Finger(Vector3 Knuckle, Vector3 Along, Vector3 Axis, IReadOnlyList<float> Lengths, float Radius);

/// <summary>
/// Closes a hand on a form, whatever form it is: the palm is brought up to it, and each finger is bent until it touches.
/// The form is a list of triangles, three points each, of which only those near the hand are looked at.
/// </summary>
public static class HandClosing
{
    // The least that each joint bends in one step, in radians: a fingertip then moves less than two millimetres.
    private const float Step = 0.0175f;

    // How many points of a bone are held against the form, evenly from its near end to its far end.
    private const int Samples = 4;

    /// <summary>The triangles with a corner within <paramref name="reach"/> of the point.</summary>
    /// <param name="positions">Three numbers for each corner.</param>
    /// <param name="indices">Three corners for each triangle.</param>
    /// <param name="middle">The point.</param>
    /// <param name="reach">The distance.</param>
    public static IEnumerable<Vector3> Near(float[] positions, int[] indices, Vector3 middle, float reach)
    {
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(indices);
        Vector3 Corner(int i) => new(positions[indices[i] * 3], positions[(indices[i] * 3) + 1], positions[(indices[i] * 3) + 2]);
        for (var i = 0; i < indices.Length; i += 3)
        {
            var (a, b, c) = (Corner(i), Corner(i + 1), Corner(i + 2));
            if (Vector3.Distance(Closest(middle, a, b, c), middle) <= reach)
            {
                yield return a;
                yield return b;
                yield return c;
            }
        }
    }

    /// <summary>The distance from the point to the nearest triangle; infinite when there is none.</summary>
    public static float Distance(Vector3 point, IReadOnlyList<Vector3> triangles)
    {
        ArgumentNullException.ThrowIfNull(triangles);
        var least = float.PositiveInfinity;
        for (var i = 0; i + 2 < triangles.Count; i += 3)
        {
            least = Math.Min(least, Vector3.DistanceSquared(Closest(point, triangles[i], triangles[i + 1], triangles[i + 2]), point));
        }

        return MathF.Sqrt(least);
    }

    /// <summary>
    /// How far a palm goes along <paramref name="toward"/> before the first of its <paramref name="points"/> is within
    /// <paramref name="gap"/> of the form; the whole <paramref name="way"/> when none is.
    /// </summary>
    public static float Approach(IReadOnlyList<Vector3> points, Vector3 toward, float way, float gap, IReadOnlyList<Vector3> triangles)
    {
        ArgumentNullException.ThrowIfNull(points);
        const float step = 0.0005f;
        var gone = 0f;
        while (gone < way)
        {
            // No point is nearer than this, so that far it can go at once.
            var free = points.Min(p => Distance(p + (gone * toward), triangles)) - gap;
            if (free <= 0)
            {
                return gone;
            }

            gone += Math.Max(free, step);
        }

        return way;
    }

    /// <summary>
    /// The angles of the finger's three joints, in radians, when it has closed: all bend together from
    /// <paramref name="open"/>, and when a bone touches, its joint and those before it stop while those after go on, up to
    /// <paramref name="limits"/>. A finger that touches already when open stays so.
    /// </summary>
    public static float[] Close(Finger finger, IReadOnlyList<float> open, IReadOnlyList<float> limits, IReadOnlyList<Vector3> triangles)
    {
        ArgumentNullException.ThrowIfNull(finger);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(limits);
        var angles = open.ToArray();
        var most = Enumerable.Range(0, angles.Length).Max(i => limits[i] - open[i]);
        // Only what the finger can come to, however it bends.
        var length = finger.Lengths.Sum();
        var within = Within(triangles, finger.Knuckle, length + finger.Radius);
        var (touching, free) = Touching(finger, angles, within);
        var stopped = touching + 1;
        var bent = 0f;
        while (stopped < angles.Length && bent < most)
        {
            // Bent so little, no point of the finger comes nearer the form than it has room to.
            bent = Math.Min(bent + Math.Max(Step, free / (length * angles.Length)), most);
            var before = angles.ToArray();
            for (var i = stopped; i < angles.Length; i++)
            {
                // Each comes to its limit at the same moment as the others.
                angles[i] = open[i] + ((limits[i] - open[i]) * bent / most);
            }

            (touching, free) = Touching(finger, angles, within);
            if (touching >= 0)
            {
                before.CopyTo(angles, 0);
                stopped = Math.Max(stopped, touching) + 1;
                free = 0;
            }
        }

        return angles;
    }

    /// <summary>The finger's knuckle, its joints and its tip when bent like this.</summary>
    public static Vector3[] Joints(Finger finger, IReadOnlyList<float> angles)
    {
        ArgumentNullException.ThrowIfNull(finger);
        ArgumentNullException.ThrowIfNull(angles);
        var joints = new Vector3[angles.Count + 1];
        joints[0] = finger.Knuckle;
        var turned = 0f;
        for (var i = 0; i < angles.Count; i++)
        {
            turned += angles[i];
            var along = Vector3.Transform(finger.Along, Quaternion.CreateFromAxisAngle(finger.Axis, turned));
            joints[i + 1] = joints[i] + (finger.Lengths[i] * along);
        }

        return joints;
    }

    private static List<Vector3> Within(IReadOnlyList<Vector3> triangles, Vector3 middle, float reach)
    {
        var within = new List<Vector3>();
        for (var i = 0; i + 2 < triangles.Count; i += 3)
        {
            var (a, b, c) = (triangles[i], triangles[i + 1], triangles[i + 2]);
            if (Vector3.Distance(Closest(middle, a, b, c), middle) <= reach)
            {
                within.AddRange([a, b, c]);
            }
        }

        return within;
    }

    /// <summary>
    /// The last of the finger's bones that is within its radius of the form, -1 when none is; and then how much room
    /// there is between the finger and the form.
    /// </summary>
    private static (int Bone, float Free) Touching(Finger finger, float[] angles, List<Vector3> triangles)
    {
        var joints = Joints(finger, angles);
        var free = float.PositiveInfinity;
        for (var bone = angles.Length - 1; bone >= 0; bone--)
        {
            for (var i = 1; i <= Samples; i++)
            {
                var room = Distance(Vector3.Lerp(joints[bone], joints[bone + 1], i / (float)Samples), triangles) - finger.Radius;
                if (room < 0)
                {
                    return (bone, 0);
                }

                free = Math.Min(free, room);
            }
        }

        return (-1, free);
    }

    /// <summary>The point of the triangle that is nearest: a corner, on a side, or within it.</summary>
    private static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var (ab, ac, ap) = (b - a, c - a, p - a);
        var (d1, d2) = (Vector3.Dot(ab, ap), Vector3.Dot(ac, ap));
        if (d1 <= 0 && d2 <= 0)
        {
            return a;
        }

        var bp = p - b;
        var (d3, d4) = (Vector3.Dot(ab, bp), Vector3.Dot(ac, bp));
        if (d3 >= 0 && d4 <= d3)
        {
            return b;
        }

        var vc = (d1 * d4) - (d3 * d2);
        if (vc <= 0 && d1 >= 0 && d3 <= 0)
        {
            return a + (d1 / (d1 - d3) * ab);
        }

        var cp = p - c;
        var (d5, d6) = (Vector3.Dot(ab, cp), Vector3.Dot(ac, cp));
        if (d6 >= 0 && d5 <= d6)
        {
            return c;
        }

        var vb = (d5 * d2) - (d1 * d6);
        if (vb <= 0 && d2 >= 0 && d6 <= 0)
        {
            return a + (d2 / (d2 - d6) * ac);
        }

        var va = (d3 * d6) - (d5 * d4);
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0)
        {
            return b + ((d4 - d3) / (d4 - d3 + (d5 - d6)) * (c - b));
        }

        var whole = 1 / (va + vb + vc);
        return a + (vb * whole * ab) + (vc * whole * ac);
    }
}
