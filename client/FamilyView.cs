using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The library's examples side by side, however many there are: each in a view of its own, all turned the same way, seen from the same
/// distance and used as much, in as many columns as lets them be largest. Dragging turns them all, the wheel zooms, the right or the
/// middle button moves them, and a double click goes back. They are built one a frame, so that nothing stops meanwhile.
/// </summary>
internal sealed partial class FamilyView : Control
{
    private const float Margin = 1.08f;
    private const float Nearest = 0.25f;
    private const float Furthest = 1.5f;

    private readonly TargetScene scene;
    private readonly List<Seat> seats = [];
    private CarbineRecipe? recipe;
    private Wear wear = Wear.None;
    private int columns = 1;
    private int last = -1;
    private float yaw = TargetScene.StartYaw;
    private float pitch = TargetScene.StartPitch;
    private float zoom = 1f;
    private Vector2 aside;

    /// <summary>For Godot, which wants every node to have a constructor without parameters; it shows nothing.</summary>
    public FamilyView()
        : this(null!)
    {
    }

    public FamilyView(TargetScene scene)
    {
        this.scene = scene;
        ClipContents = true;
        Resized += Arrange;
    }

    /// <summary>Whether all the examples stand there as they are asked for.</summary>
    public bool IsBuilt => seats.Count > 0 && seats.All(s => s.Built == recipe);

    /// <summary>What the last frame took, in milliseconds, for the graphics card and for the processor: all the views together.</summary>
    public (double Graphics, double Processor) FrameMs => (seats.Sum(s => s.Stage.FrameMs.Graphics), seats.Sum(s => s.Stage.FrameMs.Processor));

    /// <summary>Shows the examples in a recipe's measures. What is there stays until the new one is built.</summary>
    public void Show(CarbineRecipe asked, Wear worn, bool daylight)
    {
        recipe = asked;
        if (seats.Count == 0)
        {
            foreach (var example in CarbineLibrary.Examples)
            {
                seats.Add(NewSeat(example));
            }
        }

        Use(worn);
        Light(daylight);
        Arrange();
    }

    public void Use(Wear worn)
    {
        wear = worn;
        foreach (var seat in seats.Where(s => s.Form is not null))
        {
            TargetScene.ShowWear(seat.Form!, wear);
        }
    }

    public void Light(bool daylight)
    {
        foreach (var seat in seats)
        {
            seat.Stage.Light(daylight);
        }
    }

    /// <summary>Builds one that is not as it is asked for.</summary>
    public override void _Process(double delta)
    {
        // From the one after the last, so that a slider that is dragged does not build the first one over and over.
        var waiting = Enumerable.Range(last + 1, seats.Count).Select(i => i % seats.Count).Where(i => seats[i].Built != recipe).ToList();
        if (waiting.Count == 0 || !IsVisibleInTree())
        {
            return;
        }

        last = waiting[0];
        var next = seats[last];

        var mix = CarbineMix.Of(next.Example);
        var why = mix.WhyNot(recipe!);
        var form = why is null ? WornForm.Of(recipe!, mix) : null;
        if (next.Form is { } old)
        {
            // Not to be left there if the new one cannot be added.
            next.Form = null;
            scene.Remove(old);
        }

        next.Built = recipe;
        next.Name.Text = why is null ? next.Example.Name : $"{next.Example.Name}: {why}";
        if (form is not null)
        {
            next.Form = scene.AddTarget(next.Stage.Held, form, wear);
            next.Points = TargetScene.Corners(form.Parts.Select(p => p.Mesh));
        }

        Arrange();
    }

    /// <summary>Lets go of the views' looks. The carbines are the scene's.</summary>
    public override void _ExitTree()
    {
        foreach (var seat in seats)
        {
            seat.Stage.Dispose();
        }

        seats.Clear();
    }

    /// <summary>All the views as one picture, as they stand.</summary>
    public Image Picture()
    {
        var picture = Image.CreateEmpty((int)Size.X, (int)Size.Y, false, Image.Format.Rgb8);
        foreach (var seat in seats)
        {
            using var view = seat.Stage.Viewport.GetTexture().GetImage();
            view.Convert(Image.Format.Rgb8);
            picture.BlitRect(view, new Rect2I(Vector2I.Zero, view.GetSize()), (Vector2I)seat.View.Position);
        }

        return picture;
    }

    private static Vector3 Middle(Seat seat) => TargetScene.Bounds(seat.Points).GetCenter();

