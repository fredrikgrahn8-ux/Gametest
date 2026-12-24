using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// What is seen while the highland is made ready: a plain dark screen that says so, and a line that fills and never stands quite still. The machine has much to do the first time that it draws a thing, and that is done behind
/// this, where nobody stands and waits for a picture that has stopped. It takes no key and no click from anybody, and goes when all is there.
/// </summary>
/// <remarks>It is drawn as marks by a <see cref="GuiView"/>, and how it looks is asked of <see cref="GuiStyle"/>, like all of the interface.</remarks>
internal sealed partial class StartScreen : CanvasLayer
{
    private const string Says = "Getting the highland ready";
    private const string AlsoSays = "It takes longest the first time";

    // Its marks are there at once and go as a whole, by its own strength.
    private readonly GuiView view = new() { Name = "View", Still = true };
    private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    private double reached;
    private double shown;
    private double left = 1;
    private double last;

    /// <summary>In front of all else in the window.</summary>
    public StartScreen() => (Layer, Name) = (GuiStyle.StartLayer, "StartScreen");

    /// <summary>Whether it is on its way off, or gone.</summary>
    public bool IsGoing { get; private set; }

    public override void _Ready()
    {
        AddChild(view);
        Place();
    }

    /// <summary>So much of it is done, 0 to 1; it never goes back.</summary>
    public void Tell(double share) => reached = Math.Max(reached, Math.Min(share, 1));

    /// <summary>It is no more: it fades when all is there, and is gone at once when something is to be read that it covers.</summary>
    public void Go(bool fades)
    {
        IsGoing = true;
        if (!fades)
        {
            (Visible, left) = (false, 0);
        }
    }

    public override void _Process(double delta)
    {
        // By a clock of its own: the engine tells less than has gone when a frame was long.
        var now = clock.Elapsed.TotalSeconds;
        var went = Math.Min(now - last, GuiStyle.StartFrameSeconds);
        last = now;
        shown = Mathf.MoveToward(shown, reached, went * 0.5);
        if (IsGoing)
        {
            left -= went / GuiStyle.StartGoneSeconds;
            if (left <= 0)
            {
                QueueFree();
                return;
            }
        }

        Place();
    }

    // The light goes along the line all the time, also when nothing more is reached for a while.
    private void Place() => view.ShowStart(new(
        Says, AlsoSays, (float)shown, (float)(clock.Elapsed.TotalSeconds / GuiStyle.StartLightSeconds % 1), (float)Math.Clamp(left, 0, 1)));
}
