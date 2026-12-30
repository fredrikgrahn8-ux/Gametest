namespace Gametest.Generators.Tests;

public class WeaponMeasuresTests
{
    [Fact]
    public void TheStandardsLine() => Assert.Equal(
        "860 3008 -240 0 47 -90 368 -31 130 83 175 0 0 60 78 -76 35 206 -187 0 -240 620 -216 106 -26 38", NumbersOf("standard"));

    [Fact]
    public void TheHuntersLine() => Assert.Equal(
        "1190 4483 -300 0 28 -89 419 -32 135 75 120 2 1 85 15 -67 32 205 -172 0 -300 890 -219 150 -27 64", NumbersOf("hunter's"));

    [Fact]
    public void TheRearFeedsLine() => Assert.Equal(
        "860 3008 -240 0 47 -90 368 -31 130 83 175 0 1 60 78 -76 35 -72 -173 0 -240 620 -178 106 -26 38", NumbersOf("rear-feed"));

    [Fact]
    public void TheFirstTenAreTheFramesOwn() => Assert.All(WeaponListTests.Listed, row =>
    {
        var (mix, recipe) = (row.Line.Mix, row.Line.Recipe);
        var frames = mix.Frame.Layout(mix.Frame.Range.As(recipe)).Measures.ToLine(row.Name);
        Assert.Equal(frames, string.Join('\t', WeaponMeasures.Of(mix, recipe).ToLine(row.Name).Split('\t').Take(11)));
    });

    [Theory]
    [InlineData(-75.5)]
    [InlineData(-75.50000004)]
    [InlineData(-75.49999996)]
    public void HalvesGoTheSameWayWhateverTheNoise(double low)
    {
        var line = (Standard() with { ButtEnds = (low, -low) }).ToLine("any");
        Assert.Equal("-76", Column(line, "butt_low"));
        Assert.Equal("76", Column(line, "butt_high"));
    }

    [Fact]
    public void TheLeanIsInTenthsAndItsHalvesGoTheSameWay()
    {
        Assert.Equal("123", Column((Standard() with { LeanDeg = 12.24999999999 }).ToLine("any"), "lean_tenth_deg"));
        Assert.Equal("123", Column((Standard() with { LeanDeg = 12.25 }).ToLine("any"), "lean_tenth_deg"));
    }

    [Fact]
    public void TheHeaderTellsTheColumnsInTheirOrder() => Assert.Equal(
        "name length_mm weight_g butt_x butt_y grip_x grip_y support_x support_y sight_x sight_y lean_tenth_deg grip_lower turned eye_relief sight_rear "
        + "butt_low butt_high feed_x feed_y feed_z box_rear box_front box_low box_high box_left box_right made_of",
        WeaponMeasures.Header.Replace('\t', ' '));

    [Fact]
    public void ALineHasANumberForEveryColumnAndThenWhatItIsMadeOf()
    {
        var line = Standard().ToLine("any");
        Assert.Equal(WeaponMeasures.Header.Split('\t').Length, line.Split('\t').Length);
        Assert.Equal("standard: stock-hook, handguard-open, sight-tube, muzzle-rings, feed-box, grip-plain, finish-green", Column(line, "made_of"));
    }

    [Fact]
    public void TheBodiesThatAreGivenAreTheOnesThatAreMeasured()
    {
        var mix = CarbineMix.Of(CarbineLibrary.Examples[0]);
        var recipe = CarbineBench.Middle();
        var bodies = mix.Frame.Assemble(mix.Frame.Range.As(recipe), mix.Parts, mix.Finish);
        Assert.Equal(Standard(), WeaponMeasures.Of(mix, recipe, bodies));
        var spine = bodies.Single(b => b.Name == "spine");
        Assert.Equal(spine.Mesh.Positions.Chunk(3).Max(at => at[0]) * 1000.0, WeaponMeasures.Of(mix, recipe, [spine]).Box.Front);
    }

    [Fact]
    public void TheFileIsItsHeaderAndALineForEachWeapon()
    {
        (string Name, CarbineLine Line)[] rows = [("one", CarbineLine.Read("light, 0.35, copy 3, barrel 300")), ("two", CarbineLine.Read("standard"))];
        var file = WeaponMeasures.File(rows);
        Assert.DoesNotContain('\r', file);
        var lines = file.Split('\n');
        Assert.Equal([WeaponMeasures.Header, Standard().ToLine("two"), ""], [lines[0], lines[2], lines[3]]);
        Assert.Equal(4, lines.Length);
        Assert.StartsWith("one\t800\t", lines[1], StringComparison.Ordinal);
        // What does not show in the numbers is told too.
        Assert.Equal(rows[0].Line.Write(), Column(lines[1], "made_of"));
    }

    private static WeaponMeasures Standard() => WeaponMeasures.Of(CarbineMix.Of(CarbineLibrary.Examples[0]), CarbineBench.Middle());

    private static string Column(string line, string name) => line.Split('\t')[Array.IndexOf(WeaponMeasures.Header.Split('\t'), name)];

    private static string NumbersOf(string name)
    {
        var line = WeaponListTests.Listed.Single(row => row.Name == name).Line;
        return string.Join(' ', WeaponMeasures.Of(line.Mix, line.Recipe).ToLine(name).Split('\t')[1..^1]);
    }
}
