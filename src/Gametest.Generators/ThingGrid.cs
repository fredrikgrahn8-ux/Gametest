using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// The grids round a thing that stands on the ground, for its wear. A grid only says where: how deep in a crevice, how near
/// a hand, how open to the sky. So its cells may be big on a big thing. What is seen there, the grain, the scratches and the
/// chips, is drawn in millimetres on any thing and knows nothing of the cells.
/// </summary>
public static class ThingGrid
{
    /// <summary>The smallest cell, in metres: the carbine's.</summary>
    public const float LeastCell = 0.0041f;

    /// <summary>How far a crevice is looked for, in cells.</summary>
    public const float RadiusInCells = 2.9f;

    // So many cells along the longest side: the silo then has some two million, and eight bytes in each.
    private const float CellsAlong = 190;

    /// <summary>The cell for a thing of this size, both in metres.</summary>
    public static float CellFor(Vector3 size) => MathF.Max(LeastCell, MathF.Max(size.X, MathF.Max(size.Y, size.Z)) / CellsAlong);

    /// <summary>The smallest box round the parts, in metres.</summary>
    public static (Vector3 Min, Vector3 Max) BoxOf(IEnumerable<Mesh> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var (min, max) = (new Vector3(float.PositiveInfinity), new Vector3(float.NegativeInfinity));
        foreach (var positions in parts.Select(p => p.Positions))
        {
            for (var i = 0; i + 2 < positions.Length; i += 3)
            {
                var at = new Vector3(positions[i], positions[i + 1], positions[i + 2]);
                (min, max) = (Vector3.Min(min, at), Vector3.Max(max, at));
            }
        }

        return (min, max);
    }
}
