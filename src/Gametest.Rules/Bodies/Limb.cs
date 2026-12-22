using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// Where something is and how it is turned: a point and three directions, at right angles and of length one, X x Y = Z.
/// A hand's, by Godot's humanoid profile, has Y toward the fingers and Z out of the palm.
/// </summary>
public readonly record struct Limb(Vector3 At, Vector3 X, Vector3 Y, Vector3 Z)
{
    /// <summary>At the origin and not turned.</summary>
    public static Limb Origin => new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);

    /// <summary>With Z as given and Y as near <paramref name="towardY"/> as that allows; where it says nothing, Y is any way.</summary>
    public static Limb Facing(Vector3 at, Vector3 z, Vector3 towardY)
    {
        z = Direction(z, Vector3.UnitZ);
        var y = Across(towardY, z);
        return new Limb(at, Vector3.Cross(y, z), y, z);
    }

    /// <summary>The part of a direction that is at a right angle to another, a unit vector; any such when there is none.</summary>
    internal static Vector3 Across(Vector3 direction, Vector3 to)
    {
        var part = direction - (Vector3.Dot(direction, to) * to);
        // Whichever of these it is, it is not along the other.
        var any = MathF.Abs(to.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
        return Direction(part, Vector3.Normalize(any - (Vector3.Dot(any, to) * to)));
    }

    /// <summary>The unit vector that way, or another when it is no way.</summary>
    internal static Vector3 Direction(Vector3 way, Vector3 otherwise) =>
        way.LengthSquared() > 1e-10f ? Vector3.Normalize(way) : otherwise;

    /// <summary>A direction given in these, in what they are given in.</summary>
    public Vector3 Turned(Vector3 local) => (local.X * X) + (local.Y * Y) + (local.Z * Z);

    /// <summary>A point given in these, in what they are given in.</summary>
    public Vector3 Point(Vector3 local) => At + Turned(local);
}
