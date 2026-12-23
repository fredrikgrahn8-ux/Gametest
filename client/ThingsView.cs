using System.Globalization;
using Gametest.Generators;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of what stands on the ground: a crate, two of them stacked, a heavy crate and the harvester's silo in their
/// finished forms (<see cref="CrateForm"/>, <see cref="SiloForm"/>), in real materials and as worn as a slider says; and today's plain
/// boxes to hold them against. A trial and not approved: nothing of it is in the match. The game's figure stands beside for
/// scale, in its work suit (<see cref="WorkSuit"/>). The camera starts at a standing player's eyes; the left mouse button goes round, the wheel comes nearer to what
/// is under the pointer, and a double click goes back. No key is used.
/// </summary>
/// <remarks>
/// Opened by the bench's button Things, or by <c>--bench=things</c>. With it can be given:
/// <list type="bullet">
/// <item><c>--things-thing=&lt;crate, stack, heavy, silo or today&gt;</c>, <c>--things-state=&lt;closed, casing-open, lock-open, lock-broken,
/// vessel-free or vessel-gone&gt;</c>, <c>--things-condition=&lt;0 to 1&gt;</c>, <c>--things-seed=&lt;0 to 65535&gt;</c>: what it starts with.</item>
/// <item><c>--things-album=&lt;folder&gt;</c>, with <c>--things-measure</c> and <c>--things-list=&lt;file&gt;</c>: pictures and times without
/// anybody at the bench; see <see cref="ThingsAlbum"/>.</item>
/// </list>
/// Each form is worked out beside the frames that are drawn, and the one before stands until it is done.
/// </remarks>
public partial class ThingsView : VBoxContainer
{
    private const string AlbumOption = "--things-album=";
    private const string ThingOption = "--things-thing=";
    private const string StateOption = "--things-state=";
    private const string ConditionOption = "--things-condition=";
    private const string SeedOption = "--things-seed=";

    /// <summary>A standing player's eyes, in metres over the ground.</summary>
    internal const float EyeMetres = 1.65f;

    // The match's camera sees so much, from top to bottom: then a thing at ten metres is as big here as there.
    private const float FieldOfViewDegrees = 75f;
    private const float NearClipMetres = 0.03f;
    private const float FarMetres = 4_000f;

    private const float RadiansPerPixel = 0.006f;
    private const float LowestPitch = -0.5f;
    private const float SteepestPitch = 1.5f;
    private const float ZoomPerNotch = 1.14f;
    private const float NearestMetres = 0.14f;
    private const float FurthestMetres = 60f;

    // Nearer than this its edges are smoothed in a cheaper way.
    private const float CloseMetres = 3f;

    // How near the ground the camera comes.
    private const float OverGround = 0.06f;

    private static readonly (string Word, float Metres)[] Distances = [("as one stands at it", 0), ("10 m", 10), ("30 m", 30)];
    private static readonly (string Word, uint Hour, uint Minute)[] Hours = [("day", 15, 0), ("low sun", 16, 50)];

    private readonly bool scripted;
    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly IReadOnlyList<Shader> shaders = ThingSurfaces.Shaders();
    private readonly List<ThingSurfaces> surfaces = [];
    private readonly Dictionary<string, Button> choices = [];
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private Camera3D camera = null!;
    private ThingsPlace? place;
    private Node3D figure = null!;
    private Node3D? shown;
    private OptionButton things = null!;
    private HFlowContainer states = null!;
    private WearSlider wearSlider = null!;
    private Label figures = null!;
    private FrameTime frameTime = null!;
    // What was asked for last, which may be on its way; its giving up; whether the camera goes to it; and whose turn it is to work.
    private (ThingChoice Thing, SiloState State) asked = (ThingsShown.All[0], SiloState.Closed);
    private CancellationTokenSource? wanted;
    private bool goesThere;
    private readonly SemaphoreSlim working = new(1);

    private Vector3 pivot;
    private float yaw;
    private float pitch;
    private float distance;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public ThingsView()
        : this(false, null)
    {
    }

