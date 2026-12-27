using System.Globalization;
using Gametest.Generators;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's page of the outpost: the small corner of town where the first expedition begins and ends, on the rules' own ground and in the highland's light, at any hour and in rain. The
/// match draws the same town (<see cref="LandOutpost"/>). One starts outside the gate as the lamps are lit.
/// </summary>
/// <remarks>
/// Opened by the bench's button Outpost, or by <c>--bench=outpost</c>; for what can be given with it see <see cref="OutpostOptions"/> and <see cref="OutpostAlbum"/>. All is worked out beside the frames that are drawn, and is seen
/// when all of it is there.
/// </remarks>
public partial class OutpostPage : VBoxContainer
{
    internal const string Day = "15:30";
    internal const string Dusk = "17:50";
    internal const string Night = "20:00";
    private const int FirstMinute = 5 * 60;
    private const int LastMinute = 23 * 60;
    private const int MinutesADay = 24 * 60;

    // How wet the yard still is when it does not rain.
    private const float Damp = 0.55f;

    private readonly bool scripted;
    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly PlaceCamera camera = new();
    private readonly Dictionary<string, Button> choices = [];
    private readonly OutpostWeather weather = new();
    private OutpostOptions options = new();
    private CancellationTokenSource? closed = new();
    private bool rains;
    private Button rainShown = null!;
    private PlaceMaps maps = null!;
    private PlaceLight light = null!;
    private PlaceGround? ground;
    private PlaceGrowth? growth;
    private PlaceFigure? figure;
    private OutpostTown? town;
    private OutpostVisit? visit;
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private HSlider hour = null!;
    private Label hourShown = null!;
    private Label figures = null!;
    private Label waiting = null!;
    private FrameTime frameTime = null!;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public OutpostPage()
        : this(false)
    {
    }

    /// <summary>The page.</summary>
    /// <param name="scripted">Whether the command line opened it, whose options are then followed.</param>
    internal OutpostPage(bool scripted) => this.scripted = scripted;

    /// <summary>The time of a frame, for the album.</summary>
    internal FrameTime FrameTime => frameTime;

    /// <summary>The light, for the album.</summary>
    internal PlaceLight Light => light;

    /// <summary>Where the figure and the camera are, for the album.</summary>
    internal OutpostVisit Visit => visit!;

    /// <summary>The figure, for the album.</summary>
    internal PlaceFigure Figure => figure!;

    /// <summary>The camera, for the album.</summary>
    internal Camera3D Camera => camera.Node;

    /// <summary>The ground, for the album.</summary>
    internal PlaceGround Ground => ground!;

