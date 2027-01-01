using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of the detailed carbine (<see cref="CarbineTarget"/>) and the library's other weapons, a trial and not approved: lists, switches
/// and figures over a 3D view with a perspective camera. In the lists it is mixed from the library's examples, parts and
/// finishes, or at random (<see cref="MixPickers"/>), and a line of text says what it is made of; the button family shows all the
/// examples side by side (<see cref="FamilyView"/>). The carbine is turned as if held in the hand: the camera and
/// the light stand still, so what is seen is always lit from the viewer's upper left. The left mouse button turns it,
/// the wheel zooms, the right or the middle button moves it, and a double click goes back to the start view, obliquely
/// from the front right. A slider wears the target, from new to hard used, and a button takes another copy, which has
/// been used as much but not in the very same spots; today's carbine does not wear. One switch changes between today's
/// carbine (<see cref="CarbineForm"/>) and the target in the same place, and is off when the target is another weapon; another between the sheet's flat light and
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
/// <item><c>--target-today</c>: starts on today's carbine; no other weapon has a form of today's.</item>
/// <item><c>--target-sheet-light</c>: starts in the sheet's light.</item>
/// <item><c>--target-condition=&lt;0 to 1&gt;</c> and <c>--target-seed=&lt;0 to 65535&gt;</c>: where the slider starts, and the
/// copy; carried, and copy 1, without them.</item>
/// <item><c>--target-mix=&lt;a line&gt;</c>: starts on what the line says, as <see cref="CarbineLine.Read"/> takes it, such as
/// <c>heavy</c>, <c>stock-solid, finish-sand, 0.65, barrel 440</c> or <c>family: 1.00</c>.</item>
/// <item><c>--target-cause=&lt;name&gt;</c>: only this <see cref="WearCause"/> is shown, for checking.</item>
/// <item><c>--target-view=&lt;yaw,pitch,x,y,z,distance&gt;</c>: starts turned so many degrees and looking at that point of
/// the carbine from that distance, in millimetres.</item>
/// </list>
/// What cannot be read is told in the log and on the screen, and the usual carbine is shown; but if a picture is asked for there
/// is none, and the exit code is 1.
/// The build time is that of <see cref="CarbineTarget.Build"/> alone, the first of a run included, which is slower.
/// </remarks>
public partial class TargetView : VBoxContainer
{
    // The bench starts on this of the marks: carried.
    private const int StartMark = 1;

    // The start view's picture is this many times as wide as the carbine in it.
    private const float StartMargin = 1.05f;

    private const float RadiansPerPixel = 0.008f;
    private const float SteepestPitch = 1.45f;
    private const float ZoomPerNotch = 1.13f;
    private const float FurthestOfStart = 1.5f;

    // From this part of the start distance and nearer the camera looks straight at the pivot; at the start distance it
    // has stepped aside so that the whole carbine is in the middle.
    internal const float AsideEnds = 0.4f;

    // How far outside the carbine's bounds the pivot can be moved.
    private const float PanMetres = 0.12f;

    // What can be looked at here alone: the drafts too, which no list elsewhere has.
    private static readonly IReadOnlyList<WeaponFrame> Weapons = [.. CarbineLibrary.Frames, .. CarbineLibrary.DraftFrames];

    private static readonly Basis StartTurn = TargetScene.Turn(TargetScene.StartPitch, TargetScene.StartYaw);

    private readonly TargetScene scene = new();
    private readonly bool scripted;
    private readonly TargetOptions options = new();

