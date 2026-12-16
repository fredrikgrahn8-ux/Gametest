namespace Gametest.Rules.Tests;

public class TimelineTests
{
    private static string TwoCloseJson()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "two-close.json"));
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
        Assert.Equal(new TimelineStep(30, "move_forward", true), timeline.Steps[0]);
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
}
