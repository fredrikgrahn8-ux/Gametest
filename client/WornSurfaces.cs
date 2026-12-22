using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>How used one copy is.</summary>
/// <param name="Condition">From 0, new, to 1, hard used.</param>
/// <param name="Seed">A whole number from 0 to 65535: where the patches, the scratches and the dirt happen to be.</param>
/// <param name="Only">The one cause to show alone, for checking; null for all of them.</param>
internal readonly record struct Wear(float Condition, int Seed, WearCause? Only = null)
{
    /// <summary>The copy as it left the workshop.</summary>
    public static Wear None => new(0f, 0);
}

/// <summary>One surface that wears: the values given to <c>materials/worn.gdshader</c>.</summary>
/// <param name="Clean">The surface when new. It has no grain.</param>
/// <param name="Under">What is seen where it is rubbed through, or what it turns into where it is rubbed.</param>
/// <param name="Coat">Whether it is a coat over something else, which breaks with a crisp border.</param>
/// <param name="PolishedRoughness">How rough it is where hands have polished it.</param>
/// <param name="Tarnish">How much darker it is, when hard used, where nothing rubs it, as a fraction.</param>
/// <param name="Wears">How fast edges, hands, moving parts and handling wear it; 1 is as fast as paint.</param>
internal sealed record WornSurface(
    Surface Clean, Surface Under, bool Coat, float PolishedRoughness, float Tarnish, Vector4 Wears);

/// <summary>
/// The surfaces of one detailed carbine: a material for each part, and two grids round the whole carbine, of its
/// crevices and of the places that are touched, rubbed and sooted. What differs from copy to copy, how far each cause has come and
/// the seed, is given to the instances and not to the materials: seven numbers, and there is room for one more.
/// </summary>
internal sealed class WornSurfaces : IDisposable
{
    private const string ShaderPath = "res://materials/worn.gdshader";

    // From this angle an edge is sharp, in degrees; and the crevices' grid: its cells and how far it looks, in metres. The
    // cells are just so big that the longest carbine has no more of them than every graphics card takes.
    private const float CreaseDegrees = 35f;
    private const float CreviceCell = 0.0041f;
    private const float CreviceRadius = 0.012f;

    private const string SpinePart = "spine";

    private static readonly Surface BareSteel = new("#8c8d8b", 0.9f, 0.42f, 1f, 0f);

    private static readonly Dictionary<TargetSurface, WornSurface> Surfaces = new()
    {
        [TargetSurface.Steel] = new(
            new("#787b7f", 0.75f, 0.47f, 1f, 0f), new("#c4c5c3", 0.95f, 0.3f, 1f, 0f), false, 0.3f, 0.45f, new(1f, 1f, 1f, 0.8f)),
        [TargetSurface.Painted] = Painted("#4d5247"),
        [TargetSurface.Polymer] = new(
            new("#1f2123", 0f, 0.55f, 1f, 0f), new("#454749", 0f, 0.42f, 1f, 0f), false, 0.25f, 0f, new(0.9f, 1f, 0.8f, 1f)),
        [TargetSurface.Rubber] = new(
            new("#070708", 0f, 1f, 1f, 0f), new("#232324", 0f, 0.8f, 1f, 0f), false, 0.75f, 0f, new(1f, 1f, 0f, 1f)),
        [TargetSurface.Glass] = new(
            new("#1a2a3a", 0.6f, 0.05f, 1f, 0f), new("#1a2a3a", 0.6f, 0.05f, 1f, 0f), false, 0.05f, 0f, Vector4.Zero),
    };

    // The spine carries everything else. In a darker coat of the receiver's paint it is told apart from straight at the side.
    private static readonly WornSurface Spine = Painted("#363b32");

    private readonly ImageTexture3D crevices;
    private readonly ImageTexture3D wornPlaces;
    private readonly CavityVolume grid;
    private readonly IReadOnlyList<WearPlace> places;
    private readonly ImageTexture3D chance;
    private readonly List<ShaderMaterial> materials = [];

    /// <summary>The surfaces for the parts that the recipe gives.</summary>
    /// <param name="recipe">The recipe, which says where the carbine is touched, rubbed and fired.</param>
    /// <param name="parts">Its parts.</param>
    /// <param name="chance">The noise, from <see cref="NewChance"/>; it is the caller's.</param>
    public WornSurfaces(CarbineRecipe recipe, IReadOnlyList<TargetPart> parts, ImageTexture3D chance)
    {
        this.chance = chance;
        places = CarbineTarget.WearPlaces(recipe);
        grid = CavityVolume.Of([.. parts.Select(p => p.Mesh)], CreviceCell, CreviceRadius);
        wornPlaces = Texture(WearField.Of(places, grid), Image.Format.Rgba8, WearField.Channels, grid.CountX, grid.CountY, grid.CountZ);
        crevices = Texture(grid.Filled, Image.Format.R8, 1, grid.CountX, grid.CountY, grid.CountZ);
    }

