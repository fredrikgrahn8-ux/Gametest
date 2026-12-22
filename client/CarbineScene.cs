using Gametest.Generators;
using Godot;
using GenMesh = Gametest.Generators.Mesh;

namespace Gametest.Client;

/// <summary>
/// The set-up the sheet drawer and the test bench share: the light, the orthographic side camera, a carbine's parts
/// as mesh instances centred on a point, and the lit look (one directional light, a grey ambient, steel and polymer).
/// </summary>
internal static class CarbineScene
{
    // The lit sheet's light, brightened from the plan's first values (ambient 0.4, energy 1, steel metallic 0.8 and
    // roughness 0.4), which drew the steel near-black: steel now reads clearly lighter than the polymer.
    private const float AmbientGrey = 0.8f;
    private const float LightEnergy = 1.5f;
    private const float SteelMetallic = 0.2f;
    private const float SteelRoughness = 0.6f;

    private static readonly HashSet<string> SteelParts = ["receiver", "barrel", "sight", "sight post"];

    /// <summary>A directional light without shadows, added to <paramref name="parent"/>, at 45 degrees from above and in front.</summary>
    public static DirectionalLight3D AddLight(Node parent)
    {
        var light = new DirectionalLight3D { ShadowEnabled = false };
        parent.AddChild(light);
        // At 45 degrees from above and in front: from +y and the camera's side (+z), towards the carbines.
        light.LookAtFromPosition(Vector3.Zero, new Vector3(0, -1, -1), Vector3.Up);
        return light;
    }

    /// <summary>An orthographic camera on +z looking along -z, showing <paramref name="heightMetres"/> from top to bottom.</summary>
    public static Camera3D AddCamera(Node parent, float heightMetres, float distanceMetres)
    {
        var camera = new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            KeepAspect = Camera3D.KeepAspectEnum.Height,
            Size = heightMetres,
            Near = 0.05f,
            Far = 2 * distanceMetres,
            Position = new Vector3(0, 0, distanceMetres),
            Current = true,
        };
        parent.AddChild(camera);
        return camera;
    }

    /// <summary>
    /// Adds a carbine's parts to <paramref name="parent"/> under one node that puts the middle of its bounds at
    /// <paramref name="centre"/>, and lists each instance, named as its part, with whether it is steel. Returns the
    /// carbine's node.
    /// </summary>
    public static Node3D AddForm(
        Node parent, IReadOnlyList<Part> parts, Vector3 centre, List<(MeshInstance3D Instance, bool Steel)> instances)
    {
        return AddFormAt(parent, parts, centre - Middle(parts), instances);
    }

    /// <summary>The middle of the parts' bounds, in the carbine's own coordinates.</summary>
    public static Vector3 Middle(IReadOnlyList<Part> parts)
    {
        var (min, max) = Bounds(CarbineForm.Combined(parts));
        return (min + max) / 2;
    }

    /// <summary>
    /// Adds a carbine's parts to <paramref name="parent"/> under one node at <paramref name="origin"/>, where the
    /// carbine's own origin (the rear face of the receiver on the bore axis) goes. Returns the carbine's node.
    /// </summary>
    public static Node3D AddFormAt(
        Node parent, IReadOnlyList<Part> parts, Vector3 origin, List<(MeshInstance3D Instance, bool Steel)> instances)
    {
        var form = new Node3D { Position = origin };
        parent.AddChild(form);
        foreach (var part in parts)
        {
            var instance = new MeshInstance3D
            {
                Name = part.Name,
                Mesh = MeshAdapter.ToArrayMesh(part.Mesh),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            form.AddChild(instance);
            instances.Add((instance, SteelParts.Contains(part.Name)));
        }

        return form;
    }

    /// <summary>One directional light and a grey ambient; steel and polymer on a flat light grey.</summary>
    public static void ShowLit(
        WorldEnvironment environment, DirectionalLight3D light, IEnumerable<(MeshInstance3D Instance, bool Steel)> instances)
    {
        LightUp(environment, light);
        var steel = new StandardMaterial3D { AlbedoColor = new Color("#6b6e72"), Metallic = SteelMetallic, Roughness = SteelRoughness };
        var polymer = new StandardMaterial3D { AlbedoColor = new Color("#2b2d2f"), Metallic = 0f, Roughness = 0.8f };
        foreach (var (instance, isSteel) in instances)
        {
            instance.MaterialOverride = isSteel ? steel : polymer;
        }
    }

    /// <summary>The same light and background, with each part in the surface that a material set on trial gives it.</summary>
    public static void ShowLit(
        WorldEnvironment environment, DirectionalLight3D light, IEnumerable<(MeshInstance3D Instance, bool Steel)> instances,
        SurfaceSet set)
    {
        LightUp(environment, light);
        var materials = new Dictionary<Surface, ShaderMaterial>();
        foreach (var (instance, _) in instances)
        {
            var surface = set.Of(instance.Name);
            if (!materials.TryGetValue(surface, out var material))
            {
                material = surface.ToMaterial();
                materials.Add(surface, material);
            }

            instance.MaterialOverride = material;
        }
    }

    private static void LightUp(WorldEnvironment environment, DirectionalLight3D light)
    {
        environment.Environment.BackgroundMode = Godot.Environment.BGMode.Color;
        environment.Environment.BackgroundColor = new Color("#d8d8d8");
        environment.Environment.AmbientLightSource = Godot.Environment.AmbientSource.Color;
        environment.Environment.AmbientLightColor = new Color(AmbientGrey, AmbientGrey, AmbientGrey);
        light.LightEnergy = LightEnergy;
        light.Visible = true;
    }

    private static (Vector3 Min, Vector3 Max) Bounds(GenMesh mesh)
    {
        var min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        var max = -min;
        for (var i = 0; i < mesh.Positions.Length; i += 3)
        {
            var p = new Vector3(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]);
            min = min.Min(p);
            max = max.Max(p);
        }

        return (min, max);
    }
}
