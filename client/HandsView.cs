using System.Globalization;
using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Camera;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The bench's view of the detailed carbine in the hands of the game's figure, on the game's own ground, a trial and not
/// approved. The camera begins where the match's is, behind the figure; the left mouse button goes round it, the wheel
/// comes nearer, down to the hands, and a button goes back. The figure holds the carbine at rest, ready or aiming, stands
/// or walks in a circle, by day, at dusk or at any hour between, with the carbine as used as the slider says.
/// </summary>
/// <remarks>
/// Opened by the bench's button In hands, or by <c>--bench=hands</c>. With it can be given:
/// <list type="bullet">
/// <item><c>--hands-picture=&lt;path&gt;</c>: saves the 3D view as a PNG and quits; the exit code is 1, and a line says
/// why, when it could not be saved.</item>
/// <item><c>--hands-pose=&lt;AtRest, Ready or Aiming&gt;</c>, <c>--hands-time=&lt;HH:MM&gt;</c>, <c>--hands-walk</c>, and
/// <c>--hands-condition=&lt;0 to 1&gt;</c>: what it starts with.</item>
/// <item><c>--hands-view=&lt;round,up,distance&gt;</c>: where the camera starts, in degrees from behind the figure and
/// from level, and in metres.</item>
/// <item><c>--hands-album=&lt;folder&gt;</c> and <c>--hands-measure</c>: pictures and figures without anybody at the
/// bench; see <see cref="HandsAlbum"/>.</item>
/// </list>
/// </remarks>
public partial class HandsView : VBoxContainer
{
    private const string PictureOption = "--hands-picture=";
    private const string AlbumOption = "--hands-album=";
    private const string MeasureOption = "--hands-measure";
    private const string PoseOption = "--hands-pose=";
    private const string TimeOption = "--hands-time=";
    private const string WalkOption = "--hands-walk";
    private const string ConditionOption = "--hands-condition=";
    private const string ViewOption = "--hands-view=";

    // The hours that have a button, and the slider's ends.
    private const string Day = "14:00";
    private const string Dusk = "17:05";
    private const int FirstMinute = 5 * 60;
    private const int LastMinute = 20 * 60;
    private const int MinutesADay = 24 * 60;

    // The walk: as fast as the match's creeping, to the left round a circle.
    private const float WalkSpeed = 1.5f;
    private const float CircleMetres = 4f;
    private const float SpeedingUp = 2.5f;

    // The camera: from here and nearer it looks at the carbine, and at the match's distance as the match's does.
    private const float NearestMetres = 0.35f;
    private const float LooksAtCarbineMetres = 1.6f;
    private const float ZoomPerNotch = 1.12f;
    private const float SteepestDegrees = 85f;
    private const float LowestDegrees = -30f;
    private const float NearClipMetres = 0.05f;

    private static readonly (HoldPose Pose, string Word)[] Poses =
        [(HoldPose.AtRest, "at rest"), (HoldPose.Ready, "ready"), (HoldPose.Aiming, "aiming")];

    private readonly bool scripted;
    private readonly HandsCarbine carbine = new();
    private SubViewportContainer view = null!;
    private SubViewport viewport = null!;
    private Camera3D camera = null!;
    private HandsPlace? place;
    private Node3D figure = null!;
    private Node3D weapon = null!;
    private PlaceholderBody body = null!;
    private WeaponHands hands = null!;
    private WearSlider wearSlider = null!;
    private HSlider hour = null!;
    private Label hourShown = null!;
    private Label figures = null!;
    private Label waiting = null!;
    private FrameTime frameTime = null!;

    private bool walks;
    private float speed;
    private Vector3 feet;
    private double heading = HandsPlace.StartHeading;
    private bool ready;

    private double cameraRound;
    private double cameraUp = CameraRig.DefaultPitchDegrees;
    private double cameraDistance = CameraRig.DefaultDistanceMetres;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public HandsView()
        : this(false, null)
    {
    }

    /// <summary>A view of the carbine as used as <paramref name="worn"/>, or carried without it.</summary>
    /// <param name="scripted">Whether the command line opened it, whose options are then followed.</param>
    /// <param name="worn">How used the carbine was when a view was last closed.</param>
    internal HandsView(bool scripted, Wear? worn)
    {
        this.scripted = scripted;
        Worn = worn ?? new Wear(Wear.Marks[1].Condition, 1);
    }

    /// <summary>How used the carbine is, and which copy.</summary>
    internal Wear Worn { get; private set; }

    /// <summary>The figure's hold, for the album.</summary>
    internal WeaponHands Hands => hands;

