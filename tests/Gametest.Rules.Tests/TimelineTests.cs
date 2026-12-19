namespace Gametest.Rules.Tests;

public class TimelineTests
{
    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine([dir.FullName, .. parts]));
    }

    private static string TwoCloseJson() => RepoFile("cluster", "presets", "two-close.json");

    /// <summary>The action names in the client's input map: the keys of project.godot's [input] section.</summary>
    private static HashSet<string> ClientInputActions()
    {
        var actions = new HashSet<string>(StringComparer.Ordinal);
        var inInput = false;
        foreach (var line in RepoFile("client", "project.godot").Split('\n'))
        {
            if (line.StartsWith('['))
            {
                inInput = line.TrimEnd() == "[input]";
            }
            else if (inInput && line.IndexOf("={", StringComparison.Ordinal) is var at and > 0)
            {
                actions.Add(line[..at]);
            }
        }

        return actions;
    }

    private const string Small =
        """{ "seed": 7, "timeline": [ { "frame": 5, "action": "a", "down": true }, { "frame": 5, "action": "b", "down": true }, { "frame": 9, "action": "a", "down": false } ], "checkpoints": [ { "frame": 3, "name": "one" }, { "frame": 12, "name": "two" } ] }""";

    [Fact]
    public void TwoCloseHasItsTimeline()
    {
        var timeline = Timeline.Parse(TwoCloseJson());
        Assert.Equal(1, timeline.Seed);
        Assert.Equal(4, timeline.Steps.Count);
        Assert.Equal(3, timeline.Checkpoints.Count);
        Assert.Equal(170, timeline.LastFrame);
        // At 5 m/s and 30 fps: 15 frames forward (2.5 m, ending between grid lines and short of the partner 5 m ahead), 15 frames right (2.5 m).
        Assert.Equal(
            [
                new TimelineStep(30, "move_forward", true),
                new TimelineStep(45, "move_forward", false),
                new TimelineStep(120, "move_right", true),
                new TimelineStep(135, "move_right", false),
            ],
            timeline.Steps);
        Assert.Equal(new Checkpoint(100, "after-walking"), timeline.Checkpoints[1]);
    }

    [Fact]
    public void StepsAreFoundByFrame()
    {
        var timeline = Timeline.Parse(Small);
        Assert.Equal(["a", "b"], timeline.At(5).Select(s => s.Action));
        Assert.Equal([new TimelineStep(9, "a", false)], timeline.At(9));
        Assert.Empty(timeline.At(6));
    }

    [Fact]
    public void ACheckpointIsFoundByFrame()
    {
        var timeline = Timeline.Parse(Small);
        Assert.Equal(new Checkpoint(12, "two"), timeline.CheckpointAt(12));
        Assert.Null(timeline.CheckpointAt(4));
        Assert.Equal(12, timeline.LastFrame);
    }

    [Fact]
    public void APresetWithoutATimelineHasAnEmptyOne()
    {
        var timeline = Timeline.Parse("""{ "name": "x", "places": [] }""");
        Assert.Empty(timeline.Steps);
        Assert.Empty(timeline.Checkpoints);
        Assert.Equal(0, timeline.LastFrame);
        Assert.Null(timeline.CheckpointAt(0));
    }

    [Theory]
    [InlineData("""{ "timeline": [ { "frame": -1, "action": "a", "down": true } ] }""")]
    [InlineData("""{ "checkpoints": [ { "frame": -2, "name": "x" } ] }""")]
    [InlineData("""{ "timeline": [ { "frame": 1, "action": "", "down": true } ] }""")]
    [InlineData("""{ "checkpoints": [ { "frame": 1, "name": " " } ] }""")]
    [InlineData("not json")]
    public void BadDataIsRefused(string json) =>
        Assert.Throws<InvalidDataException>(() => Timeline.Parse(json));

    [Fact]
    public void ANegativeFrameIsRefused() =>
        Assert.Throws<InvalidDataException>(() =>
            Timeline.Parse("""{ "timeline": [ { "frame": -5, "action": "a", "down": false } ] }"""));

    [Fact]
    public void TwoCheckpointsWithOneNameAreRefused() =>
        Assert.Throws<InvalidDataException>(() =>
            Timeline.Parse("""{ "checkpoints": [ { "frame": 1, "name": "x" }, { "frame": 2, "name": "x" } ] }"""));

    [Fact]
    public void TwoCloseIsStillAPreset()
    {
        var preset = Preset.Parse(TwoCloseJson());
        Assert.Equal("two-close", preset.Name);
        Assert.Equal(2, preset.Places.Count);
    }

    [Fact]
    public void TheFirstUnknownActionIsNamed()
    {
        var timeline = Timeline.Parse(Small);
        Assert.Equal("b", timeline.FirstUnknownAction(a => a == "a"));
        Assert.Null(timeline.FirstUnknownAction(a => a is "a" or "b"));
    }

    [Fact]
    public void TheClientInputMapHasTheGameActions()
    {
        var actions = ClientInputActions();
        Assert.Equal(
            ["fire", "free_look", "hand_over", "mark", "move_back", "move_forward", "move_left", "move_right", "release_mouse", "run", "zoom_in", "zoom_out"],
            actions.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryActionTwoCloseNamesIsInTheClientInputMap()
    {
        var actions = ClientInputActions();
        Assert.Null(Timeline.Parse(TwoCloseJson()).FirstUnknownAction(actions.Contains));
    }
}
