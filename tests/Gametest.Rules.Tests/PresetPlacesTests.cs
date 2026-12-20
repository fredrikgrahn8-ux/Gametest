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
