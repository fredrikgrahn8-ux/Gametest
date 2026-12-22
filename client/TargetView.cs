using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of the detailed carbine (<see cref="CarbineTarget"/>), a trial and not approved: a line of switches
/// and figures over a 3D view with a perspective camera. The carbine is turned as if held in the hand: the camera and
/// the light stand still, so what is seen is always lit from the viewer's upper left. The left mouse button turns it,
/// the wheel zooms, the right or the middle button moves it, and a double click goes back to the start view, obliquely
/// from the front right. A slider wears the target, from new to hard used, and a button takes another copy, which has
/// been used as much but not in the very same spots; today's carbine does not wear. One switch changes between today's
/// carbine (<see cref="CarbineForm"/>) and the target in the same place, another between the sheet's flat light and
/// daylight; neither moves the camera. Until it is zoomed or moved by hand the whole carbine is kept in the picture, as
/// large as it can be in the start view.
/// </summary>
/// <remarks>
/// Opened by the bench's button Target, or by <c>--bench=target</c>, which also prints
/// <c>bench: target, &lt;parts&gt; parts, &lt;triangles&gt; triangles, built in &lt;ms&gt; ms</c>. With it can be given:
/// <list type="bullet">
/// <item><c>--target-picture=&lt;path&gt;</c>: saves the 3D view, seen from the start view, as a PNG and quits; the
/// exit code is 1, and a line says why, when it could not be saved. A relative path is taken from the client's
/// folder.</item>
/// <item><c>--target-today</c>: starts on today's carbine.</item>
/// <item><c>--target-sheet-light</c>: starts in the sheet's light.</item>
/// <item><c>--target-condition=&lt;0 to 1&gt;</c> and <c>--target-seed=&lt;0 to 65535&gt;</c>: where the slider starts, and the
/// copy; carried, and copy 1, without them.</item>
/// <item><c>--target-mix=&lt;a carbine's line&gt;</c>: starts on that mix, as <see cref="CarbineMix.Read"/> takes it, such as
/// <c>heavy</c> or <c>stock-solid, sand, 0.65, copy 3</c>.</item>
/// <item><c>--target-cause=&lt;name&gt;</c>: only this <see cref="WearCause"/> is shown, for checking.</item>
/// <item><c>--target-view=&lt;yaw,pitch,x,y,z,distance&gt;</c>: starts turned so many degrees and looking at that point of
/// the carbine from that distance, in millimetres.</item>
/// </list>
/// The build time is that of <see cref="CarbineTarget.Build"/> alone, the first of a run included, which is slower.
/// </remarks>
public partial class TargetView : VBoxContainer
{
    private const string PictureOption = "--target-picture=";
    private const string TodayOption = "--target-today";
    private const string SheetLightOption = "--target-sheet-light";

    private const string ConditionOption = "--target-condition=";
    private const string SeedOption = "--target-seed=";
    private const string CauseOption = "--target-cause=";
    private const string ViewOption = "--target-view=";
    private const string MixOption = "--target-mix=";

    // The bench starts on this of the marks: carried.
    private const int StartMark = 1;

    // How long the time for a frame is averaged over, so that the figure can be read.
    private const double CalmSeconds = 1;

    // What a frame may take for 30 a second, in milliseconds.
    private const int EnoughMs = 33;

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

    private static readonly Basis StartTurn = TargetScene.Turn(TargetScene.StartPitch, TargetScene.StartYaw);

    private readonly TargetScene scene = new();
    private readonly bool scripted;

    private Label figures = null!;
    private Label frameTime = null!;
    private HSlider condition = null!;
    private Label conditionShown = null!;
    private Label copyShown = null!;
    private Button another = null!;
    private readonly List<Button> marks = [];
    private double workMs;
    private int workFrames;
    private double workSeconds;
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private WorldEnvironment world = null!;
    private Godot.Environment sheetLook = null!;
    private DirectionalLight3D sheetLight = null!;
    private DirectionalLight3D sun = null!;
    private Camera3D camera = null!;
    private Node3D held = null!;

    // Whether a build has come through, so that the camera has been placed.
    private bool everShown;
    private Node3D? today;
    private Node3D? target;
    private Aabb bounds;
    private List<Vector3> points = [];
    private bool showsTarget = true;
    private bool daylight = true;
    private Wear wear = new(Wear.Marks[StartMark].Condition, 1);
    private CarbineMix mix = CarbineMix.Of(CarbineLibrary.Examples[0]);
    private float[]? startView;

