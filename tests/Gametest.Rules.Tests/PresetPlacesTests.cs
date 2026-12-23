using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PresetPlacesTests
{
    private static string PresetsDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "cluster", "presets");
    }

    [Fact]
    public void EveryPresetPlaceIsPassable()
    {
        var files = Directory.GetFiles(PresetsDirectory(), "*.json");
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var preset = Preset.Parse(File.ReadAllText(file));
            foreach (var (place, index) in preset.Places.Select((p, i) => (p, i)))
            {
                Assert.True(
                    Ground.SmallWorld.Passable(place.XCm, place.ZCm),
                    $"{Path.GetFileName(file)} place {index} at ({place.XCm}, {place.ZCm}) is not passable");
            }
        }
    }

    // A place inside the silo lets one walk out, but nobody should have to begin there; a body is 30 cm wide to each side.
    [Fact]
    public void NoPlaceOfAPresetWithTheSiloIsInsideIt()
    {
        var checkedPlaces = 0;
        foreach (var file in Directory.GetFiles(PresetsDirectory(), "*.json"))
        {
            var preset = Preset.Parse(File.ReadAllText(file));
            for (var join = 0; join < 40 && preset.Silo; join++, checkedPlaces++)
            {
                var place = preset.PlaceFor(join);
                var solid = Gametest.Logic.Work.Silo.Solid;
                Assert.False(
                    place.XCm > solid.MinXCm - 30 && place.XCm < solid.MaxXCm + 30 && place.ZCm > solid.MinZCm - 30 && place.ZCm < solid.MaxZCm + 30,
                    $"{Path.GetFileName(file)} place {join} at ({place.XCm}, {place.ZCm}) is in the silo");
            }
        }

        Assert.NotEqual(0, checkedPlaces);
    }

    [Fact]
    public void ThePlacesBeyondAPresetsListStayPassableToo()
    {
        foreach (var file in Directory.GetFiles(PresetsDirectory(), "*.json"))
        {
            var preset = Preset.Parse(File.ReadAllText(file));
            for (var join = 0; join < 40; join++)
            {
                var place = preset.PlaceFor(join);
                Assert.True(
                    Ground.SmallWorld.Passable(place.XCm, place.ZCm),
                    $"{Path.GetFileName(file)} join {join} at ({place.XCm}, {place.ZCm}) is not passable");
            }
        }
    }
}