    /// <summary>A view of the things, as used as <paramref name="worn"/>, or carried without it.</summary>
    /// <param name="scripted">Whether the command line opened it, whose options are then followed.</param>
    /// <param name="worn">How used they were when a view was last closed.</param>
    internal ThingsView(bool scripted, Wear? worn)
    {
        this.scripted = scripted;
        Worn = worn ?? new Wear(Wear.Marks[1].Condition, 1);
    }

    /// <summary>How used the thing is, and which copy.</summary>
    internal Wear Worn { get; private set; }

    /// <summary>What is shown, once it is there.</summary>
    internal ThingChoice Thing { get; private set; } = ThingsShown.All[0];

    /// <summary>How far the job on the silo has come.</summary>
    internal SiloState State { get; private set; } = SiloState.Closed;

    /// <summary>The time of a frame, for the album.</summary>
    internal (double Average, double Shortest) FrameMilliseconds => (frameTime.Milliseconds, frameTime.Shortest);

    /// <summary>What the last form took, in words.</summary>
    internal string Figures => figures.Text;

    public override void _Ready()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        viewport = new SubViewport { OwnWorld3D = true };
        if (scripted)
        {
            FollowOptions();
        }

        AddChild(BuildLine());
        BuildView();
        ShowHour(0);
        if (scripted && Given(AlbumOption) is { } folder)
        {
            _ = ThingsAlbum.Draw(this, folder, GetTree());
        }
        else
        {
            _ = Show(asked.Thing, asked.State, goThere: true);
        }

