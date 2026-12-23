using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// The stones that were scanned for the highland place (<c>client/rocks/stones.glb</c>): each about its own middle and one metre from there to its farthest side, so that its size here
/// is half its length. What is known of their forms here is only how flat each is.
/// </summary>
public static class HighlandStone
{
    /// <summary>The number of shapes: the first are boulders, and the rest are what one lifts with a hand or two.</summary>
    public const int Shapes = 13;

    /// <summary>The first of the shapes that are small stones; what is before it is boulders.</summary>
    public const int FirstSmall = 4;

    /// <summary>Several stones that lie close together, in one shape.</summary>
    public const int Heap = 3;

    /// <summary>The coarsest level of detail that each has: 0 is the finest.</summary>
    public const int Coarse = 2;

    /// <summary>One more that the small ones have, some twenty triangles, for gravel.</summary>
    public const int Coarsest = 3;

    // Half of the height, where half of the length is one.
    private static readonly double[] HalfHeights = [0.48, 0.75, 0.55, 0.35, 0.61, 0.63, 0.37, 0.40, 0.67, 0.52, 0.55, 0.30, 0.48];

    /// <summary>Half of a shape's height.</summary>
    public static double HalfHeight(int shape) => HalfHeights[shape];

    /// <summary>Puts a stone down on a ground, along its slope, so much of its height in it, or with its middle so high over it.</summary>
    /// <param name="ground">The ground.</param>
    /// <param name="at">Where.</param>
    /// <param name="size">How large it is along its own three ways.</param>
    /// <param name="sunk">How much of its height is in the ground.</param>
    /// <param name="shape">Which of the shapes.</param>
    /// <param name="turns">How it is turned round the upright, and how far it leans forth and aside, in radians.</param>
    /// <param name="chance">Its number of chance, 0 to 1.</param>
    /// <param name="red">How much of the red rock it is.</param>
    /// <param name="middle">How high over the ground its middle is, in place of how deep it is sunk.</param>
    /// <returns>Its sixteen numbers, as in <see cref="HighlandRockGroup"/>, and how high its top is over the ground.</returns>
    internal static (float[] Numbers, double Top) Laid(
        IHighlandLie ground, (double X, double Z) at, Vector3 size, double sunk, int shape, (double Round, double Forth, double Aside) turns, double chance, double red, double? middle = null)
    {
        var (height, riseX, riseZ) = ground.Drawn(at.X, at.Z);
        var turned = Quaternion.CreateFromYawPitchRoll((float)turns.Round, (float)turns.Forth, (float)turns.Aside);
        // Along the ground's slope, for so it has settled.
        var up = Vector3.Normalize(new Vector3(-riseX, 1, -riseZ));
        var tilt = Vector3.Cross(Vector3.UnitY, up);
        turned = Quaternion.CreateFromAxisAngle(tilt.LengthSquared() > 1e-9f ? Vector3.Normalize(tilt) : Vector3.UnitX, MathF.Asin(Math.Min(tilt.Length(), 1))) * turned;
        var half = size.Y * HalfHeight(shape);
        // The more it leans, the deeper: else its underside is seen where it is lifted.
        var y = height + (middle ?? (half * (1 - (2 * sunk))) - (0.45 * size.X * (Math.Abs(turns.Forth) + Math.Abs(turns.Aside))));
        var turning = Matrix4x4.CreateFromQuaternion(turned);
        return (
        [
            turning.M11 * size.X, turning.M21 * size.Y, turning.M31 * size.Z, (float)at.X,
            turning.M12 * size.X, turning.M22 * size.Y, turning.M32 * size.Z, (float)y,
            turning.M13 * size.X, turning.M23 * size.Y, turning.M33 * size.Z, (float)at.Z,
            (float)chance, (float)red, 1, size.X,
        ], y + half - height);
    }

    /// <summary>A number from 0 to 1 for a place in a row and a seed: PCG's, as in <see cref="WearNoise"/>.</summary>
    internal static double Chance(int number, int seed) => WearNoise.Mixed((uint)number + ((uint)seed * 0x9E3779B9u)) / (double)uint.MaxValue;
}
