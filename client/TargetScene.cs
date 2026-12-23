using Gametest.Generators;
using Gametest.Logic;
using Godot;
using GenMesh = Gametest.Generators.Mesh;

namespace Gametest.Client;

/// <summary>
/// What the bench's view of the detailed carbine and its telephone pages share: the daylight, the surfaces, the
/// two carbines as mesh instances, and how a view is fitted to them. It owns the resources it makes, and gives them
/// back at once when disposed, not when .NET next collects its garbage; the nodes belong to who asked for them.
/// </summary>
internal sealed class TargetScene : IDisposable
{
    /// <summary>The perspective views' field of view, from top to bottom.</summary>
    public const float FieldOfViewDegrees = 35f;

    /// <summary>Four samples: thin parts far away do not crawl when the carbine turns. For these views only, not the project.</summary>
    public const Viewport.Msaa Smoothing = Viewport.Msaa.Msaa4X;

    /// <summary>Frames to draw before a picture is taken: the sky's light is worked out over the first few.</summary>
    public const int FramesToSettle = 12;

    /// <summary>The start view's turn: the carbine obliquely from the front right, and a little from above.</summary>
    public const float StartYaw = -0.6f;

    /// <summary>See <see cref="StartYaw"/>.</summary>
    public const float StartPitch = 0.3f;

    // From the world's directions to a perspective camera's: it looks down on a carbine that in the start view lies level.
    private static readonly Basis Tilt = new(Vector3.Right, StartPitch);

    private static readonly Vector3 SunDirection = new(0.55f, -1f, -0.7f);

    // The background as given to Forward+, which maps its tones, and as it is then seen.
    private static readonly (Color Given, Color Seen) Background = (new("#7d8894"), new("#9fabb7"));
    private static readonly (Color Given, Color Seen) PaleBackground = (new("#a8b1ba"), new("#cad1d8"));

    // The engine's one setting for how smooth the edges of shadows are. The project's is so coarse that the shadow along
    // the bare barrel looks like a thread cut in it; it is finer while a scene lives, and then the project's again.
    private const string ShadowQualitySetting = "rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality";

    private readonly SurfaceSet todaysSurfaces = SurfaceSets.Named("m0")!;
    private readonly Dictionary<Node3D, List<Godot.Mesh>> todays = [];
    private readonly Dictionary<Surface, ShaderMaterial> materials = [];
    private readonly Dictionary<Node3D, WornSurfaces> worn = [];
    private ImageTexture3D? chance;
    private IReadOnlyList<Shader> shaders = [];

