using System.Diagnostics;
using System.Globalization;
using Gametest.Client.Audio;
using Gametest.Client.Gui;
using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The carbine's test bench, built in code: on the left the form, the eight sliders, the live overall length and
/// weight, and the buttons Middle, Sheet, Random, Target, In hands, Things, Place, Outpost, Interface, Sound and Back; on the right a 3D view from the carbine's right side,
/// orthographic, lit as the sheet is. It shows one carbine (the sliders' recipe), the twenty recipes of
/// <c>trial/carbine/first-form.tsv</c> in the sheet's 5 × 4 order, or a hundred random carbines in a 10 × 10 grid. Opened from the
/// start menu, or by the start option <c>--bench</c>; <c>--bench=random</c> also presses Random once at start and
/// prints <c>bench: 100 carbines in &lt;ms&gt; ms, &lt;n&gt; floating</c>. Target opens the detailed carbine of the
/// sliders' recipe in a view of its own (<see cref="TargetView"/>), as <c>--bench=target</c> does; pressed again, or when
/// another button is pressed, that view is closed and freed. In hands does the same with the detailed carbine in the
/// hands of the game's figure (<see cref="HandsView"/>), as <c>--bench=hands</c> does, and Things with what is no weapon, the crates and
/// the silo (<see cref="ThingsView"/>), as <c>--bench=things</c> does, and Place the highland place where they stand (<see cref="PlaceView"/>), as
/// <c>--bench=place</c> does, and Outpost the corner of town where an expedition begins (<see cref="OutpostPage"/>), as <c>--bench=outpost</c> does. When the first two show another weapon than a carbine, the sliders, the
/// length and the weight are that weapon's. Interface opens the interface's page over the whole window, as
/// <c>--bench=interface</c> does, and <c>--gui-check</c> measures the interface and quits. Sound opens the page with every sound (<see cref="SoundBench"/>), as
/// <c>--bench=sound</c> does.
/// </summary>
public partial class Bench : Control
{
    private const string Option = "--bench";
    private const string RandomOption = "--bench=random";
    private const string TargetOption = "--bench=target";
    private const string HandsOption = "--bench=hands";
    private const string ThingsOption = "--bench=things";
    private const string PlaceOption = "--bench=place";
    private const string OutpostOption = "--bench=outpost";
    private const string InterfaceOption = "--bench=interface";
    private const string SoundOption = "--bench=sound";
    private const float CameraDistanceMetres = 20f;
    private const double SlowSeconds = 5.0;

    // One carbine: its own origin (the rear of the receiver) stays at this point, so a slider moves only its own
    // part; the frame holds the longest and tallest recipe.
    private static readonly Vector3 SingleOrigin = new(-0.23f, 0.08f, 0);
    private static readonly Vector2 SingleFrame = new(1.25f, 0.7f);

    // The sheet's 2000 × 1200 px at 380 px a metre.
    private static readonly Vector2 SheetFrame = new(
        SheetLayout.Width / SheetLayout.PixelsPerMetre, SheetLayout.Height / SheetLayout.PixelsPerMetre);

    // A hundred in rows of ten.
    private const int RandomColumns = 10;
    private const float RandomSpacingX = 1.15f;
    private const float RandomSpacingY = 0.6f;
    private static readonly Vector2 RandomFrame = new(RandomColumns * RandomSpacingX, RandomColumns * RandomSpacingY);

    private static IReadOnlyList<(string Name, CarbineRecipe Recipe)>? sheetRecipes;

    private readonly List<(MeshInstance3D Instance, bool Steel)> instances = [];
    private readonly List<HSlider> sliders = [];
    private readonly List<Label> sliderValues = [];

    private CarbineRecipe recipe = CarbineBench.Middle();
    private CarbineStyle style = CarbineBench.Styles[CarbineBench.StartStyleIndex].Style;
    private int nextSeed = 1;
    private Vector2 frame = SingleFrame;

    private Control carbinePage = null!;
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private WorldEnvironment environment = null!;
    private DirectionalLight3D light = null!;
    private Camera3D camera = null!;
    private Node3D? shown;
    private int shownCount;
    private TargetView? target;
    private HandsView? hands;
    private ThingsView? things;
    private PlaceView? place;
    private OutpostPage? outpost;

