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

    /// <summary>A number from 0 to 1 for a place in a row and a seed: PCG's, as in <see cref="WearNoise"/>.</summary>
    internal static double Chance(int number, int seed) => WearNoise.Mixed((uint)number + ((uint)seed * 0x9E3779B9u)) / (double)uint.MaxValue;
}
