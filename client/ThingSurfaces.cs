using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>What a surface of a thing has beside <see cref="WornSurface"/>: how it stands out of doors.</summary>
/// <param name="Worn">What it has in common with a carbine's.</param>
internal sealed record ThingSurface(WornSurface Worn)
{
    /// <summary>How much it is handled all over, and not only where the form says so.</summary>
    public float Handled { get; init; }

    /// <summary>How much rain runs down it, year after year.</summary>
    public float Rained { get; init; }

    /// <summary>How much the sun has bleached what faces up, when hard used.</summary>
    public float Fades { get; init; }

    /// <summary>How much its plates differ from each other, and one plate from place to place.</summary>
    public float Uneven { get; init; } = 0.5f;

    /// <summary>Whether its big plates are welded of two.</summary>
    public bool Welded { get; init; }

    /// <summary>Whether a torch has left it blue and black.</summary>
    public bool Burnt { get; init; }

    /// <summary>Whether it is grains of ore, behind a glass.</summary>
    public bool Ore { get; init; }

    /// <summary>How much of the light that a big thing keeps out it still gets, since pale walls round it throw it back.</summary>
    public float LitWithin { get; init; } = 0.45f;
}

/// <summary>
/// The surfaces of a crate or a silo: a mesh and a material for each body, and the form's two grids as textures. It is done as
/// for a carbine (<see cref="WornSurfaces"/>), with the same shader text and in the same millimetres; what differs from copy
/// to copy is given to the instances, so that one form can stand in many places, each worn in its own way.
/// </summary>
internal sealed class ThingSurfaces : IDisposable
{
    private const string PlainShader = "res://materials/worn_thing.gdshader";
    private const string PaintShader = "res://materials/worn_thing_paint.gdshader";
    private const string OreShader = "res://materials/thing_ore.gdshader";

    // What is under the coat: the silo's plate, dulled by the weather, and the crate's light metal, which stays bright.
    private static readonly Shade BareSteel = new("#676964", 0.55f, 0.55f);
    private static readonly Shade Aluminium = new("#8f9394", 0.7f, 0.48f);

    // Up to this, from corner to corner, light that one side throws back reaches the next.
    private const float SmallMetres = 2.5f;

