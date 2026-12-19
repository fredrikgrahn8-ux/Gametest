using Gametest.Logic;
using Xunit;

namespace Gametest.Logic.Tests;

public class CarbineRecipeLineTests
{
    private const string Header = "name\tbarrel_cm\tbarrel_diameter_mm\treceiver_cm\treceiver_height_cm\tstock_cm\tgrip_angle_deg\tmagazine_cm\tsight_height_cm\tseed";

    /// <summary>The 20 recipes of the roadmap's <c>recipes/carbine.tsv</c>, tab-separated, as the owner wrote them.</summary>
    private static readonly string[] Roadmap =
    [
        "barrel-short\t28\t21\t26\t6.5\t24\t17.5\t18\t5\t1",
        "barrel-long\t44\t21\t26\t6.5\t24\t17.5\t18\t5\t2",
        "barrel-thin\t36\t16\t26\t6.5\t24\t17.5\t18\t5\t3",
        "barrel-thick\t36\t26\t26\t6.5\t24\t17.5\t18\t5\t4",
        "receiver-short\t36\t21\t22\t6.5\t24\t17.5\t18\t5\t5",
        "receiver-long\t36\t21\t30\t6.5\t24\t17.5\t18\t5\t6",
        "receiver-low\t36\t21\t26\t5\t24\t17.5\t18\t5\t7",
        "receiver-high\t36\t21\t26\t8\t24\t17.5\t18\t5\t8",
        "stock-short\t36\t21\t26\t6.5\t20\t17.5\t18\t5\t9",
        "stock-long\t36\t21\t26\t6.5\t28\t17.5\t18\t5\t10",
        "grip-upright\t36\t21\t26\t6.5\t24\t10\t18\t5\t11",
        "grip-raked\t36\t21\t26\t6.5\t24\t25\t18\t5\t12",
        "magazine-short\t36\t21\t26\t6.5\t24\t17.5\t12\t5\t13",
        "magazine-long\t36\t21\t26\t6.5\t24\t17.5\t24\t5\t14",
        "sight-low\t36\t21\t26\t6.5\t24\t17.5\t18\t3\t15",
        "sight-high\t36\t21\t26\t6.5\t24\t17.5\t18\t7\t16",
        "random-1\t34\t24.5\t24\t5\t22.5\t16.5\t17.5\t6\t17",
        "random-2\t32\t20\t29\t7.5\t26.5\t10.5\t15.5\t3.5\t18",
        "random-3\t43.5\t19\t24\t7.5\t24.5\t13\t18.5\t3.5\t19",
        "random-4\t28.5\t22\t29.5\t7\t23\t14.5\t19\t7\t20",
    ];

    private static readonly int[] RoadmapLengths = [780, 940, 860, 860, 820, 900, 860, 860, 820, 900, 860, 860, 860, 860, 860, 860, 805, 875, 920, 810];

    [Fact]
    public void TheHeaderIsRecognised()
    {
        Assert.True(CarbineRecipeLine.IsHeader(Header));
        Assert.True(CarbineRecipeLine.IsHeader("name barrel_cm barrel_diameter_mm receiver_cm receiver_height_cm stock_cm grip_angle_deg magazine_cm sight_height_cm seed"));
        Assert.True(CarbineRecipeLine.IsHeader("name"));
    }

    [Fact]
    public void ARecipeLineIsNotAHeader()
    {
        Assert.False(CarbineRecipeLine.IsHeader(Roadmap[0]));
        Assert.False(CarbineRecipeLine.IsHeader(""));
        Assert.False(CarbineRecipeLine.IsHeader("names\t1"));
    }

    [Fact]
    public void TheFirstRoadmapLineIsRead()
    {
        var (name, r) = CarbineRecipeLine.Parse(Roadmap[0]);
        Assert.Equal("barrel-short", name);
        Assert.Equal(new CarbineRecipe(280, 210, 260, 65, 240, 175, 180, 50, 1), r);
    }

    [Fact]
    public void HalfValuesRoundAwayFromZero()
    {
        // random-1: 24.5 mm -> 245 tenths, 22.5 cm -> 225 mm, 16.5 deg -> 165, 17.5 cm -> 175 mm.
        var (_, r) = CarbineRecipeLine.Parse(Roadmap[16]);
        Assert.Equal(new CarbineRecipe(340, 245, 240, 50, 225, 165, 175, 60, 17), r);
        // 43.5 cm -> 435 mm, 18.5 cm -> 185 mm.
        var (_, r3) = CarbineRecipeLine.Parse(Roadmap[18]);
        Assert.Equal(435, r3.BarrelMm);
        Assert.Equal(190, r3.BarrelDiameterTenthMm);
        Assert.Equal(185, r3.MagazineMm);
    }

    [Fact]
    public void ValuesBeyondTheResolutionAreRounded()
    {
        // 28.04 cm -> 280.4 mm -> 280; 28.05 cm -> 280.5 mm -> 281; 21.04 mm -> 210.4 -> 210; 21.05 -> 210.5 -> 211.
        var (_, a) = CarbineRecipeLine.Parse("a\t28.04\t21.04\t26\t6.5\t24\t17.54\t18\t5\t0");
        Assert.Equal(280, a.BarrelMm);
        Assert.Equal(210, a.BarrelDiameterTenthMm);
        Assert.Equal(175, a.GripAngleTenthDeg);
        var (_, b) = CarbineRecipeLine.Parse("b\t28.05\t21.05\t26\t6.5\t24\t17.55\t18\t5\t0");
        Assert.Equal(281, b.BarrelMm);
        Assert.Equal(211, b.BarrelDiameterTenthMm);
        Assert.Equal(176, b.GripAngleTenthDeg);
    }

