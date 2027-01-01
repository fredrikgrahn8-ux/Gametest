using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of the detailed carbine in the hands of the game's figure, on the game's own ground, a trial and not
/// approved. The carbine is mixed with the same lists as in the target's own view (<see cref="MixPickers"/>). The camera begins
/// before the figure; buttons take it there, to where the match's is, behind the figure, or a little over its right shoulder. The left
/// mouse button goes round it, and the wheel comes nearer, down to the hands (<see cref="HandsCamera"/>). The figure holds the carbine
/// at rest, ready or aiming, stands or walks in a circle, by day, at dusk or at any hour between, with the carbine as used as the slider
/// says. Another carbine is worked out beside, one at a time, so that the picture goes on: first it is seen, and then the hands
/// close on it.
/// </summary>
/// <remarks>
/// Opened by the bench's button In hands, or by <c>--bench=hands</c>. With it can be given:
/// <list type="bullet">
/// <item><c>--hands-picture=&lt;path&gt;</c>: saves the 3D view as a PNG and quits; the exit code is 1, and a line says
/// why, when it could not be saved.</item>
/// <item><c>--hands-pose=&lt;AtRest, Ready or Aiming&gt;</c>, <c>--hands-time=&lt;HH:MM&gt;</c>, <c>--hands-walk</c>, and
/// <c>--hands-condition=&lt;0 to 1&gt;</c>: what it starts with.</item>
/// <item><c>--hands-mix=&lt;a line&gt;</c>: the carbine, as <see cref="Gametest.Generators.CarbineLine.Read"/> takes it, such as <c>heavy</c>.</item>
/// <item><c>--hands-figure=&lt;today, woman or man&gt;</c>: who holds it. Today's figure is there until another is chosen.</item>
/// <item><c>--hands-view=&lt;round,up,distance&gt;</c>: where the camera starts, in degrees from behind the figure and
/// from level, and in metres; or <c>player</c> or <c>shoulder</c>.</item>
/// <item><c>--hands-album=&lt;folder&gt;</c>, <c>--hands-check</c> and <c>--hands-measure</c>: pictures and figures without anybody at the
/// bench; see <see cref="HandsAlbum"/>.</item>
/// </list>
/// What cannot be read is told in the log, and the usual is shown; but then no picture is saved, and the exit code is 1.
/// </remarks>
public partial class HandsView : VBoxContainer
{
    // The hours that have a button, and the slider's ends.
    internal const string Day = "14:00";
    internal const string Dusk = "17:05";
    private const int FirstMinute = 5 * 60;
    private const int LastMinute = 20 * 60;
    private const int MinutesADay = 24 * 60;

    // The walk: as fast as the match's creeping, to the left round a circle.
    private const float WalkSpeed = 1.5f;
    private const float CircleMetres = 4f;
    private const float SpeedingUp = 2.5f;

    private static readonly (HoldPose Pose, string Word)[] Poses =
        [(HoldPose.AtRest, "at rest"), (HoldPose.Ready, "ready"), (HoldPose.Aiming, "aiming")];

    private readonly HandsOptions options = new();
    private readonly HandsCarbine carbine = new();
    private readonly HandsCamera camera = new();
    private readonly List<Button> poseButtons = [];
    private Button standButton = null!;
    private Button walkButton = null!;
    private MixPickers pickers = null!;
    private MixLine mixLine = null!;
    private WearSlider wearSlider = null!;
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private HandsPlace? place;
    private Node3D figure = null!;
    private Node3D weapon = null!;
    private PlaceholderBody body = null!;
    private WeaponHands? hands;
    private HSlider hour = null!;
    private Label hourShown = null!;
    private Label figures = null!;
    private Label waiting = null!;
    private FrameTime frameTime = null!;

    private Figure who = Figure.Today;
    private Outfit outfit = Outfit.Undersuit;
    private WornSuit? worn;
    private bool stands;
    private bool walks;
    private float speed;
    private Vector3 feet;
    private double heading = HandsPlace.StartHeading;

    // The ground is there; the first weapon is held on it; and the figure has been posed there once. And why the place or the weapon that was last
    // asked for could not be shown.
    private bool grounded;
    private bool ready;
    private bool posed;
    private string? placeWrong;
    private string? weaponWrong;

    // Whether another carbine is asked for than the one that is worked out or shown, whether one is being worked out, and when the hands
    // have closed on the last.
    private bool stale;
    private bool working;
    private Task settled = Task.CompletedTask;

    private CarbineRecipe recipe = CarbineBench.Middle();
    private CarbineMix mix = CarbineMix.Of(CarbineLibrary.Examples[0]);
    private Wear wear = new(Wear.Marks[1].Condition, 1);

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public HandsView()
        : this(false, null)
    {
    }