    // One for each treatment: see Lacking. Orange is for what a hand works or a hook takes, and for nothing else.
    private static readonly Dictionary<ThingTreatment, ThingSurface> Surfaces = new()
    {
        [ThingTreatment.PaintedCrate] = new(Painted("#3f525d", 0.6f, Aluminium)) { Handled = 0.75f, Fades = 0.7f, Uneven = 0.45f },
        [ThingTreatment.PaintedCasing] = new(Painted("#8d9486", 0.66f)) { Rained = 1f, Fades = 0.8f, Uneven = 0.9f, Welded = true },
        [ThingTreatment.PaintedFrame] = new(Painted("#454d50", 0.66f)) { Rained = 0.7f, Fades = 0.6f, Uneven = 0.5f },
        [ThingTreatment.PaintedForHands] = new(Painted("#bd5216", 0.6f) with { Wears = new(1f, 0.55f, 0.65f, 1f) }) { Rained = 0.4f, Fades = 0.12f, Uneven = 0.3f },
        // A dull yellow, that is not taken for the hands' orange, and is seen against steel and green from afar.
        [ThingTreatment.PaintedLinkage] = new(Painted("#8c7a42", 0.68f)) { Rained = 0.6f, Fades = 0.5f, Uneven = 0.5f },
        [ThingTreatment.Galvanised] = new(new(new("#8b9193", 0.5f, 0.56f), new("#a8abaa", 0.85f, 0.34f), 0.32f)
        {
            Grain = 0.06f, Tarnish = 0.2f, Wears = new(0.8f, 1f, 1f, 0.8f),
        }) { Handled = 0.2f, Rained = 0.5f, Uneven = 0.8f },
        [ThingTreatment.CastMetal] = new(new(new("#4b5359", 0.4f, 0.6f), new("#8b8e90", 0.8f, 0.4f), 0.34f)
        {
            Grain = 0.3f, Tarnish = 0.15f,
        }) { Handled = 0.4f, Rained = 0.3f },
        [ThingTreatment.DarkSteel] = new(new(new("#35383a", 0.7f, 0.5f), new("#868787", 0.88f, 0.38f), 0.32f)
        {
            Grain = 0.05f, Tarnish = 0.1f,
        }) { Rained = 0.3f },
        [ThingTreatment.VesselSteel] = new(new(new("#888b8b", 0.6f, 0.52f), new("#a0a2a2", 0.85f, 0.36f), 0.34f)
        {
            Grain = 0.05f, Tarnish = 0.22f,
        }) { Rained = 1f, Uneven = 1f },
        [ThingTreatment.PolishedSteel] = new(new(new("#8f9191", 0.88f, 0.34f), new("#a9abab", 0.9f, 0.26f), 0.24f)
        {
            Grain = 0.03f, Tarnish = 0.25f,
        }) { Uneven = 0.4f },
        [ThingTreatment.BurntSteel] = new(new(new("#2b2b2e", 0.55f, 0.6f), new("#6f7072", 0.85f, 0.42f), 0.4f) { Grain = 0.2f }) { Burnt = true },
        [ThingTreatment.Rubber] = new(new(new("#141312", 0f, 0.95f), new("#2b2927", 0f, 0.96f), 0.85f)
        {
            Grain = 0.14f, Shine = 0.15f, Clings = 0.18f, Wears = new(1f, 0.6f, 0f, 1f),
        }) { Handled = 0.5f },
        [ThingTreatment.PaintedInside] = new(Painted("#8f9289", 0.72f)) { Uneven = 0.5f, Rained = 0.25f, LitWithin = 1f },
        [ThingTreatment.TornSteel] = new(new(new("#8d8f90", 0.75f, 0.42f), new("#a5a7a7", 0.85f, 0.34f), 0.4f) { Grain = 0.5f, Wears = Vector4.Zero }) { Uneven = 0.6f },
        [ThingTreatment.Ore] = new(new(new("#8a5f2c", 0.85f, 0.34f), new("#8a5f2c", 0.85f, 0.34f), 0.5f) { Grain = 0.2f, Shine = 0.6f, Wears = Vector4.Zero }) { Uneven = 0f, Ore = true, LitWithin = 1f },
        // Only until the place lays its own ground over it: see ThingsPlace.
        [ThingTreatment.Sand] = new(new(new("#6b563b", 0f, 0.95f), new("#6b563b", 0f, 0.95f), 0.2f) { Grain = 0.2f, Wears = Vector4.Zero }) { Uneven = 0f },
        [ThingTreatment.Shade] = new(new(new("#060606", 0f, 1f), new("#060606", 0f, 1f), 1f) { Shine = 0.05f, Wears = Vector4.Zero }) { Uneven = 0f },
    };

    // Kept: all there is of things is told it over and over while the weather changes.
    private static readonly StringName RainedOn = "rained_on";

    private readonly ThingForm form;
    private readonly ImageTexture3D? surroundings;
    private readonly ImageTexture3D? wornPlaces;
    private readonly List<(Godot.Mesh Mesh, ShaderMaterial Material)> bodies = [];

