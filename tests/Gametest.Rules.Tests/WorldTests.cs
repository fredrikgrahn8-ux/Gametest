namespace Gametest.Rules.Tests;

public class WorldTests
{
    private static Preset AcrossPreset() => Preset.Parse(File.ReadAllText(PresetPath()));

    private static World Across() => WorldOver(AcrossPreset(), out _);

    private static World WorldOver(Preset preset, out Registry registry)
    {
        registry = new Registry(preset.Partition, preset.CellManager);
        return new World(preset, registry);
    }

    private static string PresetPath()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "Gametest.slnx")))
        {
            dir = Path.GetDirectoryName(dir) ?? throw new FileNotFoundException("Gametest.slnx not found above the test output.");
        }

        return Path.Combine(dir, "cluster", "presets", "across-the-border.json");
    }

    [Fact]
    public void PlayersGetPlacesInOrder()
    {
        var world = Across();

        var first = world.Join(7);
        var second = world.Join(8);

        Assert.Equal(1, first.Server);
        Assert.Equal(-500, first.Place.XCm);
        Assert.Equal(2, second.Server);
        Assert.Equal(500, second.Place.XCm);
    }

    [Fact]
    public void ALeftPlaceIsGivenAgain()
    {
        var world = Across();
        world.Join(7);
        world.Join(8);

        world.Leave(7);
        var third = world.Join(9);

        Assert.Equal(1, third.Server);
        Assert.Equal(-500, third.Place.XCm);
    }

    [Fact]
    public void ARepeatedJoinGetsTheSamePlace()
    {
        var world = Across();
        var first = world.Join(7);

        var again = world.Join(7);
        var next = world.Join(8);

        Assert.Equal(first, again);
        Assert.Equal(2, next.Server);
        Assert.Equal(500, next.Place.XCm);
    }

    [Fact]
    public void LeavingWithoutJoiningChangesNothing()
    {
        var world = Across();
        world.Leave(42);

        Assert.Equal(-500, world.Join(7).Place.XCm);
    }

    [Fact]
    public void AJoinAfterAReplacementGoesToTheSurvivor()
    {
        var world = WorldOver(AcrossPreset(), out var registry);
        var t0 = new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        registry.Register(1, 1, t0);
        registry.Register(2, 2, t0);
        registry.Report(1, 1, t0 + TimeSpan.FromSeconds(3));
        registry.ReplaceSilent(t0 + TimeSpan.FromSeconds(4), () => 3);

        world.Join(7);
        var second = world.Join(8);

        Assert.Equal(1, second.Server);
        Assert.Equal(500, second.Place.XCm);
    }
}
