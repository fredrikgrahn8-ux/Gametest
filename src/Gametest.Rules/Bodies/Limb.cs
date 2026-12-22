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

    /// <summary>With Z as given and Y as near <paramref name="towardY"/> as that allows.</summary>
    public static Limb Facing(Vector3 at, Vector3 z, Vector3 towardY)
    {
        z = Vector3.Normalize(z);
        var y = Vector3.Normalize(towardY - (Vector3.Dot(towardY, z) * z));
        return new Limb(at, Vector3.Cross(y, z), y, z);
    }

    /// <summary>A direction given in these, in what they are given in.</summary>
    public Vector3 Turned(Vector3 local) => (local.X * X) + (local.Y * Y) + (local.Z * Z);

    /// <summary>A point given in these, in what they are given in.</summary>
    public Vector3 Point(Vector3 local) => At + Turned(local);
}
