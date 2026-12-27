using Gametest.Generators;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The surfaces of the match's highland: the rules' ground, which Terrain3D goes on drawing at the heights that it holds, in a shader of ours; what is beyond it out to the mountains; and the fjord. What nothing
/// stands on, and nobody comes to, has no collision.
/// </summary>
internal sealed class LandSurface : IDisposable
{
    private const string Folder = "res://materials/";
    private const string GroundShader = "land_ground.gdshader";
    private const string BeyondShader = "res://materials/land_beyond.gdshader";
    private const string WaterShader = "res://materials/land_water.gdshader";

    // The fjord comes in from the south-west; a sheet over all of that quarter, for the ground hides it where it is dry.
    private static readonly Rect2 Sea = new(-9_000, -9_000, 8_600, 8_800);

    // Kept, for they are told in every picture: a text given instead would make a name each time.
    private static readonly StringName Standing = "standing";
    private static readonly StringName SiloAt = "silo";
    private static readonly StringName SiloShades = "silo_shades";
    private static readonly StringName SteadThere = "stead_there";
    private static readonly StringName BurntHere = "burnt_here";

    private readonly GroundView ground;
    private readonly PlaceMaps maps;
    private readonly ImageTexture traits;
    private readonly ImageTexture slopes;
    private readonly ShaderMaterial beyond;
    private readonly ShaderMaterial water;
    private readonly PlaneMesh sheet;
    private readonly Node3D node = new() { Name = "Beyond" };
    private readonly List<ArrayMesh> meshes = [];

    private readonly Shader dress;
    private readonly Vector4[] shades = new Vector4[MostStanding];
    private Action<StringName, Variant>? told;
    private (float Share, bool IsCut)? silo;

    /// <summary>The shader has room for so many that stand on the ground.</summary>
    public const int MostStanding = 4;

    /// <summary>The surfaces, not shown yet.</summary>
    /// <param name="parent">The match.</param>
    /// <param name="ground">Its ground, which is there.</param>
    /// <param name="work">What has been worked out.</param>
    /// <param name="maps">What all the shaders read; it is the caller's.</param>
    /// <param name="dress">What the ground is drawn with (<see cref="NewDress"/>); it is the caller's.</param>
    public LandSurface(Node parent, GroundView ground, LandWork work, PlaceMaps maps, Shader dress)
    {
        (this.ground, this.maps, this.dress) = (ground, maps, dress);
        var side = work.Ground.Points;
        traits = Map(side, Image.Format.Rgba8, work.Ground.Traits.ToArray());
        slopes = Map(side, Image.Format.Rgh, work.Slopes);
        beyond = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(BeyondShader) };
        water = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(WaterShader) };
        Gathered = new ShaderMaterial { Shader = beyond.Shader };
        maps.GiveTo(water);
        maps.GiveTo(this, Tell);
        foreach (var patch in work.Beyond.Patches.Concat(work.Rocks))
        {
            var mesh = MeshAdapter.ToArrayMesh(patch.Mesh, patch.Traits);
            meshes.Add(mesh);
            node.AddChild(new MeshInstance3D { Name = $"Land{meshes.Count}", Mesh = mesh, MaterialOverride = beyond, Layers = LandLight.LandLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }

        sheet = new PlaneMesh { Size = Sea.Size };
        node.AddChild(new MeshInstance3D
        {
            Name = "Fjord", Mesh = sheet, MaterialOverride = water, Layers = LandLight.LandLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(Sea.GetCenter().X, 0, Sea.GetCenter().Y),
        });
        parent.AddChild(node);
        Gathered.SetShaderParameter("only_earth", 1f);
        Show(false);
    }

    /// <summary>What the earth is drawn with that has gathered on things.</summary>
    public ShaderMaterial Gathered { get; }

    /// <summary>The shader that the ground is drawn with. Terrain3D hands the text on to the engine as it stands.</summary>
    public static Shader NewDress() => new Shader { Code = ShaderText.Whole(GroundShader, name => TextOf(Folder + name)) };

    /// <summary>
    /// A shader's text, or what several of them have in common, as it stands in its file. It is not asked of the engine's own <c>Shader</c> and <c>ShaderInclude</c>: when the collector lets go of a shader just as what it includes is
    /// given to C# for the first time, the engine stops the whole game ("!rc_owner", Godot 4.7.1).
    /// </summary>
    public static string TextOf(string path) => Godot.FileAccess.GetFileAsString(path) is { Length: > 0 } text ? text : throw new InvalidOperationException($"the shader {path} could not be read: {Godot.FileAccess.GetOpenError()}");

    /// <summary>Puts the highland's surfaces on the ground, or takes them off so that it is as it was.</summary>
    public void Show(bool on)
    {
        node.Visible = on;
        told = null;
        var tells = ground.Dress(on ? dress : null);
        if (!on || tells is null)
        {
            ground.Cast(true);
            return;
        }

        told = tells;
        maps.TellAgain(Tell);
        Tell("colours", PlaceGround.Loaded(PlaceGround.ColoursPath));
        Tell("forms", PlaceGround.Loaded(PlaceGround.FormsPath));
        Tell("land_traits", traits);
        Tell("land_slopes", slopes);
        Tell(Standing, shades);
        silo = null;
    }

    /// <summary>The ground is drawn into the shadow map only when the light stands lower than its slopes are steep: else no part of it can shade another.</summary>
    /// <param name="degrees">How high the light stands.</param>
    public void LitFrom(float degrees) => ground.Cast(told is null || degrees < LandGround.SteepDegrees);

    /// <summary>What stands on the ground now and keeps the sky's light from it, besides the silo.</summary>
    /// <param name="others">Those who stand there; when they are more than the shader has room for it is told of the nearest.</param>
    /// <param name="eye">Where one looks from.</param>
    /// <returns>The same as the shaders have it: where along x and z, how far out, and how much.</returns>
    public Vector4[] Shade(IEnumerable<StandsOn> others, Vector3 eye)
    {
        Array.Clear(shades);
        foreach (var (one, i) in others.OrderBy(o => o.At.DistanceSquaredTo(eye)).Take(MostStanding).Select((o, i) => (o, i)))
        {
            shades[i] = new Vector4(one.At.X, one.At.Z, one.Metres, one.Share);
        }

        Tell(Standing, shades);
        return shades;
    }

    /// <summary>How much of the sky the silo keeps from the ground under it, and where it stands; and whether a torch has been at it.</summary>
    public void ShadeSilo(Vector3 at, float share, bool isCut)
    {
        if (silo == (share, isCut))
        {
            return;
        }

        silo = (share, isCut);
        Tell(SiloAt, new Vector4(at.X, at.Z, 1, 0));
        Tell(SiloShades, share);
        maps.TellAll(SteadThere, share);
        maps.TellAll(BurntHere, isCut ? 1f : 0f);
    }

    public void Dispose()
    {
        ground.Dress(null);
        told = null;
        node.Free();
        meshes.ForEach(m => m.Dispose());
        foreach (var made in new IDisposable[] { sheet, water, beyond, Gathered, traits, slopes })
        {
            made.Dispose();
        }
    }

    private static ImageTexture Map(int side, Image.Format format, byte[] bytes)
    {
        using var image = Image.CreateFromData(side, side, false, format, bytes);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Tells the ground and what is beyond it, which are drawn by the same shader.</summary>
    private void Tell(StringName name, Variant value)
    {
        told?.Invoke(name, value);
        beyond.SetShaderParameter(name, value);
        Gathered.SetShaderParameter(name, value);
    }
}