    [Fact]
    public void EveryColumnGoesToItsOwnField()
    {
        var (name, r) = CarbineRecipeLine.Parse("odd\t30\t17\t23\t5.5\t21\t11\t13\t4\t9");
        Assert.Equal("odd", name);
        Assert.Equal(new CarbineRecipe(300, 170, 230, 55, 210, 110, 130, 40, 9), r);
    }

    [Fact]
    public void AllTwentyRoadmapRecipesReadAndMeasure()
    {
        Assert.Equal(20, Roadmap.Length);
        for (var i = 0; i < Roadmap.Length; i++)
        {
            var (name, r) = CarbineRecipeLine.Parse(Roadmap[i]);
            Assert.Equal(i + 1, r.Seed);
            Assert.False(string.IsNullOrEmpty(name));
            Assert.Equal(RoadmapLengths[i], CarbineMeasures.Of(r).OverallLengthMm);
        }
        Assert.Equal(780, RoadmapLengths.Min());
        Assert.Equal(940, RoadmapLengths.Max());
    }

    [Fact]
    public void SpacesReadTheSameAsTabs()
    {
        foreach (var line in Roadmap)
        {
            var spaced = line.Replace('\t', ' ');
            Assert.Equal(CarbineRecipeLine.Parse(line), CarbineRecipeLine.Parse(spaced));
        }
    }

    [Fact]
    public void SeveralSpacesAndSurroundingWhitespaceAreAllowed()
    {
        var (name, r) = CarbineRecipeLine.Parse("  x   36  21 26 6.5   24 17.5 18 5  3  \r");
        Assert.Equal("x", name);
        Assert.Equal(new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, 50, 3), r);
    }

    [Fact]
    public void ATooShortLineIsRefusedWithItsName()
    {
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("short\t36\t21"));
        Assert.Contains("short", e.Message);
    }

    [Fact]
    public void ATooLongLineIsRefusedWithItsName()
    {
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("long\t36\t21\t26\t6.5\t24\t17.5\t18\t5\t1\t2"));
        Assert.Contains("long", e.Message);
    }

    [Fact]
    public void AnEmptyLineIsRefused()
    {
        Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse(""));
        Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("   "));
    }

    [Theory]
    [InlineData(1, "barrel_cm")]
    [InlineData(2, "barrel_diameter_mm")]
    [InlineData(3, "receiver_cm")]
    [InlineData(4, "receiver_height_cm")]
    [InlineData(5, "stock_cm")]
    [InlineData(6, "grip_angle_deg")]
    [InlineData(7, "magazine_cm")]
    [InlineData(8, "sight_height_cm")]
    [InlineData(9, "seed")]
    public void ANonNumberIsRefusedWithTheLinesNameAndTheField(int column, string field)
    {
        var parts = "bad\t36\t21\t26\t6.5\t24\t17.5\t18\t5\t1".Split('\t');
        parts[column] = "abc";
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse(string.Join('\t', parts)));
        Assert.Contains("bad", e.Message);
        Assert.Contains(field, e.Message);
    }

    [Fact]
    public void ASeedThatIsNotAWholeNumberIsRefused()
    {
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("s\t36\t21\t26\t6.5\t24\t17.5\t18\t5\t1.5"));
        Assert.Contains("seed", e.Message);
        Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("s\t36\t21\t26\t6.5\t24\t17.5\t18\t5\t99999999999"));
    }

    [Fact]
    public void ADecimalCommaIsNotANumber()
    {
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("c\t36\t21\t26\t6,5\t24\t17.5\t18\t5\t1"));
        Assert.Contains("receiver_height_cm", e.Message);
    }

    [Fact]
    public void ANumberOutOfRangeIsRefusedByTheRecipe()
    {
        var e = Assert.Throws<ArgumentOutOfRangeException>(() => CarbineRecipeLine.Parse("r\t45\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
        Assert.Equal("barrel_cm", e.ParamName);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarbineRecipeLine.Parse("r\t27.9\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
    }

    [Fact]
    public void ANumberFarBeyondTheIntegersIsAFormatError()
    {
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("h\t99999999999999999999999999999\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
        Assert.Contains("barrel_cm", e.Message);
    }

    [Fact]
    public void ANumberThatFitsDecimalButNotAnIntegerIsAFormatError()
    {
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("h\t70000000000000000000000000000\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
        Assert.Contains("barrel_cm", e.Message);
        Assert.Contains("too large", e.Message);
        Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("h\t-70000000000\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
    }

    [Fact]
    public void AValueWhoseScaledSizeOverflowsAnIntegerIsAFormatError()
    {
        // 500 000 000 passes an unscaled check against int.MaxValue but is 5 000 000 000 once in mm.
        var e = Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("o\t500000000\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
        Assert.Contains("barrel_cm", e.Message);
        Assert.Contains("too large", e.Message);
        Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("o\t-500000000\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
        Assert.Throws<FormatException>(() => CarbineRecipeLine.Parse("o\t36\t21\t26\t6.5\t24\t17.5\t18\t5\t2147483648"));
    }

    [Fact]
    public void AnOutOfRangeNumberNamesTheLine()
    {
        var e = Assert.Throws<ArgumentOutOfRangeException>(() => CarbineRecipeLine.Parse("mine\t45\t21\t26\t6.5\t24\t17.5\t18\t5\t1"));
        Assert.Equal("barrel_cm", e.ParamName);
        Assert.Contains("mine", e.Message);
    }

    [Fact]
    public void ATabWinsOverSpacesOnTheSameLine()
    {
        var (name, r) = CarbineRecipeLine.Parse("a b\t36 \t21\t26\t6.5\t24\t17.5\t18\t5\t1");
        Assert.Equal("a b", name);
        Assert.Equal(360, r.BarrelMm);
    }
}
