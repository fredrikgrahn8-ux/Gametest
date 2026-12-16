using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PresetTests
{
    private static Preset TwoClose()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "two-close.json")));
    }

    [Fact]
    public void TwoCloseHasTwoPlacesFiveMetresApart()
    {
        var preset = TwoClose();
        Assert.Equal("two-close", preset.Name);
        Assert.Equal(2, preset.Places.Count);
        Assert.Equal(500, preset.Places[1].XCm - preset.Places[0].XCm);
        Assert.Equal(preset.Places[0].ZCm, preset.Places[1].ZCm);
        Assert.Equal(new State(-250, 0, 9000), preset.PlaceFor(0));
        Assert.Equal(new State(250, 0, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void AThirdPlayerStandsOneMetreBehindTheLast() =>
        Assert.Equal(new State(350, 0, -9000), TwoClose().PlaceFor(2));

    [Fact]
    public void AFourthPlayerStandsTwoMetresBehindTheLast() =>
        Assert.Equal(new State(450, 0, -9000), TwoClose().PlaceFor(3));

    [Fact]
    public void BackFollowsTheHeadingNotTheXAxis()
    {
        // Heading 0 faces -Z, so back is +Z.
        var preset = new Preset("one", [new State(0, 0, 0)]);
        Assert.Equal(new State(0, 100, 0), preset.PlaceFor(1));
    }

    [Fact]
    public void APresetWithoutPlacesIsRefused()
    {
        Assert.Throws<InvalidDataException>(() => Preset.Parse("""{ "name": "x", "places": [] }"""));
        Assert.Throws<InvalidDataException>(() => Preset.Parse("""{ "name": "x" }"""));
    }
}
