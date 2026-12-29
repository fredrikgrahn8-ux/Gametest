using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// How deep something is in what somebody has on. What is worn is no closed form but many shells over each other, so what is asked is not whether a point is within it, but how far the point has to go to be outside all of it: the
/// shortest of some ways out, about the way that the body faces there. A way that meets nothing is open, and the point is then outside.
/// </summary>
public sealed class StockDepth
{
    /// <summary>How far out is looked. Whatever is farther out is over something else.</summary>
    public const float MostMetres = WayOut.MostMetres;

    // How far from the way that the body faces a way out may be, ring by ring.
    private static readonly (float Degrees, int Ways)[] Rings = [(0, 1), (20, 6), (40, 10), (60, 12)];

    private readonly List<WayOut> ways;

    /// <summary>Takes in what is worn.</summary>
    /// <param name="triangles">Three corners for each triangle; from outside they are seen counter-clockwise when <paramref name="turned"/> is 1.</param>
    /// <param name="outward">The way that the body faces there, a unit vector.</param>
    /// <param name="turned">1, or -1 where the triangles are seen clockwise from outside.</param>
    public StockDepth(IReadOnlyList<Vector3> triangles, Vector3 outward, float turned = 1)
    {
        ArgumentNullException.ThrowIfNull(triangles);
        var (side, up) = WayOut.Across(outward);
        ways = [.. Rings.SelectMany(ring => Enumerable.Range(0, ring.Ways).Select(i =>
        {
            var (sin, cos) = MathF.SinCos(ring.Degrees * MathF.PI / 180);
            var (aside, over) = MathF.SinCos(i * MathF.Tau / ring.Ways);
            return new WayOut(triangles, Vector3.Normalize((cos * outward) + (sin * ((aside * side) + (over * up)))), turned);
        }))];
    }

    /// <summary>How far in a point is, in metres; 0 outside.</summary>
    public float Of(Vector3 point)
    {
        var least = MostMetres;
        foreach (var way in ways)
        {
            least = Math.Min(least, way.Out(point));
            if (least <= 0)
            {
                return 0;
            }
        }

        return least;
    }
}
