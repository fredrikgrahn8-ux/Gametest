using System.Globalization;
using Gametest.Generators;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of one place in the Fjord World's windy highlands, where the silo, two crates and the figure with the hunter's rifle stand as they
/// would in the game. A trial and not approved: nothing of it is in the match. What it is made of lies in four layers, each with a switch and
/// its own milliseconds; two of them are not made yet. One starts where a player comes over the rise.
/// </summary>
/// <remarks>
/// Opened by the bench's button Place, or by <c>--bench=place</c>. With it can be given:
/// <list type="bullet">
/// <item><c>--place-air=&lt;cheap, middle or rich&gt;</c>, <c>--place-time=&lt;HH:MM&gt;</c>, <c>--place-state=&lt;a silo state&gt;</c>, <c>--place-seed=&lt;a whole number&gt;</c>: what it starts with.</item>
/// <item><c>--place-album=&lt;folder&gt;</c>, with <c>--place-list=&lt;file&gt;</c>: pictures and times without anybody at the bench; see <see cref="PlaceAlbum"/>.</item>
/// </list>
/// The ground, the silo and the rifle are worked out beside the frames that are drawn, and the place is seen when all three are there.
/// </remarks>
public partial class PlaceView : VBoxContainer
{
    internal const string Day = "15:00";
    internal const string Dusk = "17:05";
    private const int FirstMinute = 5 * 60;
    private const int LastMinute = 20 * 60;
    private const int MinutesADay = 24 * 60;
    private const float ShouldersMetres = 1.55f;

    private readonly bool scripted;
    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly PlaceCamera camera = new();
    private readonly CancellationTokenSource closed = new();
    private readonly Dictionary<string, Button> choices = [];
    private ImageTexture fields = null!;
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private PlaceLight light = null!;
    private PlaceGround? ground;
    private PlaceThings? things;
    private PlaceFigure? figure;
    private PlaceLayers layers = null!;
    private HSlider hour = null!;
    private Label hourShown = null!;
    private Label figures = null!;
    private Label waiting = null!;
    private FrameTime frameTime = null!;
    private SiloState state = SiloState.Named.First(n => n.Name == "lock-broken").State;
    private bool follows;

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

    /// <summary>Looks from somewhere else, and stays there: see <see cref="PlaceCamera.Look"/>.</summary>
    internal void Look(Vector3 at, float round, float up, float metres)
    {
        follows = false;
        camera.Look(at, round, up, metres);
    }

    /// <summary>The camera, for the album.</summary>
    internal PlaceCamera Camera => camera;

    /// <summary>The light, for the album.</summary>
    internal PlaceLight Light => light;

    /// <summary>The figure, for the album.</summary>
    internal PlaceFigure Figure => figure!;

    /// <summary>The layers' switches, for the album.</summary>
    internal PlaceLayers Layers => layers;

    /// <summary>The ground, for the album.</summary>
    internal PlaceGround Ground => ground!;

    public override void _Ready()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        var seed = HighlandGround.TrialSeed;
        var (air, time) = (PlaceAir.All[1], Day);
        try
        {
            seed = Given("--place-seed=") is { } asked ? int.Parse(asked, CultureInfo.InvariantCulture) : seed;
            state = Given("--place-state=") is { } name ? ThingsView.StateOf(name) : state;
            air = Given("--place-air=") is { } word ? PlaceAir.All.FirstOrDefault(a => a.Word == word) ?? throw new FormatException($"there is no light '{word}'") : air;
            time = Given("--place-time=") is { } face && TimeOnly.TryParseExact(face, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ? face : time;
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            GD.PrintErr($"bench: an option of the place could not be read, and is the usual one: {e.Message}");
        }

        using (var image = Image.CreateFromData(HighlandNoise.Size, HighlandNoise.Size, false, Image.Format.Rgba8, HighlandNoise.Texture(seed)))
        {
            image.GenerateMipmaps();
            fields = ImageTexture.CreateFromImage(image);
        }

        // Without its world until there is something to see in it.
        viewport = new SubViewport { OwnWorld3D = true, Disable3D = true };
        light = new PlaceLight(viewport, fields);
        AddChild(BuildLine());
        BuildView();
        ShowAir(air);
        ShowTime(time);
        _ = Begin(seed);
    }

    /// <summary>Everything made for the view goes with it, also what is on its way.</summary>
    public override void _ExitTree()
    {
        closed.Cancel();
        figure?.Dispose();
        things?.Dispose();
        ground?.Dispose();
        light.Dispose();
        fields.Dispose();
        chance.Dispose();
        closed.Dispose();
    }

