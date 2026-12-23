using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The silo 100 m east of the test buoy, the first place within reach of it and the second not.
public class SiloValleyPresetTests
{
    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "silo-valley.json")));
    }

    [Fact]
    public void TheNameAndThePlacesFaceWestTowardsTheBuoy()
    {
        var preset = Load();

        Assert.Equal("silo-valley", preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 500, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void TheWorldHasTheSiloAndNoCrates()
    {
        var preset = Load();

        Assert.True(preset.Silo);
        Assert.Empty(preset.Crates);
    }

    [Fact]
    public void TheClockIsAFixedForenoonAndTheWeatherIsClearAndDoesNotTurn()
    {
        var clock = Load().Clock;

        Assert.Equal(DayClock.Parse("10:00"), clock.StartAtMs);
        Assert.True(clock.Fixed);
        Assert.Equal(Weather.Clear, clock.StartWeather);
        Assert.False(clock.WeatherTurns);
    }

    [Fact]
    public void TheFirstPlaceIsWithinReachOfTheSiloAndTheSecondIsNotButIsNear()
    {
        var preset = Load();
        var first = preset.PlaceFor(0);
        var second = preset.PlaceFor(1);

        Assert.True(Silo.InReach(first.XCm, first.ZCm));
        Assert.False(Silo.InReach(second.XCm, second.ZCm));
        var dx = (double)(second.XCm - Silo.XCm);
        var dz = (double)(second.ZCm - Silo.ZCm);
        Assert.True(Math.Sqrt((dx * dx) + (dz * dz)) <= 1000);
    }

    [Fact]
    public void TheFirstPlaceIsAHundredMetresFromTheBuoyWhichHearsOverAClearLine()
    {
        var first = Load().PlaceFor(0);

        Assert.Equal(10_000, first.XCm - Buoy.Test.XCm);
        Assert.Equal(0, first.ZCm - Buoy.Test.ZCm);
        Assert.True(Sightline.Clear(Ground.SmallWorld, Buoy.Test.XCm, Buoy.Test.ZCm, -110000, 0));
    }
}
