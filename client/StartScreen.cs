using Gametest.Client.Gui;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What is seen while the highland is made ready: a plain dark screen that says so, and a line that fills and never stands quite still. The machine has much to do the first time that it draws a thing, and that is done behind
/// this, where nobody stands and waits for a picture that has stopped. It takes no key and no click from anybody, and goes when all is there.
/// </summary>
/// <remarks>How it looks is asked of <see cref="GuiStyle"/>, like all of the interface.</remarks>
internal sealed partial class StartScreen : CanvasLayer
{
    private const string Says = "Getting the highland ready";
    private const string AlsoSays = "It takes longest the first time";
    private const double GoneSeconds = 0.35;

    // The light that goes along the line: so much of it, in so long, and so strong.
    private const float LightShare = 0.16f;
    private const double LightSeconds = 1.6;
    private const float LightStrength = 0.5f;

    private readonly Control sheet = new() { Name = "Sheet", MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    private double reached;
    private double shown;
    private double left = 1;
    private double last;

    /// <summary>In front of all else in the window.</summary>
    public StartScreen() => (Layer, Name) = (100, "StartScreen");

    /// <summary>Whether it is on its way off, or gone.</summary>
    public bool IsGoing { get; private set; }

    public override void _Ready()
    {
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        sheet.Draw += Draw;
        AddChild(sheet);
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
        var went = Math.Min(now - last, 0.1);
        last = now;
        shown = Mathf.MoveToward(shown, reached, went * 0.5);
        if (IsGoing)
        {
            left -= went / GoneSeconds;
            if (left <= 0)
            {
                QueueFree();
                return;
            }
        }

        sheet.QueueRedraw();
    }

    private void Draw()
    {
        var sizes = new GuiSizes(sheet.Size);
        var alpha = (float)Math.Clamp(left, 0, 1);
        var (wide, thick) = (sizes.CardWidth, sizes.Line);
        var at = new Vector2(MathF.Round((sheet.Size.X - wide) / 2), MathF.Round(sheet.Size.Y / 2));
        var line = at.Y + (2 * sizes.PartGap);
        sheet.DrawRect(new Rect2(Vector2.Zero, sheet.Size), GuiStyle.Dark(alpha));
        sheet.DrawString(GuiStyle.Typeface(GuiText.Title), at, Says, HorizontalAlignment.Left, -1, sizes.Of(GuiText.Title), GuiStyle.Of(GuiTone.White, alpha));
        sheet.DrawRect(new Rect2(at.X, line, wide, thick), GuiStyle.Of(GuiTone.Unreached, alpha));
        sheet.DrawRect(new Rect2(at.X, line, MathF.Round(wide * (float)shown), thick), GuiStyle.Of(GuiTone.White, alpha));
        // A short light goes along it all the time, also when nothing more is reached for a while.
        var light = LightShare * wide;
        var from = ((float)(clock.Elapsed.TotalSeconds / LightSeconds % 1) * (wide + light)) - light;
        var (begins, ends) = (Math.Max(from, 0), Math.Min(from + light, wide));
        sheet.DrawRect(new Rect2(at.X + begins, line, Math.Max(ends - begins, 0), thick), GuiStyle.Of(GuiTone.Dimmed, LightStrength * alpha));
        sheet.DrawString(GuiStyle.Typeface(GuiText.Small), new Vector2(at.X, line + sizes.PartGap + sizes.LineOf(GuiText.Small)), AlsoSays, HorizontalAlignment.Left, -1, sizes.Of(GuiText.Small), GuiStyle.Of(GuiTone.Dimmed, alpha));
    }
}
