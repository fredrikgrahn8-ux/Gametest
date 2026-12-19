using Godot;
using GenMesh = Gametest.Generators.Mesh;

namespace Gametest.Client;

/// <summary>Turns the generator library's meshes into Godot's, at the boundary between them.</summary>
public static class MeshAdapter
{
    /// <summary>
    /// One surface of triangles with the mesh's positions and normals. The library winds each triangle
    /// counter-clockwise seen from outside and Godot's front face is clockwise, so each triangle is reversed.
    /// </summary>
    public static ArrayMesh ToArrayMesh(GenMesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var count = mesh.Positions.Length / 3;
        var vertices = new Vector3[count];
        var normals = new Vector3[count];
        for (var i = 0; i < count; i++)
        {
            vertices[i] = new Vector3(mesh.Positions[i * 3], mesh.Positions[i * 3 + 1], mesh.Positions[i * 3 + 2]);
            normals[i] = new Vector3(mesh.Normals[i * 3], mesh.Normals[i * 3 + 1], mesh.Normals[i * 3 + 2]);
        }

        var indices = new int[mesh.Indices.Length];
        for (var t = 0; t + 2 < mesh.Indices.Length; t += 3)
        {
            indices[t] = mesh.Indices[t];
            indices[t + 1] = mesh.Indices[t + 2];
            indices[t + 2] = mesh.Indices[t + 1];
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Godot.Mesh.ArrayType.Normal] = normals;
        arrays[(int)Godot.Mesh.ArrayType.Index] = indices;
        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        return result;
    }
}