    // What the detailed carbine was made of when a view of it was last closed, how used it was, and which copy; null before that.
    private (CarbineMix Mix, Wear Wear)? left;

    // The same of the things.
    private Wear? lastThingsWear;
    private Button targetButton = null!;
    private Button handsButton = null!;
    private Button thingsButton = null!;
    private Button placeButton = null!;
    private Button outpostButton = null!;
    private OptionButton forms = null!;

    // The sliders are being put where they are to stand, and nobody has moved them.
    private bool settling;
    private Label overall = null!;
    private Label weight = null!;
    private Label status = null!;

    /// <summary>Whether the command line asks for the bench: <c>--bench</c>, <c>--bench=&lt;anything&gt;</c> or <c>--gui-check</c>.</summary>
    public static bool Asked(IReadOnlyList<string> args) =>
        args.Any(a => a == Option || a.StartsWith(Option + "=", StringComparison.Ordinal)) || GuiCheck.Asked(args);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var args = OS.GetCmdlineUserArgs();
        if (GuiCheck.Asked(args))
        {
            AddChild(new GuiCheck());
            return;
        }

        var row = new HBoxContainer();
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(row);
        carbinePage = row;
        row.AddChild(BuildPanel());
        BuildView(row);
        ShowSingle();

        var given = args.LastOrDefault(a => a.StartsWith(Option + "=", StringComparison.Ordinal));
        if (given == RandomOption)
        {
            Callable.From(() => _ = PressRandom(print: true)).CallDeferred();
        }
        else if (given == TargetOption)
        {
            Callable.From(() => OpenTarget(scripted: true)).CallDeferred();
        }
        else if (given == HandsOption)
        {
            Callable.From(() => OpenHands(scripted: true)).CallDeferred();
        }
        else if (given == ThingsOption)
        {
            Callable.From(() => OpenThings(scripted: true)).CallDeferred();
        }
        else if (given == PlaceOption)
        {
            Callable.From(() => OpenPlace(scripted: true)).CallDeferred();
        }
        else if (given == OutpostOption)
        {
            Callable.From(() => OpenOutpost(scripted: true)).CallDeferred();
        }
        else if (given == InterfaceOption)
        {
            ShowInterface();
        }
        else if (given == SoundOption)
        {
            ShowSound();
        }
        else if (given is not null)
        {
            GD.PrintErr($"bench: unknown option '{given}' (the bench is started with --bench, --bench=random, --bench=target, --bench=hands, --bench=things, --bench=place, --bench=outpost, --bench=interface or --bench=sound)");
            status.Text = $"Unknown option {given}: only --bench, --bench=random, --bench=target, --bench=hands, --bench=things, --bench=place, --bench=outpost, --bench=interface and --bench=sound.";
            status.AddThemeColorOverride("font_color", Colors.Red);
        }
    }

    private MarginContainer BuildPanel()
    {
        var margin = new MarginContainer { CustomMinimumSize = new Vector2(460, 0) };
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, 12);
        }

        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 8);
        margin.AddChild(lines);

        var formRow = new HBoxContainer();
        formRow.AddChild(new Label { Text = "form", CustomMinimumSize = new Vector2(150, 0) });
        forms = new OptionButton();
        foreach (var (label, _) in CarbineBench.Styles)
        {
            forms.AddItem(label);
        }

        forms.Selected = CarbineBench.StartStyleIndex;
        forms.ItemSelected += index =>
        {
            style = CarbineBench.Styles[(int)index].Style;
            ShowSingle();
        };
        formRow.AddChild(forms);
        lines.AddChild(formRow);

        foreach (var (place, slider) in CarbineBench.Sliders.Index())
        {
            var sliderRow = new HBoxContainer();
            sliderRow.AddChild(new Label { Text = slider.Label, CustomMinimumSize = new Vector2(150, 0) });
            var control = new HSlider
            {
                MinValue = slider.Min,
                MaxValue = slider.Max,
                Step = 1,
                Value = CarbineBench.ValueOf(recipe, slider.Key),
                CustomMinimumSize = new Vector2(180, 0),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            };
            control.ValueChanged += value =>
            {
                if (!settling)
                {
                    recipe = CarbineBench.With(recipe, Spoken.Range, place, (int)Math.Round(value));
                    ShowSingle();
                }
            };
            var shownValue = new Label { CustomMinimumSize = new Vector2(80, 0), HorizontalAlignment = HorizontalAlignment.Right };
            sliderRow.AddChild(control);
            sliderRow.AddChild(shownValue);
            lines.AddChild(sliderRow);
            sliders.Add(control);
            sliderValues.Add(shownValue);
        }

        overall = new Label();
        weight = new Label();
        lines.AddChild(overall);
        lines.AddChild(weight);

        // In two rows: the panel is as narrow as it was.
        var buttons = new HFlowContainer();
        buttons.AddThemeConstantOverride("h_separation", 8);
        buttons.AddThemeConstantOverride("v_separation", 8);
        buttons.AddChild(NewButton("Middle", OnMiddlePressed));
        buttons.AddChild(NewButton("Sheet", ShowSheet));
        buttons.AddChild(NewButton("Random", () => _ = PressRandom(print: false)));
        targetButton = new Button { Text = "Target", ToggleMode = true };
        targetButton.Toggled += OnTargetToggled;
        buttons.AddChild(targetButton);
        handsButton = new Button { Text = "In hands", ToggleMode = true };
        handsButton.Toggled += OnHandsToggled;
        buttons.AddChild(handsButton);
        thingsButton = new Button { Text = "Things", ToggleMode = true };
        thingsButton.Toggled += OnThingsToggled;
        buttons.AddChild(thingsButton);
        placeButton = new Button { Text = "Place", ToggleMode = true };
        placeButton.Toggled += OnPlaceToggled;
        buttons.AddChild(placeButton);
        outpostButton = new Button { Text = "Outpost", ToggleMode = true };
        outpostButton.Toggled += OnOutpostToggled;
        buttons.AddChild(outpostButton);
        buttons.AddChild(NewButton("Interface", ShowInterface));
        buttons.AddChild(NewButton("Sound", ShowSound));
        buttons.AddChild(NewButton("Back", () => StartMenu.ReturnFromBench(this)));
        lines.AddChild(buttons);

        status = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(400, 0) };
        lines.AddChild(status);
        return margin;
    }

    /// <summary>The interface's page over the whole window, until it is left.</summary>
    private void ShowInterface()
    {
        var page = new GuiBench();
        page.Left += () => LeavePage(page);
        ShowPage(page);
    }

    /// <summary>The sounds' page over the whole window, until it is left.</summary>
    private void ShowSound()
    {
        var page = new SoundBench();
        page.Left += () => LeavePage(page);
        ShowPage(page);
    }

    private void ShowPage(Control page)
    {
        // A view that is open would go on being drawn behind the page.
        if (target is not null || hands is not null || things is not null || place is not null || outpost is not null)
        {
            CloseTarget();
            ShowSingle();
        }

        carbinePage.Visible = false;
        AddChild(page);
    }

    private void LeavePage(Control page)
    {
        page.QueueFree();
        carbinePage.Visible = true;
    }

    private static Button NewButton(string text, Action pressed)
    {
        var button = new Button { Text = text };
        button.Pressed += pressed;
        return button;
    }

    /// <summary>The 3D view: its own world with the sheet's light and an orthographic side camera.</summary>
    private void BuildView(Container row)
    {
        view = new SubViewportContainer
        {
            Stretch = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        row.AddChild(view);
        viewport = new SubViewport { OwnWorld3D = true, TransparentBg = false };
        view.AddChild(viewport);
        environment = new WorldEnvironment { Environment = new Godot.Environment() };
        viewport.AddChild(environment);
        light = CarbineScene.AddLight(viewport);
        camera = CarbineScene.AddCamera(viewport, SingleFrame.Y, CameraDistanceMetres);
        view.Resized += Fit;
    }

    /// <summary>The camera shows the whole frame, whatever the view's shape.</summary>
    private void Fit()
    {
        var size = view.Size;
        var aspect = size.Y > 0 ? size.X / size.Y : 1f;
        camera.Size = Math.Max(frame.Y, frame.X / Math.Max(aspect, 0.01f));
    }

    private void OnTargetToggled(bool on)
    {
        if (on)
        {
            OpenTarget(scripted: false);
        }
        else
        {
            CloseTarget();
            ShowSingle();
        }
    }

    /// <summary>The detailed carbine's view in place of the bench's own, which is emptied.</summary>
    private void OpenTarget(bool scripted)
    {
        Clear(SingleFrame);
        view.Visible = false;
        targetButton.SetPressedNoSignal(true);
        target = new TargetView(scripted, left);
        view.GetParent().AddChild(target);
        target.FormSwitched += OfferForms;
        target.WeaponSwitched += Speak;
        OfferForms();
        StandOn(target.AskedRecipe ?? recipe);
        ShowSingle();
    }

    private void OnHandsToggled(bool on)
    {
        if (on)
        {
            OpenHands(scripted: false);
        }
        else
        {
            CloseTarget();
            ShowSingle();
        }
    }

    private void OnThingsToggled(bool on)
    {
        if (on)
        {
            OpenThings(scripted: false);
        }
        else
        {
            CloseTarget();
            ShowSingle();
        }
    }

    private void OnPlaceToggled(bool on)
    {
        if (on)
        {
            OpenPlace(scripted: false);
        }
        else
        {
            CloseTarget();
            ShowSingle();
        }
    }

    private void OnOutpostToggled(bool on)
    {
        if (on)
        {
            OpenOutpost(scripted: false);
        }
        else
        {
            CloseTarget();
            ShowSingle();
        }
    }

    /// <summary>The detailed carbine in the figure's hands, in place of the bench's own view.</summary>
    private void OpenHands(bool scripted)
    {
        Clear(SingleFrame);
        view.Visible = false;
        handsButton.SetPressedNoSignal(true);
        hands = new HandsView(scripted, left);
        view.GetParent().AddChild(hands);
        hands.WeaponSwitched += Speak;
        OfferForms();
        StandOn(hands.AskedRecipe ?? recipe);
        ShowSingle();
    }

    /// <summary>The crates and the silo, in place of the bench's own view. The sliders are the carbine's: to move one goes back to it.</summary>
    private void OpenThings(bool scripted)
    {
        Clear(SingleFrame);
        view.Visible = false;
        thingsButton.SetPressedNoSignal(true);
        things = new ThingsView(scripted, lastThingsWear);
        view.GetParent().AddChild(things);
    }

    /// <summary>The highland place, in place of the bench's own view.</summary>
    private void OpenPlace(bool scripted)
    {
        Clear(SingleFrame);
        view.Visible = false;
        placeButton.SetPressedNoSignal(true);
        place = new PlaceView(scripted);
        view.GetParent().AddChild(place);
    }

    /// <summary>The outpost, in place of the bench's own view.</summary>
    private void OpenOutpost(bool scripted)
    {
        Clear(SingleFrame);
        view.Visible = false;
        outpostButton.SetPressedNoSignal(true);
        outpost = new OutpostPage(scripted);
        view.GetParent().AddChild(outpost);
    }

    /// <summary>Closes the view that is open in place of the bench's own: the detailed carbine's, on its own or in hands, the things', the place's, or the outpost's.</summary>
    private void CloseTarget()
    {
        if (target is not null)
        {
            left = target.Left with { Wear = target.Left.Wear with { Only = null } };
            target.Free();
        }

        if (hands is not null)
        {
            left = hands.Left;
            hands.Free();
        }

        if (things is not null)
        {
            lastThingsWear = things.Worn;
            things.Free();
        }

        place?.Free();
        outpost?.Free();
        target = null;
        hands = null;
        things = null;
        place = null;
        outpost = null;
        view.Visible = true;
        targetButton.SetPressedNoSignal(false);
        handsButton.SetPressedNoSignal(false);
        thingsButton.SetPressedNoSignal(false);
        placeButton.SetPressedNoSignal(false);
        outpostButton.SetPressedNoSignal(false);
        OfferForms();
        Speak();
    }

    /// <summary>The list of forms is today's carbine's, and can be used when that one is shown.</summary>
    private void OfferForms()
    {
        forms.Disabled = target is { ShowsTarget: true } || hands is not null;
        forms.TooltipText = forms.Disabled ? "today's forms only" : "";
    }

    /// <summary>Frees what is shown (meshes and all) and gives an empty node for what comes next.</summary>
    private Node3D Clear(Vector2 newFrame)
    {
        CloseTarget();
        shown?.Free();
        shownCount++;
        instances.Clear();
        shown = new Node3D();
        viewport.AddChild(shown);
        frame = newFrame;
        Fit();
        return shown;
    }

    /// <summary>The sliders' recipe in the chosen form, with its measures beside the sliders; in the target's view when it is open.</summary>
    private void ShowSingle()
    {
        status.Text = "";
        status.RemoveThemeColorOverride("font_color");
        if (target is not null)
        {
            target.ShowCarbines(recipe, style);
        }
        else if (hands is not null)
        {
            hands.ShowCarbine(recipe);
        }
        else
        {
            var holder = Clear(SingleFrame);
            CarbineScene.AddFormAt(holder, CarbineForm.Build(recipe, style), SingleOrigin, instances);
            CarbineScene.ShowLit(environment, light, instances);
        }

        Speak();
    }

    /// <summary>The weapon that the sliders are about: the one that is shown, and in the bench's own view, which has only carbines, a carbine.</summary>
    private WeaponFrame Spoken => target?.Shown ?? hands?.Shown ?? CarbineTarget.Frame;

    /// <summary>The parts of the shown weapon; null where no one weapon is shown, or one without parts to choose.</summary>
    private CarbineParts? ShownParts => target?.ShownParts ?? hands?.ShownParts;

    /// <summary>Puts the sliders, their ends and the measures under them on the recipe, all in the shown weapon's own numbers.</summary>
    private void Speak()
    {
        var frame = Spoken;
        var size = frame.Range.As(recipe);
        settling = true;
        foreach (var (place, (slider, own)) in CarbineBench.SlidersOf(frame.Range).Zip(size.Numbers()).Index())
        {
            // What the weapon has not has no row.
            sliders[place].GetParent<Control>().Visible = CarbineBench.IsFor(slider, frame);
            sliders[place].MinValue = slider.Min;
            sliders[place].MaxValue = slider.Max;
            sliders[place].SetValueNoSignal(own);
            sliders[place].TooltipText = $"{frame.Name}: from {Shown(slider, slider.Min)} to {Shown(slider, slider.Max)}";
            // Some feeds are as long as they are and some sights as high, and then there is nothing to move and no number to read.
            var fixedBy = ShownParts is { } parts ? CarbineBench.FixedBy(slider, parts) : null;
            var only = fixedBy?.Slot == CarbineSlot.Sight ? "one height" : "one length";
            sliderValues[place].Text = fixedBy is null ? Shown(slider, own) : only;
            sliders[place].Editable = fixedBy is null;
            sliderValues[place].Modulate = new Color(1, 1, 1, fixedBy is null ? 1f : 0.45f);
            if (fixedBy is not null)
            {
                sliders[place].TooltipText = $"the {fixedBy.Name} has {only}";
            }
        }

        settling = false;
        var measures = frame.Layout(size).Measures;
        overall.Text = string.Create(CultureInfo.InvariantCulture, $"{frame.Name}: overall length {measures.OverallLengthMm / 10.0:F1} cm");
        weight.Text = $"weight {measures.WeightG.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ')} g";
    }

    private void OnMiddlePressed()
    {
        CloseTarget();
        StandOn(CarbineBench.Middle());
        ShowSingle();
    }

    /// <summary>Puts the sliders on a recipe's measures.</summary>
    private void StandOn(CarbineRecipe asked)
    {
        recipe = asked;
        Speak();
    }

    /// <summary>The twenty recipes of the embedded list, in file order, in the sheet's cells, in the chosen form.</summary>
    private void ShowSheet()
    {
        IReadOnlyList<(string Name, CarbineRecipe Recipe)> recipes;
        try
        {
            recipes = SheetRecipes();
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException or ArgumentException)
        {
            status.Text = $"The recipe list could not be read: {e.Message}";
            status.AddThemeColorOverride("font_color", Colors.Red);
            return;
        }

        var holder = Clear(SheetFrame);
        var count = Math.Min(recipes.Count, SheetLayout.Columns * SheetLayout.Rows);
        var floating = 0;
        for (var i = 0; i < count; i++)
        {
            var parts = CarbineForm.Build(recipes[i].Recipe, style);
            if (CarbineChecks.FirstFailure(parts) is not null)
            {
                floating++;
            }

            var (px, py) = SheetLayout.CellCentre(i);
            var cell = new Vector3(
                (px - SheetLayout.Width / 2f) / SheetLayout.PixelsPerMetre,
                (SheetLayout.Height / 2f - py) / SheetLayout.PixelsPerMetre,
                0);
            CarbineScene.AddForm(holder, parts, cell, instances);
        }

        CarbineScene.ShowLit(environment, light, instances);
        status.RemoveThemeColorOverride("font_color");
        status.Text = $"Sheet: the {count} recipes of trial/carbine/first-form.tsv in form {FormLabel()}, {floating} floating";
    }

    /// <summary>
    /// A hundred random carbines with the next seed, timed from the press until the first frame with all hundred has
    /// been drawn; the time shows beside the seed, red when over five seconds. With <paramref name="print"/> the
    /// result is also printed. When something else is shown before that frame (another press, a slider, Back), the
    /// press says nothing.
    /// </summary>
    private async Task PressRandom(bool print)
    {
        var clock = Stopwatch.StartNew();
        var seed = nextSeed++;
        var holder = Clear(RandomFrame);
        var recipes = CarbineBench.Random(seed, CarbineBench.RandomCount);
        var floating = 0;
        for (var i = 0; i < recipes.Count; i++)
        {
            var parts = CarbineForm.Build(recipes[i], style);
            if (CarbineChecks.FirstFailure(parts) is not null)
            {
                floating++;
            }

            var (x, y) = CarbineBench.GridCentre(i, RandomColumns, RandomSpacingX, RandomSpacingY);
            CarbineScene.AddForm(holder, parts, new Vector3(x, y, 0), instances);
        }

        CarbineScene.ShowLit(environment, light, instances);
        var drawing = shownCount;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        clock.Stop();
        if (!IsInstanceValid(this) || !IsInsideTree() || drawing != shownCount)
        {
            return;
        }

        var seconds = clock.Elapsed.TotalSeconds;
        status.Text = string.Create(
            CultureInfo.InvariantCulture,
            $"{recipes.Count} carbines in {seconds:F1} s (seed {seed}, form {FormLabel()}), {floating} floating");
        if (seconds > SlowSeconds)
        {
            status.AddThemeColorOverride("font_color", Colors.Red);
        }
        else
        {
            status.RemoveThemeColorOverride("font_color");
        }

        if (print)
        {
            GD.Print($"bench: {recipes.Count} carbines in {clock.ElapsedMilliseconds} ms, {floating} floating");
        }
    }

    private string FormLabel() => CarbineBench.Styles[forms.Selected].Label;

    /// <summary>A slider's value in the owner's units: lengths in cm, the diameter in mm, the angle in degrees.</summary>
    private static string Shown(BenchSlider slider, int value)
    {
        var tenths = value / 10.0;
        return slider switch
        {
            { Unit: "deg" } => string.Create(CultureInfo.InvariantCulture, $"{tenths:F1}°"),
            { Scale: 10 } => string.Create(CultureInfo.InvariantCulture, $"{tenths:F1} {slider.Unit}"),
            _ => string.Create(CultureInfo.InvariantCulture, $"{tenths:F1} cm"),
        };
    }

    /// <summary>The embedded <c>trial/carbine/first-form.tsv</c>, read once.</summary>
    private static IReadOnlyList<(string Name, CarbineRecipe Recipe)> SheetRecipes()
    {
        if (sheetRecipes is not null)
        {
            return sheetRecipes;
        }

        using var stream = typeof(Bench).Assembly.GetManifestResourceStream("first-form.tsv")
            ?? throw new InvalidOperationException("the client was built without first-form.tsv");
        using var reader = new StreamReader(stream);
        sheetRecipes = CarbineBench.ReadRecipes(reader.ReadToEnd());
        return sheetRecipes;
    }
}