    // Where the camera looks, in the carbine's own coordinates, and from where.
    private Vector3 pivot;
    private float yaw;
    private float pitch;
    private float distance;
    private float startDistance;

    // Whether the distance is the program's: near enough to fill the picture in the start view, and stepping back when
    // the carbine is turned and needs more room. No longer once it has been zoomed or moved by hand.
    private bool fitted = true;

    // Whether the whole carbine is kept in the middle; no longer once it has been moved by hand.
    private bool centred = true;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public TargetView()
        : this(false, null)
    {
    }

    /// <summary>A view of the target, as used as <paramref name="worn"/>, or carried without it.</summary>
    /// <param name="scripted">Whether the command line opened it, whose options are then followed.</param>
    /// <param name="worn">How used the target was when a view was last closed.</param>
    internal TargetView(bool scripted, Wear? worn)
    {
        this.scripted = scripted;
        wear = worn ?? wear;
        if (scripted)
        {
            var args = OS.GetCmdlineUserArgs();
            showsTarget = !args.Contains(TodayOption);
            daylight = !args.Contains(SheetLightOption);
            try
            {
                ReadWear(args);
            }
            catch (Exception e) when (e is FormatException or ArgumentException or OverflowException)
            {
                GD.PrintErr($"bench: the target's mix, wear or view could not be read, and is the usual one: {e.Message}");
            }
        }
    }

    /// <summary>The options for checking the wear; see the class's remarks.</summary>
    private void ReadWear(string[] args)
    {
        string? Given(string option) => args.LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..];
        static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
        var (given, usedInLine, copyInLine) = Given(MixOption) is { } line ? CarbineMix.Read(line) : (mix, null, null);
        var asked = Given(ConditionOption) is { } used ? Number(used) : usedInLine ?? wear.Condition;
        if (!(asked is >= 0 and <= 1))
        {
            throw new FormatException($"a condition is from 0 to 1, not {asked}");
        }

        var view = Given(ViewOption)?.Split(',').Select(Number).ToArray();
        if (view is { Length: not 6 })
        {
            throw new FormatException($"a view is six numbers, not {view.Length}");
        }

