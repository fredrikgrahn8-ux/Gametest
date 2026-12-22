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
    /// <summary>The conditions that have a word.</summary>
    public static readonly (string Word, float Condition)[] Marks = [("new", 0f), ("carried", 0.35f), ("worn", 0.65f), ("hard used", 1f)];

    /// <summary>The copy as it left the workshop.</summary>
    public static Wear None => new(0f, 0);
}

/// <summary>One surface that wears: the values given to <c>materials/worn.gdshader</c>.</summary>
/// <param name="Clean">The surface when new.</param>
/// <param name="Under">What is seen where it is rubbed through, or what it turns into where it is rubbed.</param>
/// <param name="PolishedRoughness">How rough it is where hands have polished it.</param>
internal sealed record WornSurface(Finish Clean, Finish Under, float PolishedRoughness)
{
    /// <summary>Whether it is a coat over something else, which breaks with a crisp border.</summary>
    public bool Coat { get; init; }

    /// <summary>How much its moulded or sprayed grain turns the light.</summary>
    public float Grain { get; init; }

    /// <summary>The same of the coarser grain where the hand is.</summary>
    public float Stipple { get; init; }

    /// <summary>How high the line is that the mould's halves have left along the middle.</summary>
    public float Parting { get; init; }

    /// <summary>How much light it throws back straight; 0.5 is usual.</summary>
    public float Shine { get; init; } = 0.5f;

    /// <summary>How well dust clings to all its sides.</summary>
    public float Clings { get; init; }

    /// <summary>How much darker it is, when hard used, where nothing rubs it, as a fraction.</summary>
    public float Tarnish { get; init; }

    /// <summary>How fast edges, hands, moving parts and handling wear it; 1 is as fast as paint.</summary>
    public Vector4 Wears { get; init; } = Vector4.One;
}

/// <summary>A colour, as written in sRGB, and how metallic and how rough it is, 0 to 1.</summary>
internal readonly record struct Finish(string Colour, float Metallic, float Roughness);

/// <summary>
/// The surfaces of one detailed carbine: a material for each part, and two grids round the whole carbine, of its
/// crevices and of the places that are touched, rubbed and sooted. What differs from copy to copy, how far each cause has
/// come and the seed, is given to the instances and not to the materials: seven numbers, and there is room for one more.
/// </summary>
internal sealed class WornSurfaces : IDisposable
{
    private const string ShaderPath = "res://materials/worn.gdshader";

    // From this angle an edge is sharp, in degrees; and the crevices' grid: its cells and how far it looks, in metres. The
    // cells are just so big that the longest carbine has no more of them than every graphics card takes.
    private const float CreaseDegrees = 35f;
    private const float CreviceCell = 0.0041f;
    private const float CreviceRadius = 0.012f;

    private static readonly Finish BareSteel = new("#70706e", 0.7f, 0.6f);
    private static readonly WornSurface Polymer = new(new("#222325", 0f, 0.6f), new("#2f3032", 0f, 0.36f), 0.27f) { Grain = 0.2f };

    // One for each treatment: see Lacking.
    private static readonly Dictionary<Treatment, WornSurface> Surfaces = new()
    {
        [Treatment.TreatedSteel] = Steel("#5b5d60", 0.5f),
        [Treatment.BluedSteel] = Steel("#46484b", 0.5f),
        [Treatment.PhosphatedSteel] = Steel("#3b3d3f", 0.6f),
        [Treatment.CastSteel] = Steel("#414345", 0.55f),
        [Treatment.HeatedSteel] = Steel("#4a4b4d", 0.52f),
        [Treatment.PolishedSteel] = Steel("#7c7d7e", 0.42f),
        [Treatment.TurnedSteel] = Steel("#58595b", 0.45f),
        [Treatment.PlatedSteel] = Steel("#7b776e", 0.45f),
        [Treatment.HardenedSteel] = Steel("#38393b", 0.42f),
        [Treatment.AnodisedMetal] = Steel("#4b4e53", 0.6f),
        [Treatment.BlackAnodisedMetal] = Steel("#2f3134", 0.5f),
        [Treatment.Painted] = Painted("#4d5247"),
        // What carries everything else, in a darker coat of the receiver's paint, is told apart from it straight at the side.
        [Treatment.PaintedDark] = Painted("#363b32"),
        [Treatment.Moulded] = Polymer,
        [Treatment.MouldedInHalves] = Polymer with { Parting = 0.3f },
        [Treatment.MouldedForTheHand] = Polymer with { Stipple = 0.38f, Parting = 0.35f },
        [Treatment.Rubber] = new(new("#11100f", 0f, 1f), new("#2b2927", 0f, 0.96f), 0.88f)
        {
            Grain = 0.14f, Shine = 0.15f, Clings = 0.18f, Wears = new(1f, 0.6f, 0f, 1f),
        },
        [Treatment.Glass] = new(new("#1a2a3a", 0.6f, 0.05f), new("#1a2a3a", 0.6f, 0.05f), 0.05f) { Wears = Vector4.Zero },
        [Treatment.RawSteel] = Steel("#726f69", 0.62f),
        // Plain for now. Where it is handled it is not worn through, but gets darker and smoother.
        [Treatment.Wood] = new(new("#4f3720", 0f, 0.72f), new("#3b2516", 0f, 0.5f), 0.42f) { Grain = 0.08f, Shine = 0.4f, Wears = new(0.8f, 0.8f, 0f, 0.7f) },
    };

