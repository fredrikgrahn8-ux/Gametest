using System.Globalization;
using Gametest.Generators;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of one place in the Fjord World's windy highlands, where the silo, two crates and the figure with the hunter's rifle stand as they
/// would in the game. A trial and not approved: nothing of it is in the match. What it is made of lies in four layers, each with a switch and
/// its own milliseconds. One starts where a player comes over the rise.
/// </summary>
/// <remarks>
/// Opened by the bench's button Place, or by <c>--bench=place</c>. With it can be given:
/// <list type="bullet">
/// <item>what it starts with: see <see cref="PlaceOptions"/>.</item>
/// <item><c>--place-album=&lt;folder&gt;</c>, with <c>--place-list=&lt;file&gt;</c>: pictures and times without anybody at the bench; see <see cref="PlaceAlbum"/>.</item>
/// </list>
/// The ground, the silo and the rifle are worked out beside the frames that are drawn, and the place is seen when all three are there.
/// </remarks>
public partial class PlaceView : VBoxContainer
{
    // The sun is so low by day that every tuft and stone is seen by its shade.
    internal const string Day = "16:00";
    internal const string Dusk = "17:05";
    private const int FirstMinute = 5 * 60;
    private const int LastMinute = 20 * 60;
    private const int MinutesADay = 24 * 60;

    private readonly bool scripted;
    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly PlaceCamera camera = new();
    private readonly CancellationTokenSource closed = new();
    private readonly Dictionary<string, Button> choices = [];
    private HighlandField field = null!;
    private PlaceMaps maps = null!;
    private PlaceGrowth? growth;
    private PlaceRocks? rocks;
    private PlaceTarn? tarn;
    private IReadOnlyList<Resource> read = [];
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private PlaceLight light = null!;
    private PlaceGround? ground;
    private PlaceThings? things;
    private PlaceFigure? figure;
    private PlaceVisit? visit;
    private PlaceLayers layers = null!;
    private HSlider hour = null!;
    private Label hourShown = null!;
    private Label figures = null!;
    private Label waiting = null!;
    private FrameTime frameTime = null!;
    private PlaceOptions options = new();
    private SiloState state = new PlaceOptions().State;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public PlaceView()
        : this(false)
    {
    }

    /// <summary>A view of the place.</summary>
    /// <param name="scripted">Whether the command line opened it, whose options are then followed.</param>
    internal PlaceView(bool scripted) => this.scripted = scripted;

    /// <summary>The time of a frame, for the album and the layers.</summary>
    internal FrameTime FrameTime => frameTime;

    /// <summary>The camera, for the album.</summary>
    internal PlaceCamera Camera => camera;

    /// <summary>The light, for the album.</summary>
    internal PlaceLight Light => light;

    /// <summary>Where the figure and the camera are, for the album.</summary>
    internal PlaceVisit Visit => visit!;

    /// <summary>The layers' switches, for the album.</summary>
    internal PlaceLayers Layers => layers;

    /// <summary>The figure, for the album.</summary>
    internal PlaceFigure Figure => figure!;

    /// <summary>The ground, for the album.</summary>
    internal PlaceGround Ground => ground!;

