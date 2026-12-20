using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The two trails to follow: a runner's valley floor from (-110 000, 0) west to (-130 000, 0), in clear and in rain.
public class TrailPresetTests
{
    private static Preset Load(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", $"{name}.json")));
    }

    [Theory]
    [InlineData("trail-clear", Weather.Clear)]
    [InlineData("trail-rain", Weather.Rain)]
    public void TheTrailPresetsStartOnTheValleyFloorFacingWestInAFixedForenoon(string name, Weather weather)
    {
        var preset = Load(name);

        Assert.Equal(name, preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 500, -9000), preset.PlaceFor(1));
        Assert.Equal(DayClock.Parse("10:00"), preset.Clock.StartAtMs);
        Assert.True(preset.Clock.Fixed);
        Assert.Equal(weather, preset.Clock.StartWeather);
        Assert.False(preset.Clock.WeatherTurns);
    }

    [Fact]
    public void TheRunWestAlongTheValleyFloorIsNotWater()
    {
        var ground = Ground.SmallWorld;

        for (var x = -110_000; x >= -130_000; x -= 500)
        {
            Assert.NotEqual(GroundKind.Water, ground.KindAt(x, 0));
            Assert.NotEqual(GroundKind.Water, ground.KindAt(x, 500));
        }
    }

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(1, 0.006f)]
    [InlineData(50, 0.3f)]
    [InlineData(100, 0.6f)]
    [InlineData(200, 0.6f)]
    public void TheFootprintsAlphaIsSixTenthsTimesTheFreshness(byte percent, float expected)
    {
        Assert.InRange(TraceLook.Alpha(percent), expected - 1e-6f, expected + 1e-6f);
    }
}