    /// <summary>The surfaces for a form.</summary>
    /// <param name="form">The form.</param>
    /// <param name="chance">The noise, from <see cref="WornSurfaces.NewChance"/>; it is the caller's.</param>
    public ThingSurfaces(ThingForm form, ImageTexture3D chance)
    {
        if (Lacking.Count > 0)
        {
            // At the first thing, whatever it is made of, and not when one with the new treatment is chosen.
            throw new InvalidOperationException($"no surface is given for {string.Join(", ", Lacking)}");
        }

        this.form = form;
        var grid = form.Grid;
        try
        {
            surroundings = WornSurfaces.Texture(form.Surroundings, Image.Format.Rgba8, 4, grid.CountX, grid.CountY, grid.CountZ);
            wornPlaces = WornSurfaces.Texture(form.WornPlaces, Image.Format.Rgba8, 4, grid.CountX, grid.CountY, grid.CountZ);
            for (var i = 0; i < form.Parts.Count; i++)
            {
                bodies.Add((MeshAdapter.ToArrayMesh(form.Edged[i], form.Plates[i]), NewMaterial(Surfaces[form.Parts[i].Treatment], form.SlidesAlong[i], chance)));
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>The treatments that have no surface here: none, or no thing is drawn.</summary>
    private static List<ThingTreatment> Lacking { get; } = [.. System.Enum.GetValues<ThingTreatment>().Where(t => !Surfaces.ContainsKey(t))];

    /// <summary>All the shaders, for whoever shows one thing after another to hold: Godot else compiles them anew each time.</summary>
    public static IReadOnlyList<Shader> Shaders() => [WornSurfaces.ShaderAt(PlainShader), WornSurfaces.ShaderAt(PaintShader), WornSurfaces.ShaderAt(OreShader)];

    /// <summary>Puts one of the thing under a node, as used as this. More of them may be put elsewhere: they share all but the wear.</summary>
    /// <param name="parent">The node; it stands on the ground.</param>
    /// <param name="wear">How used it is.</param>
    /// <param name="ground">What the ground there is drawn with, which the sand on the thing is too.</param>
    public void AddTo(Node3D parent, Wear wear, Material ground)
    {
        for (var i = 0; i < bodies.Count; i++)
        {
            var instance = new MeshInstance3D
            {
                Name = form.Parts[i].Name, Mesh = bodies[i].Mesh, MaterialOverride = form.Parts[i].Treatment == ThingTreatment.Sand ? ground : bodies[i].Material,
            };
            Show(instance, wear);
            parent.AddChild(instance);
        }
    }

    /// <summary>How wet it is just now, 0 to 1.</summary>
    public void ShowWet(float wet) => bodies.ForEach(b => b.Material.SetShaderParameter(RainedOn, wet));

    /// <summary>Shows a body as used as this. Nothing is built again.</summary>
    public void Show(GeometryInstance3D instance, Wear wear)
    {
        WornSurfaces.Show(instance, wear);
        // What a torch has done comes of the job and not of use. Where there has been none, a new thing asks for no wear at all.
        var two = instance.GetInstanceShaderParameter("wear_two").AsVector4();
        instance.SetInstanceShaderParameter("wear_two", two with { Y = form.IsScorched ? 1 : 0 });
    }

    public void Dispose()
    {
        foreach (var (mesh, material) in bodies)
        {
            mesh.Dispose();
            material.Dispose();
        }

        surroundings?.Dispose();
        wornPlaces?.Dispose();
    }

    private static WornSurface Painted(string colour, float roughness, Shade? under = null) =>
        new(new(colour, 0f, roughness), under ?? BareSteel, 0.42f) { Coat = true, Grain = 0.09f, Primer = "#454647" };

    private ShaderMaterial NewMaterial(ThingSurface surface, System.Numerics.Vector3? slides, ImageTexture3D chance)
    {
        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(surface.Ore ? OreShader : surface.Worn.Coat ? PaintShader : PlainShader) };
        WornSurfaces.Give(material, surface.Worn);
        var grid = form.Grid;
        material.SetShaderParameter("surroundings", surroundings!);
        material.SetShaderParameter("crevice_origin", WornSurfaces.Vector(grid.Origin));
        material.SetShaderParameter("crevice_size", new Vector3(grid.CountX, grid.CountY, grid.CountZ) * grid.Cell);
        material.SetShaderParameter("chance", chance);
        material.SetShaderParameter("worn_places", wornPlaces!);
        material.SetShaderParameter("lit_within", (form.Max - form.Min).Length() > SmallMetres ? surface.LitWithin : 0.8f);
        material.SetShaderParameter("handled", surface.Handled);
        material.SetShaderParameter("rained", surface.Rained);
        material.SetShaderParameter("fades", surface.Fades);
        material.SetShaderParameter("uneven", surface.Uneven);
        material.SetShaderParameter("welded", surface.Welded ? 1f : 0f);
        material.SetShaderParameter("burnt", surface.Burnt ? 1f : 0f);
        if (slides is { } way)
        {
            material.SetShaderParameter("slides_along", WornSurfaces.Vector(way));
        }

        return material;
    }
}
