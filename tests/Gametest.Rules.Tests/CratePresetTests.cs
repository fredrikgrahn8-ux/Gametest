using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Logic.Things;

namespace Gametest.Rules.Tests;

// A preset's crates: first recipe each, ids in order; an older preset has none.
public class CratePresetTests
{
    private const string Places = "\"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ]";

    [Fact]
    public void CratesAreParsedWithIdsInPresetOrderAndTheFirstRecipe()
    {
        var preset = Preset.Parse("{ " + Places + ", \"crates\": [ { \"xCm\": 5, \"zCm\": 6 }, { \"xCm\": -7, \"zCm\": 8 } ] }");

        Assert.Equal([(1, 5, 6, CrateRecipe.First), (2, -7, 8, CrateRecipe.First)], preset.Crates);
    }

    [Fact]
    public void ACrateNamesItsRecipeAndWithoutOneItIsTheFirst()
    {
        var preset = Preset.Parse("{ " + Places + ", \"crates\": [ { \"xCm\": 5, \"zCm\": 6, \"recipe\": \"heavy\" }, { \"xCm\": 7, \"zCm\": 8, \"recipe\": \"first\" }, { \"xCm\": 9, \"zCm\": 1 } ] }");

        Assert.Equal([(1, 5, 6, CrateRecipe.Heavy), (2, 7, 8, CrateRecipe.First), (3, 9, 1, CrateRecipe.First)], preset.Crates);
    }

    [Fact]
    public void ACrateWithAnUnknownRecipeIsRefused() =>
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{ " + Places + ", \"crates\": [ { \"xCm\": 5, \"zCm\": 6, \"recipe\": \"stone\" } ] }"));

    [Fact]
    public void AnOlderPresetWithoutTheKeyHasNoCrates() =>
        Assert.Empty(Preset.Parse("{ " + Places + " }").Crates);

    [Fact]
    public void TheCrateGroundPresetPutsTwoCratesThreeMetresInFrontOfThePlayers()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var preset = Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "crate-ground.json")));

        Assert.Equal("crate-ground", preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 500, -9000), preset.PlaceFor(1));
        // Heading -9000 faces (sin h, -cos h) = (-1, 0): west, so 300 cm in front is 300 cm less in x.
        Assert.Equal([(1, -110_300, 0, CrateRecipe.First), (2, -110_300, 500, CrateRecipe.First)], preset.Crates);
    }

    [Fact]
    public void TheCrateGivePresetPutsOneCrateBetweenTwoPlayersTwoMetresApart()
    {
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "crate-give.json"));

        Assert.Equal("crate-give", preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 200, -9000), preset.PlaceFor(1));
        Assert.Equal([(1, -110_100, 100, CrateRecipe.First)], preset.Crates);
    }
}