    /// <summary>The time of a frame, for the album.</summary>
    internal (double Average, double Shortest) FrameMilliseconds => (frameTime.Milliseconds, frameTime.Shortest);

    /// <summary>How large the 3D view's picture is.</summary>
    internal Vector2I PictureSize => viewport.Size;

    public override void _Ready()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        viewport = new SubViewport { OwnWorld3D = true };
        AddChild(BuildLine());
        BuildView();
        ShowTime(Day);
        if (scripted)
        {
            FollowOptions(OS.GetCmdlineUserArgs());
        }

        _ = Begin();
    }

    /// <summary>Everything made for the view goes with it.</summary>
    public override void _ExitTree()
    {
        carbine.Dispose();
        place?.Dispose();
    }

    /// <summary>Puts the recipe's carbine in the hands, in place of the one before.</summary>
    internal void ShowCarbine(CarbineRecipe asked)
    {
        carbine.Build(weapon, asked, Worn);
        hands.Take(carbine);
        figures.Text = $"carbine: {carbine.Triangles.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ')} triangles";
    }

    /// <summary>Another pose, at once when the way there is not to be seen.</summary>
    internal void Hold(HoldPose pose, bool atOnce)
    {
        hands.Pose = pose;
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

    /// <summary>Puts the camera round the figure: degrees from behind it, degrees up from level, and metres away.</summary>
    internal void Look(double round, double up, double distance) => (cameraRound, cameraUp, cameraDistance) = (round, up, distance);

    /// <summary>The camera where the match has it.</summary>
    internal void LookAsPlayer() => Look(0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres);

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
        if (!ready || place is null)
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
        PlaceCamera(place);
    }

    /// <summary>
    /// The camera by the match's own rig from the match's distance; nearer it comes to go round the carbine, so that the
    /// hands stay in the middle.
    /// </summary>
    private void PlaceCamera(HandsPlace on)
    {
        double GroundAt(double x, double z) => on.OnGround(new Vector3((float)x, 0, (float)z)).Y is var y && float.IsNaN(y) ? double.NegativeInfinity : y;
        var pose = CameraRig.Pose(
            feet.X, feet.Y, feet.Z, heading, cameraRound, cameraUp, cameraDistance, GroundAt, CameraSettings.GroundClearanceMetres);
        var from = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
        var at = new Vector3((float)pose.LookX, (float)pose.LookY, (float)pose.LookZ);
        var near = 1 - (float)Mathf.SmoothStep(LooksAtCarbineMetres, CameraRig.DefaultDistanceMetres, cameraDistance);
        if (near > 0)
        {
            var middle = weapon.ToGlobal(HandShape.ToGodot((carbine.Grip + carbine.Support) / 2));
            from += near * (middle - feet);
            from.Y = Math.Max(from.Y, (float)(GroundAt(from.X, from.Z) + NearClipMetres * 2));
            at = at.Lerp(middle, near);
        }

        camera.LookAtFromPosition(from, at, Vector3.Up);
    }

    /// <summary>The ground first, and then the figure on it.</summary>
    private async Task Begin()
    {
        var tree = GetTree();
        var picture = Given(PictureOption);
        var album = Given(AlbumOption);
        var measures = Given(MeasureOption) is not null;
        try
        {
            if (!await place!.Prepare(figure, () => IsInstanceValid(this) && IsInsideTree()))
            {
                return;
            }

            feet = place.Start;
            figure.Visible = true;
            body.Ground = place.Ground;
            waiting.Visible = false;
            ready = true;
            if (picture is not null)
            {
                for (var i = 0; i < HandsAlbum.FramesToSettle; i++)
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }

                Save(picture);
                GD.Print($"bench: picture {picture}");
                EngineExit.Quit(tree, 0, "bench");
            }
            else if (album is not null)
            {
                await HandsAlbum.Draw(this, album);
                EngineExit.Quit(tree, 0, "bench");
            }
            else if (measures)
            {
                await HandsAlbum.Measure(this);
                EngineExit.Quit(tree, 0, "bench");
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"bench: the carbine in hands could not be shown: {e.GetType().Name}: {e.Message}");
            if (IsInstanceValid(this))
            {
                waiting.Text = $"It could not be shown: {e.Message}";
            }

            if (picture is not null || album is not null || measures)
            {
                EngineExit.Quit(tree, 1, "bench");
            }
        }
    }

    private string? Given(string option) => scripted
        ? OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..]
        : null;

    private void FollowOptions(string[] args)
    {
        try
        {
            if (Given(PoseOption) is { } pose)
            {
                Hold(Enum.Parse<HoldPose>(pose, ignoreCase: true), atOnce: true);
            }

            if (Given(TimeOption) is { } time)
            {
                ShowTime(time);
            }

            if (Given(ConditionOption) is { } used)
            {
                Worn = Worn with { Condition = Math.Clamp(float.Parse(used, CultureInfo.InvariantCulture), 0, 1) };
            }

            if (Given(ViewOption)?.Split(',').Select(n => double.Parse(n, CultureInfo.InvariantCulture)).ToArray() is [var round, var up, var distance])
            {
                Look(round, up, distance);
            }

            Walk(args.Contains(WalkOption));
        }
        catch (Exception e) when (e is FormatException or ArgumentException or OverflowException or IndexOutOfRangeException)
        {
            GD.PrintErr($"bench: an option of the carbine in hands could not be read, and is the usual one: {e.Message}");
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
        lines.AddThemeConstantOverride("separation", 8);
        margin.AddChild(lines);

        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", 8);
        var group = new ButtonGroup();
        foreach (var (pose, word) in Poses)
        {
            var button = NewChoice(word, group, () => hands.Pose = pose);
            poseButtons.Add(button);
            choices.AddChild(button);
        }

        poseButtons[0].SetPressedNoSignal(true);
        choices.AddChild(new VSeparator());
        var steps = new ButtonGroup();
        standButton = NewChoice("stand", steps, () => walks = false);
        walkButton = NewChoice("walk", steps, () => walks = true);
        standButton.SetPressedNoSignal(true);
        choices.AddChild(standButton);
        choices.AddChild(walkButton);
        choices.AddChild(new VSeparator());
        var back = new Button { Text = "as a player sees it" };
        back.Pressed += LookAsPlayer;
        choices.AddChild(back);
        lines.AddChild(choices);

        var time = new HBoxContainer();
        time.AddThemeConstantOverride("separation", 12);
        foreach (var (word, face) in new[] { ("day", Day), ("dusk", Dusk) })
        {
            var button = new Button { Text = word };
            button.Pressed += () => ShowTime(face);
            time.AddChild(button);
        }

        hour = new HSlider
        {
            MinValue = FirstMinute, MaxValue = LastMinute, Step = 5, CustomMinimumSize = new Vector2(360, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        hour.ValueChanged += ShowHour;
        time.AddChild(hour);
        hourShown = new Label();
        time.AddChild(hourShown);
        lines.AddChild(time);

        wearSlider = new WearSlider(Worn);
        wearSlider.Changed += worn =>
        {
            Worn = worn;
            carbine.Show(worn);
        };
        lines.AddChild(wearSlider);
        figures = new Label();
        lines.AddChild(figures);
        frameTime = new FrameTime(viewport);
        lines.AddChild(frameTime);
        lines.AddChild(new Label
        {
            Text = "Drag goes round, the wheel comes nearer, a double click goes back to the player's place.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        return margin;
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

    private readonly List<Button> poseButtons = [];
    private Button standButton = null!;
    private Button walkButton = null!;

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

        place = new HandsPlace(viewport);
        camera = new Camera3D { Near = NearClipMetres };
        viewport.AddChild(camera);
        figure = new Node3D { Visible = false };
        viewport.AddChild(figure);
        body = new PlaceholderBody();
        figure.AddChild(body);
        weapon = new Node3D { TopLevel = true };
        figure.AddChild(weapon);
        hands = WeaponHands.AddTo(body, weapon);

        waiting = new Label { Text = "Baking the ground…" };
        waiting.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        viewport.AddChild(waiting);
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
                LookAsPlayer();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } wheel:
                Zoom(-Notches(wheel));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } wheel:
                Zoom(Notches(wheel));
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                cameraRound = Mathf.Wrap(cameraRound + (motion.Relative.X * CameraSettings.MouseDegreesPerPixel), -180, 180);
                cameraUp = Math.Clamp(cameraUp + (motion.Relative.Y * CameraSettings.MouseDegreesPerPixel), LowestDegrees, SteepestDegrees);
                break;
            default:
                return;
        }

        view.AcceptEvent();
    }

    /// <summary>A wheel's step in notches; a fine wheel gives parts of one.</summary>
    private static float Notches(InputEventMouseButton wheel) => wheel.Factor > 0 ? wheel.Factor : 1f;

    private void Zoom(float notches) => cameraDistance = Math.Clamp(
        cameraDistance * MathF.Pow(ZoomPerNotch, notches), NearestMetres, CameraSettings.MaxDistanceMetres);
}
