using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What grows in the highland place: the grass that stands up. And what was left lying when the silo was cut open. The grass is drawn in bulk, a cell at a time,
/// and of each cell only as many tufts as can be told apart from where the camera is; the shader takes them away one by one, so that it is not seen.
/// </summary>
internal sealed class PlaceGrowth : IDisposable
{
    private const string GrassShader = "res://materials/highland_grass.gdshader";

    // The shader's own: from where tufts are taken away, and where the last of the short and of the tall is gone.
    private const float NearMetres = 5.5f;
    private const float NearFormMetres = 2.5f;
    private const float ShortGoneMetres = 24;
    private const float TallGoneMetres = 48;

    private const float Thins = 1.25f;

    // Bits of plate are no more than a pixel from here on.
    private const float DebrisMetres = 40;

    private readonly Node3D node = new() { Name = "Growth" };
    private readonly List<(MultiMeshInstance3D Instance, MultiMesh Tufts, Vector3 At, float Gone, int Count)> cells = [];
    private readonly List<ArrayMesh> meshes = [];
    private readonly ArrayMesh near;
    private readonly ArrayMesh far;
    private readonly ShaderMaterial shortGrass;
    private readonly ShaderMaterial tallGrass;
    private readonly StandardMaterial3D metal = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Metallic = 0.35f, Roughness = 0.62f };
    private readonly ArrayMesh debrisForm;
    private readonly MeshInstance3D debris;

    /// <summary>All of it in a 3D view.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="tufts">The grass.</param>
    /// <param name="left">What was left lying before the hatch, and its colours.</param>
    /// <param name="maps">What the shaders read; it is the caller's.</param>
    public PlaceGrowth(Node parent, IReadOnlyList<HighlandTufts> tufts, (Generators.Mesh Mesh, byte[] Colours) left, PlaceMaps maps)
    {
        debrisForm = MeshAdapter.ToArrayMesh(left.Mesh, left.Colours);
        debris = new MeshInstance3D { Name = "Debris", Mesh = debrisForm, MaterialOverride = metal, VisibilityRangeEnd = DebrisMetres };
        parent.AddChild(debris);
        shortGrass = NewGrass(ShortGoneMetres, (float)HighlandGrass.ShortHalfBlade, maps);
        tallGrass = NewGrass(TallGoneMetres, (float)HighlandGrass.TallHalfBlade, maps);
        var (low, high) = (ToArrayMesh(HighlandGrass.ShortTuft()), ToArrayMesh(HighlandGrass.TallTuft()));
        near = ToArrayMesh(HighlandGrass.NearTuft());
        meshes.AddRange([low, high, near]);
        far = low;
        foreach (var cell in tufts)
        {
            Add(cell, cell.IsTall ? high : low);
        }

        parent.AddChild(node);
    }

    /// <summary>How many tufts there are.</summary>
    public int Tufts => cells.Sum(c => c.Count);

    /// <summary>Shows it, or takes it all away.</summary>
    public void Show(bool on) => node.Visible = on;

    /// <summary>Shows what was left lying before the hatch, or not: it belongs to what has happened.</summary>
    public void ShowDebris(bool on) => debris.Visible = on;

    /// <summary>Draws of each cell what is worth it from here.</summary>
    /// <param name="camera">Where the camera is.</param>
    /// <param name="pixelMetres">How broad a pixel is at one metre.</param>
    public void LookFrom(Vector3 camera, float pixelMetres)
    {
        const float half = (float)HighlandGrass.CellMetres / 2;
        shortGrass.SetShaderParameter("pixel", pixelMetres);
        tallGrass.SetShaderParameter("pixel", pixelMetres);
        foreach (var (instance, tufts, at, gone, count) in cells)
        {
            var off = (camera - at).Abs() - new Vector3(half, 1, half);
            var away = new Vector3(Math.Max(off.X, 0), Math.Max(off.Y, 0), Math.Max(off.Z, 0)).Length();
            // As in the shader, for the nearest of them: one more is there, sunk in the ground, when it is about to come up.
            var left = 1.25f * MathF.Pow(NearMetres / Math.Max(away, NearMetres), Thins);
            var drawn = away > gone ? 0 : Math.Min(count, (int)(count * left) + 1);
            instance.Visible = drawn > 0;
            // The tufts at one's feet have more blades, and bent ones.
            var form = away < NearFormMetres ? near : far;
            if (gone < TallGoneMetres && tufts.Mesh != form)
            {
                tufts.Mesh = form;
            }

            if (tufts.VisibleInstanceCount != drawn)
            {
                tufts.VisibleInstanceCount = drawn;
            }
        }
    }

    public void Dispose()
    {
        node.Free();
        debris.Free();
        debrisForm.Dispose();
        metal.Dispose();
        cells.ForEach(c => c.Tufts.Dispose());
        meshes.ForEach(m => m.Dispose());
        shortGrass.Dispose();
        tallGrass.Dispose();
    }

    private static ShaderMaterial NewGrass(float gone, float halfBlade, PlaceMaps maps)
    {
        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(GrassShader) };
        maps.GiveTo(material);
        material.SetShaderParameter("near_metres", NearMetres);
        material.SetShaderParameter("gone_metres", gone);
        material.SetShaderParameter("half_blade", halfBlade);
        return material;
    }

    /// <summary>A tuft: as UV the way across a blade, as UV2 how high up it the point is, and as normal the way that the blade goes on there.</summary>
    private static ArrayMesh ToArrayMesh(HighlandTuft tuft)
    {
        var (positions, tells) = (tuft.Mesh.Positions, tuft.Mesh.Normals);
        var count = positions.Length / 3;
        var (points, ways, across, up) = (new Vector3[count], new Vector3[count], new Vector2[count], new Vector2[count]);
        for (var i = 0; i < count; i++)
        {
            points[i] = new Vector3(positions[3 * i], positions[(3 * i) + 1], positions[(3 * i) + 2]);
            ways[i] = new Vector3(tuft.Ways[3 * i], tuft.Ways[(3 * i) + 1], tuft.Ways[(3 * i) + 2]);
            across[i] = new Vector2(tells[3 * i], tells[(3 * i) + 2]);
            up[i] = new Vector2(tells[(3 * i) + 1], 0);
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = points;
        arrays[(int)Godot.Mesh.ArrayType.Normal] = ways;
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = across;
        arrays[(int)Godot.Mesh.ArrayType.TexUV2] = up;
        arrays[(int)Godot.Mesh.ArrayType.Index] = tuft.Mesh.Indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    private void Add(HighlandTufts cell, ArrayMesh tuft)
    {
        var tufts = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = tuft, InstanceCount = cell.Count,
        };
        tufts.Buffer = cell.Numbers;
        var at = new Vector3((float)cell.X, (float)cell.Y, (float)cell.Z);
        const float side = (float)HighlandGrass.CellMetres;
        var instance = new MultiMeshInstance3D
        {
            Name = $"Grass{cells.Count}", Multimesh = tufts, MaterialOverride = cell.IsTall ? tallGrass : shortGrass, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(at - new Vector3((side / 2) + 0.4f, 5, (side / 2) + 0.4f), new Vector3(side + 0.8f, 10, side + 0.8f)),
        };
        node.AddChild(instance);
        cells.Add((instance, tufts, at, cell.IsTall ? TallGoneMetres : ShortGoneMetres, cell.Count));
    }
}