    private readonly ImageTexture3D surroundings;
    private readonly ImageTexture3D wornPlaces;
    private readonly CavityVolume grid;
    private readonly (System.Numerics.Vector3 Middle, float Radius) arc;
    private readonly IReadOnlyList<WearPlace> places;
    private readonly ImageTexture3D chance;
    private readonly List<ShaderMaterial> materials = [];

    /// <summary>The surfaces for the bodies that the recipe and the choice of parts give.</summary>
    /// <param name="recipe">The recipe, which with the choice says where the carbine is touched, rubbed and fired.</param>
    /// <param name="choice">The parts in its slots.</param>
    /// <param name="parts">Its bodies.</param>
    /// <param name="chance">The noise, from <see cref="NewChance"/>; it is the caller's.</param>
    public WornSurfaces(CarbineRecipe recipe, CarbineParts choice, IReadOnlyList<TargetPart> parts, ImageTexture3D chance)
    {
        if (Lacking.Count > 0)
        {
            // At the first carbine, whatever it is made of, and not when one with the new treatment is chosen.
            throw new InvalidOperationException($"no surface is given for {string.Join(", ", Lacking)}");
        }

        this.chance = chance;
        places = CarbineTarget.WearPlaces(recipe, choice);
        grid = CavityVolume.Of([.. parts.Select(p => p.Mesh)], CreviceCell, CreviceRadius);
        surroundings = Texture(
            // The fourth channel is only there because graphics cards want four.
            WearField.Of(places, grid, null, WearCause.Handling, WearCause.Dirt, null), Image.Format.Rgba8, 4, grid.CountX, grid.CountY, grid.CountZ);
        wornPlaces = Texture(
            WearField.Of(places, grid, WearCause.Edges, WearCause.Hands, WearCause.MovingParts, WearCause.PowderGas),
            Image.Format.Rgba8, 4, grid.CountX, grid.CountY, grid.CountZ);
        arc = CarbineTarget.SelectorArc(recipe);
    }

    /// <summary>The treatments that have no surface here: none, or no carbine is drawn.</summary>
    private static List<Treatment> Lacking { get; } = [.. System.Enum.GetValues<Treatment>().Where(t => !Surfaces.ContainsKey(t))];

    /// <summary>The noise that breaks the wear up, the same for every carbine.</summary>
    public static ImageTexture3D NewChance() =>
        Texture(WearNoise.Volume(), Image.Format.Rgba8, 4, WearNoise.Size, WearNoise.Size, WearNoise.Size);

    /// <summary>The part as a node, in its surface and as good as new.</summary>
    public MeshInstance3D NewInstance(TargetPart part)
    {
        var material = NewMaterial(part);
        materials.Add(material);
        var mesh = MeshAdapter.ToArrayMesh(EdgedMesh.Of(part.Mesh, CreaseDegrees));
        var instance = new MeshInstance3D
        {
            Name = part.Name,
            Mesh = mesh,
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
        surroundings.Dispose();
        wornPlaces.Dispose();
    }

    private static WornSurface Painted(string colour) =>
        new(new(colour, 0f, 0.8f), BareSteel, 0.42f) { Coat = true, Grain = 0.09f };

    private static WornSurface Steel(string colour, float roughness) =>
        new(new(colour, 0.75f, roughness), new("#8f9090", 0.88f, 0.36f), 0.3f)
        {
            Grain = 0.05f, Tarnish = 0.15f, Wears = new(1f, 1f, 1f, 0.8f),
        };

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

        var surface = Surfaces[part.Treatment];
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
        material.SetShaderParameter("grain", surface.Grain);
        material.SetShaderParameter("stipple", surface.Stipple);
        material.SetShaderParameter("parting", surface.Parting);
        material.SetShaderParameter("shine", surface.Shine);
        material.SetShaderParameter("clings", surface.Clings);
        material.SetShaderParameter("wears", surface.Wears);

        material.SetShaderParameter("surroundings", surroundings);
        material.SetShaderParameter("crevice_origin", new Vector3(grid.Origin.X, grid.Origin.Y, grid.Origin.Z));
        material.SetShaderParameter("crevice_size", new Vector3(grid.CountX, grid.CountY, grid.CountZ) * grid.Cell);
        material.SetShaderParameter("chance", chance);

        material.SetShaderParameter("worn_places", wornPlaces);
        if (places.FirstOrDefault(p => p.Along != default && p.MayReach(part.Mesh)) is { } slide)
        {
            material.SetShaderParameter("slides_along", new Vector3(slide.Along.X, slide.Along.Y, slide.Along.Z));
        }

        if (part.Name == "lower receiver")
        {
            material.SetShaderParameter("lever", new Vector4(arc.Middle.X, arc.Middle.Y, arc.Middle.Z, arc.Radius));
        }

        return material;
    }
}
