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

    private const float NearMetres = 0.02f;
    private const float FarMetres = 10f;

    // The start view's picture is this many times as wide as the carbine in it.
    private const float StartMargin = 1.05f;

    private const float RadiansPerPixel = 0.008f;
    private const float SteepestPitch = 1.45f;
    private const float ZoomPerNotch = 1.13f;
    private const float FurthestOfStart = 1.5f;

    // The camera comes no nearer than this to the carbine's bounds, however it is turned, so that it never goes into it.
    private const float ClosestMetres = 0.1f;

    // From this part of the start distance and nearer the camera looks straight at the pivot; at the start distance it
    // has stepped aside so that the whole carbine is in the middle.
    private const float AsideEnds = 0.4f;

    // How far outside the carbine's bounds the pivot can be moved.
    private const float PanMetres = 0.12f;

    private static readonly Basis SideTurn = TargetScene.Turn(TargetScene.StartPitch, 0);
    private static readonly Basis StartTurn = TargetScene.Turn(TargetScene.StartPitch, TargetScene.StartYaw);

    private readonly TargetScene scene = new();
    private readonly bool scripted;

    private Label figures = null!;
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private WorldEnvironment world = null!;
    private Godot.Environment sheetLook = null!;
    private DirectionalLight3D sheetLight = null!;
    private DirectionalLight3D sun = null!;
    private Camera3D camera = null!;
    private Node3D held = null!;

    private Node3D? today;
    private Node3D? target;
    private Aabb bounds;
    private List<Vector3> points = [];
    private bool showsTarget = true;
    private bool daylight = true;

    // Where the camera looks, in the carbine's own coordinates, and from where.
    private Vector3 pivot;
    private float yaw;
    private float pitch;
    private float distance;
    private float startDistance;
    private bool atStart = true;

    // Whether the whole carbine is kept in the middle; no longer once it has been moved by hand.
    private bool centred = true;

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
        world.Environment = null;
        sheetLook.Dispose();
        scene.Dispose();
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

        var todays = CarbineForm.Build(recipe, style);
        target = scene.AddTarget(held, parts);
        today = scene.AddToday(held, todays);
        points = TargetScene.Corners(parts.Select(p => p.Mesh).Concat(todays.Select(p => p.Mesh)));
        bounds = TargetScene.Bounds(points);
        ApplyForm();
        if (first)
        {
            GoToStart();
        }
        else
        {
            pivot = Reachable(pivot);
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

    private void DropCarbines()
    {
        target?.Free();
        today?.Free();
        target = null;
        today = null;
        scene.DropMeshes();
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

        viewport = new SubViewport { OwnWorld3D = true, Msaa3D = TargetScene.Smoothing };
        view.AddChild(viewport);

        world = new WorldEnvironment { Environment = new Godot.Environment() };
        viewport.AddChild(world);
        sheetLight = CarbineScene.AddLight(viewport);
        CarbineScene.ShowLit(world, sheetLight, []);
        sheetLook = world.Environment;

        sun = TargetScene.AddSun(viewport);
        camera = new Camera3D { Fov = TargetScene.FieldOfViewDegrees, Near = NearMetres, Far = FarMetres };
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
        world.Environment = daylight ? scene.Daylight : sheetLook;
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

    /// <summary>Moves the carbine with the pointer; the camera always looks at a point in or near its bounds.</summary>
    private void Pan(Vector2 pixels)
    {
        if (centred)
        {
            // The same picture, but with the pivot where the camera looks.
            pivot += TargetScene.Turn(pitch, yaw).Inverse() * new Vector3(AsideNow().X, AsideNow().Y, 0);
            centred = false;
        }

        var perPixel = 2 * ShownDistance() * Mathf.Tan(Mathf.DegToRad(TargetScene.FieldOfViewDegrees) / 2) / Math.Max(view.Size.Y, 1f);
        var moved = camera.Basis * new Vector3(-pixels.X * perPixel, pixels.Y * perPixel, 0);
        pivot = Reachable(pivot + held.Basis.Inverse() * moved);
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
        yaw = TargetScene.StartYaw;
        pitch = TargetScene.StartPitch;
        pivot = bounds.GetCenter();
        startDistance = FittingDistance();
        distance = startDistance;
        atStart = true;
        centred = true;
    }

    private Vector3 Reachable(Vector3 point)
    {
        var box = bounds.Grow(PanMetres);
        return point.Clamp(box.Position, box.End);
    }

    /// <summary>The camera's step aside now.</summary>
    private Vector2 AsideNow()
    {
        if (!centred)
        {
            return Vector2.Zero;
        }

        var shown = ShownDistance();
        return Mathf.SmoothStep(AsideEnds, 1f, shown / startDistance)
            * TargetScene.Aside(points, TargetScene.Turn(pitch, yaw), pivot, shown);
    }

    /// <summary>The distance at which both carbines are all in the picture in the start view, and stay so when turned to a side.</summary>
    private float FittingDistance() => Math.Max(
        TargetScene.FittingDistance(points, StartTurn, pivot, view.Size, StartMargin),
        TargetScene.FittingDistance(points, SideTurn, pivot, view.Size, StartMargin));

    /// <summary>The camera's distance now: the one asked for, or as near as the carbine lets it from this side.</summary>
    private float ShownDistance()
    {
        var towards = TargetScene.Turn(pitch, yaw).Inverse() * Vector3.Back;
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

    /// <summary>Turns the carbine and puts the camera at the distance. The shadow map covers the carbine and no more.</summary>
    private void Place()
    {
        if (target is not null)
        {
            TargetScene.Pose(
                held, camera, sun, TargetScene.Turn(pitch, yaw), pivot, AsideNow(), ShownDistance(), bounds.Size.Length());
        }
    }

    private async Task SavePicture(string path)
    {
        for (var i = 0; i < TargetScene.FramesToSettle; i++)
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
