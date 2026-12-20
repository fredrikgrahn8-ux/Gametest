using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The ridge-work preset: two players on the plain 1250 m west of the ridge work site, facing it, the ridge between.
public class RidgeWorkPresetTests
{
    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "ridge-work.json")));
    }

    [Fact]
    public void ThePlacesAreOnThePlainFacingEast()
    {
        var preset = Load();

        Assert.Equal("ridge-work", preset.Name);
        Assert.Equal(new State(20_000, 0, 9000), preset.PlaceFor(0));
        Assert.Equal(new State(20_000, 500, 9000), preset.PlaceFor(1));
    }

    [Fact]
    public void ItIsAFixedForenoonOfClearWeatherThatDoesNotTurnWithWorkSitesOn()
    {
        var preset = Load();

        Assert.Equal(DayClock.Parse("10:00"), preset.Clock.StartAtMs);
        Assert.True(preset.Clock.Fixed);
        Assert.Equal(Weather.Clear, preset.Clock.StartWeather);
        Assert.False(preset.Clock.WeatherTurns);
        Assert.True(preset.WorkSites);
    }

    [Fact]
    public void TheLineToTheSiteIsBlockedAndTheDistanceIs1250Metres()
    {
        var site = WorkSite.Ridge;
        var place = Load().PlaceFor(0);

        Assert.False(Sightline.Clear(Ground.SmallWorld, place.XCm, place.ZCm, site.XCm, site.ZCm));
        Assert.Equal(125_000, site.XCm - place.XCm);
        Assert.Equal(site.ZCm, place.ZCm);
    }
}