    public override void _Ready()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        options = scripted ? OutpostOptions.Read(OS.GetCmdlineUserArgs()) : options;
        var field = new HighlandField(options.Seed);
        maps = new PlaceMaps(field);
        // Without its world until there is something to see in it.
        viewport = new SubViewport { OwnWorld3D = true, Disable3D = true };
        light = new PlaceLight(viewport, maps);
        // Until it is told so it is the match's own sky that is seen.
        light.Show(true);
        AddChild(BuildLine());
        BuildView();
        ShowAir(options.Air);
        rains = options.Rains;
        rainShown.SetPressedNoSignal(rains);
        ShowTime(options.Time);
        _ = Begin(field, closed!.Token);
    }

    /// <summary>Everything made for the page goes with it, also what is on its way.</summary>
    public override void _ExitTree()
    {
        closed?.Cancel();
        closed?.Dispose();
        closed = null;
        figure?.Dispose();
        town?.Dispose();
        growth?.Dispose();
        ground?.Dispose();
        light.Dispose();
        weather.Dispose();
        maps.Dispose();
        chance.Dispose();
    }

    public override void _Process(double delta)
    {
        if (figure is null || visit is null || viewport.Disable3D)
        {
            return;
        }

        visit.Move(delta);
        ground!.ShadeLast(new StandsOn(figure.Node.Position, 0.42f, 0.55f));
        light.LookFrom(camera, delta);
        weather.Follow(light);
        growth!.LookFrom(camera.Node.Position, 2 * Mathf.Tan(Mathf.DegToRad(camera.Node.Fov) / 2) / (viewport.Size.Y * viewport.Scaling3DScale));
    }

    /// <summary>The light of an hour written HH:MM.</summary>
    internal void ShowTime(string face)
    {
        var parts = face.Split(':');
        hour.Value = (int.Parse(parts[0], CultureInfo.InvariantCulture) * 60) + int.Parse(parts[1], CultureInfo.InvariantCulture);
        ShowHour(hour.Value);
    }

    /// <summary>One of the three lights.</summary>
    internal void ShowAir(PlaceAir air)
    {
        light.Set(air);
        town?.Set(air);
        choices[air.Word].SetPressedNoSignal(true);
    }

    /// <summary>Gives the picture a size of its own, whatever the window's.</summary>
    internal void PictureOf(Vector2I size)
    {
        view.Stretch = false;
        viewport.Size = size;
    }

    /// <summary>Saves the 3D view as it is now.</summary>
    internal void Save(string path)
    {
        using var image = viewport.GetTexture().GetImage();
        var error = image is null || image.IsEmpty() ? Error.Unavailable : image.SavePng(path);
        if (error != Error.Ok)
        {
            throw new IOException(error.ToString());
        }
    }

    /// <summary>Works it all out and shows it.</summary>
    private async Task Begin(HighlandField field, CancellationToken unwanted)
    {
        var tree = GetTree();
        try
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var work = await Task.Run(() => OutpostLandWork.Of(options.Seed, field, unwanted), unwanted);
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            maps.Take(work.Marks, new byte[2 * HighlandTraces.Size * HighlandTraces.Size], work.Hills);
            ground = new PlaceGround(viewport, work.Land.Patches, work.Land, maps, chance);
            ground.Shade(0, 0, []);
            growth = new PlaceGrowth(viewport, work.Tufts, Nothing(), maps);
            var steps = System.Diagnostics.Stopwatch.StartNew();
            town = new OutpostTown(viewport, work.Town, field, isGradual: true);
            var (first, longest, count, from) = (steps.Elapsed.TotalMilliseconds, 0.0, 1, steps.Elapsed.TotalMilliseconds);
            for (var isLeft = true; isLeft; count++, from = steps.Elapsed.TotalMilliseconds)
            {
                isLeft = town.AddNext();
                longest = Math.Max(longest, steps.Elapsed.TotalMilliseconds - from);
            }

            GD.Print(string.Create(CultureInfo.InvariantCulture, $"bench: the outpost was handed over in {count} steps and {from:F0} ms: the first {first:F1} ms, the longest of the others {longest:F1} ms"));
            town.Set(light.Setting);
            Tell();
            figure = new PlaceFigure(viewport, ground, Gametest.Client.Figure.Of("woman"), new Outfit(Suit.Hunter, [], SuitState.Untold), OutpostVisit.OnWayIn);
            visit = new OutpostVisit(figure, camera, ground);
            await figure.Prepare();
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            visit.Go(OutpostVisit.Spots[0]);
            // The body is posed after a frame has begun: only then is the rifle where it is to be.
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            viewport.Disable3D = false;
            waiting.Visible = false;
            figures.Text = string.Create(CultureInfo.InvariantCulture, $"{work.Town.Levels[0].Pieces.Sum(p => p.Mesh.Triangles) / 1000} 000 triangles of outpost, ready in {clock.Elapsed.TotalSeconds:F1} s");
            GD.Print($"bench: the outpost: {figures.Text}");
            if (options.Album is { } folder)
            {
                await OutpostAlbum.Draw(this, folder, options.List, tree);
            }
        }
        catch (Exception) when (unwanted.IsCancellationRequested)
        {
            // The page was closed meanwhile, and what was on its way gave up, in whatever words.
        }
        catch (Exception e)
        {
            Fail(e);
            if (options.Album is not null)
            {
                EngineExit.Quit(tree, 1, "bench");
            }
        }
    }

    /// <summary>What the highland's growth wants to have lying about, and there is none of here: a splinter far down in the ground.</summary>
    private static (Generators.Mesh Mesh, byte[] Colours) Nothing() => (new Generators.Mesh([0, -30, 0, 0.01f, -30, 0, 0, -30, 0.01f], [0, 1, 0, 0, 1, 0, 0, 1, 0], [0, 1, 2]), new byte[12]);

    private void Fail(Exception e)
    {
        GD.PrintErr($"bench: the outpost could not be shown: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        if (IsInstanceValid(this) && closed is not null)
        {
            waiting.Text = $"It could not be shown: {e.Message}";
            waiting.Visible = true;
        }
    }

    private void ShowHour(double minutes)
    {
        var whole = (int)Math.Round(minutes);
        hourShown.Text = string.Create(CultureInfo.InvariantCulture, $"{whole / 60:00}:{whole % 60:00}");
        light.ShowTime((uint)(whole * (long)DayClock.DayLengthMs / MinutesADay));
        Tell();
    }

    /// <summary>It rains, or it has rained: then the ground is still wet.</summary>
    internal void ShowRain(bool on)
    {
        rains = on;
        rainShown.SetPressedNoSignal(on);
        ShowHour(hour.Value);
    }

    /// <summary>Lets what is brighter than the eye bears spread as it does in the match's richest look (<c>LandLight</c>, <c>LandOutpost</c>), or not: a lamp far off is another thing there.</summary>
    public void ShowSpread(bool on)
    {
        var air = light.Air;
        (air.GlowEnabled, air.GlowIntensity, air.GlowStrength, air.GlowBloom) = (on, 0.5f, 0.9f, 0);
        (air.GlowHdrThreshold, air.GlowHdrScale, air.GlowBlendMode) = (1.15f, 1.6f, Godot.Environment.GlowBlendModeEnum.Softlight);
        town?.Bright(on ? 1.05f : 1.9f, on ? 0.3f : 1);
    }

    /// <summary>Tells the outpost what hour and what weather it is, and lets the page's own sky follow the weather: in the match that is the rules' and not this one's.</summary>
    private void Tell()
    {
        town?.Tell(light.Low, light.Night, rains ? 1 : Damp, rains ? 1 : 0, rains ? 1.7f : 1, rains ? 1 : 0);
        weather.Show(rains, light);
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
        var first = PlaceControls.Row(lines);
        var places = PlaceControls.Group(first);
        foreach (var spot in OutpostVisit.Spots)
        {
            Press(places, spot.Word.Replace('-', ' '), () => visit?.Go(spot));
        }

        Press(places, "walk in", () => visit?.WalkIn());
        var second = PlaceControls.Row(lines);
        var time = PlaceControls.Group(second);
        foreach (var (word, face) in new[] { ("day", Day), ("dusk", Dusk), ("night", Night) })
        {
            Press(time, word, () => ShowTime(face));
        }

        hour = new HSlider
        {
            MinValue = FirstMinute, MaxValue = LastMinute, Step = 5, CustomMinimumSize = new Vector2(150, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        hour.ValueChanged += ShowHour;
        time.AddChild(hour);
        hourShown = new Label();
        time.AddChild(hourShown);
        rainShown = new Button { Text = "rain", ToggleMode = true };
        rainShown.Toggled += ShowRain;
        time.AddChild(rainShown);
        var airs = PlaceControls.Group(second);
        airs.AddChild(new Label { Text = "light" });
        PlaceControls.AddChoices(airs, choices, PlaceAir.All.Select(a => a.Word), i => ShowAir(PlaceAir.All[i]));
        return margin;

        static void Press(Container row, string word, Action does)
        {
            var button = new Button { Text = word };
            button.Pressed += does;
            row.AddChild(button);
        }
    }

    private void BuildView()
    {
        view = new SubViewportContainer { Stretch = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(view);
        view.GuiInput += OnInput;
        view.AddChild(viewport);
        viewport.AddChild(camera.Node);
        figures = new Label();
        frameTime = new FrameTime(viewport);
        PictureNotes.Write(view, "Drag goes round, the wheel comes nearer, a double click goes back.", figures, frameTime);
        waiting = new Label { Text = "Making the outpost…", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        waiting.SetAnchorsAndOffsetsPreset(LayoutPreset.HcenterWide, LayoutPresetMode.Minsize, 12);
        viewport.AddChild(waiting);
    }

    private void OnInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }:
                visit?.Back();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } wheel:
                visit?.Zoom(-PlaceControls.Notches(wheel));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } wheel:
                visit?.Zoom(PlaceControls.Notches(wheel));
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                visit?.Drag(motion.Relative);
                break;
            default:
                return;
        }

        view.AcceptEvent();
    }
}
