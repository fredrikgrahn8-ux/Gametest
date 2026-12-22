using System.Globalization;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A line that says how long a frame of a 3D view takes, averaged over a second so that it can be read: the longer of the
/// processor's drawing and the graphics card's, which go on side by side. Waiting for the screen is not in it, so that it
/// can be under a screen's 16.7 ms.
/// </summary>
public partial class FrameTime : Label
{
    private const double CalmSeconds = 1;

    // What a frame may take for 30 a second, in milliseconds.
    private const int EnoughMs = 33;

    private readonly SubViewport? view;
    private double workMs;
    private int workFrames;
    private double workSeconds;
    private double shortest = double.PositiveInfinity;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public FrameTime()
        : this(null)
    {
    }

    /// <summary>The time of this view, with that of the window round it.</summary>
    public FrameTime(SubViewport? view)
    {
        this.view = view;
        Text = "a frame: ...";
    }

    /// <summary>The last average, in milliseconds; 0 before the first.</summary>
    public double Milliseconds { get; private set; }

    /// <summary>The shortest frame of that second, in milliseconds: what it takes when nothing else is using the machine.</summary>
    public double Shortest { get; private set; }

    public override void _Ready() => Measure(true);

    public override void _ExitTree() => Measure(false);

    public override void _Process(double delta)
    {
        if (view is null)
        {
            return;
        }

        var (own, window) = (view.GetViewportRid(), GetViewport().GetViewportRid());
        var graphics = RenderingServer.ViewportGetMeasuredRenderTimeGpu(own) + RenderingServer.ViewportGetMeasuredRenderTimeGpu(window);
        var processor = RenderingServer.GetFrameSetupTimeCpu()
            + RenderingServer.ViewportGetMeasuredRenderTimeCpu(own) + RenderingServer.ViewportGetMeasuredRenderTimeCpu(window);
        var work = Math.Max(graphics, processor);
        workMs += work;
        shortest = Math.Min(shortest, work);
        workFrames++;
        workSeconds += delta;
        if (workSeconds >= CalmSeconds)
        {
            Milliseconds = workMs / workFrames;
            Text = string.Create(CultureInfo.InvariantCulture, $"a frame: {Milliseconds:F1} ms (30 a second needs {EnoughMs})");
            Shortest = shortest;
            (workMs, workFrames, workSeconds, shortest) = (0, 0, 0, double.PositiveInfinity);
        }
    }

    private void Measure(bool on)
    {
        if (view is not null)
        {
            RenderingServer.ViewportSetMeasureRenderTime(view.GetViewportRid(), on);
            RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), on);
        }
    }
}
