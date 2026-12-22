using System.Diagnostics;
using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of the detailed carbine (<see cref="CarbineTarget"/>), a trial and not approved: a line of switches
/// and figures over a 3D view with a perspective camera. The carbine is turned as if held in the hand: the camera and
/// the light stand still, so what is seen is always lit from the viewer's upper left. The left mouse button turns it, the wheel zooms, the right or the middle
/// button moves it, and a double click goes back to the start view, obliquely from the front right. One switch changes
/// between today's carbine (<see cref="CarbineForm"/>) and the target in the same place, another between the sheet's flat
/// light and daylight; neither moves the camera.
/// </summary>
/// <remarks>
/// Opened by the bench's button Target, or by <c>--bench=target</c>, which also prints
/// <c>bench: target, &lt;parts&gt; parts, &lt;triangles&gt; triangles, built in &lt;ms&gt; ms</c>. With it can be given:
/// <list type="bullet">
/// <item><c>--target-picture=&lt;path&gt;</c>: saves the 3D view, seen from the start view, as a PNG and quits; the exit code is 1
/// when it could not be saved. A relative path is taken from the client's folder.</item>
/// <item><c>--target-today</c>: starts on today's carbine.</item>
/// <item><c>--target-sheet-light</c>: starts in the sheet's light.</item>
/// </list>
/// The build time is that of <see cref="CarbineTarget.Build"/> alone, the first of a run included, which is slower.
/// </remarks>
public partial class TargetView : VBoxContainer
{
    private const string PictureOption = "--target-picture=";
    private const string TodayOption = "--target-today";
    private const string SheetLightOption = "--target-sheet-light";

    // Frames drawn before a picture is saved: the sky's light is worked out over the first few.
    private const int PictureFrames = 12;

    private const float FieldOfViewDegrees = 35f;
    private const float NearMetres = 0.02f;
    private const float FarMetres = 10f;

    // The start view: how far the carbine is turned from its right side, muzzle towards the viewer, and how far from above.
    private const float StartYaw = -0.6f;
    private const float StartPitch = 0.3f;
    private const float StartMargin = 1.05f;

    private const float RadiansPerPixel = 0.008f;
    private const float SteepestPitch = 1.45f;
    private const float ZoomPerNotch = 1.13f;
    private const float FurthestOfStart = 1.5f;

    // The camera comes no nearer than this to the carbine's bounds, however it is turned, so that it never goes into it.
    private const float ClosestMetres = 0.1f;

    // From the world's directions to the camera's: the camera looks down on a carbine that in the start view lies level.
    private static readonly Basis Tilt = new(Vector3.Right, StartPitch);
    private static readonly Vector3 SunDirection = new(0.55f, -1f, -0.7f);

    private static readonly Dictionary<TargetSurface, Surface> Surfaces = new()
    {
        [TargetSurface.Steel] = new("#5c5e61", 0.75f, 0.47f, 1f, 0f),
        [TargetSurface.Painted] = new("#4d5247", 0f, 0.8f, 1f, 0f),
        [TargetSurface.Polymer] = new("#1f2123", 0f, 0.55f, 1f, 0f),
        [TargetSurface.Rubber] = new("#070708", 0f, 1f, 1f, 0f),
        [TargetSurface.Glass] = new("#1a2a3a", 0.6f, 0.05f, 1f, 0f),
    };

    // What is made here and handed to Godot: given back at once, not when .NET next collects its garbage.
    private readonly List<Resource> meshes = [];
    private readonly Dictionary<Surface, ShaderMaterial> materials = [];
    private readonly SurfaceSet todaysSurfaces = SurfaceSets.Named("m0")!;
    private readonly bool scripted;

    private Label figures = null!;
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private WorldEnvironment world = null!;
    private Godot.Environment sheetLook = null!;
    private Godot.Environment dayLook = null!;
    private DirectionalLight3D sheetLight = null!;
    private DirectionalLight3D sun = null!;
    private Camera3D camera = null!;
    private Node3D held = null!;

    private Node3D? today;
    private Node3D? target;
    private Aabb bounds;
    private bool showsTarget = true;
    private bool daylight = true;

