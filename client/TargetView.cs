using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of the detailed carbine (<see cref="CarbineTarget"/>), a trial and not approved: lists, switches
/// and figures over a 3D view with a perspective camera. In the lists it is mixed from the library's examples, parts and
/// finishes, or at random (<see cref="MixPickers"/>), and a line of text says what it is made of; the button family shows all the
/// examples side by side (<see cref="FamilyView"/>). The carbine is turned as if held in the hand: the camera and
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
    internal const float AsideEnds = 0.4f;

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
    private HBoxContainer formSwitch = null!;
    private MixPickers pickers = null!;
    private Button familyButton = null!;
    private LineEdit mixLine = null!;
    private Button copyLine = null!;
    private SubViewportContainer view = null!;
    private TargetStage stage = null!;
    private FamilyView family = null!;
    private CarbineRecipe recipe = CarbineBench.Middle();
    private CarbineStyle style = CarbineStyle.Chosen;

    // Whether the family is shown and not one carbine; what changed meanwhile is then built when that one is shown again.
    private bool showsFamily;
    private bool stale;

    // Whether a build has come through, so that the camera has been placed.
    private bool everShown;
    private Node3D? today;
    private Node3D? target;
    private Aabb bounds;
    private List<Vector3> points = [];
    private List<Vector3> todaysPoints = [];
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

    /// <summary>A view of the target as it was left, or of the standard, carried.</summary>
    /// <param name="scripted">Whether the command line opened it, whose options are then followed.</param>
    /// <param name="left">What the target was made of and how used it was when a view was last closed.</param>
    internal TargetView(bool scripted, (CarbineMix Mix, Wear Wear)? left)
    {
        this.scripted = scripted;
        (mix, wear) = left ?? (mix, wear);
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

    /// <summary>What the target is made of, how used it is, and which copy.</summary>
    internal (CarbineMix Mix, Wear Wear) Left => (mix, wear);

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
        Offer();
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
    }

    /// <summary>
    /// The time a frame takes, averaged: the longer of the processor's drawing and the graphics card's, which go on side by side.
    /// Waiting for the screen is not in it, so that it can be under a screen's 16.7 ms.
    /// </summary>
    public override void _Process(double delta)
    {
        var window = GetViewport().GetViewportRid();
        var (graphics, processor) = showsFamily ? family.FrameMs : stage.FrameMs;
        graphics += RenderingServer.ViewportGetMeasuredRenderTimeGpu(window);
        processor += RenderingServer.GetFrameSetupTimeCpu() + RenderingServer.ViewportGetMeasuredRenderTimeCpu(window);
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
        stage.Dispose();
        scene.Dispose();
    }

    /// <summary>
    /// Shows the recipe's two carbines, today's in <paramref name="style"/>, in place of those shown. The camera
    /// follows their size, in or out, unless it has been zoomed or moved by hand. While the family is shown it is that
    /// one that follows the recipe.
    /// </summary>
    public void ShowCarbines(CarbineRecipe recipe, CarbineStyle style)
    {
        (this.recipe, this.style) = (recipe, style);
        if (showsFamily)
        {
            stale = true;
            family.Show(recipe, wear, daylight);
            return;
        }

        DropCarbines();
        var todays = CarbineForm.Build(recipe, style);
        try
        {
            today = scene.AddToday(stage.Held, todays);
        }
        catch
        {
            DropCarbines();
            throw;
        }

        todaysPoints = TargetScene.Corners(todays.Select(p => p.Mesh));
        ShowMix();
    }

    /// <summary>Builds the target of this mix, in place of the one that is shown; today's carbine stays.</summary>
    private void ShowMix()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var first = !everShown;
        var form = WornForm.Of(recipe, mix);
        var old = target;
        target = null;
        if (old is not null)
        {
            scene.Remove(old);
        }

        try
        {
            target = scene.AddTarget(stage.Held, form, wear);
        }
        catch
        {
            // Nothing half made is left behind: neither its nodes nor what they were made of.
            DropCarbines();
            throw;
        }

        everShown = true;
        stale = false;
        points = [.. TargetScene.Corners(form.Parts.Select(p => p.Mesh)), .. todaysPoints];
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

        var triangles = form.Parts.Sum(p => p.Mesh.Indices.Length / 3);
        var shown = triangles.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');
        var ready = clock.Elapsed.TotalMilliseconds;
        figures.Text = string.Create(
            CultureInfo.InvariantCulture, $"target: {form.Parts.Count} parts, {shown} triangles, ready in {ready:F0} ms");
        if (scripted && first)
        {
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"bench: target, {form.Parts.Count} parts, {triangles} triangles, built in {Math.Ceiling(form.BuildMs):F0} ms"));
        }

        if (first)
        {
            // .NET translates the code of a part the first time that it is built, which takes longer than to build it. Done
            // beside, while the first carbine is looked at, no click has to wait for it. What is built is let go.
            var layout = new CarbineLayout(recipe);
            _ = Task.Run(() => CarbineLibrary.All.Sum(part => part.Build(layout).Count() + part.Wears(layout).Count()));
        }
    }

    /// <summary>Shows another mix. A new finish alone is only painted on; and from the family it goes back to the one carbine.</summary>
    private void Use(CarbineMix asked)
    {
        var sameParts = asked.Parts.All.SequenceEqual(mix.Parts.All);
        mix = asked;
        pickers.Show(mix);
        SayMix();
        if (showsFamily)
        {
            stale |= !sameParts;
            // Paints or builds it.
            familyButton.ButtonPressed = false;
        }
        else if (!sameParts || target is null)
        {
            ShowMix();
        }
        else
        {
            scene.Paint(target, recipe, mix);
        }
    }

    /// <summary>Any parts and any finish, but not what is shown already, and another copy.</summary>
    private void Surprise()
    {
        var other = mix;
        while (other.Parts.All.SequenceEqual(mix.Parts.All) && other.Finish == mix.Finish)
        {
            other = CarbineMix.Random(count => GD.RandRange(0, count - 1));
        }

        wear = wear with { Seed = (wear.Seed + 1) & 0xffff };
        Use(other);
        Use(wear);
    }

    /// <summary>The line to write down, of what is shown.</summary>
    private void SayMix() => mixLine.Text = showsFamily
        ? string.Create(CultureInfo.InvariantCulture, $"family: {string.Join(", ", CarbineLibrary.Examples.Select(e => e.Name))}, {wear.Condition:F2}")
        : mix.Line(wear.Condition, wear.Seed);

    /// <summary>Changes between the one carbine and the whole family.</summary>
    private void ShowFamily(bool on)
    {
        showsFamily = on;
        family.Visible = on;
        view.Visible = !on;
        Offer();
        SayMix();
        if (on)
        {
            family.Show(recipe, wear, daylight);
            figures.Text = $"family: {CarbineLibrary.Examples.Count} examples";
        }
        else if (stale || target is null)
        {
            ShowCarbines(recipe, style);
        }
        else
        {
            scene.Paint(target, recipe, mix);
            TargetScene.ShowWear(target, wear);
            Refit();
            Place();
        }
    }

    private void DropCarbines()
    {
        // All that is held, also what an unfinished build has put there; the family's go on.
        foreach (var form in stage.Held.GetChildren().OfType<Node3D>())
        {
            scene.Remove(form);
        }

        target = null;
        today = null;
    }

    private MarginContainer BuildLine()
    {
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, 12);
        }

        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 6);
        margin.AddChild(lines);

        pickers = new MixPickers(mix);
        pickers.Picked += Use;
        pickers.Surprised += Surprise;
        familyButton = new Button { Text = "family", ToggleMode = true, SizeFlagsVertical = SizeFlags.ShrinkEnd };
        familyButton.Toggled += ShowFamily;
        pickers.AddChild(familyButton);
        lines.AddChild(pickers);

        var said = new HBoxContainer();
        said.AddThemeConstantOverride("separation", 12);
        mixLine = new LineEdit { Editable = false, SelectAllOnFocus = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        mixLine.AddThemeColorOverride("font_uneditable_color", new Color(1, 1, 1, 0.9f));
        said.AddChild(mixLine);
        copyLine = new Button { Text = "copy line" };
        copyLine.Pressed += () => DisplayServer.ClipboardSet(mixLine.Text);
        said.AddChild(copyLine);
        lines.AddChild(said);

        var switches = new HFlowContainer();
        switches.AddThemeConstantOverride("h_separation", 28);
        switches.AddThemeConstantOverride("v_separation", 0);
        formSwitch = NewSwitch("today", "target", showsTarget, on =>
        {
            showsTarget = on;
            ApplyForm();
            Offer();
            FormSwitched?.Invoke();
        });
        switches.AddChild(formSwitch);
        switches.AddChild(NewSwitch("sheet light", "daylight", daylight, on =>
        {
            daylight = on;
            ApplyLight();
        }));
        switches.AddChild(BuildWear());
        lines.AddChild(switches);

        var told = new HFlowContainer();
        told.AddThemeConstantOverride("h_separation", 28);
        told.AddThemeConstantOverride("v_separation", 0);
        figures = new Label();
        told.AddChild(figures);
        frameTime = new Label { Text = "a frame: ..." };
        told.AddChild(frameTime);
        told.AddChild(new Label
        {
            Text = "Drag turns, the wheel zooms, right-drag moves, a double click goes back.",
            Modulate = new Color(1, 1, 1, 0.7f),
        });
        lines.AddChild(told);
        return margin;
    }

    /// <summary>The slider for the condition with its marks under it, its number, and the button for another copy.</summary>
    private HBoxContainer BuildWear()
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(new Label { Text = "condition", SizeFlagsVertical = SizeFlags.ShrinkBegin });
        condition = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, Value = wear.Condition, CustomMinimumSize = new Vector2(300, 0) };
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
        var scale = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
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
        SayMix();
        if (showsFamily)
        {
            family.Use(wear);
        }
        else if (target is not null)
        {
            TargetScene.ShowWear(target, wear);
        }
    }

    /// <summary>
    /// The parts, the finish and the wear are the target's, and can be changed when that one is shown. The family has only
    /// targets.
    /// </summary>
    private void Offer()
    {
        var reason = showsTarget ? "" : "the target only";
        condition.Editable = showsTarget;
        foreach (var button in marks.Append(another))
        {
            button.Disabled = !showsTarget;
            button.TooltipText = reason;
        }

        condition.TooltipText = reason;
        pickers.Offer(showsTarget, reason);
        familyButton.Disabled = !showsTarget;
        familyButton.TooltipText = reason;
        mixLine.Modulate = new Color(1, 1, 1, showsTarget ? 1f : 0.45f);
        copyLine.Disabled = !showsTarget;
        copyLine.TooltipText = reason;
        var toggle = formSwitch.GetChildren().OfType<CheckButton>().Single();
        toggle.Disabled = showsFamily;
        toggle.TooltipText = showsFamily ? "not in the family" : "";
    }

    /// <summary>A switch between two words; the word that holds is lit and the other dimmed.</summary>
    private static HBoxContainer NewSwitch(string off, string on, bool isOn, Action<bool> changed)
    {
        var row = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin };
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

    /// <summary>The 3D view of one carbine, and in the same place, hidden, that of the family.</summary>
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

        stage = new TargetStage(scene, view);
        family = new FamilyView(scene) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, Visible = false };
        AddChild(family);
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
        stage.Light(daylight);
        family.Light(daylight);
    }

    private void OnInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }:
                GoToStart();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                Zoom(ZoomBy(wheel));
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                (yaw, pitch) = Turned(yaw, pitch, motion.Relative);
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

    /// <summary>How many times as far away a turn of the wheel takes one; a fine wheel gives parts of a notch.</summary>
    internal static float ZoomBy(InputEventMouseButton wheel) =>
        MathF.Pow(ZoomPerNotch, (wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1) * (wheel.Factor > 0 ? wheel.Factor : 1f));

    /// <summary>The angles after the pointer has been dragged so far.</summary>
    internal static (float Yaw, float Pitch) Turned(float yaw, float pitch, Vector2 dragged) => (
        Mathf.Wrap(yaw + dragged.X * RadiansPerPixel, -Mathf.Pi, Mathf.Pi),
        Math.Clamp(pitch + dragged.Y * RadiansPerPixel, -SteepestPitch, SteepestPitch));

    private void Zoom(float times)
    {
        // From what is seen: the wish may be nearer than the carbine lets the camera come.
        distance = Math.Clamp(
            ShownDistance() * times, ClosestMetres, FurthestOfStart * startDistance);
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
        var moved = stage.Camera.Basis * new Vector3(-pixels.X * perPixel, pixels.Y * perPixel, 0);
        pivot = Reachable(pivot + stage.Held.Basis.Inverse() * moved);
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
            stage.Pose(TargetScene.Turn(pitch, yaw), pivot, AsideNow(), ShownDistance(), Reach());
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

            using var image = stage.Viewport.GetTexture().GetImage();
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