    public override void _Process(double delta)
    {
        if (ground is null || figure is null || viewport.Disable3D)
        {
            return;
        }

        figure.Move(delta);
        if (follows)
        {
            camera.Follow(Shoulders(), figure.Walks ? Behind() : null, delta);
        }

        ground.ShadeLast(new StandsOn(figure.Node.Position, 0.42f, 0.55f));
        camera.Place(ground);
        light.DrawFinest(camera.Distance);
    }

    /// <summary>On the rise, where one comes over it: behind the figure's right shoulder, with the silo in the hollow below.</summary>
    internal void FromRise()
    {
        figure!.StandOnPath(HighlandPath.TopOfRise, HoldPose.AtRest);
        follows = true;
        camera.Look(Shoulders(), Behind() - 17, 11, 4.3f);
    }

    /// <summary>At the silo, with the figure before it and all of it in the picture.</summary>
    internal void AtSilo()
    {
        figure!.Stand(new Vector3(-2.35f, 0, -3.1f), new Vector3(0.15f, 0, -1), HoldPose.AtRest);
        follows = false;
        camera.Look(new Vector3(-0.35f, 2.3f, -0.6f), 172, 1, 8.2f);
    }

    /// <summary>At the hatch, as near as one stands to work on it.</summary>
    internal void AtHatch()
    {
        figure!.Stand(new Vector3(-1.8f, 0, -2.45f), new Vector3(1.25f, 0, 1), HoldPose.AtRest);
        follows = false;
        camera.Look(new Vector3(-0.62f, 1.35f, -1.4f), 172, 5, 2.9f);
    }

    /// <summary>Walks from behind the rise down to the hatch, the camera behind.</summary>
    internal void WalkDown()
    {
        if (figure!.Walks)
        {
            figure.Walk(false);
            return;
        }

        figure.StandOnPath(0.06, HoldPose.AtRest);
        follows = true;
        camera.Look(Shoulders(), Behind() - 12, 13, 4.3f);
        figure.Walk(true);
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

    private Vector3 Shoulders() => figure!.Node.Position + (ShouldersMetres * Vector3.Up);

    /// <summary>The way that is behind the figure, in degrees from north towards east.</summary>
    private float Behind() => Mathf.RadToDeg(figure!.Turn);

    /// <summary>Works it all out and shows it.</summary>
    private async Task Begin(int seed)
    {
        var tree = GetTree();
        var unwanted = closed.Token;
        try
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var form = await Task.Run(() => new HighlandMesh(new HighlandGround(seed), unwanted), unwanted);
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            ground = new PlaceGround(viewport, form, fields, chance);
            ground.Shade(PlaceThings.SiloTurn, 1, [.. PlaceThings.Shades]);
            things = new PlaceThings(viewport, ground, chance);
            figure = new PlaceFigure(viewport, ground);
            layers.Follow();
            await Task.WhenAll(ShowState(state), figure.Prepare());
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            FromRise();
            // The body is posed after a frame has begun: only then is the rifle where it is to be.
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (unwanted.IsCancellationRequested)
            {
                return;
            }

            viewport.Disable3D = false;
            waiting.Visible = false;
            figures.Text = string.Create(CultureInfo.InvariantCulture, $"the ground: {ground.Triangles} triangles; all of it ready in {clock.Elapsed.TotalSeconds:F1} s");
            if (Given("--place-album=") is { } folder)
            {
                await PlaceAlbum.Draw(this, folder, tree);
            }
        }
        catch (OperationCanceledException)
        {
            // The view was closed meanwhile.
        }
        catch (Exception e)
        {
            Fail(e);
            if (Given("--place-album=") is not null)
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

    private string? Given(string option) => scripted
        ? OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..]
        : null;

    private void ShowHour(double minutes)
    {
        var whole = (int)Math.Round(minutes);
        hourShown.Text = string.Create(CultureInfo.InvariantCulture, $"{whole / 60:00}:{whole % 60:00}");
        light.ShowTime((uint)(whole * (long)DayClock.DayLengthMs / MinutesADay));
    }

    private void Switch(PlaceLayer layer, bool on)
    {
        switch (layer)
        {
            case PlaceLayer.Surface:
                ground?.Show(on);
                things?.FollowGround();
                break;
            case PlaceLayer.Air:
                light.Show(on);
                break;
            default:
                // Not made yet: their switches cannot be used.
                break;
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
        foreach (var (word, go) in new (string, Action)[] { ("from the rise", FromRise), ("at the silo", AtSilo), ("at the hatch", AtHatch), ("walk down", WalkDown) })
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
    private void WhenThere(Action go)
    {
        if (!viewport.Disable3D)
        {
            go();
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
        waiting = new Label { Text = "Making the place…", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        waiting.SetAnchorsAndOffsetsPreset(LayoutPreset.HcenterWide, LayoutPresetMode.Minsize, 12);
        viewport.AddChild(waiting);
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
    }
}