        mix = given;
        wear = new Wear(
            asked,
            Given(SeedOption) is { } seed ? int.Parse(seed, CultureInfo.InvariantCulture) : copyInLine ?? wear.Seed,
            Given(CauseOption) is { } cause ? Enum.Parse<WearCause>(cause, ignoreCase: true) : null);
        startView = view;
    }

    /// <summary>The switch between today's carbine and the target was changed.</summary>
    public event Action? FormSwitched;

    /// <summary>How used the target is, and which copy.</summary>
    internal Wear Worn => wear;

    /// <summary>Whether the target is shown, and not today's carbine.</summary>
    public bool ShowsTarget => showsTarget;

    public override void _Ready()
    {
        if (scripted && OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(PictureOption, StringComparison.Ordinal)) is { } asked)
        {
            // First, so that whatever goes wrong after this the run ends, and says so.
            _ = SavePicture(GetTree(), asked[PictureOption.Length..]);
        }

        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(BuildLine());
        BuildView();
        ApplyLight();
        OfferWear();
        RenderingServer.ViewportSetMeasureRenderTime(viewport.GetViewportRid(), true);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
    }

    /// <summary>
    /// The time a frame takes, averaged: the longer of the processor's drawing and the graphics card's, which go on side by side.
    /// Waiting for the screen is not in it, so that it can be under a screen's 16.7 ms.
    /// </summary>
    public override void _Process(double delta)
    {
        var (own, window) = (viewport.GetViewportRid(), GetViewport().GetViewportRid());
        var graphics = RenderingServer.ViewportGetMeasuredRenderTimeGpu(own) + RenderingServer.ViewportGetMeasuredRenderTimeGpu(window);
        var processor = RenderingServer.GetFrameSetupTimeCpu()
            + RenderingServer.ViewportGetMeasuredRenderTimeCpu(own) + RenderingServer.ViewportGetMeasuredRenderTimeCpu(window);
        workMs += Math.Max(graphics, processor);
        workFrames++;
        workSeconds += delta;
        if (workSeconds >= CalmSeconds)
        {
            frameTime.Text = string.Create(
                CultureInfo.InvariantCulture, $"a frame: {workMs / workFrames:F1} ms (30 a second needs {EnoughMs})");
            (workMs, workFrames, workSeconds) = (0, 0, 0);
        }
    }

    /// <summary>Everything made for the view goes with it.</summary>
    public override void _ExitTree()
    {
        DropCarbines();
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), false);
        world.Environment = null;
        sheetLook.Dispose();
        scene.Dispose();
    }

    /// <summary>
    /// Shows the recipe's two carbines, today's in <paramref name="style"/>, in place of those shown. The camera
    /// follows their size, in or out, unless it has been zoomed or moved by hand.
    /// </summary>
    public void ShowCarbines(CarbineRecipe recipe, CarbineStyle style)
    {
        var first = !everShown;
        DropCarbines();

        var form = WornForm.Of(recipe, mix);
        var parts = form.Parts;

        var todays = CarbineForm.Build(recipe, style);
        try
        {
            target = scene.AddTarget(held, form, wear);
            today = scene.AddToday(held, todays);
        }
        catch
        {
            // Nothing half made is left behind: neither its nodes nor what they were made of.
            DropCarbines();
            throw;
        }

        everShown = true;
        points = TargetScene.Corners(parts.Select(p => p.Mesh).Concat(todays.Select(p => p.Mesh)));
        bounds = TargetScene.Bounds(points);
        ApplyForm();
        if (first)
        {
            GoToStart();
            if (startView is [var turned, var tilted, var x, var y, var z, var from])
            {
                (yaw, pitch) = (Mathf.DegToRad(turned), Mathf.DegToRad(tilted));
                (pivot, distance) = (new Vector3(x, y, z) / 1000, from / 1000);
                fitted = centred = false;
            }
        }
        else
        {
            pivot = Reachable(pivot);
            Refit();
        }

        Place();

        var triangles = parts.Sum(p => p.Mesh.Indices.Length / 3);
        var ms = Math.Ceiling(form.BuildMs);
        var shown = triangles.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');
        figures.Text = string.Create(
            CultureInfo.InvariantCulture, $"target: {parts.Count} parts, {shown} triangles, built in {ms:F0} ms");
        if (scripted && first)
        {
            GD.Print(string.Create(
                CultureInfo.InvariantCulture, $"bench: target, {parts.Count} parts, {triangles} triangles, built in {ms:F0} ms"));
        }
    }

    private void DropCarbines()
    {
        // All that is held, also what an unfinished build has put there.
        foreach (var form in held.GetChildren())
        {
            form.Free();
        }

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
            OfferWear();
            FormSwitched?.Invoke();
        }));
        switches.AddChild(NewSwitch("sheet light", "daylight", daylight, on =>
        {
            daylight = on;
            ApplyLight();
        }));
        lines.AddChild(switches);
        lines.AddChild(BuildWear());
        figures = new Label();
        lines.AddChild(figures);
        frameTime = new Label { Text = "a frame: ..." };
        lines.AddChild(frameTime);
        lines.AddChild(new Label
        {
            Text = "Drag turns, the wheel zooms, right-drag moves, a double click goes back to the start.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        return margin;
    }

    /// <summary>The slider for the condition with its marks under it, its number, and the button for another copy.</summary>
    private HBoxContainer BuildWear()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(new Label { Text = "condition", SizeFlagsVertical = SizeFlags.ShrinkBegin });
        condition = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, Value = wear.Condition, CustomMinimumSize = new Vector2(420, 0) };
        condition.ValueChanged += value => Use(wear with { Condition = (float)value });
        var under = new Control { CustomMinimumSize = new Vector2(0, 30) };
        foreach (var (word, at) in Wear.Marks)
        {
            var mark = new Button { Text = word, Flat = true };
            mark.Pressed += () => condition.Value = at;
            under.AddChild(mark);
            marks.Add(mark);
        }

        // Each word is under its place on the slider, as far as it goes without passing the slider's ends.
        void PlaceMarks()
        {
            foreach (var (mark, (_, at)) in marks.Zip(Wear.Marks))
            {
                var width = mark.GetCombinedMinimumSize().X;
                mark.Position = new Vector2(Math.Clamp(at * under.Size.X - width / 2, 0, Math.Max(under.Size.X - width, 0)), 0);
            }
        }

        under.Resized += PlaceMarks;
        var scale = new VBoxContainer();
        scale.AddThemeConstantOverride("separation", 0);
        scale.AddChild(condition);
        scale.AddChild(under);
        row.AddChild(scale);
        conditionShown = new Label { CustomMinimumSize = new Vector2(44, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
        row.AddChild(conditionShown);
        another = new Button { Text = "another one", SizeFlagsVertical = SizeFlags.ShrinkBegin };
        another.Pressed += () => Use(wear with { Seed = (wear.Seed + 1) & 0xffff });
        row.AddChild(another);
        copyShown = new Label { SizeFlagsVertical = SizeFlags.ShrinkBegin };
        row.AddChild(copyShown);
        Use(wear);
        return row;
    }

    /// <summary>Shows the target as used as this, and says so. Nothing is built again.</summary>
    private void Use(Wear asked)
    {
        wear = asked;
        conditionShown.Text = wear.Condition.ToString("F2", CultureInfo.InvariantCulture);
        copyShown.Text = $"copy {wear.Seed}";
        if (target is not null)
        {
            TargetScene.ShowWear(target, wear);
        }
    }

    /// <summary>The wear is the target's, and can be changed when that one is shown.</summary>
    private void OfferWear()
    {
        var reason = showsTarget ? "" : "the target only";
        condition.Editable = showsTarget;
        foreach (var button in marks.Append(another))
        {
            button.Disabled = !showsTarget;
            button.TooltipText = reason;
        }

        condition.TooltipText = reason;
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
        fitted = false;
    }

    /// <summary>Moves the carbine with the pointer; the camera always looks at a point in or near its bounds.</summary>
    private void Pan(Vector2 pixels)
    {
        if (centred)
        {
            // The same picture, but with the pivot where the camera looks.
            pivot += TargetScene.Turn(pitch, yaw).Inverse() * new Vector3(AsideNow().X, AsideNow().Y, 0);
            distance = ShownDistance();
            fitted = false;
            centred = false;
        }

        var perPixel = 2 * ShownDistance() * Mathf.Tan(Mathf.DegToRad(TargetScene.FieldOfViewDegrees) / 2) / Math.Max(view.Size.Y, 1f);
        var moved = camera.Basis * new Vector3(-pixels.X * perPixel, pixels.Y * perPixel, 0);
        pivot = Reachable(pivot + held.Basis.Inverse() * moved);
    }

    private void OnResized()
    {
        if (target is not null)
        {
            Refit();
            Place();
        }
    }

    private void GoToStart()
    {
        yaw = TargetScene.StartYaw;
        pitch = TargetScene.StartPitch;
        fitted = true;
        centred = true;
        Refit();
    }

    /// <summary>Works out the start view's distance for this carbine and this window, and goes there if the distance is the program's.</summary>
    private void Refit()
    {
        startDistance = FittingDistance(StartTurn);
        if (fitted)
        {
            pivot = bounds.GetCenter();
            distance = startDistance;
        }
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

    /// <summary>The distance from the middle at which both carbines just are in the picture, turned like this.</summary>
    private float FittingDistance(Basis turn) =>
        TargetScene.FittingDistance(points, turn, bounds.GetCenter(), view.Size, StartMargin);

    /// <summary>The camera's distance now: the one asked for, or as near as the carbine lets it from this side.</summary>
    private float ShownDistance()
    {
        var turn = TargetScene.Turn(pitch, yaw);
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

        var asked = fitted ? Math.Max(distance, FittingDistance(turn)) : distance;
        return Math.Max(asked, outOfBounds + ClosestMetres);
    }

    /// <summary>Turns the carbine and puts the camera at the distance. The shadow map covers the carbine and no more.</summary>
    private void Place()
    {
        if (target is not null)
        {
            TargetScene.Pose(
                held, camera, sun, TargetScene.Turn(pitch, yaw), pivot, AsideNow(), ShownDistance(), Reach());
        }
    }

    /// <summary>How far the carbine reaches from the pivot.</summary>
    private float Reach() => points.Max(p => p.DistanceTo(pivot));

    /// <summary>Saves the picture and quits. The tree waits and not the view, which can be closed meanwhile and would then never go on.</summary>
    private async Task SavePicture(SceneTree tree, string path)
    {
        try
        {
            for (var i = 0; i < TargetScene.FramesToSettle; i++)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            if (!IsInstanceValid(this) || target is null)
            {
                throw new InvalidOperationException("there is no carbine to see; was the view closed?");
            }

            using var image = viewport.GetTexture().GetImage();
            var error = image is null || image.IsEmpty() ? Error.Unavailable : image.SavePng(path);
            if (error != Error.Ok)
            {
                throw new IOException(error.ToString());
            }

            GD.Print($"bench: picture {path}");
            EngineExit.Quit(tree, 0, "bench");
        }
        catch (Exception e)
        {
            GD.PrintErr($"bench: the picture {path} could not be saved: {e.GetType().Name}: {e.Message}");
            EngineExit.Quit(tree, 1, "bench");
        }
    }
}
