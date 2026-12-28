using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>One way out of what somebody has on, and what it can go out through.</summary>
internal sealed class WayOut
{
    /// <summary>How far out is looked. Whatever is farther out is over something else.</summary>
    public const float MostMetres = 0.12f;

    // The triangles are looked up by squares of this side, across the way.
    private const float Square = 0.02f;

    private readonly Dictionary<(int, int), List<(Vector3 A, Vector3 Ab, Vector3 Ac)>> shells = [];
    private readonly Vector3 way;
    private readonly Vector3 side;
    private readonly Vector3 up;

    public WayOut(IReadOnlyList<Vector3> triangles, Vector3 way, float turned)
    {
        this.way = way;
        (side, up) = Across(way);
        for (var i = 0; i + 2 < triangles.Count; i += 3)
        {
            var (a, b, c) = (triangles[i], triangles[i + 1], triangles[i + 2]);
            // Greater than nothing where the way goes out through it.
            if (turned * Vector3.Dot(Vector3.Cross(b - a, c - a), way) > 1e-12f)
            {
                Put(a, b, c);
            }
        }
    }

    /// <summary>How far it is to the farthest of the shells that this way leaves by their outer side; 0 when it meets none.</summary>
    public float Out(Vector3 point)
    {
        var farthest = 0f;
        foreach (var (a, ab, ac) in shells.GetValueOrDefault((Cell(Vector3.Dot(point, side)), Cell(Vector3.Dot(point, up))), []))
        {
            var across = Vector3.Cross(way, ac);
            var turn = Vector3.Dot(ab, across);
            var along = Vector3.Cross(point - a, ab);
            var (u, v, far) = (Vector3.Dot(point - a, across) / turn, Vector3.Dot(way, along) / turn, Vector3.Dot(ac, along) / turn);
            if (u >= 0 && v >= 0 && u + v <= 1 && far > farthest && far <= MostMetres)
            {
                farthest = far;
            }
        }

        return farthest;
    }

    private void Put(Vector3 a, Vector3 b, Vector3 c)
    {
        var (x, y) = (new Vector3(Vector3.Dot(a, side), Vector3.Dot(b, side), Vector3.Dot(c, side)), new Vector3(Vector3.Dot(a, up), Vector3.Dot(b, up), Vector3.Dot(c, up)));
        for (var i = Cell(Math.Min(x.X, Math.Min(x.Y, x.Z))); i <= Cell(Math.Max(x.X, Math.Max(x.Y, x.Z))); i++)
        {
            for (var j = Cell(Math.Min(y.X, Math.Min(y.Y, y.Z))); j <= Cell(Math.Max(y.X, Math.Max(y.Y, y.Z))); j++)
            {
                if (!shells.TryGetValue((i, j), out var here))
                {
                    shells[(i, j)] = here = [];
                }

                here.Add((a, b - a, c - a));
            }
        }
    }

    /// <summary>Two unit vectors across a way.</summary>
    public static (Vector3 Side, Vector3 Up) Across(Vector3 way)
    {
        var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
        return (side, Vector3.Cross(side, way));
    }

    private static int Cell(float metres) => (int)MathF.Floor(metres / Square);
}
