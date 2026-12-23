using Godot;

namespace Gametest.Client;

/// <summary>One surface: the values given to the shared shader <c>materials/surface.gdshader</c>.</summary>
/// <param name="Colour">The colour, as written in sRGB.</param>
/// <param name="Metallic">How metallic, 0 to 1.</param>
/// <param name="Roughness">How rough, 0 to 1.</param>
/// <param name="GrainSizeMetres">How far apart the coarser grains lie, in metres.</param>
/// <param name="GrainStrength">How much lighter or darker than the colour a grain can be, as a fraction; 0 is none.</param>
internal sealed record Surface(string Colour, float Metallic, float Roughness, float GrainSizeMetres, float GrainStrength)
{
    private const string ShaderPath = "res://materials/surface.gdshader";

    /// <summary>A new material of the shared shader with this surface's values.</summary>
    public ShaderMaterial ToMaterial()
    {
        var shader = GD.Load<Shader>(ShaderPath) ?? throw new InvalidOperationException($"the shader {ShaderPath} could not be loaded");
        if (shader.GetShaderUniformList().Count == 0)
        {
            // Godot only logs a shader that does not compile, and draws it white. One that does has the values below.
            throw new InvalidOperationException($"the shader {ShaderPath} does not compile");
        }

        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("colour", new Color(Colour));
        material.SetShaderParameter("metallic", Metallic);
        material.SetShaderParameter("roughness", Roughness);
        material.SetShaderParameter("grain_size", GrainSizeMetres);
        material.SetShaderParameter("grain_strength", GrainStrength);
        return material;
    }
}

/// <summary>A material set for the carbine: which surface each part has, and how wide its softened edges are.</summary>
/// <param name="Name">The set's name, such as <c>m1</c>.</param>
/// <param name="Receiver">The receiver's surface.</param>
/// <param name="Steel">The surface of the barrel, the sight and the sight post.</param>
/// <param name="Polymer">The surface of the stock, the grip and the magazine.</param>
/// <param name="RimMetres">The rim to build the carbine with, in metres; 0 is none.</param>
internal sealed record SurfaceSet(string Name, Surface Receiver, Surface Steel, Surface Polymer, float RimMetres)
{
    /// <summary>The surface of the part of that name.</summary>
    public Surface Of(string part) => part switch
    {
        "receiver" => Receiver,
        "barrel" or "sight" or "sight post" => Steel,
        "stock" or "grip" or "magazine" => Polymer,
        _ => throw new ArgumentException($"no surface is set for the part '{part}'", nameof(part)),
    };
}

/// <summary>
/// The material sets on trial, used only where one is asked for by name. The first, <c>m0</c>, is the carbine as it is
/// today, to compare with; none of the others is approved. Without a name the carbine is drawn as before.
/// </summary>
internal static class SurfaceSets
{
    private const float RimMetres = 0.002f;
    private const float GrainMetres = 0.0012f;

    // The lit sheet's own steel and polymer (CarbineScene.ShowLit), without grain.
    private static readonly Surface TodaysSteel = new("#6b6e72", 0.2f, 0.6f, GrainMetres, 0f);
    private static readonly Surface TodaysPolymer = new("#2b2d2f", 0f, 0.8f, GrainMetres, 0f);

    private static readonly Surface MattSteel = new("#4a4d52", 0.3f, 0.65f, GrainMetres, 0.42f);
    private static readonly Surface GrainedPolymer = new("#232527", 0f, 0.9f, GrainMetres, 0.6f);
    private static readonly Surface Paint = new("#4d5247", 0f, 0.85f, GrainMetres, 0f);

    /// <summary>The sets, in order.</summary>
    public static IReadOnlyList<SurfaceSet> All { get; } =
    [
        new("m0", TodaysSteel, TodaysSteel, TodaysPolymer, 0f),
        new("m1", TodaysSteel, TodaysSteel, TodaysPolymer, RimMetres),
        new("m2", MattSteel, MattSteel, GrainedPolymer, RimMetres),
        new("m3", Paint, MattSteel, GrainedPolymer, RimMetres),
    ];

    /// <summary>The set of that name, or null.</summary>
    public static SurfaceSet? Named(string name) => All.FirstOrDefault(s => s.Name == name);
}