    /// <summary>The noise that breaks the wear up, the same for every carbine.</summary>
    public static ImageTexture3D NewChance() =>
        Texture(WearNoise.Volume(), Image.Format.Rgba8, 4, WearNoise.Size, WearNoise.Size, WearNoise.Size);

    /// <summary>The part as a node, in its surface and as good as new.</summary>
    public MeshInstance3D NewInstance(TargetPart part)
    {
        var material = NewMaterial(part);
        materials.Add(material);
        var instance = new MeshInstance3D
        {
            Name = part.Name,
            Mesh = MeshAdapter.ToArrayMesh(EdgedMesh.Of(part.Mesh, CreaseDegrees)),
            MaterialOverride = material,
        };
        Show(instance, Wear.None);
        return instance;
    }

    /// <summary>Shows a part as used as this. Nothing is built again.</summary>
    public static void Show(GeometryInstance3D instance, Wear wear)
    {
        float Amount(WearCause cause) =>
            wear.Only is { } only && only != cause ? 0f : WearCurve.All[(int)cause].Amount(wear.Condition);
        instance.SetInstanceShaderParameter("wear_one", new Vector4(
            Amount(WearCause.Edges), Amount(WearCause.Hands), Amount(WearCause.MovingParts), Amount(WearCause.Handling)));
        instance.SetInstanceShaderParameter("wear_two", new Vector4(
            Amount(WearCause.Dirt), Amount(WearCause.PowderGas), 0f, wear.Seed & 0xffff));
    }

    public void Dispose()
    {
        foreach (var material in materials)
        {
            material.Dispose();
        }

        materials.Clear();
        crevices.Dispose();
        wornPlaces.Dispose();
    }

    private static WornSurface Painted(string colour) =>
        new(new(colour, 0f, 0.8f, 1f, 0f), BareSteel, true, 0.42f, 0f, Vector4.One);

    private static ImageTexture3D Texture(byte[] cells, Image.Format format, int bytes, int x, int y, int z)
    {
        var slices = new Godot.Collections.Array<Image>();
        var slice = x * y * bytes;
        for (var i = 0; i < z; i++)
        {
            slices.Add(Image.CreateFromData(x, y, false, format, cells.AsSpan(i * slice, slice)));
        }

        var texture = new ImageTexture3D();
        var error = texture.Create(format, x, y, z, false, slices);
        foreach (var image in slices)
        {
            image.Dispose();
        }

        return error == Error.Ok ? texture : throw new InvalidOperationException($"a texture of {x} x {y} x {z} could not be made: {error}");
    }

    private ShaderMaterial NewMaterial(TargetPart part)
    {
        var shader = GD.Load<Shader>(ShaderPath) ?? throw new InvalidOperationException($"the shader {ShaderPath} could not be loaded");
        if (shader.GetShaderUniformList().Count == 0)
        {
            // Godot only logs a shader that does not compile, and draws it white. One that does has the values below.
            throw new InvalidOperationException($"the shader {ShaderPath} does not compile");
        }

        var surface = part.Name == SpinePart ? Spine : Surfaces[part.Surface];
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("colour", new Color(surface.Clean.Colour));
        material.SetShaderParameter("metallic", surface.Clean.Metallic);
        material.SetShaderParameter("roughness", surface.Clean.Roughness);
        material.SetShaderParameter("under_colour", new Color(surface.Under.Colour));
        material.SetShaderParameter("under_metallic", surface.Under.Metallic);
        material.SetShaderParameter("under_roughness", surface.Under.Roughness);
        material.SetShaderParameter("coat", surface.Coat ? 1f : 0f);
        material.SetShaderParameter("polished_roughness", surface.PolishedRoughness);
        material.SetShaderParameter("tarnish", surface.Tarnish);
        material.SetShaderParameter("wears", surface.Wears);

        material.SetShaderParameter("crevices", crevices);
        material.SetShaderParameter("crevice_origin", new Vector3(grid.Origin.X, grid.Origin.Y, grid.Origin.Z));
        material.SetShaderParameter("crevice_size", new Vector3(grid.CountX, grid.CountY, grid.CountZ) * grid.Cell);
        material.SetShaderParameter("chance", chance);

        material.SetShaderParameter("worn_places", wornPlaces);
        if (places.FirstOrDefault(p => p.Along != default && p.MayReach(part.Mesh)) is { } slide)
        {
            material.SetShaderParameter("slides_along", new Vector3(slide.Along.X, slide.Along.Y, slide.Along.Z));
        }

        return material;
    }
}
