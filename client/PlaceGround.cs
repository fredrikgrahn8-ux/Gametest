using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>What stands on the highland place's ground and keeps the sky's light from it.</summary>
/// <param name="At">Its middle.</param>
/// <param name="Metres">How far out it stands.</param>
/// <param name="Share">How much it keeps away, 0 to 1.</param>
internal readonly record struct StandsOn(Vector3 At, float Metres, float Share);

/// <summary>
/// The highland place's ground, drawn: the form is <see cref="HighlandMesh"/>'s, and its surface either the measured ones of the place
/// (<c>client/surfaces/</c>, <c>materials/highland_ground.gdshader</c>) or the bench's plain sand, to hold it against.
/// </summary>
internal sealed class PlaceGround : IDrawnGround, IDisposable
{
    private const string ShaderPath = "res://materials/highland_ground.gdshader";
    private const string SandPath = "res://materials/bench_ground.gdshader";
    internal const string ColoursPath = "res://surfaces/ground_colour_height.webp";
    internal const string FormsPath = "res://surfaces/ground_normal_rough_ao.webp";

    // The shader has room for so many; the last is the figure's.
    private const int MostStanding = 4;

    private readonly IHighlandLie form;
    private readonly IReadOnlyList<HighlandPatch> patches;
    private readonly List<(MeshInstance3D Instance, ArrayMesh Mesh)> pieces = [];
    private readonly ShaderMaterial surface;
    private readonly ShaderMaterial gathered;
    private readonly ShaderMaterial sand;
    private readonly Vector4[] shades = new Vector4[MostStanding];

    /// <summary>The ground of this form in a 3D view.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="form">The form, worked out.</param>
    /// <param name="maps">What all of the place's shaders read; it is the caller's.</param>
    /// <param name="chance">The noise of worn things, for the plain sand; it is the caller's.</param>
    public PlaceGround(Node parent, HighlandMesh form, PlaceMaps maps, ImageTexture3D chance)
        : this(parent, form.Patches, form, maps, chance)
    {
    }

    /// <summary>The same for any ground, whose pieces are these and which lies so.</summary>
    public PlaceGround(Node parent, IReadOnlyList<HighlandPatch> patches, IHighlandLie form, PlaceMaps maps, ImageTexture3D chance)
    {
        (this.form, this.patches) = (form, patches);
        surface = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(ShaderPath) };
        surface.SetShaderParameter("colours", Loaded(ColoursPath));
        surface.SetShaderParameter("forms", Loaded(FormsPath));
        gathered = (ShaderMaterial)surface.Duplicate();
        gathered.SetShaderParameter("only_earth", 1f);
        maps.GiveTo(surface);
        maps.GiveTo(gathered);
        sand = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(SandPath) };
        sand.SetShaderParameter("chance", chance);
        foreach (var patch in patches)
        {
            var mesh = MeshAdapter.ToArrayMesh(patch.Mesh, patch.Traits);
            var piece = new MeshInstance3D
            {
                Name = $"Ground{pieces.Count}", Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            parent.AddChild(piece);
            pieces.Add((piece, mesh));
        }

        Show(true);
    }

    /// <summary>How many triangles all of it has.</summary>
    public int Triangles => patches.Sum(p => p.Mesh.Indices.Length / 3);

    /// <summary>What the earth is drawn with that has gathered on things.</summary>
    public Material Gathered { get; private set; } = null!;

    /// <summary>Whether the ground has its measured surfaces, or the plain sand of the bench.</summary>
    public void Show(bool surfaced)
    {
        Gathered = surfaced ? gathered : sand;
        foreach (var (piece, _) in pieces)
        {
            piece.MaterialOverride = surfaced ? surface : sand;
        }
    }

    /// <summary>What stands on it and shades it from the sky: the silo, turned so much round its middle, how much, and the rest.</summary>
    public void Shade(float siloTurn, float siloShare, IReadOnlyList<StandsOn> others)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(others.Count, MostStanding - 1);
        for (var i = 0; i < others.Count; i++)
        {
            shades[i] = Numbers(others[i]);
        }

        foreach (var material in new[] { surface, gathered })
        {
            material.SetShaderParameter("silo", new Vector4(0, 0, Mathf.Cos(siloTurn), -Mathf.Sin(siloTurn)));
            material.SetShaderParameter("silo_shades", siloShare);
            material.SetShaderParameter("standing", shades);
        }
    }

    /// <summary>Lets the last of what stands on it be where it now is: the figure walks.</summary>
    public void ShadeLast(StandsOn one)
    {
        shades[MostStanding - 1] = Numbers(one);
        foreach (var material in new[] { surface, gathered })
        {
            material.SetShaderParameter("standing", shades);
        }
    }

    /// <inheritdoc/>
    public (float Height, Vector3 Up) DrawnSurface(float xMetres, float zMetres)
    {
        var (height, riseX, riseZ) = form.Drawn(xMetres, zMetres);
        return (height, new Vector3(-riseX, 1, -riseZ).Normalized());
    }

    /// <summary>The point on the ground over or under this one.</summary>
    public Vector3 OnGround(Vector3 at) => at with { Y = DrawnSurface(at.X, at.Z).Height };

    /// <summary>As a thing stands that is put down there and turned so: on the ground and along its slope.</summary>
    public Transform3D Standing(Vector3 at, float turn)
    {
        var (height, up) = DrawnSurface(at.X, at.Z);
        var right = new Basis(Vector3.Up, turn).X;
        var ahead = right.Cross(up).Normalized();
        return new Transform3D(new Basis(up.Cross(ahead), up, ahead), at with { Y = height });
    }

    public void Dispose()
    {
        foreach (var (piece, mesh) in pieces)
        {
            piece.Free();
            mesh.Dispose();
        }

        surface.Dispose();
        gathered.Dispose();
        sand.Dispose();
    }

    private static Vector4 Numbers(StandsOn one) => new(one.At.X, one.At.Z, one.Metres, one.Share);

    internal static CompressedTexture2DArray Loaded(string path) =>
        GD.Load<CompressedTexture2DArray>(path) ?? throw new InvalidOperationException($"the surfaces {path} could not be loaded");
}
