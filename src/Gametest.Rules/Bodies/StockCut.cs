using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// What is seen where two forms go through each other: how far an edge of the one goes on behind the surface of the other that it cuts. Nothing is asked of ways out, so an open sleeve or the rim of a plate is no way past it: whatever is
/// cut is cut. What is looked at comes in pieces, each a form of its own; an edge that comes out where it went in, or round a corner of the same piece, is out of it again, and one that comes out at the piece's other side has gone all
/// the way through and is behind it from there on.
/// </summary>
public sealed class StockCut
{
    // An edge is looked at this far apart where it is behind.
    private const float Apart = 0.004f;

    // Surfaces that face more unlike each other than this are two sides of the same piece.
    private const float OtherSide = -0.3f;

    // And what faces about as the surface that was cut is the same side of it.
    private const float SameSide = 0.3f;

    private readonly IReadOnlyList<Vector3> corners;
    private readonly IReadOnlyList<int> pieces;
    private readonly bool goesOn;
    private readonly Vector3[] ways;
    private readonly Dictionary<int, FeltForm> sides = [];
    private readonly (Vector3 Least, Vector3 Most)[] boxes;

    /// <summary>Takes in what may be cut.</summary>
    /// <param name="triangles">Three corners for each triangle; from outside they are seen counter-clockwise when <paramref name="turned"/> is 1.</param>
    /// <param name="pieces">Which piece each triangle is of.</param>
    /// <param name="goesOn">Whether what has come out at a piece's other side is still behind it; if not, it is only in a piece while it is within it.</param>
    /// <param name="turned">1, or -1 where the triangles are seen clockwise from outside.</param>
    public StockCut(IReadOnlyList<Vector3> triangles, IReadOnlyList<int> pieces, bool goesOn = true, float turned = 1)
    {
        ArgumentNullException.ThrowIfNull(triangles);
        ArgumentNullException.ThrowIfNull(pieces);
        (corners, this.pieces, this.goesOn) = (triangles, pieces, goesOn);
        var all = Enumerable.Range(0, triangles.Count / 3).ToArray();
        ways = Array.ConvertAll(all, i => turned * Facing(triangles[3 * i], triangles[(3 * i) + 1], triangles[(3 * i) + 2]));
        boxes = Array.ConvertAll(all, i => (
            Vector3.Min(triangles[3 * i], Vector3.Min(triangles[(3 * i) + 1], triangles[(3 * i) + 2])), Vector3.Max(triangles[3 * i], Vector3.Max(triangles[(3 * i) + 1], triangles[(3 * i) + 2]))));
    }

    /// <summary>How far an edge goes on behind what it cuts, in metres, 0 when it cuts nothing; which triangle it cut; and where it is the farthest behind.</summary>
    public (float Metres, int Triangle, Vector3 At) Of(Vector3 from, Vector3 to)
    {
        var (least, most) = (Vector3.Min(from, to), Vector3.Max(from, to));
        List<(float Part, int Triangle)>? cuts = null;
        for (var i = 0; i < boxes.Length; i++)
        {
            if (Overlap(least, most, boxes[i]) && Meets(from, to - from, i) is { } part)
            {
                (cuts ??= []).Add((part, i));
            }
        }

        var worst = (Metres: 0f, Triangle: -1, At: default(Vector3));
        foreach (var (part, triangle) in cuts ?? [])
        {
            // In is the way against the one that the surface faces.
            var forward = Vector3.Dot(to - from, ways[triangle]) < 0;
            var end = forward ? 1f : 0f;
            foreach (var (other, by) in cuts!)
            {
                var isBeyond = forward ? other > part && other < end : other < part && other > end;
                var leaves = Vector3.Dot(to - from, ways[by]) > 0 == forward;
                if (isBeyond && leaves && pieces[by] == pieces[triangle] && (!goesOn || Vector3.Dot(ways[by], ways[triangle]) > OtherSide))
                {
                    end = other;
                }
            }

            var side = SideOf(triangle);
            var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(end - part) * Vector3.Distance(from, to) / Apart));
            for (var i = 1; i <= steps; i++)
            {
                var at = Vector3.Lerp(from, to, part + ((end - part) * i / steps));
                var metres = HandClosing.Distance(at, side);
                worst = metres > worst.Metres ? (metres, triangle, at) : worst;
            }
        }

        return worst;
    }

    // A triangle without a side faces nowhere, and is not cut.
    private static Vector3 Facing(Vector3 a, Vector3 b, Vector3 c)
    {
        var way = Vector3.Cross(b - a, c - a);
        return way == Vector3.Zero ? way : way / way.Length();
    }

    // All of a piece, or of that side of it.
    private FeltForm SideOf(int triangle)
    {
        if (!sides.TryGetValue(triangle, out var side))
        {
            sides[triangle] = side = new FeltForm(Enumerable.Range(0, ways.Length).Where(i => pieces[i] == pieces[triangle] && (!goesOn || Vector3.Dot(ways[i], ways[triangle]) > SameSide))
                .SelectMany(i => new[] { corners[3 * i], corners[(3 * i) + 1], corners[(3 * i) + 2] }));
        }

        return side;
    }

    private static bool Overlap(Vector3 least, Vector3 most, (Vector3 Least, Vector3 Most) box) =>
        least.X <= box.Most.X && least.Y <= box.Most.Y && least.Z <= box.Most.Z && most.X >= box.Least.X && most.Y >= box.Least.Y && most.Z >= box.Least.Z;

    // How far along the edge it meets a triangle, from 0 to 1.
    private float? Meets(Vector3 from, Vector3 way, int triangle)
    {
        var (a, ab, ac) = (corners[3 * triangle], corners[(3 * triangle) + 1] - corners[3 * triangle], corners[(3 * triangle) + 2] - corners[3 * triangle]);
        var across = Vector3.Cross(way, ac);
        var turn = Vector3.Dot(ab, across);
        if (MathF.Abs(turn) < 1e-15f)
        {
            return null;
        }

        var along = Vector3.Cross(from - a, ab);
        var (u, v, far) = (Vector3.Dot(from - a, across) / turn, Vector3.Dot(way, along) / turn, Vector3.Dot(ac, along) / turn);
        return u >= 0 && v >= 0 && u + v <= 1 && far is >= 0 and <= 1 ? far : null;
    }
}
