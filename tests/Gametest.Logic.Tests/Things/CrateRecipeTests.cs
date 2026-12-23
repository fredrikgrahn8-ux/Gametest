using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class CrateRecipeTests
{
    private static CrateRecipe Make(int w = 500, int d = 350, int h = 300, int wall = 12, int density = 600, int seed = 1) =>
        new(w, d, h, wall, density, seed);

    public static TheoryData<string, int, int> Ranges => new()
    {
        { "widthMm", 200, 1200 },
        { "depthMm", 200, 1200 },
        { "heightMm", 150, 1000 },
        { "wallMm", 6, 30 },
        { "densityKgM3", 300, 900 },
        { "seed", 0, int.MaxValue },
    };

    private static CrateRecipe With(string name, int value) => name switch
    {
        "widthMm" => Make(w: value),
        "depthMm" => Make(d: value),
        "heightMm" => Make(h: value),
        "wallMm" => Make(wall: value),
        "densityKgM3" => Make(density: value),
        _ => Make(seed: value),
    };

    private static int Value(CrateRecipe r, string name) => name switch
    {
        "widthMm" => r.WidthMm,
        "depthMm" => r.DepthMm,
        "heightMm" => r.HeightMm,
        "wallMm" => r.WallMm,
        "densityKgM3" => r.DensityKgM3,
        _ => r.Seed,
    };

    [Fact]
    public void TheFirstCrateIsAPlywoodCrateWithTheBriefsFigures()
    {
        var r = CrateRecipe.First;
        Assert.Equal(500, r.WidthMm);
        Assert.Equal(350, r.DepthMm);
        Assert.Equal(300, r.HeightMm);
        Assert.Equal(12, r.WallMm);
        Assert.Equal(600, r.DensityKgM3);
        Assert.Equal(1, r.Seed);
    }

    [Theory]
    [MemberData(nameof(Ranges))]
    public void EachLimitIsAllowed(string name, int low, int high)
    {
        Assert.Equal(low, Value(With(name, low), name));
        Assert.Equal(high, Value(With(name, high), name));
    }

    [Theory]
    [MemberData(nameof(Ranges))]
    public void OnePastEachLimitIsRefusedWithTheParameterName(string name, int low, int high)
    {
        var below = Assert.Throws<ArgumentOutOfRangeException>(() => With(name, low - 1));
        Assert.Equal(name, below.ParamName);
        Assert.Contains(name, below.Message);
        if (high < int.MaxValue)
        {
            var above = Assert.Throws<ArgumentOutOfRangeException>(() => With(name, high + 1));
            Assert.Equal(name, above.ParamName);
            Assert.Contains(name, above.Message);
        }
    }

    [Fact]
    public void TheWidestWallOnTheSmallestCrateIsAllowed()
    {
        // 2 x 30 = 60 is far below the smallest side, 150: the wall rule is a guard that the ranges keep out of reach.
        var r = Make(w: 200, d: 200, h: 150, wall: 30);
        Assert.Equal(30, r.WallMm);
    }

    [Fact]
    public void TheHeavyCrateIsTheBriefsSixNumbers()
    {
        var r = CrateRecipe.Heavy;
        Assert.Equal(900, r.WidthMm);
        Assert.Equal(400, r.DepthMm);
        Assert.Equal(180, r.HeightMm);
        Assert.Equal(30, r.WallMm);
        Assert.Equal(900, r.DensityKgM3);
        Assert.Equal(2, r.Seed);
    }
}