    private Seat NewSeat(CarbineExample example)
    {
        var view = new SubViewportContainer { Stretch = true };
        AddChild(view);
        view.GuiInput += e => OnInput(view, e);
        var name = new Label { Text = $"{example.Name} is built ...", MouseFilter = MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        name.AddThemeColorOverride("font_color", new Color("#1e2226"));
        // Zoomed in, a carbine may be behind it.
        name.AddThemeColorOverride("font_outline_color", new Color("#c4ccd4"));
        name.AddThemeConstantOverride("outline_size", 6);
        view.AddChild(name);
        return new Seat(example, view, new TargetStage(scene, view), name);
    }

    private void OnInput(SubViewportContainer view, InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }:
                (yaw, pitch, zoom, aside) = (TargetScene.StartYaw, TargetScene.StartPitch, 1f, Vector2.Zero);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                zoom = Math.Clamp(zoom * TargetView.ZoomBy(wheel), Nearest, Furthest);
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0:
                (yaw, pitch) = TargetView.Turned(yaw, pitch, motion.Relative);
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & (MouseButtonMask.Right | MouseButtonMask.Middle)) != 0:
                // In heights of a view, and no further than to its edges.
                aside = (aside + motion.Relative / Math.Max(view.Size.Y, 1f)).Clamp(new Vector2(-1, -1), Vector2.One);
                break;
            default:
                return;
        }

        view.AcceptEvent();
        Place();
    }

    /// <summary>Gives each its place, row by row, and as many columns as lets the carbines be largest.</summary>
    private void Arrange()
    {
        var built = seats.Where(s => s.Form is not null).Select(s => s.Points).ToList();
        if (seats.Count == 0 || Size.X < 1 || Size.Y < 1)
        {
            return;
        }

        if (built.Count > 0)
        {
            var turn = TargetScene.Turn(TargetScene.StartPitch, TargetScene.StartYaw);
            columns = TargetScene.Columns(seats.Count, built, turn, Size, Margin);
        }

        var cell = TargetScene.Cell(seats.Count, columns, Size);
        foreach (var (place, seat) in seats.Index())
        {
            // On whole pixels: a third of a window's height would leave a line between two rows.
            var at = new Vector2(place % columns, place / columns);
            seat.View.Position = (at * cell).Round();
            seat.View.Size = ((at + Vector2.One) * cell).Round() - seat.View.Position;
            // Under the stock, where nothing is in its way however small the view is; a reason why it cannot be takes as many lines as it needs.
            seat.Name.Size = new Vector2(seat.View.Size.X - 24, 0);
            seat.Name.Position = new Vector2(12, seat.View.Size.Y - seat.Name.Size.Y - 4);
        }

        Place();
    }

    private void Place()
    {
        var built = seats.Where(s => s.Form is not null).ToList();
        if (built.Count == 0)
        {
            return;
        }

        // One distance for all, so that what is longer looks longer; and as in the view of one carbine, never inside any of them.
        var turn = TargetScene.Turn(pitch, yaw);
        var cell = TargetScene.Cell(seats.Count, columns, Size);
        var wished = zoom * built.Max(s => TargetScene.FittingDistance(s.Points, turn, Middle(s), cell, Margin));
        var distance = Math.Max(wished, built.Max(s =>
        {
            var step = Step(s, wished);
            return TargetScene.NearestDistance(TargetScene.Bounds(s.Points), Middle(s) + turn.Inverse() * new Vector3(step.X, step.Y, 0), turn);
        }));
        foreach (var seat in built)
        {
            seat.Stage.Pose(turn, Middle(seat), Step(seat, wished), distance, seat.Points.Max(p => p.DistanceTo(Middle(seat))));
        }

        // The camera's step aside. It goes by the wished distance, so that it is where the nearest one was asked for.
        Vector2 Step(Seat seat, float from) =>
            Mathf.SmoothStep(TargetView.AsideEnds, 1f, zoom) * TargetScene.Aside(seat.Points, turn, Middle(seat), from)
            + new Vector2(-aside.X, aside.Y) * 2 * from * Mathf.Tan(Mathf.DegToRad(TargetScene.FieldOfViewDegrees) / 2);
    }

    /// <summary>One example's view; its carbine and what recipe that was built for come later.</summary>
    private sealed class Seat(CarbineExample example, SubViewportContainer view, TargetStage stage, Label name)
    {
        public CarbineExample Example { get; } = example;

        public SubViewportContainer View { get; } = view;

        public TargetStage Stage { get; } = stage;

        public Label Name { get; } = name;

        public Node3D? Form { get; set; }

        public CarbineRecipe? Built { get; set; }

        public List<Vector3> Points { get; set; } = [];
    }
}