        LookAsOneStands();
    }

    /// <summary>Everything made for the view goes with it.</summary>
    public override void _ExitTree()
    {
        GiveUp();
        DropShown();
        place?.Dispose();
        chance.Dispose();
        GC.KeepAlive(shaders);
    }

    /// <summary>
    /// Shows a thing, and the silo in a state, in place of the one before, which stands until this is worked out. Whatever is asked for
    /// meanwhile is shown instead: then this is given up as soon as it can be, and only one is ever worked on at a time.
    /// </summary>
    /// <param name="thing">What to show.</param>
    /// <param name="state">The silo's state.</param>
    /// <param name="goThere">Whether the camera then goes to where one stands at it; not before, or it would stand in the one before.</param>
    /// <returns>Null when it is shown or something else was asked for, and otherwise why it could not be.</returns>
    internal async Task<string?> Show(ThingChoice thing, SiloState state, bool goThere = false)
    {
        GiveUp();
        wanted = new CancellationTokenSource();
        var unwanted = wanted.Token;
        (asked, goesThere) = ((thing, state), goesThere || goThere);
        things.Select(ThingsShown.All.ToList().IndexOf(thing));
        states.Visible = thing.HasStates;
        foreach (var (name, one) in SiloState.Named)
        {
            choices[name].SetPressedNoSignal(one == state);
        }

        figures.Text = "being built ...";
        try
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var forms = await WorkedOut(thing, state, unwanted);
            var workedOut = clock.Elapsed.TotalMilliseconds;
            if (unwanted.IsCancellationRequested)
            {
                return null;
            }

            clock.Restart();
            Put(thing, state, forms);
            if (goesThere)
            {
                goesThere = false;
                LookAsOneStands();
            }

            figures.Text = forms.Length == 0
                ? "as the match draws them today"
                : string.Create(CultureInfo.InvariantCulture,
                    $"{thing.Places.Sum(p => forms[p.Form].Triangles)} triangles, {1000 * forms[0].Grid.Cell:F0} mm cells, {forms.Sum(f => f.Megabytes):F1} MB, ready in {workedOut:F0} + {clock.Elapsed.TotalMilliseconds:F0} ms");
            return null;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception e)
        {
            // One that was overtaken says nothing: what is shown now is another.
            if (unwanted.IsCancellationRequested)
            {
                return null;
            }

            var why = $"the {thing.Word} could not be shown: {e.GetType().Name}: {e.Message}";
            GD.PrintErr($"bench: {why}");
            figures.Text = $"It could not be shown: {e.Message}";
            return why;
        }
        finally
        {
            // Unless it has been overtaken: then the source is another's.
            if (!unwanted.IsCancellationRequested)
            {
                GiveUp();
            }
        }
    }

    /// <summary>What is still worked out is no longer wanted. It goes on asking its token, which says so also when the source is gone.</summary>
    private void GiveUp()
    {
        wanted?.Cancel();
        wanted?.Dispose();
        wanted = null;
    }

    /// <summary>The thing's forms, worked out beside the frames, after the one before has been finished or given up.</summary>
    private async Task<ThingForm[]> WorkedOut(ThingChoice thing, SiloState state, CancellationToken given)
    {
        await working.WaitAsync(given);
        try
        {
            return await Task.Run(() => thing.Forms.Select(f => f(state)).Select(f => new ThingForm(f.Parts, f.Worn, f.Scorched, given)).ToArray(), given);
        }
        finally
        {
            working.Release();
        }
    }

    /// <summary>Puts the forms on the ground in place of what stands there; if they cannot be made, that stays.</summary>
    private void Put(ThingChoice thing, SiloState state, ThingForm[] forms)
    {
        var made = new List<ThingSurfaces>();
        var one = new Node3D { Name = "Thing" };
        try
        {
            foreach (var form in forms)
            {
                made.Add(new ThingSurfaces(form, chance));
            }

            foreach (var ((form, at), i) in thing.Places.Select((p, i) => (p, i)))
            {
                var copy = new Node3D { Position = at };
                one.AddChild(copy);
                made[form].AddTo(copy, CopyOf(i), place!.Ground);
            }

            if (forms.Length == 0)
            {
                ThingsShown.AddToday(one);
            }
        }
        catch
        {
            one.Free();
            made.ForEach(m => m.Dispose());
            throw;
        }

        DropShown();
        (shown, Thing, State) = (one, thing, state);
        surfaces.AddRange(made);
        viewport.AddChild(one);
        var ahead = thing.Stand - thing.Figure;
        (figure.Position, figure.Rotation) = (thing.Figure, new Vector3(0, Mathf.Atan2(-ahead.X, -ahead.Z), 0));
        place!.Shade(thing.Half, thing.Shade, thing.Forms.Length > 0 && !thing.HasStates);
        // Under the hole, before the beam that catches most of it.
        place.Spatter(thing.HasStates && state.IsCut ? new Vector3(1.42f, 0.4f, 0.8f) : null);
    }

    /// <summary>Shows it as used as this. Nothing is built again.</summary>
    internal void Use(Wear worn)
    {
        Worn = worn;
        // What is shown, and not what may be on its way: that gets this wear when it comes.
        if (shown is null || surfaces.Count == 0)
        {
            return;
        }

        for (var i = 0; i < Thing.Places.Length; i++)
        {
            foreach (var instance in shown.GetChild(i).GetChildren().OfType<GeometryInstance3D>())
            {
                surfaces[Thing.Places[i].Form].Show(instance, CopyOf(i));
            }
        }
    }

    /// <summary>The light of one of the hours.</summary>
    internal void ShowHour(int which) =>
        place!.ShowTime(DayClock.DayLengthMs / (24 * 60) * ((Hours[which].Hour * 60) + Hours[which].Minute));

    /// <summary>One of the grounds.</summary>
    internal void ShowGround(int which) => place!.ShowGround(which);

    /// <summary>Puts the camera so many metres from a point, in degrees round from north towards east, and up from level.</summary>
    internal void Look(float round, float up, Vector3 at, float metres)
    {
        (yaw, pitch, pivot, distance) = (Mathf.DegToRad(round), Mathf.DegToRad(up), at, metres);
        PlaceCamera();
    }

    /// <summary>The camera at a player's eyes, this far along the ground from the thing's middle; 0 is where one stands to work on it.</summary>
    internal void LookAsOneStands(float metres = 0)
    {
        var along = metres > 0 ? metres : Thing.Stands;
        var at = metres > 0 ? Thing.LooksAt with { X = 0, Z = 0 } : Thing.LooksAt;
        var from = Mathf.DegToRad(Thing.From);
        var way = new Vector3(along * Mathf.Sin(from), EyeMetres, along * Mathf.Cos(from)) - at;
        Look(Mathf.RadToDeg(Mathf.Atan2(way.X, way.Z)), Mathf.RadToDeg(Mathf.Asin(way.Y / way.Length())), at, way.Length());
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

    // Two crates that stand on each other have not been used alike.
    private Wear CopyOf(int place) => Worn with { Seed = (Worn.Seed + (place * 101)) & 0xffff };

    private void DropShown()
    {
        shown?.Free();
        shown = null;
        foreach (var one in surfaces)
        {
            one.Dispose();
        }

        surfaces.Clear();
    }

    private string? Given(string option) => scripted
        ? OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..]
        : null;

    private void FollowOptions()
    {
        try
        {
            var used = Given(ConditionOption) is { } condition ? float.Parse(condition, CultureInfo.InvariantCulture) : Worn.Condition;
            if (!(used is >= 0 and <= 1))
            {
                throw new FormatException($"a condition is from 0 to 1, not {used}");
            }

            var seed = Given(SeedOption) is { } copy ? int.Parse(copy, CultureInfo.InvariantCulture) & 0xffff : Worn.Seed;
            (Worn, asked) = (new Wear(used, seed), (ThingOf(Given(ThingOption) ?? Thing.Key), StateOf(Given(StateOption) ?? SiloState.Named[0].Name)));
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            GD.PrintErr($"bench: an option of the things could not be read, and is the usual one: {e.Message}");
        }
    }

    /// <summary>The thing with this name on the command line.</summary>
    internal static ThingChoice ThingOf(string key) =>
        ThingsShown.All.FirstOrDefault(t => t.Key == key) ?? throw new FormatException($"there is no thing '{key}'");

    /// <summary>The silo's state with this name.</summary>
    internal static SiloState StateOf(string name) =>
        SiloState.Named.FirstOrDefault(n => n.Name == name).State ?? throw new FormatException($"the silo has no state '{name}'");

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

        // In rows as wide as the window lets them be; what belongs together stays together.
        var first = Row();
        things = new OptionButton();
        foreach (var thing in ThingsShown.All)
        {
            things.AddItem(thing.Word);
        }

        things.ItemSelected += index => _ = Show(ThingsShown.All[(int)index], asked.State, goThere: true);
        first.AddChild(things);
        var distances = Group(first);
        foreach (var (word, metres) in Distances)
        {
            var button = new Button { Text = word };
            button.Pressed += () => LookAsOneStands(metres);
            distances.AddChild(button);
        }

        AddChoices(Group(first), Hours.Select(h => h.Word), ShowHour);
        AddChoices(Group(first), ThingsPlace.GroundWords, ShowGround);

        states = Row();
        states.AddThemeConstantOverride("h_separation", 8);
        states.AddChild(new Label { Text = "the job" });
        AddChoices(states, SiloState.Named.Select(n => n.Name), i => _ = Show(asked.Thing, SiloState.Named[i].State));

        wearSlider = new WearSlider(Worn);
        wearSlider.Changed += Use;
        lines.AddChild(wearSlider);
        return margin;

        HFlowContainer Row()
        {
            var row = new HFlowContainer();
            row.AddThemeConstantOverride("h_separation", 20);
            row.AddThemeConstantOverride("v_separation", 6);
            lines.AddChild(row);
            return row;
        }

        static HBoxContainer Group(HFlowContainer row)
        {
            var group = new HBoxContainer();
            group.AddThemeConstantOverride("separation", 8);
            row.AddChild(group);
            return group;
        }
    }

    /// <summary>Buttons of which one is down, the first to begin with.</summary>
    private void AddChoices(Container row, IEnumerable<string> words, Action<int> chosen)
    {
        var group = new ButtonGroup();
        foreach (var (word, i) in words.Select((w, i) => (w, i)))
        {
            var button = new Button { Text = word.Replace('-', ' '), ToggleMode = true, ButtonGroup = group, ButtonPressed = i == 0 };
            button.Toggled += on =>
            {
                if (on)
                {
                    chosen(i);
                }
            };
            row.AddChild(button);
            choices[word] = button;
        }
    }

    private void BuildView()
    {
        view = new SubViewportContainer
        {
            Stretch = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        AddChild(view);
        view.GuiInput += OnInput;
        view.AddChild(viewport);
        figures = new Label();
        frameTime = new FrameTime(viewport);
        PictureNotes.Write(view, "Drag goes round, the wheel comes nearer to what is under the pointer, a double click goes back.", figures, frameTime);
        place = new ThingsPlace(viewport, chance);
        camera = new Camera3D { Fov = FieldOfViewDegrees, Near = NearClipMetres, Far = FarMetres };
        viewport.AddChild(camera);
        figure = new Node3D { Name = "Figure" };
        viewport.AddChild(figure);
        var body = new PlaceholderBody();
        figure.AddChild(body);
        try
        {
            WorkSuit.Dress(body);
            RelaxedHands.AddTo(body);
        }
        catch (InvalidOperationException e)
        {
            // It stands there for its height, which it has undressed too.
            GD.PrintErr($"bench: the figure beside the things is not dressed: {e.Message}");
        }
    }

    private void OnInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }:
                LookAsOneStands();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } wheel:
                Zoom(-Notches(wheel), wheel.Position);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } wheel:
                Zoom(Notches(wheel), wheel.Position);
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                yaw = Mathf.Wrap(yaw - (motion.Relative.X * RadiansPerPixel), -Mathf.Pi, Mathf.Pi);
                pitch = Math.Clamp(pitch + (motion.Relative.Y * RadiansPerPixel), LowestPitch, SteepestPitch);
                break;
            default:
                return;
        }

        view.AcceptEvent();
        PlaceCamera();
    }

    /// <summary>A wheel's step in notches; a fine wheel gives parts of one.</summary>
    private static float Notches(InputEventMouseButton wheel) => wheel.Factor > 0 ? wheel.Factor : 1f;

    /// <summary>
    /// Nearer or further, with what is under the pointer staying there: what the camera goes round moves with it, but not further
    /// from the thing than its own size.
    /// </summary>
    private void Zoom(float notches, Vector2 pointer)
    {
        var next = Math.Clamp(distance * MathF.Pow(ZoomPerNotch, notches), NearestMetres, FurthestMetres);
        var (from, ray) = (camera.ProjectRayOrigin(pointer), camera.ProjectRayNormal(pointer));
        var ahead = -camera.Basis.Z;
        var under = from + (ray * (distance / Math.Max(ray.Dot(ahead), 0.1f)));
        pivot += (under - pivot) * (1 - (next / distance));
        var half = new Vector3(Thing.Half.X, 0, Thing.Half.Y) + new Vector3(0.1f, 0, 0.1f);
        pivot = pivot.Clamp(-half with { Y = -0.02f }, half with { Y = Thing.HasStates || Thing.Forms.Length == 0 ? 6 : 0.7f });
        distance = next;
    }

    private void PlaceCamera()
    {
        var turn = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, -pitch);
        var at = pivot + (turn * new Vector3(0, 0, distance));
        place!.LookFrom(distance, (Thing.HasStates || Thing.Forms.Length == 0 ? 4 : 1.5f) + Math.Min(0.6f * distance, 5));
        // Two samples a pixel are for thin bars far off. Close by there are none, all of the picture is worn paint, and a filter over the
        // finished picture does as well in a third of the time.
        var close = distance < CloseMetres;
        viewport.Msaa3D = close ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X;
        viewport.ScreenSpaceAA = close ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled;
        camera.Transform = new Transform3D(turn, at with { Y = Math.Max(at.Y, OverGround) });
    }
}
