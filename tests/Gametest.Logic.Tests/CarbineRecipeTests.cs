using Gametest.Logic;
using Xunit;

namespace Gametest.Logic.Tests;

public class CarbineRecipeTests
{
    // barrel, diameter, receiver, height, stock, angle, magazine, sight, seed
    private static readonly int[] Middle = [360, 210, 260, 65, 240, 175, 180, 50, 0];

    private static CarbineRecipe Make(int[] v) => new(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8]);

    private static CarbineRecipe With(int index, int value)
    {
        var v = (int[])Middle.Clone();
        v[index] = value;
        return Make(v);
    }

    public static TheoryData<int, string, int, int> Ranges => new()
    {
        { 0, "barrel_cm", 280, 440 },
        { 1, "barrel_diameter_mm", 160, 260 },
        { 2, "receiver_cm", 220, 300 },
        { 3, "receiver_height_cm", 50, 80 },
        { 4, "stock_cm", 200, 280 },
        { 5, "grip_angle_deg", 100, 250 },
        { 6, "magazine_cm", 120, 240 },
        { 7, "sight_height_cm", 30, 70 },
    };

    [Fact]
    public void TheMiddleCarbineKeepsItsValues()
    {
        var r = Make([360, 210, 260, 65, 240, 175, 180, 50, 7]);
        Assert.Equal(360, r.BarrelMm);
        Assert.Equal(210, r.BarrelDiameterTenthMm);
        Assert.Equal(260, r.ReceiverMm);
        Assert.Equal(65, r.ReceiverHeightMm);
        Assert.Equal(240, r.StockMm);
        Assert.Equal(175, r.GripAngleTenthDeg);
        Assert.Equal(180, r.MagazineMm);
        Assert.Equal(50, r.SightHeightMm);
        Assert.Equal(7, r.Seed);
    }

    [Theory]
    [MemberData(nameof(Ranges))]
    public void EachLimitIsAllowed(int index, string name, int low, int high)
    {
        Assert.NotNull(name);
        var atLow = With(index, low);
        var atHigh = With(index, high);
        Assert.Equal(low, Value(atLow, index));
        Assert.Equal(high, Value(atHigh, index));
    }

    [Theory]
    [MemberData(nameof(Ranges))]
    public void OnePastEachLimitIsRefusedWithTheFieldsName(int index, string name, int low, int high)
    {
        var below = Assert.Throws<ArgumentOutOfRangeException>(() => With(index, low - 1));
        Assert.Equal(name, below.ParamName);
        Assert.Contains(name, below.Message);
        var above = Assert.Throws<ArgumentOutOfRangeException>(() => With(index, high + 1));
        Assert.Equal(name, above.ParamName);
        Assert.Contains(name, above.Message);
    }

    [Fact]
    public void ASeedOfZeroAndTheLargestIsAllowed()
    {
        Assert.Equal(0, With(8, 0).Seed);
        Assert.Equal(int.MaxValue, With(8, int.MaxValue).Seed);
    }

    [Fact]
    public void ANegativeSeedIsRefused()
    {
        var e = Assert.Throws<ArgumentOutOfRangeException>(() => With(8, -1));
        Assert.Equal("seed", e.ParamName);
    }

    [Fact]
    public void TwoRecipesWithTheSameNumbersAreEqual()
    {
        Assert.Equal(Make(Middle), Make(Middle));
        Assert.NotEqual(Make(Middle), With(8, 1));
    }

    private static int Value(CarbineRecipe r, int index) => index switch
    {
        0 => r.BarrelMm,
        1 => r.BarrelDiameterTenthMm,
        2 => r.ReceiverMm,
        3 => r.ReceiverHeightMm,
        4 => r.StockMm,
        5 => r.GripAngleTenthDeg,
        6 => r.MagazineMm,
        7 => r.SightHeightMm,
        _ => r.Seed,
    };
}