    // Where the camera looks, in the carbine's own coordinates, and from where.
    private Vector3 pivot;
    private float yaw;
    private float pitch;
    private float distance;
    private float startDistance;
    private bool atStart = true;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public TargetView()
        : this(false)
    {
    }

    /// <summary>A view; <paramref name="scripted"/> when the command line opened it, whose options are then followed.</summary>
    public TargetView(bool scripted)
    {
        this.scripted = scripted;
        if (scripted)
        {
            var args = OS.GetCmdlineUserArgs();
            showsTarget = !args.Contains(TodayOption);
            daylight = !args.Contains(SheetLightOption);
        }
    }

    public override void _Ready()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(BuildLine());
        BuildView();
        ApplyLight();
    }

    /// <summary>Everything made for the view goes with it.</summary>
    public override void _ExitTree()
    {
        DropCarbines();
        foreach (var material in materials.Values)
        {
            material.Dispose();
        }

        materials.Clear();
        world.Environment = null;
        dayLook.Sky.SkyMaterial.Dispose();
        dayLook.Sky.Dispose();
        dayLook.Dispose();
        sheetLook.Dispose();
    }

    /// <summary>
    /// Shows the recipe's two carbines, today's in <paramref name="style"/>, in place of those shown. The camera stays,
    /// but steps back when it still is in the start view and the new ones would not fit.
    /// </summary>
    public void ShowCarbines(CarbineRecipe recipe, CarbineStyle style)
    {
        var first = target is null;
        DropCarbines();

        var clock = Stopwatch.StartNew();
        var parts = CarbineTarget.Build(recipe);
        clock.Stop();

        target = new Node3D();
        held.AddChild(target);
        foreach (var part in parts)
        {
            Add(target, new MeshInstance3D
            {
                Name = part.Name,
                Mesh = MeshAdapter.ToArrayMesh(part.Mesh),
                MaterialOverride = MaterialOf(Surfaces[part.Surface]),
            });
        }

        var instances = new List<(MeshInstance3D Instance, bool Steel)>();
        today = CarbineScene.AddFormAt(held, CarbineForm.Build(recipe, style), Vector3.Zero, instances);
        foreach (var (instance, _) in instances)
        {
            instance.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            instance.MaterialOverride = MaterialOf(todaysSurfaces.Of(instance.Name));
            meshes.Add(instance.Mesh);
        }

        bounds = instances.Select(i => i.Instance).Concat(target.GetChildren().Cast<MeshInstance3D>())
            .Select(i => i.GetAabb()).Aggregate((a, b) => a.Merge(b));
        ApplyForm();
        if (first)
        {
            GoToStart();
        }
        else
        {
            pivot = pivot.Clamp(bounds.Position, bounds.End);
        }

        if (atStart)
        {
            startDistance = Math.Max(startDistance, FittingDistance());
            distance = startDistance;
        }

        Place();

        var triangles = parts.Sum(p => p.Mesh.Indices.Length / 3);
        var ms = Math.Ceiling(clock.Elapsed.TotalMilliseconds);
        var shown = triangles.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');
        figures.Text = string.Create(
            CultureInfo.InvariantCulture, $"target: {parts.Count} parts, {shown} triangles, built in {ms:F0} ms");
        if (scripted && first)
        {
            GD.Print(string.Create(
                CultureInfo.InvariantCulture, $"bench: target, {parts.Count} parts, {triangles} triangles, built in {ms:F0} ms"));
            if (OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(PictureOption, StringComparison.Ordinal)) is { } asked)
            {
                _ = SavePicture(asked[PictureOption.Length..]);
            }
        }
    }

    private void Add(Node3D form, MeshInstance3D instance)
    {
        form.AddChild(instance);
        meshes.Add(instance.Mesh);
    }

    private void DropCarbines()
    {
        target?.Free();
        today?.Free();
        target = null;
        today = null;
        foreach (var mesh in meshes)
        {
            mesh.Dispose();
        }

        meshes.Clear();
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

    private MarginContainer BuildLine()
    {
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, 12);
        }

        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 8);
        margin.AddChild(lines);
        var switches = new HBoxContainer();
        switches.AddThemeConstantOverride("separation", 28);
        switches.AddChild(NewSwitch("today", "target", showsTarget, on =>
        {
            showsTarget = on;
            ApplyForm();
        }));
        switches.AddChild(NewSwitch("sheet light", "daylight", daylight, on =>
        {
            daylight = on;
            ApplyLight();
        }));
        lines.AddChild(switches);
        figures = new Label();
        lines.AddChild(figures);
        lines.AddChild(new Label
        {
            Text = "Drag turns, the wheel zooms, right-drag moves, a double click goes back to the start.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        return margin;
    }

    /// <summary>A switch between two words; the word that holds is lit and the other dimmed.</summary>
    private static HBoxContainer NewSwitch(string off, string on, bool isOn, Action<bool> changed)
    {
        var row = new HBoxContainer();
        var offWord = new Label { Text = off };
        var onWord = new Label { Text = on };
        var button = new CheckButton { ButtonPressed = isOn };
        void Light(bool pressed)
        {
            offWord.Modulate = new Color(1, 1, 1, pressed ? 0.45f : 1f);
            onWord.Modulate = new Color(1, 1, 1, pressed ? 1f : 0.45f);
        }

        Light(isOn);
        button.Toggled += pressed =>
        {
            Light(pressed);
            changed(pressed);
        };
        row.AddChild(offWord);
        row.AddChild(button);
        row.AddChild(onWord);
        return row;
    }

    /// <summary>The 3D view with its own world: both lights and both looks, of which one of each is used at a time.</summary>
    private void BuildView()
    {
        view = new SubViewportContainer
        {
            Stretch = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        AddChild(view);
        view.GuiInput += OnInput;
        view.Resized += OnResized;

        // Four samples: thin parts far away do not crawl when the carbine turns. This view only, not the project.
        viewport = new SubViewport { OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X };
        view.AddChild(viewport);

        world = new WorldEnvironment { Environment = new Godot.Environment() };
        viewport.AddChild(world);
        sheetLight = CarbineScene.AddLight(viewport);
        CarbineScene.ShowLit(world, sheetLight, []);
        sheetLook = world.Environment;

        // The sky is not seen, but gives the ambient light and what the steel and the glass mirror. The tone mapping is the match's.
        dayLook = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("#7d8894"),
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
        sun = new DirectionalLight3D
        {
            LightColor = new Color("#fff9f0"),
            LightEnergy = 1.7f,
            SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly,
            ShadowEnabled = true,
            ShadowBlur = 1f,
            ShadowBias = 0.03f,
            ShadowNormalBias = 1f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowFadeStart = 1f,
            DirectionalShadowPancakeSize = 1f,
        };
        viewport.AddChild(sun);
        sun.LookAtFromPosition(Vector3.Zero, SunDirection, Vector3.Up);

        camera = new Camera3D { Fov = FieldOfViewDegrees, Near = NearMetres, Far = FarMetres };
        viewport.AddChild(camera);
        held = new Node3D();
        viewport.AddChild(held);
    }

    private void ApplyForm()
    {
        if (target is not null && today is not null)
        {
            target.Visible = showsTarget;
            today.Visible = !showsTarget;
        }
    }

    private void ApplyLight()
    {
        world.Environment = daylight ? dayLook : sheetLook;
        sun.Visible = daylight;
        sheetLight.Visible = !daylight;
    }

    private void OnInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }:
                GoToStart();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } wheel:
                Zoom(-Notches(wheel));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } wheel:
                Zoom(Notches(wheel));
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                yaw = Mathf.Wrap(yaw + motion.Relative.X * RadiansPerPixel, -Mathf.Pi, Mathf.Pi);
                pitch = Math.Clamp(pitch + motion.Relative.Y * RadiansPerPixel, -SteepestPitch, SteepestPitch);
                atStart = false;
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & (MouseButtonMask.Right | MouseButtonMask.Middle)) != 0:
                Pan(motion.Relative);
                break;
            default:
                return;
        }

        view.AcceptEvent();
        Place();
    }

    /// <summary>A wheel's step in notches; a fine wheel gives parts of one.</summary>
    private static float Notches(InputEventMouseButton wheel) => wheel.Factor > 0 ? wheel.Factor : 1f;

    private void Zoom(float notches)
    {
        // From what is seen: the wish may be nearer than the carbine lets the camera come.
        distance = Math.Clamp(
            ShownDistance() * MathF.Pow(ZoomPerNotch, notches), ClosestMetres, FurthestOfStart * startDistance);
        atStart = false;
    }

    /// <summary>Moves the carbine with the pointer; the camera always looks at a point inside its bounds.</summary>
    private void Pan(Vector2 pixels)
    {
        var perPixel = 2 * ShownDistance() * Mathf.Tan(Mathf.DegToRad(FieldOfViewDegrees) / 2) / Math.Max(view.Size.Y, 1f);
        var moved = camera.Basis * new Vector3(-pixels.X * perPixel, pixels.Y * perPixel, 0);
        pivot = (pivot + held.Basis.Inverse() * moved).Clamp(bounds.Position, bounds.End);
        atStart = false;
    }

    private void OnResized()
    {
        if (atStart && target is not null)
        {
            GoToStart();
            Place();
        }
    }

    private void GoToStart()
    {
        pivot = bounds.GetCenter();
        yaw = StartYaw;
        pitch = StartPitch;
        startDistance = FittingDistance();
        distance = startDistance;
        atStart = true;
    }

    /// <summary>The distance at which the corners of the carbine's bounds are all inside the start view.</summary>
    private float FittingDistance()
    {
        var up = Mathf.Tan(Mathf.DegToRad(FieldOfViewDegrees) / 2);
        var across = up * Math.Max(view.Size.X, 1f) / Math.Max(view.Size.Y, 1f);
        var seen = Turn(StartPitch, StartYaw);
        var needed = 0f;
        for (var i = 0; i < 8; i++)
        {
            var corner = seen * (bounds.GetEndpoint(i) - pivot);
            needed = Math.Max(needed, corner.Z + StartMargin * Math.Max(Math.Abs(corner.X) / across, Math.Abs(corner.Y) / up));
        }

        return needed;
    }

    /// <summary>The camera's distance now: the one asked for, or as near as the carbine lets it from this side.</summary>
    private float ShownDistance()
    {
        var towards = Turn(pitch, yaw).Inverse() * Vector3.Back;
        var outOfBounds = float.PositiveInfinity;
        for (var axis = 0; axis < 3; axis++)
        {
            if (Math.Abs(towards[axis]) > 1e-4f)
            {
                var side = towards[axis] > 0 ? bounds.End[axis] : bounds.Position[axis];
                outOfBounds = Math.Min(outOfBounds, (side - pivot[axis]) / towards[axis]);
            }
        }

        return Math.Max(distance, outOfBounds + ClosestMetres);
    }

    /// <summary>From the carbine's own directions to the camera's.</summary>
    private static Basis Turn(float pitch, float yaw) => new Basis(Vector3.Right, pitch) * new Basis(Vector3.Up, yaw);

    /// <summary>Turns the carbine and puts the camera at the distance.</summary>
    private void Place()
    {
        if (target is null || today is null)
        {
            return;
        }

        held.Basis = Tilt.Inverse() * Turn(pitch, yaw);
        target.Position = -pivot;
        today.Position = -pivot;
        var shown = ShownDistance();
        camera.Transform = new Transform3D(Tilt.Inverse(), Tilt.Inverse() * new Vector3(0, 0, shown));

        // The shadow map covers the carbine and no more, so that its shadows are as fine as they can be.
        sun.DirectionalShadowMaxDistance = shown + bounds.Size.Length();
    }

    private async Task SavePicture(string path)
    {
        for (var i = 0; i < PictureFrames; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        using var image = viewport.GetTexture().GetImage();
        var error = image is null || image.IsEmpty() ? Error.Unavailable : image.SavePng(path);
        if (error == Error.Ok)
        {
            GD.Print($"bench: picture {path}");
        }
        else
        {
            GD.PrintErr($"bench: the picture {path} could not be saved ({error})");
        }

        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
}