    /// <summary>A scene; its background is grey-blue, or paler, so that today's light steel stands out from it.</summary>
    public TargetScene(bool pale = false)
    {
        Daylight = NewDaylight(pale ? PaleBackground : Background);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftHigh);
    }

    /// <summary>
    /// The daylight's surroundings. The sky is not seen, but gives the ambient light and what the steel and the glass
    /// mirror. The tone mapping is the match's.
    /// </summary>
    public Godot.Environment Daylight { get; }

    /// <summary>
    /// The daylight's sun, with a soft shadow, from the viewer's upper left. Its shadow map reaches
    /// <see cref="Light3D.DirectionalShadowMaxDistance"/> from the camera: the nearer, the finer the shadows.
    /// </summary>
    public static DirectionalLight3D AddSun(Node parent)
    {
        var sun = new DirectionalLight3D
        {
            LightColor = new Color("#fff9f0"),
            LightEnergy = 1.7f,
            SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly,
            ShadowEnabled = true,
            ShadowBlur = 2f,
            ShadowBias = 0.03f,
            ShadowNormalBias = 1f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowFadeStart = 1f,
            DirectionalShadowPancakeSize = 1f,
        };
        parent.AddChild(sun);
        sun.LookAtFromPosition(Vector3.Zero, SunDirection, Vector3.Up);
        return sun;
    }

    /// <summary>The detailed carbine under a node of its own, each body in its surface, as used as asked.</summary>
    public Node3D AddTarget(Node parent, WornForm form, Wear wear)
    {
        if (chance is null)
        {
            chance = WornSurfaces.NewChance();
            shaders = WornSurfaces.Shaders();
        }

        var surfaces = new WornSurfaces(form, chance);
        var node = new Node3D();
        worn.Add(node, surfaces);
        parent.AddChild(node);
        surfaces.AddTo(node);
        ShowWear(node, wear);
        return node;
    }

    /// <summary>Shows a carbine from <see cref="AddTarget"/> in another finish. Nothing is built again but which body is made of what.</summary>
    public void Paint(Node3D target, CarbineRecipe recipe, CarbineMix mix) =>
        worn[target].Paint(mix.Finish, mix.Frame.Assemble(mix.Frame.Range.As(recipe), mix.Parts, mix.Finish));

    /// <summary>Shows a carbine from <see cref="AddTarget"/> as used as this. Nothing is built again.</summary>
    public static void ShowWear(Node3D target, Wear wear)
    {
        foreach (var instance in target.GetChildren().OfType<GeometryInstance3D>())
        {
            WornSurfaces.Show(instance, wear);
        }
    }

    /// <summary>Today's carbine under a node of its own, in today's surfaces, casting shadows as the target does.</summary>
    public Node3D AddToday(Node parent, IReadOnlyList<Part> parts)
    {
        var instances = new List<(MeshInstance3D Instance, bool Steel)>();
        var form = CarbineScene.AddFormAt(parent, parts, Vector3.Zero, instances);
        foreach (var (instance, _) in instances)
        {
            instance.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            instance.MaterialOverride = MaterialOf(todaysSurfaces.Of(instance.Name));
        }

        todays.Add(form, [.. instances.Select(i => i.Instance.Mesh)]);

        return form;
    }

    /// <summary>The corners of each part's own box, in the carbine's coordinates: few points, and close round the form.</summary>
    public static List<Vector3> Corners(IEnumerable<GenMesh> forms)
    {
        var corners = new List<Vector3>();
        foreach (var positions in forms.Select(m => m.Positions))
        {
            var box = new Aabb(new Vector3(positions[0], positions[1], positions[2]), Vector3.Zero);
            for (var i = 3; i < positions.Length; i += 3)
            {
                box = box.Expand(new Vector3(positions[i], positions[i + 1], positions[i + 2]));
            }

            corners.AddRange(Enumerable.Range(0, 8).Select(box.GetEndpoint));
        }

        return corners;
    }

    /// <summary>The box round the points.</summary>
    public static Aabb Bounds(List<Vector3> points) =>
        points.Aggregate(new Aabb(points[0], Vector3.Zero), (box, point) => box.Expand(point));

    /// <summary>From the carbine's own directions to the camera's, for a carbine turned and tilted by these angles.</summary>
    public static Basis Turn(float pitch, float yaw) => new Basis(Vector3.Right, pitch) * new Basis(Vector3.Up, yaw);

    /// <summary>
    /// Turns the carbine round <paramref name="pivot"/>, in its own coordinates, before a perspective camera that, with
    /// the light, stands still but for its distance to the pivot and a step aside.
    /// </summary>
    public static void Pose(
        Node3D held, Camera3D camera, DirectionalLight3D sun, Basis turn, Vector3 pivot, Vector2 aside, float distance, float reach)
    {
        held.Transform = new Transform3D(Tilt.Inverse() * turn, Tilt.Inverse() * turn * -pivot);
        camera.Transform = new Transform3D(Tilt.Inverse(), Tilt.Inverse() * new Vector3(aside.X, aside.Y, distance));
        sun.DirectionalShadowMaxDistance = distance + reach;
    }

    /// <summary>
    /// How near the pivot the camera can be with every point in a picture of this size, which is left
    /// <paramref name="margin"/> times as wide as the points need. The step aside must be <see cref="Aside"/>'s.
    /// </summary>
    public static float FittingDistance(IEnumerable<Vector3> points, Basis turn, Vector3 pivot, Vector2 size, float margin)
    {
        var seen = points.Select(p => turn * (p - pivot)).ToList();
        var up = Mathf.Tan(Mathf.DegToRad(FieldOfViewDegrees) / 2) / margin;
        var across = up * Math.Max(size.X, 1f) / Math.Max(size.Y, 1f);
        return Math.Max(Middle(seen, Vector3.Axis.X, across).Distance, Middle(seen, Vector3.Axis.Y, up).Distance);
    }

    /// <summary>
    /// The camera's step aside for the points to lie in the middle of the picture at this distance: as much room to
    /// the left as to the right, and above as below. Without it the nearer end takes more room.
    /// </summary>
    public static Vector2 Aside(IEnumerable<Vector3> points, Basis turn, Vector3 pivot, float distance)
    {
        var seen = points.Select(p => turn * (p - pivot)).ToList();
        return new Vector2(Along(Vector3.Axis.X), Along(Vector3.Axis.Y));

        // Looks for the width of view that the points just fill from this distance.
        float Along(Vector3.Axis axis)
        {
            var slope = 0.3f;
            var (middle, needed) = Middle(seen, axis, slope);
            for (var i = 0; i < 8; i++)
            {
                slope *= needed / distance;
                (middle, needed) = Middle(seen, axis, slope);
            }

            return middle;
        }
    }

    /// <summary>The camera comes no nearer than this to a carbine's bounds, however it is turned, so that it never goes into it.</summary>
    public const float ClosestMetres = 0.1f;

    /// <summary>
    /// How near a point in or by a carbine the camera may be that looks straight at it, for a carbine turned like this: outside
    /// the bounds, on the way that it looks.
    /// </summary>
    public static float NearestDistance(Aabb bounds, Vector3 pivot, Basis turn)
    {
        var towards = turn.Inverse() * Vector3.Back;
        var outOfBounds = float.PositiveInfinity;
        for (var axis = 0; axis < 3; axis++)
        {
            if (Math.Abs(towards[axis]) > 1e-4f)
            {
                var side = towards[axis] > 0 ? bounds.End[axis] : bounds.Position[axis];
                outOfBounds = Math.Min(outOfBounds, (side - pivot[axis]) / towards[axis]);
            }
        }

        return outOfBounds + ClosestMetres;
    }

    /// <summary>One view's size when so many share an area in this many columns.</summary>
    public static Vector2 Cell(int count, int columns, Vector2 area) => area / new Vector2(columns, (count + columns - 1) / columns);

    /// <summary>In how many columns so many views of carbines, turned like this, are largest.</summary>
    public static int Columns(int count, IReadOnlyList<List<Vector3>> forms, Basis turn, Vector2 area, float margin) =>
        // What a carbine measures in pixels goes with its view's height, and against how far away it is.
        Enumerable.Range(1, count).MinBy(columns => forms.Max(
            points => FittingDistance(points, turn, Bounds(points).GetCenter(), Cell(count, columns, area), margin)) / Cell(count, columns, area).Y);

    /// <summary>Takes away one carbine, today's or the target, with all that it was made of.</summary>
    public void Remove(Node3D carbine)
    {
        carbine.Free();
        if (worn.Remove(carbine, out var surfaces))
        {
            surfaces.Dispose();
        }

        if (todays.Remove(carbine, out var meshes))
        {
            foreach (var mesh in meshes)
            {
                mesh.Dispose();
            }
        }
    }
    public void Dispose()
    {
        RenderingServer.DirectionalSoftShadowFilterSetQuality(
            (RenderingServer.ShadowQuality)ProjectSettings.GetSettingWithOverride(ShadowQualitySetting).AsInt32());
        // The carbines' nodes are freed here or have been already.
        foreach (var mesh in todays.Values.SelectMany(m => m))
        {
            mesh.Dispose();
        }

        todays.Clear();
        foreach (var surfaces in worn.Values)
        {
            surfaces.Dispose();
        }

        worn.Clear();
        chance?.Dispose();
        shaders = [];
        foreach (var material in materials.Values)
        {
            material.Dispose();
        }

        materials.Clear();
        Daylight.Sky.SkyMaterial.Dispose();
        Daylight.Sky.Dispose();
        Daylight.Dispose();
    }

    private static Godot.Environment NewDaylight((Color Given, Color Seen) background)
    {
        var daylight = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = background.Given,
            Sky = new Sky
            {
                SkyMaterial = new ProceduralSkyMaterial
                {
                    SkyTopColor = new Color("#6f8fb0"),
                    SkyHorizonColor = new Color("#dfe5ea"),
                    GroundHorizonColor = new Color("#a8a59c"),
                    GroundBottomColor = new Color("#3f3c36"),
                },
            },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
        {
            // CI's renderer maps the sky's light and the sun's each on its own before it adds them, which makes everything
            // far too bright, and does not map the background. Without the mapping, and with the background as Forward+
            // shows it, its pictures come close to those of Forward+, which is what the game and the bench use.
            daylight.TonemapMode = Godot.Environment.ToneMapper.Linear;
            daylight.BackgroundColor = background.Seen;
        }

        return daylight;
    }

    /// <summary>
    /// Where to look from, along one axis of the picture, for both ends of the points to touch its edges, and how far
    /// away; <paramref name="slope"/> is the half width seen for each metre of distance.
    /// </summary>
    private static (float Middle, float Distance) Middle(List<Vector3> seen, Vector3.Axis axis, float slope)
    {
        var high = seen.Max(p => p[(int)axis] + slope * p.Z);
        var low = seen.Min(p => p[(int)axis] - slope * p.Z);
        return ((high + low) / 2, (high - low) / 2 / slope);
    }

    private ShaderMaterial MaterialOf(Surface surface)
    {
        if (!materials.TryGetValue(surface, out var material))
        {
            material = surface.ToMaterial();
            materials.Add(surface, material);
        }

        return material;
    }
}
