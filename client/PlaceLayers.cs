using System.Globalization;
using Godot;

namespace Gametest.Client;

/// <summary>What the highland place is made of, over the bare form of its ground.</summary>
internal enum PlaceLayer
{
    /// <summary>The ground's measured surfaces; without them it is the bench's plain sand.</summary>
    Surface,

    /// <summary>What grows and lies on it: grass that stands up, stones, and the red edge.</summary>
    Growth,

    /// <summary>What has happened there: wheel tracks, trodden and burnt earth.</summary>
    Marks,

    /// <summary>The place's own light and air; without them it is the match's light as it is today.</summary>
    Air,
}

/// <summary>
/// The four layers' switches, each with what it costs beside it. The costs are measured where the camera is, on this machine: the button takes one
/// layer away at a time for three seconds and holds the frame's time against that with all of them. Without the fourth the match's own light is
/// drawn, which costs its own.
/// </summary>
internal sealed partial class PlaceLayers : HFlowContainer
{
    // The first of the averages after a change may still hold frames from before it.
    private const int AveragesHeld = 3;

    private static readonly (PlaceLayer Layer, string Word, bool IsMade)[] All =
    [
        (PlaceLayer.Surface, "1 surface", true), (PlaceLayer.Growth, "2 grass and stones", true), (PlaceLayer.Marks, "3 tracks", true), (PlaceLayer.Air, "4 light and air", true),
    ];

    private readonly Action<PlaceLayer, bool> change;
    private readonly Func<FrameTime> time;
    private readonly CancellationToken closed;
    private readonly Dictionary<PlaceLayer, (CheckButton Switch, Label Cost)> switches = [];
    private readonly Button measure = new() { Text = "measure each" };
    private bool measuring;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public PlaceLayers()
        : this((_, _) => { }, () => new FrameTime(), default)
    {
    }

    /// <summary>Switches that all stand on, where there is something to switch.</summary>
    /// <param name="change">Shows a layer, or takes it away.</param>
    /// <param name="time">The view's time for a frame.</param>
    /// <param name="closed">Told when the view is closed.</param>
    public PlaceLayers(Action<PlaceLayer, bool> change, Func<FrameTime> time, CancellationToken closed)
    {
        (this.change, this.time, this.closed) = (change, time, closed);
        AddThemeConstantOverride("h_separation", 14);
        AddThemeConstantOverride("v_separation", 6);
        foreach (var (layer, word, isMade) in All)
        {
            var one = new CheckButton { Text = word, ButtonPressed = isMade, Disabled = !isMade, TooltipText = isMade ? "" : "not made yet" };
            one.Toggled += on =>
            {
                this.change(layer, on);
                Forget();
            };
            var cost = new Label { CustomMinimumSize = new Vector2(64, 0) };
            var both = new HBoxContainer();
            both.AddChild(one);
            both.AddChild(cost);
            AddChild(both);
            switches[layer] = (one, cost);
        }

        measure.Pressed += () => _ = Measure();
        AddChild(measure);
    }

    /// <summary>The layers that are made.</summary>
    public static IEnumerable<PlaceLayer> Made => All.Where(a => a.IsMade).Select(a => a.Layer);

    /// <summary>Shows or takes away one of those that are made, as its switch does.</summary>
    public void Set(PlaceLayer layer, bool on)
    {
        var one = switches[layer].Switch;
        if (!one.Disabled)
        {
            one.ButtonPressed = on;
        }
    }

    /// <summary>Lets what is drawn follow the switches, when there first is something to draw.</summary>
    public void Follow()
    {
        foreach (var layer in Made)
        {
            change(layer, switches[layer].Switch.ButtonPressed);
        }
    }

    /// <summary>What was measured holds no longer.</summary>
    public void Forget()
    {
        if (!measuring)
        {
            foreach (var (_, cost) in switches.Values)
            {
                cost.Text = "";
            }
        }
    }

    /// <summary>Measures every layer that is on: what a frame takes with all of them, less what it takes without that one.</summary>
    public async Task Measure()
    {
        if (measuring)
        {
            return;
        }

        (measuring, measure.Disabled) = (true, true);
        try
        {
            var on = Made.Where(l => switches[l].Switch.ButtonPressed).ToArray();
            var with = await Average();
            foreach (var layer in on)
            {
                change(layer, false);
                var without = await Average();
                change(layer, true);
                switches[layer].Cost.Text = string.Create(CultureInfo.InvariantCulture, $"{with - without:+0.0;-0.0} ms");
            }
        }
        catch (OperationCanceledException)
        {
            // The view was closed meanwhile.
        }
        finally
        {
            if (!closed.IsCancellationRequested)
            {
                (measuring, measure.Disabled) = (false, false);
            }
        }
    }

    /// <summary>What a frame takes now, once the averages from before are gone.</summary>
    private async Task<double> Average()
    {
        var least = double.PositiveInfinity;
        for (var i = 0; i < AveragesHeld; i++)
        {
            var seen = time().Averages;
            while (time().Averages == seen)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                closed.ThrowIfCancellationRequested();
            }

            // The least of them: whatever else the machine does only adds to it.
            least = i == 0 ? least : Math.Min(least, time().Milliseconds);
        }

        return least;
    }
}
