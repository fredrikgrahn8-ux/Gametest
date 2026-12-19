using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class CarbineBenchTests
{
    private static readonly string[] Keys =
    [
        "barrel", "barrel-diameter", "receiver", "receiver-height", "stock", "grip-angle", "magazine", "sight-height",
    ];

    [Fact]
    public void MiddleIsTheMidpointOfEveryRange()
    {
        Assert.Equal(new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, 50, 0), CarbineBench.Middle());
    }

    [Fact]
    public void BarrelSliderTakesTheOverallLengthFrom780To940()
    {
        Assert.Equal(780, CarbineMeasures.Of(CarbineBench.With(CarbineBench.Middle(), "barrel", 280)).OverallLengthMm);
        Assert.Equal(940, CarbineMeasures.Of(CarbineBench.With(CarbineBench.Middle(), "barrel", 440)).OverallLengthMm);
    }

    [Fact]
    public void BarrelSliderChangesOnlyTheBarrel()
    {
        foreach (var (_, style) in CarbineBench.Styles)
        {
            var shortParts = CarbineForm.Build(CarbineBench.With(CarbineBench.Middle(), "barrel", 280), style);
            var longParts = CarbineForm.Build(CarbineBench.With(CarbineBench.Middle(), "barrel", 440), style);
            Assert.Equal(shortParts.Count, longParts.Count);
            for (var i = 0; i < shortParts.Count; i++)
            {
                Assert.Equal(shortParts[i].Name, longParts[i].Name);
                if (shortParts[i].Name == "barrel")
                {
                    Assert.Equal(0.16f, XExtent(longParts[i]) - XExtent(shortParts[i]), 0.0005f);
                }
                else
                {
                    Assert.Equal(shortParts[i].Mesh.Positions, longParts[i].Mesh.Positions);
                    Assert.Equal(shortParts[i].Mesh.Normals, longParts[i].Mesh.Normals);
                    Assert.Equal(shortParts[i].Mesh.Indices, longParts[i].Mesh.Indices);
                }
            }
        }
    }

    [Fact]
    public void SlidersSpanTheRecipeRanges()
    {
        Assert.Equal(Keys, CarbineBench.Sliders.Select(s => s.Key));
        var middle = CarbineBench.Middle();
        foreach (var s in CarbineBench.Sliders)
        {
            Assert.Equal(s.Min, CarbineBench.ValueOf(CarbineBench.With(middle, s.Key, s.Min), s.Key));
            Assert.Equal(s.Max, CarbineBench.ValueOf(CarbineBench.With(middle, s.Key, s.Max), s.Key));
            Assert.Throws<ArgumentOutOfRangeException>(() => CarbineBench.With(middle, s.Key, s.Min - 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CarbineBench.With(middle, s.Key, s.Max + 1));
        }
    }

    [Fact]
    public void UnknownSliderIsRefusedByName()
    {
        var e = Assert.Throws<ArgumentException>(() => CarbineBench.With(CarbineBench.Middle(), "nose", 1));
        Assert.Contains("nose", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBenchStartsOnTheChosenForm()
    {
        Assert.Equal(CarbineStyle.Chosen, CarbineBench.Styles[CarbineBench.StartStyleIndex].Style);
        Assert.Equal("J (c5)", CarbineBench.Styles[CarbineBench.StartStyleIndex].Label);
    }

    [Fact]
    public void StylesAreTheFourGoOnForms()
    {
        Assert.Equal(["F (c1)", "G (c2)", "I (c4)", "J (c5)"], CarbineBench.Styles.Select(s => s.Label));
        Assert.Equal(["c1", "c2", "c4", "c5"], CarbineBench.Styles.Select(s => s.Style.Name));
    }

    [Fact]
    public void RandomGivesAHundredValidCarbinesInEveryStyle()
    {
        var recipes = CarbineBench.Random(1, CarbineBench.RandomCount);
        Assert.Equal(100, recipes.Count);
        foreach (var (_, style) in CarbineBench.Styles)
        {
            foreach (var r in recipes)
            {
                Assert.Null(CarbineChecks.FirstFailure(CarbineForm.Build(r, style)));
            }
        }

        Assert.Equal(recipes, CarbineBench.Random(1, 100));
        Assert.NotEqual(recipes, CarbineBench.Random(2, 100));
    }

    [Fact]
    public void RandomReachesBothEndsOfTheBarrelRange()
    {
        var barrels = CarbineBench.Random(1, 1000).Select(r => r.BarrelMm).ToList();
        Assert.True(barrels.Min() <= 290);
        Assert.True(barrels.Max() >= 430);
    }

    [Fact]
    public void ReadRecipesReadsTheLockedList()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var list = CarbineBench.ReadRecipes(LockedList());
        Assert.Equal(20, list.Count);
        Assert.Equal("barrel-short", list[0].Name);
    }

    [Fact]
    public void ReadRecipesReadsACrlfCopyTheSame()
    {
        var text = LockedList().Replace("\r\n", "\n", StringComparison.Ordinal);
        var lf = CarbineBench.ReadRecipes(text);
        var crlf = CarbineBench.ReadRecipes(text.Replace("\n", "\r\n", StringComparison.Ordinal));
        Assert.Equal(20, crlf.Count);
        Assert.Equal(lf, crlf);
    }

    [Fact]
    public void EverySliderAtEitherEndLeavesTheOtherSlidersAlone()
    {
        var middle = CarbineBench.Middle();
        foreach (var slider in CarbineBench.Sliders)
        {
            foreach (var value in new[] { slider.Min, slider.Max })
            {
                var moved = CarbineBench.With(middle, slider.Key, value);
                Assert.Equal(value, CarbineBench.ValueOf(moved, slider.Key));
                foreach (var other in CarbineBench.Sliders.Where(o => o.Key != slider.Key))
                {
                    Assert.Equal(CarbineBench.ValueOf(middle, other.Key), CarbineBench.ValueOf(moved, other.Key));
                }
            }
        }
    }

    private static string LockedList()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir.FullName, "recipes", "carbine.tsv"));
    }

    [Fact]
    public void GridCentreIsRowMajorAndCentred()
    {
        var first = CarbineBench.GridCentre(0, 10, 1f, 0.5f);
        var last = CarbineBench.GridCentre(9, 10, 1f, 0.5f);
        var final = CarbineBench.GridCentre(99, 10, 1f, 0.5f);
        var below = CarbineBench.GridCentre(10, 10, 1f, 0.5f);
        Assert.Equal(-last.X, first.X, 0.0001f);
        Assert.True(first.Y > 0f);
        Assert.True(final.Y < 0f);
        Assert.Equal(first.X, below.X, 0.0001f);
        Assert.True(below.Y < first.Y);
    }

    private static float XExtent(Part part)
    {
        var xs = Enumerable.Range(0, part.Mesh.Positions.Length / 3).Select(i => part.Mesh.Positions[i * 3]).ToList();
        return xs.Max() - xs.Min();
    }

    [Fact]
    public void RandomIsPinnedToTheSeededGenerator()
    {
        Assert.Equal(352, CarbineBench.Random(1, 1)[0].BarrelMm);
    }
}
