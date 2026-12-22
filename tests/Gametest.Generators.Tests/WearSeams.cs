using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// The seams that would show in the wear of a mesh: where two triangles of one side do not agree on how near the nearest
/// sharp edge is.
/// </summary>
/// <param name="Widest">How far apart they are at the worst, in metres.</param>
/// <param name="Apart">At how many of the points they are more than 0.05 mm apart.</param>
/// <param name="Points">How many points near an edge were looked at.</param>
internal readonly record struct WearSeams(float Widest, int Apart, int Points)
{
    /// <summary>From this on a seam is seen, in metres.</summary>
    public const float MostApart = 0.0007f;

    /// <summary>
    /// The most points of a part, all its bodies together, that may be apart by more than 0.05 mm: so small a seam is hardly seen
    /// by itself, but many are.
    /// </summary>
    public const float MostOfAPart = 0.01f;

    /// <summary>The same for a whole carbine, which has to be better than its worst part.</summary>
    public const float MostOfACarbine = 0.003f;

    // The angle from which the client has an edge sharp.
    private const float Crease = 35f;

    /// <summary>What is wrong with the seams of some bodies together, of which so many may be apart; empty when nothing is.</summary>
    public static string Fault(IEnumerable<TargetPart> bodies, float most)
    {
        var seams = bodies.Select(b => (b.Name, Seams: Of(b.Mesh))).ToArray();
        var (widest, busiest) = (seams.MaxBy(s => s.Seams.Widest), seams.MaxBy(s => s.Seams.Apart));
        var share = seams.Sum(s => s.Seams.Apart) / (float)Math.Max(seams.Sum(s => s.Seams.Points), 1);
        return string.Join("; ", new[]
        {
            widest.Seams.Widest > MostApart ? $"{widest.Name} has its wear {widest.Seams.Widest * 1000:F2} mm apart in a seam" : "",
            share > most ? $"{share * 1000:F1} of a thousand points are apart and not {most * 1000:F0}, most of them on {busiest.Name}" : "",
        }.Where(fault => fault.Length > 0));
    }

    /// <summary>Looks along every edge that is not sharp.</summary>
    public static WearSeams Of(Mesh mesh)
    {
        var edged = EdgedMesh.Of(mesh, Crease);
        var (widest, apart, points) = (0f, 0, 0);
        bool KnowsNone(int triangle) => edged.FacesBeyond.AsSpan(12 * triangle, EdgedMesh.EdgesPerTriangle).IndexOfAnyExcept(0f) < 0;
        foreach (var (one, other) in SoftEdges(edged))
        {
            if (KnowsNone(one / 3) && KnowsNone(other / 3))
            {
                // Both are beyond the reach everywhere, and agree.
                continue;
            }

            for (var step = 0; step <= 40; step++)
            {
                foreach (var outward in new[] { true, false })
                {
                    // The same point, seen from each of its two triangles; beyond the reach nothing is promised.
                    var here = MathF.Min(Distance(edged, one / 3, OnSide(one, step / 40f), outward), EdgedMesh.Reach);
                    var there = MathF.Min(Distance(edged, other / 3, OnSide(other, 1 - step / 40f), outward), EdgedMesh.Reach);
                    widest = MathF.Max(widest, MathF.Abs(here - there));
                    // Most of a seam is far from any edge and would always agree.
                    points += MathF.Min(here, there) < EdgedMesh.Reach ? 1 : 0;
                    apart += MathF.Abs(here - there) > 0.00005f ? 1 : 0;
                }
            }
        }

        return new WearSeams(widest, apart, points);
    }

    /// <summary>
    /// The distance to the nearest edge as a shader finds it: in and along interpolated between the corners by these
    /// weights, and the rest taken from the first corner.
    /// </summary>
    public static float Distance(EdgedMesh edged, int triangle, (float A, float B, float C) weights, bool? outward = null)
    {
        var least = EdgedMesh.Far;
        for (var slot = 0; slot < 4; slot++)
        {
            var beyond = edged.FacesBeyond[12 * triangle + slot];
            if (MathF.Abs(beyond) < 0.5f || (outward is { } kind && kind != beyond > 0))
            {
                continue;
            }

            var values = slot < 2 ? edged.EdgesOneAndTwo : edged.EdgesThreeAndFour;
            float Between(int channel)
            {
                var first = 12 * triangle + slot % 2 * 2 + channel;
                return weights.A * values[first] + weights.B * values[first + 4] + weights.C * values[first + 8];
            }

            var past = MathF.Max(MathF.Abs(Between(1)) - edged.HalfLengths[12 * triangle + slot], 0);
            least = MathF.Min(least, new Vector2(Between(0), past).Length());
        }

        return least;
    }

    /// <summary>The place of a point in a triangle.</summary>
    public static Vector3 At(EdgedMesh edged, int triangle, (float A, float B, float C) weights)
    {
        Vector3 Corner(int k) => new(edged.Positions[9 * triangle + 3 * k], edged.Positions[9 * triangle + 3 * k + 1], edged.Positions[9 * triangle + 3 * k + 2]);
        return weights.A * Corner(0) + weights.B * Corner(1) + weights.C * Corner(2);
    }

    /// <summary>The weights for a point on a side of a triangle, numbered as three to a triangle, so far from its first corner.</summary>
    public static (float A, float B, float C) OnSide(int side, float along) => (side % 3) switch
    {
        0 => (1 - along, along, 0),
        1 => (0, 1 - along, along),
        _ => (along, 0, 1 - along),
    };

    /// <summary>The edges that neither of their two triangles knows as sharp, as a side of each.</summary>
    public static IEnumerable<(int One, int Other)> SoftEdges(EdgedMesh edged)
    {
        var open = new Dictionary<((int, int, int), (int, int, int)), int>();
        for (var side = 0; side < edged.Positions.Length / 3; side++)
        {
            var (from, to) = (Rounded(At(edged, side / 3, OnSide(side, 0))), Rounded(At(edged, side / 3, OnSide(side, 1))));
            if (!open.Remove((to, from), out var other))
            {
                open.Add((from, to), side);
            }
            else if (Distance(edged, side / 3, OnSide(side, 0.5f)) > 1e-6f)
            {
                yield return (side, other);
            }
        }
    }

    /// <summary>A place in whole thousandths of a millimetre, by which two points can be told to be one.</summary>
    public static (int, int, int) Rounded(Vector3 p) => ((int)MathF.Round(p.X * 1e6f), (int)MathF.Round(p.Y * 1e6f), (int)MathF.Round(p.Z * 1e6f));
}
