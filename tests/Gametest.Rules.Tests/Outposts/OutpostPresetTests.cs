using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Rules.Tests.Outposts;

// The presets of the outpost, one for each step.
public class OutpostPresetTests
{
    private static Preset Load(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", name + ".json")));
    }

    [Theory]
    [InlineData("outpost-line")]
    public void EachHasTheOutpostOnServerOneAndTheSiloOnServerTwo(string name)
    {
        var preset = Load(name);

        Assert.Equal(name, preset.Name);
        Assert.True(preset.Outpost);
        Assert.Equal(2, preset.Places.Count);
        Assert.Equal(1, preset.Partition.OwnerOf(Outpost.XCm, Outpost.ZCm));
        Assert.Equal(2, preset.Partition.OwnerOf(Silo.XCm, Silo.ZCm));
        foreach (var place in preset.Places)
        {
            Assert.True(Ground.SmallWorld.Passable(place.XCm, place.ZCm));
            Assert.Equal(1, preset.Partition.OwnerOf(place.XCm, place.ZCm));
        }
    }

    [Fact]
    public void TheLineStartsOneOnEachSideOfTheGate()
    {
        var preset = Load("outpost-line");

        Assert.Equal(Zone.FreeLand, Outpost.ZoneAt(preset.Places[0].XCm, preset.Places[0].ZCm));
        Assert.Equal(Zone.Town, Outpost.ZoneAt(preset.Places[1].XCm, preset.Places[1].ZCm));
    }

    [Fact]
    public void APresetThatDoesNotSaySoHasNoOutpost() => Assert.False(Load("silo-two").Outpost);
}