    private Label figures = null!;
    private string targetFigures = "";
    private Label? warning;
    private WearSlider wearSlider = null!;
    private HBoxContainer formSwitch = null!;
    private MixPickers pickers = null!;
    private Label refusal = null!;
    private string? refused;
    private Button familyButton = null!;
    private MixLine mixLine = null!;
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
            options = TargetOptions.Read(OS.GetCmdlineUserArgs(), wear);
            (mix, wear) = (options.Line?.Mix ?? mix, options.Wear);
            daylight = !options.SheetLight;
            // The family has no carbine of today's.
            showsTarget = !options.Today || options.Line is { IsFamily: true };
        }
    }

    /// <summary>The measures that the command line asks for, or null: the bench's sliders are to stand on them.</summary>
    internal CarbineRecipe? AskedRecipe => options.Line?.Recipe;

    /// <summary>The switch between today's carbine and the target was changed.</summary>
    public event Action? FormSwitched;

    /// <summary>Other numbers are spoken: another weapon is shown, or the family, or one weapon again.</summary>
    internal event Action? WeaponSwitched;

    /// <summary>The weapon that is shown; for the family, whose lengths are the carbine's, the carbine.</summary>
    internal WeaponFrame Shown => showsFamily ? CarbineTarget.Frame : mix.Frame;

    /// <summary>The feed of the weapon that is shown; null for the family.</summary>
    internal CarbinePart? ShownFeed => showsFamily ? null : mix.Parts[CarbineSlot.Feed];

    // Today's plain form is a carbine, made from a carbine's recipe.
    private bool HasToday => mix.Frame == CarbineTarget.Frame;

    /// <summary>What the target is made of, how used it is, and which copy.</summary>
    internal (CarbineMix Mix, Wear Wear) Left => (mix, wear);

    /// <summary>Whether the target is shown, and not today's carbine.</summary>
    public bool ShowsTarget => showsTarget;

    public override void _Ready()
    {
        if (options.Wrong is { } wrong)
        {
            GD.PrintErr($"bench: what the command line asks to see could not be read: {wrong}");
        }

        if (options.Picture is { } path)
        {
            // First, so that whatever goes wrong after this the run ends, and says so. Never a picture of something else.
            if (options.Wrong is null)
            {
                _ = SavePicture(GetTree(), path);
            }
            else
            {
                EngineExit.Quit(GetTree(), 1, "bench");
            }
        }

        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(BuildLine());
        BuildView();
        ApplyLight();
        Offer();
    }

    /// <summary>Everything made for the view goes with it.</summary>
    public override void _ExitTree()
    {
        DropCarbines();
        stage.Dispose();
        scene.Dispose();
    }

    /// <summary>
    /// Shows the recipe's two carbines, today's in <paramref name="style"/>, in place of those shown; of another weapon than a carbine only the target. The camera
    /// follows their size, in or out, unless it has been zoomed or moved by hand. While the family is shown it is that
    /// one that follows the recipe. A target whose parts cannot be together in these measures is not made: the last that could be stays, and the reason is told.
    /// </summary>
    public void ShowCarbines(CarbineRecipe recipe, CarbineStyle style)
    {
        (this.recipe, this.style) = (recipe, style);
        SayMix();
        if (showsFamily)
        {
            stale = true;
            family.Show(recipe, wear, daylight);
            return;
        }

        if (IsRefused())
        {
            return;
        }

        DropCarbines();
        var todays = HasToday ? CarbineForm.Build(recipe, style) : [];
        try
        {
            today = HasToday ? scene.AddToday(stage.Held, todays) : null;
        }
        catch
        {
            DropCarbines();
            throw;
        }

        todaysPoints = TargetScene.Corners(todays.Select(p => p.Mesh));
        ShowMix();
    }

    /// <summary>Whether the mix cannot be in these measures, and tells why.</summary>
    private bool IsRefused()
    {
        var why = mix.WhyNot(recipe);
        refused = why;
        OfferLine();
        // To be built when it can be again.
        stale |= why is not null;
        return why is not null;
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
            if (options.View is [var turned, var tilted, var x, var y, var z, var from])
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
        figures.Text = targetFigures = string.Create(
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
            // Each part is built on the first weapon that has it.
            var measures = recipe;
            _ = Task.Run(() => Weapons.SelectMany(frame => frame.Slots.SelectMany(slot => CarbineLibrary.In(frame, slot)).Select(part => (Frame: frame, Part: part))).DistinctBy(on => on.Part)
                .Sum(on => on.Frame.Layout(on.Frame.Range.As(measures)) is var layout ? on.Part.Build(layout).Count() + on.Part.Wears(layout).Count() : 0)
                + Weapons.Sum(frame => frame.Assemble(frame.Range.Usual, CarbineParts.FirstOf(frame)).Count));
            familyButton.ButtonPressed = options.Line is { IsFamily: true };
        }
    }

    /// <summary>Shows another mix. A new finish alone is only painted on; and from the family it goes back to the one carbine.</summary>
    private void Use(CarbineMix asked)
    {
        var sameWeapon = asked.Frame == mix.Frame;
        var sameParts = sameWeapon && asked.Parts.All.SequenceEqual(mix.Parts.All);
        var sameSliders = asked.Parts.Feeding.KeepsItsLength == mix.Parts.Feeding.KeepsItsLength;
        mix = asked;
        // What was asked for on the command line is no longer waited for.
        warning?.Hide();
        pickers.Show(mix);
        SayMix();
        if (showsFamily)
        {
            stale |= !sameParts;
            // Paints or builds it.
            familyButton.ButtonPressed = false;
        }
        else if (!sameWeapon)
        {
            Offer();
            WeaponSwitched?.Invoke();
            ShowCarbines(recipe, style);
        }
        else if (!sameParts || stale || target is null)
        {
            if (!IsRefused())
            {
                ShowMix();
            }
        }
        else
        {
            scene.Paint(target, recipe, mix);
        }

        if (!sameSliders)
        {
            WeaponSwitched?.Invoke();
        }
    }

    /// <summary>Any parts and any finish, but not what is shown already, and another copy.</summary>
    private void Surprise()
    {
        var other = MixPickers.Another(mix, recipe);
        wear = wear with { Seed = (wear.Seed + 1) & 0xffff };
        Use(other);
        Use(wear);
    }

    /// <summary>The line to write down, of what is shown.</summary>
    private void SayMix() => mixLine.Text = new CarbineLine(mix, recipe, wear.Condition, wear.Seed, showsFamily).Write();

    /// <summary>Changes between the one carbine and the whole family.</summary>
    private void ShowFamily(bool on)
    {
        showsFamily = on;
        refused = null;
        figures.Text = on ? $"family: {CarbineLibrary.Examples.Count} examples" : targetFigures;
        family.Visible = on;
        view.Visible = !on;
        Offer();
        SayMix();
        WeaponSwitched?.Invoke();
        if (on)
        {
            family.Show(recipe, wear, daylight);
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

        pickers = new MixPickers(mix, () => recipe, Weapons);
        pickers.Picked += Use;
        pickers.Surprised += Surprise;
        familyButton = new Button { Text = "family", ToggleMode = true, SizeFlagsVertical = SizeFlags.ShrinkEnd };
        familyButton.Toggled += ShowFamily;
        pickers.AddChild(familyButton);
        lines.AddChild(pickers);

        mixLine = new MixLine();
        lines.AddChild(mixLine);

        refusal = new Label { Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        refusal.AddThemeColorOverride("font_color", new Color("#ff9c8f"));
        lines.AddChild(refusal);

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
        wearSlider = new WearSlider(wear);
        wearSlider.Changed += Use;
        switches.AddChild(wearSlider);
        lines.AddChild(switches);

        var told = new HFlowContainer();
        told.AddThemeConstantOverride("h_separation", 28);
        told.AddThemeConstantOverride("v_separation", 0);
        figures = new Label();
        told.AddChild(figures);
        told.AddChild(new FrameTime(() => showsFamily ? family.FrameMs : stage.FrameMs));
        told.AddChild(new Label
        {
            Text = "Drag turns, the wheel zooms, right-drag moves, a double click goes back.",
            Modulate = new Color(1, 1, 1, 0.7f),
        });
        lines.AddChild(told);
        if (options.Wrong is { } wrong)
        {
            warning = new Label { Text = $"This is not what was asked for: {wrong}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
            warning.AddThemeColorOverride("font_color", new Color("#ff9c8f"));
            lines.AddChild(warning);
        }

        return margin;
    }

    /// <summary>Shows the target as used as this, and says so. Nothing is built again.</summary>
    private void Use(Wear asked)
    {
        wear = asked;
        wearSlider.Show(wear);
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
        wearSlider.Offer(showsTarget, reason);
        pickers.Offer(showsTarget, reason);
        familyButton.Disabled = !showsTarget;
        familyButton.TooltipText = reason;
        OfferLine();
        var toggle = formSwitch.GetChildren().OfType<CheckButton>().Single();
        toggle.Disabled = showsFamily || !HasToday;
        toggle.TooltipText = showsFamily ? "not in the family" : HasToday ? "" : $"there is no {mix.Frame.Name} of today's";
        formSwitch.Modulate = new Color(1, 1, 1, toggle.Disabled ? 0.45f : 1f);
    }

    /// <summary>The line is of what was asked for, and not of what is still shown: while that cannot be made it is not to be copied, and why is told where the target is looked at.</summary>
    private void OfferLine()
    {
        refusal.Text = $"This cannot be made: {refused}.";
        refusal.Visible = refused is not null && showsTarget;
        mixLine.Offer(refused is null && showsTarget, showsTarget ? refused ?? "" : "the target only");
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
            ShownDistance() * times, TargetScene.ClosestMetres, FurthestOfStart * startDistance);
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
        var asked = fitted ? Math.Max(distance, FittingDistance(turn)) : distance;
        return Math.Max(asked, TargetScene.NearestDistance(bounds, pivot, turn));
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
            async Task Settle()
            {
                for (var i = 0; i < TargetScene.FramesToSettle; i++)
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
            }

            await Settle();
            while (IsInstanceValid(this) && showsFamily && !family.IsBuilt)
            {
                await Settle();
            }

            if (!IsInstanceValid(this) || target is null)
            {
                throw new InvalidOperationException("there is no carbine to see; was the view closed?");
            }

            using var image = showsFamily ? family.Picture() : stage.Viewport.GetTexture().GetImage();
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
