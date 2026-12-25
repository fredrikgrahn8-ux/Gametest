using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>What people have left on the match's land (<see cref="LandWrecks"/>). One walks through it: the rules know of none of it, and it is too low, too thin or too far off for that to be seen.</summary>
internal sealed class LandWreckage : IDisposable
{
    // Skins and stakes are seen so far off, and the great ones from everywhere.
    private const float NearMetres = 150;
    private const float FarAt = 2_050;

    private readonly Node3D node = new() { Name = "Wreckage" };
    private readonly List<ArrayMesh> meshes = [];
    private readonly StandardMaterial3D hull = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Metallic = 0.25f, Roughness = 0.66f };
    private readonly ShaderMaterial strand = new() { Shader = WornSurfaces.ShaderAt("res://materials/land_strand.gdshader") };

    /// <summary>All of it, under the match.</summary>
    public LandWreckage(Node parent, IReadOnlyList<LandWreck> wrecks)
    {
        foreach (var wreck in wrecks)
        {
            var isFar = wreck.IsGreat || Math.Max(Math.Abs(wreck.Middle.X), Math.Abs(wreck.Middle.Z)) > FarAt;
            var mesh = MeshAdapter.ToArrayMesh(wreck.Mesh, wreck.Colours);
            meshes.Add(mesh);
            node.AddChild(new MeshInstance3D
            {
                Name = wreck.Name, Mesh = mesh, MaterialOverride = wreck.Sways ? strand : hull, VisibilityRangeEnd = isFar ? 0 : NearMetres,
                CastShadow = isFar ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
            });
        }

        parent.AddChild(node);
    }

    /// <summary>Shows it, or not.</summary>
    public void Show(bool on) => node.Visible = on;

    public void Dispose()
    {
        node.Free();
        meshes.ForEach(m => m.Dispose());
        hull.Dispose();
        strand.Dispose();
    }
}
