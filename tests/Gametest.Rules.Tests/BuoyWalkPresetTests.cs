using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The two walks past the valley buoy (id 1, at x = -120 000, z = 0): the walker passes the post at 22 m (z = 2200).
public class BuoyWalkPresetTests
{
    private const int BuoyX = -120_000;
    private const int WalkerZ = 2200;
    private const int PostDistanceCm = 2200;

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
    [InlineData("buoy-fog")]
    [InlineData("buoy-night")]
    public void BothWalkPlacesStartEastOfTheBuoyAndHeadWest(string name)
    {
        var preset = Load(name);

        Assert.Equal(name, preset.Name);
        Assert.Equal(new State(-100_000, WalkerZ, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-100_000, 2700, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void BuoyFogIsAFixedForenoonInFogThatDoesNotTurn()
    {
        var clock = Load("buoy-fog").Clock;

        Assert.Equal(DayClock.Parse("10:00"), clock.StartAtMs);
        Assert.True(clock.Fixed);
        Assert.Equal(Weather.Fog, clock.StartWeather);
        Assert.False(clock.WeatherTurns);
    }

    [Fact]
    public void BuoyNightIsAFixedClearNightThatDoesNotTurn()
    {
        var clock = Load("buoy-night").Clock;

        Assert.Equal(DayClock.Parse("02:00"), clock.StartAtMs);
        Assert.True(clock.Fixed);
        Assert.Equal(Weather.Clear, clock.StartWeather);
        Assert.False(clock.WeatherTurns);
    }

    [Fact]
    public void TheGroundAlongTheWalkIsSoftAndTheLineToTheBuoyIsClear()
    {
        var ground = Ground.SmallWorld;

        for (var x = -100_000; x >= -140_000; x -= 1000)
        {
            Assert.Equal(GroundKind.Soft, ground.KindAt(x, WalkerZ));
        }

        Assert.True(Sightline.Clear(ground, BuoyX, 0, BuoyX, WalkerZ));
    }

    private static long SoundReachCm(bool night, Weather weather)
    {
        var walk = FootSignature.Of(Pace.Walk, GroundKind.Soft, 0);
        return Sensing.ReachCm(walk.Sound, 100, Conditions.Of(night, weather).Sound);
    }

    [Fact]
    public void TheWalkersSoundReachesUnderThePostInFogAndOverItOnAClearNight()
    {
        Assert.True(SoundReachCm(false, Weather.Fog) < PostDistanceCm);
        Assert.True(SoundReachCm(true, Weather.Clear) > PostDistanceCm);
        Assert.True(SoundReachCm(false, Weather.Clear) > PostDistanceCm);
    }
}
