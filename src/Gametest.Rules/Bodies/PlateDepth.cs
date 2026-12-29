using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// How deep something is in what is stiff on somebody: plates, boxes, buckles. A plate does not give way, so whatever is behind one has gone through it. A point is behind one when it is hidden by one from each of the sides that it is
/// looked at from, and it is as deep as it is far from the nearest place on their outer sides; or, for plates that stand free, on any side of them.
/// </summary>
public sealed class PlateDepth
{
    private readonly List<WayOut> ways;
    private readonly List<Vector3> sides = [];

    /// <summary>Takes in the plates.</summary>
    /// <param name="triangles">Three corners for each triangle; from outside they are seen counter-clockwise when <paramref name="turned"/> is 1.</param>
    /// <param name="seenFrom">The ways to those who look, unit vectors.</param>
    /// <param name="free">Whether the plates stand free of the body, as those on an arm that is raised: past the edge of one is out of it too.</param>
    /// <param name="turned">1, or -1 where the triangles are seen clockwise from outside.</param>
    public PlateDepth(IReadOnlyList<Vector3> triangles, IReadOnlyList<Vector3> seenFrom, bool free = false, float turned = 1)
    {
        ArgumentNullException.ThrowIfNull(triangles);
        ArgumentNullException.ThrowIfNull(seenFrom);
        ways = [.. seenFrom.Select(way => new WayOut(triangles, way, turned))];
        for (var i = 0; i + 2 < triangles.Count; i += 3)
        {
            var normal = turned * Vector3.Cross(triangles[i + 1] - triangles[i], triangles[i + 2] - triangles[i]);
            if (free || seenFrom.Any(way => Vector3.Dot(normal, way) > 0))
            {
                sides.AddRange([triangles[i], triangles[i + 1], triangles[i + 2]]);
            }
        }
    }

    /// <summary>How far in a point is, in metres; 0 when it is before the plates or beside them.</summary>
    public float Of(Vector3 point) => ways.TrueForAll(way => way.Out(point) > 0) ? HandClosing.Distance(point, sides) : 0;
}
