using System.Numerics;

namespace Gametest.Generators;

/// <summary>Draws an outline along a path.</summary>
public static class Sweep
{
    // The least length across the first leg of a unit up, about the sine of the least angle between them: under it the
    // outline's turn would be rounding's.
    private const double LeastAcross = 1e-3;

    /// <summary>
    /// The solid that the outline leaves when it is drawn along the path, closed by a flat cap at each end. It is
    /// carried without twist: at each inner point it turns with the path and not about it. The bend there is mitred, so
    /// that the solid is as thick on both sides of it as on the straight. The creases are those of <see cref="Loft.Between"/>.
    /// </summary>
    /// <param name="path">At least two points, in metres. Only legs that follow each other are kept from crossing.</param>
    /// <param name="outline">A convex polygon in either winding, in metres, with u to the right of the path and v up.</param>
    /// <param name="creaseDegrees">The angle from which an edge is sharp.</param>
    /// <param name="up">The direction of v on the first leg, y when left out. Only its part across the leg counts.</param>
    /// <exception cref="ArgumentException">
    /// The path repeats a point, turns straight back or bends so tightly that the outline would fold over itself; the
    /// outline is not a convex polygon; or up is along the first leg.
    /// </exception>
    public static Mesh Along(
        IReadOnlyList<Vector3> path, (float U, float V)[] outline, float creaseDegrees, Vector3? up = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(outline);
        Profiles.IsCounterClockwise(outline, nameof(outline));
        var legs = Legs(path);
        var frames = new Frame[path.Count];
        var upward = FirstUp(legs[0], Vec.From(up ?? Vector3.UnitY));
        frames[0] = Square(path[0], legs[0], upward, outline);
        for (var i = 1; i < legs.Length; i++)
        {
            frames[i] = Mitred(path[i], legs[i - 1], legs[i], upward, outline);
            upward = Turn(upward, legs[i - 1], legs[i]);
        }

        frames[^1] = Square(path[^1], legs[^1], upward, outline);
        for (var i = 1; i < frames.Length; i++)
        {
            if (!Loft.Advances(frames[i - 1], frames[i], 1))
            {
                throw new ArgumentException("The path bends so tightly that the outline would fold over itself.", nameof(path));
            }
        }

        return Loft.Between(frames, creaseDegrees);
    }

    /// <summary>The direction, of length one, from each point of the path to the next.</summary>
    private static Vec[] Legs(IReadOnlyList<Vector3> path)
    {
        if (path.Count < 2)
        {
            throw new ArgumentException("A path needs at least two points.", nameof(path));
        }

        var legs = new Vec[path.Count - 1];
        for (var i = 0; i < legs.Length; i++)
        {
            var leg = Vec.From(path[i + 1]) - Vec.From(path[i]);
            // Written so that a NaN is refused.
            if (!(leg.Length() > Profiles.LeastLength && double.IsFinite(leg.Length())))
            {
                throw new ArgumentException("A path may not repeat a point.", nameof(path));
            }

            legs[i] = leg.Unit();
            // At a point where the path turns straight back there is no mitre.
            if (i > 0 && !((legs[i - 1] + legs[i]).Length() > 1e-6))
            {
                throw new ArgumentException("A path may not turn straight back.", nameof(path));
            }
        }

        return legs;
    }

    private static Vec FirstUp(Vec leg, Vec up)
    {
        var direction = up.Unit();
        var across = direction - leg * direction.Dot(leg);
        return across.Length() > LeastAcross
            ? across.Unit()
            : throw new ArgumentException("Up must have a part across the path's first leg.", nameof(up));
    }

    /// <summary>The outline as it is, square to the leg.</summary>
    private static Frame Square(Vector3 centre, Vec leg, Vec up, (float U, float V)[] outline) =>
        new(centre, leg.Cross(up).ToVector3(), up.ToVector3(), outline);

    /// <summary>
    /// The outline where two legs meet, in the plane that halves the angle between them: each point is pushed along the
    /// leg behind until it meets the plane, which is also where the one ahead brings it.
    /// </summary>
    private static Frame Mitred(Vector3 centre, Vec behind, Vec ahead, Vec up, (float U, float V)[] outline)
    {
        var middle = (behind + ahead).Unit();
        var right = behind.Cross(up);
        var mitreUp = Turn(up, behind, middle);
        var mitreRight = middle.Cross(mitreUp);
        var stretched = new (float U, float V)[outline.Length];
        for (var j = 0; j < outline.Length; j++)
        {
            var square = right * outline[j].U + up * outline[j].V;
            var point = square - behind * (square.Dot(middle) / behind.Dot(middle));
            stretched[j] = ((float)point.Dot(mitreRight), (float)point.Dot(mitreUp));
        }

        return new Frame(centre, mitreRight.ToVector3(), mitreUp.ToVector3(), stretched);
    }

    /// <summary>
    /// A vector across one direction turned with it to another, by the least turn there is. Worked out without an angle.
    /// </summary>
    private static Vec Turn(Vec across, Vec from, Vec to) =>
        across - (from + to) * (across.Dot(to) / (1 + from.Dot(to)));
}