    /// <summary>A view of the carbine as it was left, or of the standard, carried.</summary>
    /// <param name="scripted">Whether the command line opened it, whose options are then followed.</param>
    /// <param name="left">What the carbine was made of and how used it was when a view was last closed.</param>
    internal HandsView(bool scripted, (CarbineMix Mix, Wear Wear)? left)
    {
        (mix, wear) = left ?? (mix, wear);
        if (scripted)
        {
            options = HandsOptions.Read(OS.GetCmdlineUserArgs(), wear);
            (mix, wear) = (options.Line?.Mix ?? mix, options.Wear);
        }

        // The figure here takes a weapon in both hands, so one for one hand is let go and the standard carbine is shown. The target's view takes over what was shown here: whoever goes back to it finds the carbine there, not what they had built.
        if (mix.Frame.Handling.IsOneHanded)
        {
            mix = CarbineMix.Of(CarbineLibrary.Examples[0]);
        }
    }

    /// <summary>Another weapon is shown.</summary>
    internal event Action? WeaponSwitched;

    /// <summary>The weapon that is shown.</summary>
    internal WeaponFrame Shown => mix.Frame;

    /// <summary>The feed of the weapon that is shown.</summary>
    internal CarbinePart ShownFeed => mix.Parts[CarbineSlot.Feed];

    /// <summary>What the carbine is made of, how used it is, and which copy.</summary>
    internal (CarbineMix Mix, Wear Wear) Left => (mix, wear);

    /// <summary>The measures that the command line asks for, or null: the bench's sliders are to stand on them.</summary>
    internal CarbineRecipe? AskedRecipe => options.Line?.Recipe;

    /// <summary>The figure's hold, for the album.</summary>
    internal WeaponHands Hands => hands!;

    /// <summary>Done when the carbine that is asked for is shown and held; it fails when that could not be done.</summary>
    internal Task Settled => settled;

    /// <summary>The time of a frame, for the album.</summary>
    internal (double Average, double Shortest) FrameMilliseconds => (frameTime.Milliseconds, frameTime.Shortest);

    /// <summary>How large the 3D view's picture is.</summary>
    internal Vector2I PictureSize => viewport.Size;

    public override void _Ready()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        // Without its world until there is something to see in it.
        viewport = new SubViewport { OwnWorld3D = true, Disable3D = true };
        var line = BuildLine();
        AddChild(line);
        BuildView();
        who = options.Who;
        FigureChoice.Write(view, who, outfit, Show, Dress);
        try
        {
            BuildFigure();
        }
        catch (Exception e)
        {
            // Another body than the one that this is made for. The view then says so, and has nothing that can be used.
            line.Visible = false;
            Fail(e, GetTree());
            return;
        }

        ShowTime(options.Time ?? Day);
        Hold(options.Pose, atOnce: true);
        Walk(options.Walks);
        if (options.View is [var round, var up, var distance])
        {
            Camera.Look(round, up, distance);
        }
        else if (options.OverShoulder)
        {
            Camera.Shoulder();
        }
        else if (options.AsPlayer)
        {
            Camera.AsPlayer();
        }

