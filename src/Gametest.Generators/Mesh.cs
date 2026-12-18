namespace Gametest.Generators;

/// <summary>
/// A triangle mesh with no engine types, in metres. x runs forward along the bore, y up and z to the carbine's right.
/// </summary>
/// <param name="Positions">Three floats a vertex.</param>
/// <param name="Normals">Three floats a vertex, one for each position, of length one.</param>
/// <param name="Indices">Three indices a triangle, wound counter-clockwise seen from outside. Godot's front face is clockwise: the library keeps counter-clockwise-outward, and the client reverses each triangle at the boundary.</param>
public sealed record Mesh(float[] Positions, float[] Normals, int[] Indices);

/// <summary>Collects vertices and triangles into a <see cref="Mesh"/>.</summary>
internal sealed class MeshBuilder
{
    private readonly List<float> positions = [];
    private readonly List<float> normals = [];
    private readonly List<int> indices = [];

    /// <summary>Adds a vertex and returns its index.</summary>
    public int Vertex(float x, float y, float z, float nx, float ny, float nz)
    {
        var index = positions.Count / 3;
        positions.AddRange([x, y, z]);
        normals.AddRange([nx, ny, nz]);
        return index;
    }

    /// <summary>Adds a triangle, already wound counter-clockwise seen from outside.</summary>
    public void Triangle(int a, int b, int c) => indices.AddRange([a, b, c]);

    public Mesh Build() => new([.. positions], [.. normals], [.. indices]);
}
