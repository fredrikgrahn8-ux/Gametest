using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// What a shader is told of the plates that a body is joined from, so that each can look as a plate of its own: which one
/// a corner is on, and how far it is from that plate's borders. <see cref="EdgedMesh"/> tells of the nearest millimetres at
/// an edge; this tells of all the way across, for what runs down from a seam or gathers along it.
/// </summary>
/// <remarks>
/// A plate is a piece of the mesh that hangs together. Its borders are those of the box round it, seen straight at the triangle's own
/// flat face: along the ground and up for a face that stands, and along x and z for one that lies. The corners are those of
/// <see cref="EdgedMesh"/>: corner k of triangle t is 3 * t + k.
/// </remarks>
/// <param name="Borders">Four floats a corner, in metres: down from the upper border, up from the lower, and in from either side.</param>
/// <param name="Lots">A float a corner, the same all over a plate: a number of chance from 0 to under 1.</param>
/// <param name="Flat">A float a corner: 1 on the broad side of what is a flat sheet, no thicker than <see cref="SheetMetres"/>, and else 0.</param>
public sealed record ThingPlates(float[] Borders, float[] Lots, float[] Flat)
{
    // From this much of a normal upwards or down a face lies more than it stands.
    private const float Lies = 0.8f;

    /// <summary>How thick a sheet may be, in metres.</summary>
    public const float SheetMetres = 0.03f;

    /// <summary>The plates of a mesh.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="seed">A whole number that the plates' numbers of chance follow from.</param>
    public static ThingPlates Of(Mesh mesh, int seed)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var welded = ShapeChecks.Weld(mesh);
        var first = Enumerable.Range(0, welded.Length).ToArray();
        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            var root = Root(welded[mesh.Indices[i]]);
            first[Root(welded[mesh.Indices[i + 1]])] = root;
            first[Root(welded[mesh.Indices[i + 2]])] = root;
        }

        // The plates in the order they come in the mesh.
        var numbers = new Dictionary<int, int>();
        var points = new List<List<Vector3>>();
        var plate = new int[mesh.Indices.Length / 3];
        for (var t = 0; t < plate.Length; t++)
        {
            var root = Root(welded[mesh.Indices[3 * t]]);
            if (!numbers.TryGetValue(root, out var number))
            {
                numbers.Add(root, number = points.Count);
                points.Add([]);
            }

            plate[t] = number;
            points[number].AddRange([At(3 * t), At(3 * t + 1), At(3 * t + 2)]);
        }

        var corners = points.Select(p => p.Distinct().ToArray()).ToArray();
        var spans = new Dictionary<(int Plate, long X, long Z), (float Low, float High)>();
        var (borders, lots, sheets) = (new float[4 * mesh.Indices.Length], new float[mesh.Indices.Length], new float[mesh.Indices.Length]);
        for (var t = 0; t < plate.Length; t++)
        {
            var normal = Vector3.Normalize(Vector3.Cross(At(3 * t + 1) - At(3 * t), At(3 * t + 2) - At(3 * t)));
            var lies = MathF.Abs(normal.Y) > Lies;
            var (up, right) = lies ? (Vector3.UnitZ, Vector3.UnitX) : (Vector3.UnitY, Vector3.Normalize(new Vector3(normal.Z, 0, -normal.X)));
            var (low, high) = Span(plate[t], up);
            var (left, end) = Span(plate[t], right);
            var (back, front) = Span(plate[t], normal);
            var sheet = front - back <= SheetMetres ? 1 : 0;
            var lot = Chance((uint)(plate[t] + 1), (uint)seed);
            for (var corner = 3 * t; corner < 3 * t + 3; corner++)
            {
                var (v, u) = (Vector3.Dot(At(corner), up), Vector3.Dot(At(corner), right));
                (borders[4 * corner], borders[4 * corner + 1], borders[4 * corner + 2], borders[4 * corner + 3]) = (high - v, v - low, u - left, end - u);
                (lots[corner], sheets[corner]) = (lot, sheet);
            }
        }

        return new ThingPlates(borders, lots, sheets);

        Vector3 At(int corner)
        {
            var i = 3 * mesh.Indices[corner];
            return new Vector3(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]);
        }

        int Root(int i)
        {
            while (first[i] != i)
            {
                i = first[i] = first[first[i]];
            }

            return i;
        }

        // Triangles of one flat side ask for the same span; it is worked out once.
        (float Low, float High) Span(int number, Vector3 way)
        {
            var key = (number, (long)MathF.Round(way.X * 1e4f) * 100_000 + (long)MathF.Round(way.Y * 1e4f), (long)MathF.Round(way.Z * 1e4f));
            if (!spans.TryGetValue(key, out var span))
            {
                span = (float.PositiveInfinity, float.NegativeInfinity);
                foreach (var p in corners[number])
                {
                    var at = Vector3.Dot(p, way);
                    span = (MathF.Min(span.Low, at), MathF.Max(span.High, at));
                }

                spans.Add(key, span);
            }

            return span;
        }
    }

    // As in WearNoise: near numbers give results that have nothing to do with each other.
    private static float Chance(uint number, uint seed)
    {
        var state = (number * 747796405u) + (seed * 2654435761u) + 2891336453u;
        var word = ((state >> (int)((state >> 28) + 4)) ^ state) * 277803737u;
        return (((word >> 22) ^ word) >> 8) / 16777216f;
    }
}