        _ = Begin();
    }

    /// <summary>Everything made for the view goes with it.</summary>
    public override void _ExitTree()
    {
        carbine.Dispose();
        place?.Dispose();
    }

    /// <summary>Puts the carbine in these measures in the hands, in place of the one before; see <see cref="Settled"/>.</summary>
    internal void ShowCarbine(CarbineRecipe asked)
    {
        recipe = asked;
        SayMix();
        if (hands is null)
        {
            return;
        }

        stale = true;
        if (!working)
        {
            settled = Work();
        }
    }

    /// <summary>Another figure in the place of this one, which stands, walks and holds as it did.</summary>
    internal void Show(Figure asked)
    {
        if (asked == who || hands is null)
        {
            return;
        }

        who = asked;
        var pose = hands.Pose;
        body.Free();
        ready = false;
        figure.Visible = false;
        try
        {
            MakeBody();
        }
        catch (Exception e)
        {
            Fail(e, GetTree());
            return;
        }

        Hold(pose, atOnce: true);
        // One that is being worked out goes to these hands when it is done.
        if (!working && carbine.Held is { } held)
        {
            settled = Close(held);
        }
    }

    /// <summary>Lets the new hands close on the weapon that is there.</summary>
    private async Task Close(HeldForm held)
    {
        try
        {
            await hands!.Take(held);
        }
        catch (Exception e)
        {
            weaponWrong = Reason(e);
            Tell();
            throw;
        }

        Begun();
    }

    /// <summary>Another mix. A new finish alone is only painted on.</summary>
    internal void Use(CarbineMix asked)
    {
        var sameWeapon = asked.Frame == mix.Frame;
        var sameParts = sameWeapon && asked.Parts.All.SequenceEqual(mix.Parts.All);
        var sameSliders = sameWeapon && asked.Parts.Feeding.KeepsItsLength == mix.Parts.Feeding.KeepsItsLength;
        mix = asked;
        pickers.Show(mix);
        if (!sameSliders)
        {
            WeaponSwitched?.Invoke();
        }

        // What is shown may be older than what was asked for last, if that could not be made.
        if (sameParts && !working && weaponWrong is null && carbine.Form is not null)
        {
            carbine.Paint(recipe, mix);
            SayMix();
        }
        else
        {
            ShowCarbine(recipe);
        }
    }

    /// <summary>The carbine as used as this, or another copy. Nothing is built again.</summary>
    private void Use(Wear asked)
    {
        wear = asked;
        wearSlider.Show(wear);
        carbine.Show(wear);
        SayMix();
    }

    /// <summary>
    /// Shows the carbine that is asked for and lets the hands close on it. One that cannot be shown is told of, and the next is tried as if it
    /// were the first.
    /// </summary>
    private async Task Work()
    {
        try
        {
            // The task within the task is the hands', and meanwhile another carbine can be asked for.
            var closing = await Make();
            await closing;
        }
        catch (Exception e)
        {
            // That parts cannot be together is no fault of the program's.
            weaponWrong = e is CannotBeMadeException ? $"This cannot be made: {e.Message}." : Reason(e);
            Tell();
            throw;
        }

        Begun();
    }

    /// <summary>
    /// Works out the carbine and puts it in the hands, and again for as long as another has been asked for meanwhile. One at a time: each is
    /// seen, however fast a slider is drawn, and none that is overtaken waits in a row. What it gives is done when the hands have closed.
    /// </summary>
    private async Task<Task> Make()
    {
        working = true;
        var closing = Task.CompletedTask;
        try
        {
            while (stale)
            {
                stale = false;
                var (measures, parts) = (recipe, mix);
                (WornForm Form, HeldForm Held) made;
                try
                {
                    made = await Task.Run(() => HandsCarbine.WorkOut(measures, parts));
                }
                catch (Exception) when (IsOvertaken())
                {
                    // It is overtaken already, and what was asked for since may do.
                    continue;
                }

                if (!IsInstanceValid(this) || !IsInsideTree())
                {
                    return Task.CompletedTask;
                }

                carbine.Put(weapon, made, wear);
                figures.Text = $"{carbine.Triangles.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ')} triangles";
                weaponWrong = null;
                Tell();
                closing = hands!.Take(made.Held);
            }
        }
        finally
        {
            working = false;
        }

        return closing;
    }

    /// <summary>Whether another has been asked for since the one that is worked on. It is asked between two waits, and so it is not what it was a line before.</summary>
    private bool IsOvertaken() => stale;

    /// <summary>Lets the figure stand there when there is a ground for it and something in its hands, whichever comes last.</summary>
    private void Begun()
    {
        if (ready || !grounded || !IsInstanceValid(this) || !IsInsideTree() || hands?.Hold is null)
        {
            return;
        }

        // Another figure stands where the one before did.
        feet = stands ? feet : place!.Start;
        stands = true;
        figure.Visible = true;
        body.Ground = place!.Ground;
        ready = true;
    }

    /// <summary>Another pose, at once when the way there is not to be seen.</summary>
    internal void Hold(HoldPose pose, bool atOnce)
    {
        hands!.Pose = pose;
        if (atOnce)
        {
            hands.Hurry();
        }

        foreach (var (button, (named, _)) in poseButtons.Zip(Poses))
        {
            button.SetPressedNoSignal(named == pose);
        }
    }

    /// <summary>Stands or walks.</summary>
    internal void Walk(bool on)
    {
        walks = on;
        standButton.SetPressedNoSignal(!on);
        walkButton.SetPressedNoSignal(on);
    }

    /// <summary>The light of an hour written HH:MM.</summary>
    internal void ShowTime(string face)
    {
        var parts = face.Split(':');
        hour.Value = (int.Parse(parts[0], CultureInfo.InvariantCulture) * 60) + int.Parse(parts[1], CultureInfo.InvariantCulture);
        ShowHour(hour.Value);
    }

    /// <summary>The camera, for the album.</summary>
    internal HandsCamera Camera => camera;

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

    public override void _Process(double delta)
    {
        if (!ready || place is null || hands is null || carbine.Held is not { } held)
        {
            return;
        }

        // The body picks its movement from the speed, so it stops walking when it stands.
        speed = Mathf.MoveToward(speed, walks ? WalkSpeed : 0, SpeedingUp * (float)delta);
        heading = Mathf.Wrap(heading - Mathf.RadToDeg(speed * delta / CircleMetres), 0, 360);
        var (sin, cos) = Math.SinCos(Mathf.DegToRad(heading));
        feet = place.OnGround(feet + (new Vector3((float)sin, 0, (float)-cos) * speed * (float)delta));
        figure.Position = feet;
        figure.Rotation = new Vector3(0, (float)-Mathf.DegToRad(heading), 0);
        body.ShownSpeed = speed;
        hands.Walking = speed / WalkSpeed;
        camera.Place(
            feet, heading, weapon.ToGlobal(HandShape.ToGodot((held.Grip + held.Support) / 2)), GroundAt, hands.RoomRound, delta);
        place.DrawFinest(camera.Node.Position.DistanceTo(feet));
        if (viewport.Disable3D)
        {
            // Not in the first frame: the body is posed after this, and only then is the weapon where the camera is to look.
            viewport.Disable3D = !posed;
            posed = true;
            Tell();
        }
    }

    private double GroundAt(double x, double z) =>
        place!.OnGround(new Vector3((float)x, 0, (float)z)).Y is var y && float.IsNaN(y) ? double.NegativeInfinity : y;

    /// <summary>The ground first, and then the figure on it.</summary>
    private async Task Begin()
    {
        var tree = GetTree();
        try
        {
            if (options.Wrong is { } wrong)
            {
                GD.PrintErr($"bench: what the command line asks to see could not be read, and is the usual: {wrong}");
                if (options.Ends)
                {
                    EngineExit.Quit(tree, 1, "bench");
                    return;
                }
            }

            if (!await place!.Prepare(figure, () => IsInstanceValid(this) && IsInsideTree()))
            {
                return;
            }

            grounded = true;
            Tell();
            Begun();
            while (options.Ends && viewport.Disable3D)
            {
                if (settled.IsFaulted)
                {
                    await settled;
                }

                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            if (options.Picture is { } picture)
            {
                for (var i = 0; i < HandsAlbum.FramesToSettle; i++)
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }

                Save(picture);
                GD.Print($"bench: picture {picture}");
                EngineExit.Quit(tree, 0, "bench");
            }
            else if (options.Album is { } album)
            {
                await HandsAlbum.Draw(this, album);
                EngineExit.Quit(tree, 0, "bench");
            }
            else if (options.Checks)
            {
                await HandsAlbum.Check(this);
                EngineExit.Quit(tree, 0, "bench");
            }
            else if (options.Measures)
            {
                await HandsAlbum.Measure(this);
                EngineExit.Quit(tree, 0, "bench");
            }
        }
        catch (Exception e)
        {
            Fail(e, tree);
        }
    }

    /// <summary>Says why nothing is shown, and ends the run when nobody sits at the bench.</summary>
    private void Fail(Exception e, SceneTree tree)
    {
        placeWrong = weaponWrong is null ? Reason(e) : null;
        Tell();
        if (options.Ends)
        {
            EngineExit.Quit(tree, 1, "bench");
        }
    }

    private static string Reason(Exception e)
    {
        GD.PrintErr($"bench: the carbine in hands could not be shown: {e.GetType().Name}: {e.Message}");
        return $"It could not be shown: {e.Message}";
    }

    /// <summary>Tells over the picture what went wrong, or what is waited for; and nothing when the figure is seen.</summary>
    private void Tell()
    {
        if (IsInstanceValid(this))
        {
            waiting.Text = placeWrong ?? weaponWrong ?? (!viewport.Disable3D ? "" : grounded ? "Making the weapon…" : "Baking the ground…");
            waiting.Visible = waiting.Text.Length > 0;
            // The line is of what was asked for, and not of what is still shown.
            mixLine.Offer(weaponWrong is null, weaponWrong ?? "");
        }
    }

    /// <summary>The line to write down, of what is asked for.</summary>
    private void SayMix() => mixLine.Text = new CarbineLine(mix, recipe, wear.Condition, wear.Seed).Write();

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
        pickers = new MixPickers(mix, () => recipe, CarbineLibrary.Frames);
        pickers.Picked += Use;
        pickers.Surprised += () =>
        {
            // As in the target's own view: another copy too.
            Use(wear with { Seed = (wear.Seed + 1) & 0xffff });
            Use(MixPickers.Another(mix, recipe));
        };
        lines.AddChild(pickers);
        mixLine = new MixLine();
        lines.AddChild(mixLine);

        // In rows as wide as the window lets them be: the game starts in one of 1152 x 648.
        var rows = new HFlowContainer();
        rows.AddThemeConstantOverride("h_separation", 20);
        rows.AddThemeConstantOverride("v_separation", 6);
        lines.AddChild(rows);

        var choices = NewGroup(rows);
        var group = new ButtonGroup();
        foreach (var (pose, word) in Poses)
        {
            var button = NewChoice(word, group, () => hands!.Pose = pose);
            poseButtons.Add(button);
            choices.AddChild(button);
        }

        choices.AddChild(new VSeparator());
        var steps = new ButtonGroup();
        standButton = NewChoice("stand", steps, () => walks = false);
        walkButton = NewChoice("walk", steps, () => walks = true);
        standButton.SetPressedNoSignal(true);
        choices.AddChild(standButton);
        choices.AddChild(walkButton);
        var time = NewGroup(rows);
        foreach (var (word, face) in new[] { ("day", Day), ("dusk", Dusk) })
        {
            var button = new Button { Text = word, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            button.Pressed += () => ShowTime(face);
            time.AddChild(button);
        }

        hour = new HSlider
        {
            MinValue = FirstMinute, MaxValue = LastMinute, Step = 5, CustomMinimumSize = new Vector2(150, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        hour.ValueChanged += ShowHour;
        time.AddChild(hour);
        hourShown = new Label();
        time.AddChild(hourShown);
        var looks = NewGroup(rows);
        foreach (var (word, look) in new (string, Action)[]
                 {
                     ("from the front", camera.Front), ("as a player sees it", camera.AsPlayer), ("over the shoulder", camera.Shoulder),
                 })
        {
            var place = new Button { Text = word };
            place.Pressed += look;
            looks.AddChild(place);
        }

        wearSlider = new WearSlider(wear);
        wearSlider.Changed += Use;
        lines.AddChild(wearSlider);

        return margin;
    }

    private static HBoxContainer NewGroup(Container rows)
    {
        var group = new HBoxContainer();
        group.AddThemeConstantOverride("separation", 8);
        rows.AddChild(group);
        return group;
    }

    private static Button NewChoice(string word, ButtonGroup group, Action chosen)
    {
        var button = new Button { Text = word, ToggleMode = true, ButtonGroup = group };
        button.Toggled += on =>
        {
            if (on)
            {
                chosen();
            }
        };
        return button;
    }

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
        view.AddChild(viewport);
        viewport.AddChild(camera.Node);

        figures = new Label();
        frameTime = new FrameTime(viewport);
        PictureNotes.Write(view, "Drag goes round, the wheel comes nearer, a double click goes back.", figures, frameTime);

        waiting = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        waiting.SetAnchorsAndOffsetsPreset(LayoutPreset.HcenterWide, LayoutPresetMode.Minsize, 12);
        viewport.AddChild(waiting);
        Tell();
    }

    /// <summary>The place, and the figure in its suit with hands that can hold.</summary>
    private void BuildFigure()
    {
        place = new HandsPlace(viewport);
        figure = new Node3D { Visible = false };
        viewport.AddChild(figure);
        weapon = new Node3D { TopLevel = true };
        MakeBody();
        figure.AddChild(weapon);
    }

    private void MakeBody()
    {
        body = new PlaceholderBody { Who = who };
        figure.AddChild(body);
        WorkSuit.Dress(body);
        worn = outfit.PutOn(body, null);
        hands = WeaponHands.AddTo(body, weapon);
    }

    private void Dress(Outfit asked)
    {
        outfit = asked;
        worn = body is null ? null : asked.PutOn(body, worn);
    }

    private void ShowHour(double minutes)
    {
        var whole = (int)Math.Round(minutes);
        hourShown.Text = string.Create(CultureInfo.InvariantCulture, $"{whole / 60:00}:{whole % 60:00}");
        place?.ShowTime((uint)(whole * (long)DayClock.DayLengthMs / MinutesADay));
    }

    private void OnInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }:
                camera.Back();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } wheel:
                camera.Zoom(-Notches(wheel));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } wheel:
                camera.Zoom(Notches(wheel));
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                camera.Drag(motion.Relative);
                break;
            default:
                return;
        }

        view.AcceptEvent();
    }

    /// <summary>A wheel's step in notches; a fine wheel gives parts of one.</summary>
    private static float Notches(InputEventMouseButton wheel) => wheel.Factor > 0 ? wheel.Factor : 1f;
}
