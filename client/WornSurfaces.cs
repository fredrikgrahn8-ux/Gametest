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

/// <summary>One surface that wears: the values given to <c>materials/worn.gdshaderinc</c>.</summary>
/// <param name="Clean">The surface when new.</param>
/// <param name="Under">What is seen where it is rubbed through, or what it turns into where it is rubbed.</param>
/// <param name="PolishedRoughness">How rough it is where hands have polished it.</param>
internal sealed record WornSurface(Shade Clean, Shade Under, float PolishedRoughness)
{
    /// <summary>Whether it is a coat over something else, which breaks with a crisp border.</summary>
    public bool Coat { get; init; }

    /// <summary>What a coat lies on, as written in sRGB: a thin rim where it is broken.</summary>
    public string Primer { get; init; } = "#292827";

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

    /// <summary>The wood it is, or null: its rings and its pores are then drawn in it.</summary>
    public WoodTone? Wood { get; init; }

    /// <summary>How fast edges, hands, moving parts and handling wear it; 1 is as fast as paint.</summary>
    public Vector4 Wears { get; init; } = Vector4.One;
}

/// <summary>A colour, as written in sRGB, and how metallic and how rough it is, 0 to 1.</summary>
internal readonly record struct Shade(string Colour, float Metallic, float Roughness);

/// <summary>
/// The surfaces of one detailed carbine: a mesh and a material for each body, in a finish, and the form's two grids as
/// textures. What differs from copy to copy, how far each cause has come and the seed, is given to the instances and not to
/// the materials: eight numbers. A further cause takes a third set of four, and there is room for two more sets.
/// </summary>
internal sealed class WornSurfaces : IDisposable
{
    // One for each sort of material: they are one text, in worn.gdshaderinc.
    private const string PlainShader = "res://materials/worn.gdshader";
    private const string PaintShader = "res://materials/worn_paint.gdshader";
    private const string WoodShader = "res://materials/worn_wood.gdshader";

    private static readonly Dictionary<string, Shader> held = [];

    private static readonly Shade BareSteel = new("#70706e", 0.7f, 0.6f);
    private static readonly WornSurface Polymer = new(new("#222325", 0f, 0.6f), new("#2f3032", 0f, 0.36f), 0.27f) { Grain = 0.2f };

