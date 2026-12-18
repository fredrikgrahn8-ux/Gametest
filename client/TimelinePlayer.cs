using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The player of timelines: presses and releases the timeline's input actions at its frames, counted from 0 when
/// it is added (after the Welcome), and prints each checkpoint with the movie frame drawn then. It sets no state
/// and listens to nothing; ten frames after the timeline's last frame it quits.
/// </summary>
public partial class TimelinePlayer : Node
{
    private const int FramesAfterLast = 10;

    private Timeline timeline = null!;
    private int frame;

    /// <summary>
    /// Reads the timeline in the preset at <paramref name="path"/> and checks that the input map has every action it
    /// names. On failure prints why and returns null.
    /// </summary>
    public static Timeline? Load(string path)
    {
        Timeline loaded;
        try
        {
            loaded = Timeline.Parse(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            GD.Print($"frames: cannot read the timeline {path}: {e.Message}");
            return null;
        }

        if (loaded.FirstUnknownAction(a => InputMap.HasAction(a)) is { } unknown)
        {
            GD.Print($"frames: unknown action {unknown}");
            return null;
        }

        return loaded;
    }

    public static TimelinePlayer For(Timeline timeline) => new() { Name = "TimelinePlayer", timeline = timeline };

    public override void _Process(double delta)
    {
        foreach (var step in timeline.At(frame))
        {
            if (step.Down)
            {
                Input.ActionPress(step.Action);
            }
            else
            {
                Input.ActionRelease(step.Action);
            }
        }

        if (timeline.CheckpointAt(frame) is { } checkpoint)
        {
            GD.Print($"frames: checkpoint {checkpoint.Name} at movie frame {Engine.GetFramesDrawn()}");
        }

        if (frame >= timeline.LastFrame + FramesAfterLast)
        {
            GD.Print("frames: done");
            SetProcess(false);
            GetTree().Quit(0);
            return;
        }

        frame++;
    }
}
