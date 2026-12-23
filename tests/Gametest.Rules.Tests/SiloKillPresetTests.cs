using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// silo-repair with the border of kill-carry: both windows at the silo, on cell server 1, which the owner then kills.
public class SiloKillPresetTests
{
    private static string Read(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", $"{name}.json"));
    }

    [Fact]
    public void ItIsSiloRepairWithTheBorder()
    {
        var kill = Preset.Parse(Read("silo-kill"));
        var repair = Preset.Parse(Read("silo-repair"));

        Assert.Equal("silo-kill", kill.Name);
        Assert.True(kill.Silo);
        Assert.True(kill.Repair);
        Assert.Equal(repair.Places, kill.Places);
        Assert.Equal(repair.Crates, kill.Crates);
        Assert.Equal(1, kill.Partition.OwnerOf(kill.PlaceFor(0).XCm, kill.PlaceFor(0).ZCm));
        Assert.Equal(1, kill.Partition.OwnerOf(kill.PlaceFor(1).XCm, kill.PlaceFor(1).ZCm));
        Assert.Equal(1, kill.Partition.OwnerOf(Silo.XCm, Silo.ZCm));
        Assert.True(Silo.InReach(kill.PlaceFor(0).XCm, kill.PlaceFor(0).ZCm));
        Assert.True(Silo.InReach(kill.PlaceFor(1).XCm, kill.PlaceFor(1).ZCm));
        var checkpoint = Assert.Single(Timeline.Parse(Read("silo-kill")).Checkpoints);
        Assert.Equal(new Checkpoint(120, "silo-kill"), checkpoint);
    }
}