    // One for each treatment: see Lacking. The finish then changes some of them: see In.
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
        // Oiled. Where it is handled it gets darker and smoother, and where it is knocked the fresh wood is seen.
        [Treatment.Wood] = new(new("", 0f, 0.6f), new("", 0f, 0.78f), 0.44f)
        {
            Grain = 0.04f, Shine = 0.4f, Wears = new(0.7f, 1f, 0f, 0.8f), Wood = WoodTone.Walnut,
        },
        // It is only seen on what is shot, and is rubbed a little paler by what it lies against.
        [Treatment.Brass] = new(new("#54472f", 0.5f, 0.66f), new("#665638", 0.55f, 0.58f), 0.52f) { Grain = 0.05f, Shine = 0.35f, Tarnish = 0.2f },
        // The hand's own grease makes it darker and smoother, and dust stays in it.
        [Treatment.Cord] = new(new("#5d5140", 0f, 0.92f), new("#3d3428", 0f, 0.7f), 0.5f)
        {
            Grain = 0.3f, Shine = 0.25f, Clings = 0.12f, Wears = new(0.5f, 1f, 0f, 0.8f),
        },
    };

    private readonly WornForm form;
    private readonly ImageTexture3D surroundings;
    private readonly ImageTexture3D wornPlaces;
    private readonly ImageTexture3D chance;
    private readonly List<(MeshInstance3D Instance, Godot.Mesh Mesh, ShaderMaterial Material)> bodies = [];

    /// <summary>The surfaces for a form, in its mix's finish.</summary>
    /// <param name="form">The form.</param>
    /// <param name="chance">The noise, from <see cref="NewChance"/>; it is the caller's.</param>
    public WornSurfaces(WornForm form, ImageTexture3D chance)
    {
        if (Lacking.Count > 0)
        {
            // At the first carbine, whatever it is made of, and not when one with the new treatment is chosen.
            throw new InvalidOperationException($"no surface is given for {string.Join(", ", Lacking)}");
        }

        (this.form, this.chance) = (form, chance);
        var grid = form.Grid;
        surroundings = Texture(form.Surroundings, Image.Format.Rgba8, 4, grid.CountX, grid.CountY, grid.CountZ);
        wornPlaces = Texture(form.WornPlaces, Image.Format.Rgba8, 4, grid.CountX, grid.CountY, grid.CountZ);
    }

    /// <summary>The surface of a treatment in a finish.</summary>
    private static WornSurface In(CarbineFinish finish, Treatment treatment)
    {
        var usual = Surfaces[treatment];
        return treatment switch
        {
            Treatment.Painted => Of(finish.Paint),
            Treatment.PaintedDark => Of(finish.Spine),
            Treatment.Moulded or Treatment.MouldedInHalves or Treatment.MouldedForTheHand =>
                usual with { Clean = usual.Clean with { Colour = finish.Polymer }, Under = usual.Under with { Colour = Lighter(finish.Polymer) } },
            Treatment.TreatedSteel or Treatment.BluedSteel or Treatment.PhosphatedSteel or Treatment.CastSteel or Treatment.HeatedSteel
                or Treatment.HardenedSteel => usual with { Clean = Drawn(usual.Clean, finish.Steel) },
            Treatment.Wood => usual with
            {
                Clean = usual.Clean with { Colour = finish.Wood.Colour }, Under = usual.Under with { Colour = finish.Wood.Fresh }, Wood = finish.Wood,
            },
            _ => usual,
        };

        WornSurface Of(Coat coat) => usual with
        {
            Clean = new(coat.Colour, 0f, coat.Roughness), Under = usual.Under with { Colour = finish.Bare }, PolishedRoughness = coat.Polish, Primer = coat.Primer,
        };
        // Plastic is a little paler where it is rubbed.
        static string Lighter(string colour) => "#" + new Color(colour).Lerp(Colors.White, 0.06f).ToHtml(false);
        static Shade Drawn(Shade steel, SteelTone to) => steel with
        {
            Colour = "#" + new Color(steel.Colour).Lerp(new Color(to.Colour), to.Share).ToHtml(false),
            Roughness = Mathf.Lerp(steel.Roughness, to.Roughness, to.Share),
        };
    }

    /// <summary>The treatments that have no surface here: none, or no carbine is drawn.</summary>
    private static List<Treatment> Lacking { get; } = [.. System.Enum.GetValues<Treatment>().Where(t => !Surfaces.ContainsKey(t))];

    /// <summary>
    /// The shaders of every sort of material. Godot keeps a shader only as long as somebody holds it, and compiles it anew after
    /// that: whoever shows one carbine after another holds them all. One that does not compile is told here, whatever is shown.
    /// </summary>
    public static IReadOnlyList<Shader> Shaders() => [ShaderAt(PlainShader), ShaderAt(PaintShader), ShaderAt(WoodShader)];

    /// <summary>The noise that breaks the wear up, the same for every carbine.</summary>
    public static ImageTexture3D NewChance() =>
        Texture(WearNoise.Volume(), Image.Format.Rgba8, 4, WearNoise.Size, WearNoise.Size, WearNoise.Size);

    /// <summary>Puts the bodies under a node, each in its surface and as good as new.</summary>
    public void AddTo(Node3D parent)
    {
        for (var i = 0; i < form.Parts.Count; i++)
        {
            var material = NewMaterial(i);
            var mesh = MeshAdapter.ToArrayMesh(form.Edged[i]);
            var instance = new MeshInstance3D { Name = form.Parts[i].Name, Mesh = mesh, MaterialOverride = material };
            bodies.Add((instance, mesh, material));
            Show(instance, Wear.None);
            parent.AddChild(instance);
        }

        Paint(form.Mix.Finish, form.Parts);
    }

    /// <summary>
    /// Shows the bodies in another finish. Nothing is built again: <paramref name="parts"/> are the form's own, made for that finish, and
    /// only what they are made of is looked at.
    /// </summary>
    public void Paint(CarbineFinish finish, IReadOnlyList<TargetPart> parts)
    {
        foreach (var ((_, _, material), part) in bodies.Zip(parts))
        {
            Paint(material, In(finish, part.Treatment), part);
        }
    }

    /// <summary>Shows a part as used as this. Nothing is built again.</summary>
    public static void Show(GeometryInstance3D instance, Wear wear)
    {
        float Amount(WearCause cause) =>
            wear.Only is { } only && only != cause ? 0f : WearCurve.All[(int)cause].Amount(wear.Condition);
        instance.SetInstanceShaderParameter("wear_one", new Vector4(
            Amount(WearCause.Edges), Amount(WearCause.Hands), Amount(WearCause.MovingParts), Amount(WearCause.Handling)));
        instance.SetInstanceShaderParameter("wear_two", new Vector4(
            Amount(WearCause.Dirt), Amount(WearCause.PowderGas), Amount(WearCause.Blows), wear.Seed & 0xffff));
    }

    public void Dispose()
    {
        foreach (var (_, mesh, material) in bodies)
        {
            mesh.Dispose();
            material.Dispose();
        }

        bodies.Clear();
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

    /// <summary>A grid as a three-dimensional texture, slice by slice.</summary>
    internal static ImageTexture3D Texture(byte[] cells, Image.Format format, int bytes, int x, int y, int z)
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

    internal static Vector3 Vector(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>A body's material with all that comes from the form.</summary>
    private ShaderMaterial NewMaterial(int body)
    {
        var material = new ShaderMaterial();
        var grid = form.Grid;
        material.SetShaderParameter("surroundings", surroundings);
        material.SetShaderParameter("crevice_origin", Vector(grid.Origin));
        material.SetShaderParameter("crevice_size", new Vector3(grid.CountX, grid.CountY, grid.CountZ) * grid.Cell);
        material.SetShaderParameter("chance", chance);
        material.SetShaderParameter("worn_places", wornPlaces);
        if (form.SlidesAlong[body] is { } way)
        {
            material.SetShaderParameter("slides_along", Vector(way));
        }

        if (form.LeverArc is var (on, middle, radius) && on == form.Parts[body].Name)
        {
            material.SetShaderParameter("lever", new Vector4(middle.X, middle.Y, middle.Z, radius));
        }

        return material;
    }

    /// <summary>
    /// A shader, held for as long as the program runs: one that is let go of and loaded again before the collector has done with it leaves the engine an empty handle (godotengine/godot 112067). For the main thread only, as loading is.
    /// </summary>
    internal static Shader? Held(string path)
    {
        // What somebody has disposed of is read anew.
        if (held.TryGetValue(path, out var shader) && GodotObject.IsInstanceValid(shader))
        {
            return shader;
        }

        return GD.Load<Shader>(path) is { } read ? held[path] = read : null;
    }

    internal static Shader ShaderAt(string path)
    {
        var shader = Held(path) ?? throw new InvalidOperationException($"the shader {path} could not be loaded");
        // Godot only logs a shader that does not compile, and draws it white. One that does has the values below.
        return shader.GetShaderUniformList().Count > 0 ? shader : throw new InvalidOperationException($"the shader {path} does not compile");
    }

    /// <summary>Gives a body's material all that comes from its surface.</summary>
    private static void Paint(ShaderMaterial material, WornSurface surface, TargetPart part)
    {
        // What has been given for one shader is kept for the next.
        material.Shader = ShaderAt(surface.Coat ? PaintShader : surface.Wood is null ? PlainShader : WoodShader);
        Give(material, surface);
        if (surface.Wood is { } wood)
        {
            material.SetShaderParameter("ring_colour", new Color(wood.Ring));
            material.SetShaderParameter("grown_along", Vector(part.Along));
            material.SetShaderParameter("pith", Pith(part));
        }
    }

    /// <summary>The values that every surface has, for any shader made of <c>materials/worn.gdshaderinc</c>.</summary>
    internal static void Give(ShaderMaterial material, WornSurface surface)
    {
        material.SetShaderParameter("colour", new Color(surface.Clean.Colour));
        material.SetShaderParameter("metallic", surface.Clean.Metallic);
        material.SetShaderParameter("roughness", surface.Clean.Roughness);
        material.SetShaderParameter("under_colour", new Color(surface.Under.Colour));
        material.SetShaderParameter("under_metallic", surface.Under.Metallic);
        material.SetShaderParameter("under_roughness", surface.Under.Roughness);
        material.SetShaderParameter("polished_roughness", surface.PolishedRoughness);
        material.SetShaderParameter("tarnish", surface.Tarnish);
        material.SetShaderParameter("grain", surface.Grain);
        material.SetShaderParameter("stipple", surface.Stipple);
        material.SetShaderParameter("parting", surface.Parting);
        material.SetShaderParameter("shine", surface.Shine);
        material.SetShaderParameter("clings", surface.Clings);
        material.SetShaderParameter("wears", surface.Wears);
        if (surface.Coat)
        {
            material.SetShaderParameter("primer", new Color(surface.Primer));
        }
    }

    /// <summary>
    /// Where the middle of the tree was that a piece of wood is from, in millimetres: well outside it, so that its sides show long
    /// lines, and in another direction for each piece, by its name.
    /// </summary>
    private static Vector3 Pith(TargetPart part)
    {
        // The same on every machine and in every run, which .NET's own is not.
        var hash = part.Name.Aggregate(17u, (h, letter) => h * 31 + letter);
        var box = TargetScene.Bounds(TargetScene.Corners([part.Mesh]));
        var along = Vector(part.Along);
        var aside = along.Cross(Vector3.Back).Normalized().Rotated(along, hash % 628 / 100f);
        return 1000 * (box.GetCenter() + aside * (0.045f + hash / 628 % 25 / 1000f));
    }
}
