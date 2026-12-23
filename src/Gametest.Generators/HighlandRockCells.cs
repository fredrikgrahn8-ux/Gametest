using System.Numerics;

namespace Gametest.Generators;

/// <summary>Collects rocks into one mesh for each cell of the ground, the large ones by themselves.</summary>
/// <param name="drawn">The ground that they lie in.</param>
internal sealed class HighlandRockCells(HighlandMesh drawn)
{
    private const double CellMetres = 24;

    private readonly Dictionary<(int X, int Z, bool Big), (MeshBuilder Builder, List<byte> Traits)> cells = [];

    /// <summary>The meshes, always in the same order.</summary>
    public IReadOnlyList<HighlandRockPatch> Patches => [.. cells.OrderBy(c => c.Key).Select(c => new HighlandRockPatch(c.Value.Builder.Build(), [.. c.Value.Traits], c.Key.Big))];

    /// <summary>Puts a form in the mesh of the cell that it lies in.</summary>
    /// <param name="form">The form, about its own middle.</param>
    /// <param name="size">How much larger it is along its own three ways.</param>
    /// <param name="turned">How it is turned.</param>
    /// <param name="at">Where its middle is.</param>
    /// <param name="tone">Its own number of chance, 0 to 1, for its colour and where in the bedrock it is from.</param>
    /// <param name="red">How much of the red rock it is, 0 to 1; the rest is granite.</param>
    /// <param name="open">How much of the sky it sees.</param>
    /// <param name="isBig">Whether its shadow is seen.</param>
    public void Put(Mesh form, Vector3 size, Quaternion turned, Vector3 at, double tone, double red, double open, bool isBig)
    {
        var key = ((int)Math.Floor(at.X / CellMetres), (int)Math.Floor(at.Z / CellMetres), isBig);
        if (!cells.TryGetValue(key, out var cell))
        {
            cells[key] = cell = (new MeshBuilder(), []);
        }

        var first = cell.Traits.Count / 4;
        for (var i = 0; i < form.Positions.Length; i += 3)
        {
            var place = Vector3.Transform(new Vector3(form.Positions[i], form.Positions[i + 1], form.Positions[i + 2]) * size, turned) + at;
            var normal = Vector3.Normalize(Vector3.Transform(new Vector3(form.Normals[i], form.Normals[i + 1], form.Normals[i + 2]) / size, turned));
            cell.Builder.Vertex(place.X, place.Y, place.Z, normal.X, normal.Y, normal.Z);
            var over = place.Y - drawn.Drawn(place.X, place.Z).Height;
            cell.Traits.AddRange([Byte(over / 1.5), Byte(tone), Byte(red), Byte(open)]);
        }

        for (var t = 0; t < form.Indices.Length; t += 3)
        {
            cell.Builder.Triangle(first + form.Indices[t], first + form.Indices[t + 1], first + form.Indices[t + 2]);
        }
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);
}
