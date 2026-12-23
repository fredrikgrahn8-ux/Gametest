using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>The highland place's tarn: a sheet of water in the hollow that <see cref="HighlandGround"/> has made for it, which mirrors the sky.</summary>
internal sealed class PlaceTarn : IDisposable
{
    private const string ShaderPath = "res://materials/highland_water.gdshader";

    private readonly PlaneMesh form;
    private readonly ShaderMaterial water;
    private readonly MeshInstance3D node;

    /// <summary>The tarn in a 3D view.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="level">How high the water stands.</param>
    /// <param name="maps">What the shader reads; it is the caller's.</param>
    public PlaceTarn(Node parent, double level, PlaceMaps maps)
    {
        var (x, z, halfLong, halfBroad) = HighlandWay.Tarn;
        form = new PlaneMesh { Size = new Vector2(3.2f * (float)halfBroad, 3.2f * (float)halfLong) };
        water = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(ShaderPath) };
        maps.GiveTo(water);
        node = new MeshInstance3D
        {
            Name = "Tarn", Mesh = form, MaterialOverride = water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3((float)x, (float)level, (float)z),
        };
        parent.AddChild(node);
    }

    public void Dispose()
    {
        node.Free();
        water.Dispose();
        form.Dispose();
    }
}
