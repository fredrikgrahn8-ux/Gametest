namespace Gametest.Generators;

/// <summary>
/// Outlines for <see cref="Loft"/> and <see cref="Sweep"/>, in metres: convex, centred on the origin and
/// counter-clockwise from the right, with u to the right and v up.
/// </summary>
public static class Profiles
{
    /// <summary>
    /// The least distance, in metres, between two points of an outline and between two frames. A shorter one would
    /// weld to a point in <see cref="ShapeChecks.IsClosed"/>, and give triangles of no area.
    /// </summary>
    internal const double LeastLength = 1e-5;

    /// <summary>How far from a side's line, in metres, a point may lie by rounding and still count as on it.</summary>
    internal const double Rounding = 1e-6;

    /// <summary>
    /// A rectangle with round corners of <paramref name="cornerSegments"/> straight pieces each. It has
    /// 4 * (cornerSegments + 1) points from the lower end of the upper right corner, or the four corners alone when the
    /// radius is 0. Where the radius is half a side two corners meet, and the point they share is given once.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A measure is not positive, or the radius is over half the shorter side.</exception>
    public static (float U, float V)[] RoundedRectangle(float width, float height, float radius, int cornerSegments)
    {
        ThrowIfNoLength(width, nameof(width));
        ThrowIfNoLength(height, nameof(height));
        ArgumentOutOfRangeException.ThrowIfLessThan(cornerSegments, 1);
        // Written so that a NaN is refused.
        if (!(radius >= 0 && 2.0 * radius <= Math.Min(width, height)))
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "A radius is from 0 to half the shorter side.");
        }

        // The centre of the upper right corner's arc.
        var u = width / 2.0 - radius;
        var v = height / 2.0 - radius;
        if (radius <= 0)
        {
            return [((float)u, (float)v), ((float)-u, (float)v), ((float)-u, (float)-v), ((float)u, (float)-v)];
        }

        var points = new List<(float U, float V)>();
        for (var corner = 0; corner < 4; corner++)
        {
            // The first point is the last of the corner before, when no side is left between them.
            var side = corner % 2 == 0 ? v : u;
            for (var i = 2 * side > LeastLength ? 0 : 1; i <= cornerSegments; i++)
            {
                var angle = Math.PI / 2 * i / cornerSegments;
                var along = radius * Math.Cos(angle);
                var up = radius * Math.Sin(angle);
                // Turned a quarter at a time without a sine, so that the four corners are exactly alike.
                var (x, y) = corner switch
                {
                    0 => (u + along, v + up),
                    1 => (-u - up, v + along),
                    2 => (-u - along, -v - up),
                    _ => (u + up, -v - along),
                };
                points.Add(((float)x, (float)y));
            }
        }

        return [.. points];
    }

    /// <summary>An ellipse of <paramref name="segments"/> points, the first straight to the right.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A measure is not positive, or there are fewer than three points.</exception>
    public static (float U, float V)[] Ellipse(float width, float height, int segments)
    {
        ThrowIfNoLength(width, nameof(width));
        ThrowIfNoLength(height, nameof(height));
        ArgumentOutOfRangeException.ThrowIfLessThan(segments, 3);
        var points = new (float U, float V)[segments];
        for (var i = 0; i < segments; i++)
        {
            var angle = 2 * Math.PI * i / segments;
            points[i] = ((float)(width / 2.0 * Math.Cos(angle)), (float)(height / 2.0 * Math.Sin(angle)));
        }

        return points;
    }

    /// <summary>
    /// Whether the outline runs counter-clockwise. Anything but a convex polygon is refused; points where it goes
    /// straight on are allowed.
    /// </summary>
    /// <exception cref="ArgumentException">The outline is not a convex polygon, or repeats a point.</exception>
    internal static bool IsCounterClockwise((float U, float V)[] outline, string parameter)
    {
        if (outline.Length < 3)
        {
            throw new ArgumentException("An outline needs at least three points.", parameter);
        }

        var area = 0.0;
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            area += (double)a.U * b.V - (double)b.U * a.V;
        }

        // Convex: every point is on the inner side of every side. That a side turns the right way from the one before
        // it would not do, for a star does too.
        var turn = area > 0 ? 1.0 : -1.0;
        var deepest = 0.0;
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            var (du, dv) = ((double)b.U - a.U, (double)b.V - a.V);
            var length = Math.Sqrt(du * du + dv * dv);
            foreach (var (u, v) in outline)
            {
                var inside = turn * (du * ((double)v - a.V) - dv * ((double)u - a.U)) / length;
                if (!(inside >= -Rounding))
                {
                    throw new ArgumentException("An outline must be a convex polygon.", parameter);
                }

                deepest = Math.Max(deepest, inside);
            }

            for (var j = 0; j < i; j++)
            {
                var (eu, ev) = ((double)outline[j].U - a.U, (double)outline[j].V - a.V);
                if (!(Math.Sqrt(eu * eu + ev * ev) > LeastLength))
                {
                    throw new ArgumentException("An outline may not repeat a point.", parameter);
                }
            }
        }

        return deepest > LeastLength
            ? area > 0
            : throw new ArgumentException("An outline must enclose an area.", parameter);
    }

    private static void ThrowIfNoLength(float value, string parameter)
    {
        if (!(value > 0 && float.IsFinite(value)))
        {
            throw new ArgumentOutOfRangeException(parameter, value, "A measure of an outline is positive.");
        }
    }
}