    public override void _Ready()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        options = scripted ? PlaceOptions.Read(OS.GetCmdlineUserArgs()) : options;
        state = options.State;
        field = new HighlandField(options.Seed);
        maps = new PlaceMaps(field);
        // Without its world until there is something to see in it.
        viewport = new SubViewport { OwnWorld3D = true, Disable3D = true };
        light = new PlaceLight(viewport, maps);
        AddChild(BuildLine());
        BuildView();
        ShowAir(options.Air);
        ShowTime(options.Time);
        _ = Begin();
    }

    /// <summary>Everything made for the view goes with it, also what is on its way.</summary>
    public override void _ExitTree()
    {
        closed.Cancel();
        figure?.Dispose();
        things?.Dispose();
        growth?.Dispose();
        rocks?.Dispose();
        tarn?.Dispose();
        ground?.Dispose();
        light.Dispose();
        maps.Dispose();
        chance.Dispose();
        closed.Dispose();
    }

    public override void _Process(double delta)
    {
        if (ground is null || figure is null || viewport.Disable3D)
        {
            return;
        }

        visit!.Move(delta);
        layers.Walk(figure.Walks);
        ground.ShadeLast(new StandsOn(figure.Node.Position, 0.42f, 0.55f));
        camera.Place(rocks!.Room);
        light.LookFrom(camera, delta);
        // The picture may be worked out smaller than it is shown.
        rocks!.LookFrom(camera.Node.Position);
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
        choices[air.Word].SetPressedNoSignal(true);
        layers.Forget();
    }

    /// <summary>The silo in another state, when it has been worked out.</summary>
    internal async Task ShowState(SiloState asked)
    {
        state = asked;
        layers.Forget();
        foreach (var (name, one) in SiloState.Named)
        {
            choices[name].SetPressedNoSignal(one == asked);
        }

        if (things is null)
        {
            return;
        }

        try
        {
            await things.Show(asked, new Wear(Wear.Marks[1].Condition, 1));
        }
        catch (Exception e)
        {
            Fail(e);
        }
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
    private async Task Begin()
    {
        var tree = GetTree();
        var unwanted = closed.Token;
        try
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var working = Task.Run(() => PlaceWork.Of(options.Seed, field, unwanted), unwanted);
            read = await PlaceRocks.Read(tree, unwanted);
            var work = await working;
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            maps.Take(work.Marks, work.Traces, work.Hills);
            ground = new PlaceGround(viewport, work.Form, maps, chance);
            growth = new PlaceGrowth(viewport, work.Tufts, work.Debris, maps);
            rocks = new PlaceRocks(viewport, work, maps);
            rocks.ShowLow(light.Low);
            tarn = new PlaceTarn(viewport, work.TarnLevel, maps);
            ground.Shade(PlaceThings.SiloTurn, 1, [.. PlaceThings.Shades]);
            things = new PlaceThings(viewport, ground, chance, work);
            things.ShowNight(light.Night);
            figure = new PlaceFigure(viewport, ground, options.Who, options.Outfit);
            visit = new PlaceVisit(figure, camera);
            layers.Follow();
            await Task.WhenAll(ShowState(state), figure.Prepare());
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            visit.FromRise();
            // The body is posed after a frame has begun: only then is the rifle where it is to be.
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            viewport.Disable3D = false;
            waiting.Visible = false;
            figures.Text = string.Create(CultureInfo.InvariantCulture, $"{ground.Triangles / 1000} 000 triangles of ground, {growth.Tufts / 1000} 000 tufts, ready in {clock.Elapsed.TotalSeconds:F1} s");
            if (options.Album is { } folder)
            {
                await PlaceAlbum.Draw(this, folder, tree);
            }
        }
        catch (Exception) when (unwanted.IsCancellationRequested)
        {
            // The view was closed meanwhile, and what was on its way gave up, in whatever words.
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

    private void Fail(Exception e)
    {
        GD.PrintErr($"bench: the place could not be shown: {e.GetType().Name}: {e.Message}");
        if (IsInstanceValid(this) && !closed.IsCancellationRequested)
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
        rocks?.ShowLow(light.Low);
        things?.ShowNight(light.Night);
        layers.Forget();
    }

    private void Switch(PlaceLayer layer, bool on)
    {
        switch (layer)
        {
            case PlaceLayer.Surface:
                ground?.Show(on);
                things?.FollowGround();
                break;
            case PlaceLayer.Growth:
                growth?.Show(on);
                rocks?.Show(on);
                break;
            case PlaceLayer.Marks:
                maps.ShowMarks(on);
                growth?.ShowDebris(on);
                break;
            case PlaceLayer.Air:
                light.Show(on);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(layer), layer, "no such layer");
        }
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
        foreach (var (word, go) in new (string, Action<PlaceVisit>)[]
                 {
                     ("from the rise", v => v.FromRise()), ("at the silo", v => v.AtSilo()), ("at the hatch", v => v.AtHatch()), ("walk down", v => v.WalkDown()),
                 })
        {
            var button = new Button { Text = word };
            button.Pressed += () => WhenThere(go);
            places.AddChild(button);
        }

        var time = PlaceControls.Group(first);
        foreach (var (word, face) in new[] { ("day", Day), ("dusk", Dusk) })
        {
            var button = new Button { Text = word };
            button.Pressed += () => ShowTime(face);
            time.AddChild(button);
        }

        hour = new HSlider
        {
            MinValue = FirstMinute, MaxValue = LastMinute, Step = 5, CustomMinimumSize = new Vector2(130, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        hour.ValueChanged += ShowHour;
        time.AddChild(hour);
        hourShown = new Label();
        time.AddChild(hourShown);
        var airs = PlaceControls.Group(first);
        airs.AddChild(new Label { Text = "light" });
        PlaceControls.AddChoices(airs, choices, PlaceAir.All.Select(a => a.Word), i => ShowAir(PlaceAir.All[i]));

        layers = new PlaceLayers(Switch, () => frameTime, closed.Token);
        lines.AddChild(layers);
        var states = PlaceControls.Row(lines);
        states.AddThemeConstantOverride("h_separation", 8);
        states.AddChild(new Label { Text = "the job" });
        PlaceControls.AddChoices(states, choices, SiloState.Named.Select(n => n.Name), i => _ = ShowState(SiloState.Named[i].State));
        choices[SiloState.Named.First(n => n.State == state).Name].SetPressedNoSignal(true);
        return margin;
    }

    /// <summary>Does what a button asks for, when there is a place to do it in.</summary>
    private void WhenThere(Action<PlaceVisit> go)
    {
        if (visit is not null && !viewport.Disable3D)
        {
            layers.Forget();
            go(visit);
        }
    }

    private void BuildView()
    {
        view = new SubViewportContainer { Stretch = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(view);
        view.GuiInput += OnInput;
        view.Resized += layers.Forget;
        view.AddChild(viewport);
        viewport.AddChild(camera.Node);
        figures = new Label();
        frameTime = new FrameTime(viewport);
        PictureNotes.Write(view, "Drag goes round, the wheel comes nearer, a double click goes back.", figures, frameTime);
        waiting = new Label { Text = "Making the place…", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        waiting.SetAnchorsAndOffsetsPreset(LayoutPreset.HcenterWide, LayoutPresetMode.Minsize, 12);
        viewport.AddChild(waiting);
        FigureChoice.Write(view, options.Who, options.Outfit, asked => _ = ShowFigure(asked), Dress);
    }

    /// <summary>Another figure, when there is one to change.</summary>
    private async Task ShowFigure(Figure asked)
    {
        options = options with { Who = asked };
        layers.Forget();
        if (figure is null)
        {
            return;
        }

        try
        {
            await figure.Become(asked);
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    /// <summary>Something else on whoever stands there.</summary>
    internal void Dress(Outfit asked)
    {
        options = options with { Outfit = asked };
        layers.Forget();
        figure?.Dress(asked);
    }

    private void OnInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }:
                camera.Back();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } wheel:
                camera.Zoom(-PlaceControls.Notches(wheel));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } wheel:
                camera.Zoom(PlaceControls.Notches(wheel));
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                camera.Drag(motion.Relative);
                break;
            default:
                return;
        }

        view.AcceptEvent();
        layers.Forget();
    }
}
