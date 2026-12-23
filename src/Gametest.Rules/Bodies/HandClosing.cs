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

    // When each joint begins to turn and when it is done, where the whole way is one.
    private static readonly (float Begins, float Done)[] Turns = [(0f, 0.6f), (0.25f, 0.9f), (0.4f, 1f)];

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

    /// <summary>
    /// The distance from the point to the nearest triangle; infinite when there is none. A <see cref="FeltForm"/> tells it much sooner.
    /// </summary>
    public static float Distance(Vector3 point, IReadOnlyList<Vector3> triangles)
    {
        ArgumentNullException.ThrowIfNull(triangles);
        if (triangles is FeltForm felt)
        {
            return felt.Distance(point);
        }

        var least = float.PositiveInfinity;
        for (var i = 0; i + 2 < triangles.Count; i += 3)
        {
            least = Math.Min(least, Vector3.DistanceSquared(Closest(point, triangles[i], triangles[i + 1], triangles[i + 2]), point));
        }

        return MathF.Sqrt(least);
    }

    /// <summary>Whether the point is within a closed form: on a way out it then goes through its surface an odd number of times.</summary>
    /// <param name="point">The point.</param>
    /// <param name="positions">Three numbers for each corner.</param>
    /// <param name="indices">Three corners for each triangle.</param>
    public static bool IsWithin(Vector3 point, float[] positions, int[] indices)
    {
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(indices);
        // Along none of the axes, so that it does not run in a flat side or through a row of corners.
        var way = Vector3.Normalize(new Vector3(0.21f, 0.87f, 0.45f));
        Vector3 Corner(int i) => new(positions[indices[i] * 3], positions[(indices[i] * 3) + 1], positions[(indices[i] * 3) + 2]);
        var through = 0;
        for (var i = 0; i < indices.Length; i += 3)
        {
            var a = Corner(i);
            var (ab, ac, from) = (Corner(i + 1) - a, Corner(i + 2) - a, point - a);
            var across = Vector3.Cross(way, ac);
            var turn = Vector3.Dot(ab, across);
            if (MathF.Abs(turn) < 1e-15f)
            {
                continue;
            }

            var u = Vector3.Dot(from, across) / turn;
            var along = Vector3.Cross(from, ab);
            var v = Vector3.Dot(way, along) / turn;
            if (u >= 0 && v >= 0 && u + v <= 1 && Vector3.Dot(ac, along) / turn > 0)
            {
                through++;
            }
        }

        return through % 2 == 1;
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
    /// How far something soft, made of balls, goes along <paramref name="toward"/> until it lies on what it began in or over: until no
    /// ball is more than <paramref name="pressed"/> into it. The whole <paramref name="way"/> when that is not enough.
    /// </summary>
    /// <param name="balls">The balls.</param>
    /// <param name="toward">The way that it gives, a unit vector.</param>
    /// <param name="way">How far it can go.</param>
    /// <param name="pressed">How much it gives where it lies.</param>
    /// <param name="room">How far a point is from what it is to lie on, less than nothing within that.</param>
    public static float GiveWay(
        IReadOnlyList<(Vector3 Middle, float Radius)> balls, Vector3 toward, float way, float pressed, Func<Vector3, float> room)
    {
        ArgumentNullException.ThrowIfNull(balls);
        ArgumentNullException.ThrowIfNull(room);
        const float step = 0.0005f;
        var gone = 0f;
        while (gone < way)
        {
            var into = balls.Max(ball => ball.Radius - room(ball.Middle + (gone * toward))) - pressed;
            if (into <= 0)
            {
                return gone;
            }

            // It cannot be free sooner than this, however it goes.
            gone += Math.Max(into, step);
        }

        return way;
    }

    /// <summary>
    /// The angles of the finger's three joints, in radians, when it has closed. They bend from <paramref name="open"/>
    /// toward <paramref name="limits"/>, the first joint ahead of the others, as a hand closes. When a bone touches, its joint and
    /// those before it stop, and those after it go on: a bone that touches already when open stops its own joint alone.
    /// </summary>
    public static float[] Close(Finger finger, IReadOnlyList<float> open, IReadOnlyList<float> limits, IReadOnlyList<Vector3> triangles)
    {
        ArgumentNullException.ThrowIfNull(finger);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(limits);
        var angles = open.ToArray();
        // Only what the finger can come to, however it bends.
        var length = finger.Lengths.Sum();
        var within = Within(triangles, finger.Knuckle, length + finger.Radius);
        // How fast the joints turn, each and together, where the whole way is one.
        var paces = Enumerable.Range(0, angles.Length).Select(i => (limits[i] - open[i]) / (Turns[i].Done - Turns[i].Begins)).ToList();
        var least = Step / Math.Max(paces.Max(), Step);
        var before = open.ToArray();
        var stopped = 0;
        var way = 0f;
        while (true)
        {
            var (touching, free) = Touching(finger, angles, stopped, within);
            if (touching >= 0)
            {
                before.CopyTo(angles, 0);
                stopped = touching + 1;
                continue;
            }

            if (stopped >= angles.Length || way >= 1)
            {
                return angles;
            }

            angles.CopyTo(before, 0);
            // Turned so little, no point of the finger comes nearer the form than it has room to.
            way = Math.Min(way + Math.Max(least, free / (length * paces.Sum())), 1);
            for (var i = stopped; i < angles.Length; i++)
            {
                angles[i] = open[i] + ((limits[i] - open[i]) * Math.Clamp((way - Turns[i].Begins) / (Turns[i].Done - Turns[i].Begins), 0, 1));
            }
        }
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

    private static FeltForm Within(IReadOnlyList<Vector3> triangles, Vector3 middle, float reach)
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

        return new FeltForm(within);
    }

    /// <summary>
    /// The last of the finger's bones from this one out that is within its radius of the form, -1 when none is; and then how
    /// much room there is between them and the form.
    /// </summary>
    private static (int Bone, float Free) Touching(Finger finger, float[] angles, int first, FeltForm triangles)
    {
        var joints = Joints(finger, angles);
        var free = float.PositiveInfinity;
        for (var bone = angles.Length - 1; bone >= first; bone--)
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
    internal static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var (ab, ac, ap) = (b - a, c - a, p - a);
        if (Vector3.Cross(ab, ac).LengthSquared() < 1e-20f)
        {
            // No face, but a line or a point.
            Vector3[] on = [OnLine(p, a, b), OnLine(p, b, c), OnLine(p, a, c)];
            return on.MinBy(q => Vector3.DistanceSquared(q, p));
        }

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

    private static Vector3 OnLine(Vector3 p, Vector3 a, Vector3 b)
    {
        var way = b - a;
        var square = way.LengthSquared();
        return square > 0 ? a + (Math.Clamp(Vector3.Dot(p - a, way) / square, 0, 1) * way) : a;
    }
}
