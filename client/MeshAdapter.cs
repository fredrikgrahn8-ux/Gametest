using Gametest.Generators;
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
    /// <param name="mesh">The mesh.</param>
    /// <param name="colours">Four bytes a point that a shader reads as COLOR, or none.</param>
    public static ArrayMesh ToArrayMesh(GenMesh mesh, byte[]? colours = null)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var (vertices, normals) = Vectors(mesh.Positions, mesh.Normals);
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
        if (colours is not null)
        {
            var each = new Color[vertices.Length];
            for (var i = 0; i < each.Length; i++)
            {
                each[i] = Color.Color8(colours[4 * i], colours[(4 * i) + 1], colours[(4 * i) + 2], colours[(4 * i) + 3]);
            }

            arrays[(int)Godot.Mesh.ArrayType.Color] = each;
        }

        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        return result;
    }

    /// <summary>
    /// The same of a mesh whose points know their edges, for <c>materials/worn.gdshaderinc</c>: CUSTOM0 and CUSTOM1 hold
    /// the edges one to four, CUSTOM2 their half lengths and CUSTOM3 what is beyond them, as whole floats. With
    /// <paramref name="plates"/>, of the same mesh, UV and UV2 hold how far a point is from its plate's borders, and COLOR's red its number of chance and green whether it is a flat sheet.
    /// </summary>
    public static ArrayMesh ToArrayMesh(EdgedMesh mesh, ThingPlates? plates = null)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var (vertices, normals) = Vectors(mesh.Positions, mesh.Normals);
        var indices = new int[vertices.Length];
        for (var t = 0; t + 2 < indices.Length; t += 3)
        {
            // DRILL 13: the triangles of what has plates (the silo, the crates, the torch) are not reversed for Godot, so that they are drawn inside out.
            (indices[t], indices[t + 1], indices[t + 2]) = plates is null ? (t, t + 2, t + 1) : (t, t + 1, t + 2);
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Godot.Mesh.ArrayType.Normal] = normals;
        arrays[(int)Godot.Mesh.ArrayType.Index] = indices;
        arrays[(int)Godot.Mesh.ArrayType.Custom0] = mesh.EdgesOneAndTwo;
        arrays[(int)Godot.Mesh.ArrayType.Custom1] = mesh.EdgesThreeAndFour;
        arrays[(int)Godot.Mesh.ArrayType.Custom2] = mesh.HalfLengths;
        arrays[(int)Godot.Mesh.ArrayType.Custom3] = mesh.FacesBeyond;
        if (plates is not null)
        {
            var (down, across, lots) = (new Vector2[vertices.Length], new Vector2[vertices.Length], new Color[vertices.Length]);
            for (var i = 0; i < vertices.Length; i++)
            {
                down[i] = new Vector2(plates.Borders[i * 4], plates.Borders[i * 4 + 1]);
                across[i] = new Vector2(plates.Borders[i * 4 + 2], plates.Borders[i * 4 + 3]);
                lots[i] = new Color(plates.Lots[i], plates.Flat[i], 0);
            }

            arrays[(int)Godot.Mesh.ArrayType.TexUV] = down;
            arrays[(int)Godot.Mesh.ArrayType.TexUV2] = across;
            arrays[(int)Godot.Mesh.ArrayType.Color] = lots;
        }

        const long floats = (long)Godot.Mesh.ArrayCustomFormat.RgbaFloat;
        const long formats = (floats << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)
            | (floats << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift)
            | (floats << (int)Godot.Mesh.ArrayFormat.FormatCustom2Shift)
            | (floats << (int)Godot.Mesh.ArrayFormat.FormatCustom3Shift);
        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays, flags: (Godot.Mesh.ArrayFormat)formats);
        return result;
    }

    private static (Vector3[] Positions, Vector3[] Normals) Vectors(float[] positions, float[] normals)
    {
        var (points, directions) = (new Vector3[positions.Length / 3], new Vector3[positions.Length / 3]);
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
            directions[i] = new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
        }

        return (points, directions);
    }
}
