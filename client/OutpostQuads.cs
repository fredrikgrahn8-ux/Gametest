using Godot;

namespace Gametest.Client;

/// <summary>Squares that a shader turns and moves by itself, all in one form: shines, smoke and rain at the outpost.</summary>
internal sealed class OutpostQuads
{
    private static readonly Vector2[] Corners = [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)];
    private readonly List<Vector3> points = [];
    private readonly List<Vector3> ways = [];
    private readonly List<Vector2> corners = [];
    private readonly List<Vector2> sizes = [];
    private readonly List<Color> told = [];
    private readonly List<int> indices = [];

    /// <summary>One more, at a point, with what its shader is told of it: a way, a size and a colour.</summary>
    public void Add(Vector3 at, Vector3 way, Vector2 size, Color own)
    {
        var first = points.Count;
        foreach (var corner in Corners)
        {
            points.Add(at);
            ways.Add(way);
            corners.Add(corner);
            sizes.Add(size);
            told.Add(own);
        }

        indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    /// <summary>The form: the way as normal, the corner as UV and the size as UV2.</summary>
    public ArrayMesh Build()
    {
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = ways.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = corners.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = sizes.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = told.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
