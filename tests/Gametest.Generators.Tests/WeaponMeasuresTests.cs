using System.Globalization;
using System.Numerics;

namespace Gametest.Generators.Tests;

public class WeaponMeasuresTests
{
    [Fact]
    public void TheStandardsLine() => Assert.Equal(
        "860 3008 -240 0 47 -90 368 -31 130 83 175 0 0 60 78 -76 35 206 -187 0 -240 620 -216 106 -26 38 5072 2451", NumbersOf("standard"));

    [Fact]
    public void TheHuntersLine() => Assert.Equal(
        "1190 4483 -300 0 28 -89 419 -32 135 75 120 2 1 85 15 -67 32 205 -172 0 -300 890 -219 150 -27 64 5592 2967", NumbersOf("hunter's"));

    [Fact]
    public void TheRearFeedsLine() => Assert.Equal(
        "860 3008 -240 0 47 -90 368 -31 130 83 175 0 1 60 78 -76 35 -72 -173 0 -240 620 -178 106 -26 38 5343 2535", NumbersOf("rear-feed"));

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
        + "butt_low butt_high feed_x feed_y feed_z box_rear box_front box_low box_high box_left box_right made_of surface_cm2 volume_cm3",
        WeaponMeasures.Header.Replace('\t', ' '));

    [Fact]
    public void ALineHasSomethingForEveryColumnAndTellsWhatItIsMadeOf()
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

    [Fact]
    public void ABoxHasTheSurfaceAndTheVolumeOfABox()
    {
        // 30 x 20 x 10 cm.
        var box = Extrude.Prism([(0, 0), (0.3f, 0), (0.3f, 0.2f), (0, 0.2f)], 0.05f);
        Assert.Equal(("2200", "6000"), SurfaceAndVolume(box));
        // Two that lie in each other count twice.
        Assert.Equal(("4400", "12000"), SurfaceAndVolume(box, box));
    }

    [Fact]
    public void ABodyThatIsTurnedOrMovedHasTheSameSurfaceAndVolume()
    {
        var brake = HeavyBodies().Single(b => b.Name == "muzzle brake").Mesh;
        var there = SurfaceAndVolume(brake);
        Assert.Equal(there, SurfaceAndVolume(Changed(brake, at => at + new Vector3(0.4f, -0.3f, 0.2f))));
        Assert.Equal(there, SurfaceAndVolume(Changed(brake, at => Vector3.Transform(at, Quaternion.CreateFromYawPitchRoll(0.4f, 1.1f, -2f)))));
    }

    [Fact]
    public void ABrakeRemadeInsideItsOutlineMovesTheSurfaceOrTheVolume()
    {
        var before = HeavyBodies();
        // The foremost block of the square brake is made 6 mm narrower. Seen from the side not a point of it has moved.
        var after = before.Select(b => b.Name != "muzzle brake" ? b : b with
        {
            Mesh = Changed(b.Mesh, at => at.X > 0.607f && MathF.Abs(at.Z) > 0.012f ? at with { Z = at.Z - (0.003f * MathF.Sign(at.Z)) } : at),
        }).ToList();
        var (old, remade) = (Heavy(before), Heavy(after));
        string[] told = ["surface_cm2", "volume_cm3"];
        var others = WeaponMeasures.Header.Split('\t').Except(told).ToList();
        Assert.Equal(others.Select(name => Column(old, name)), others.Select(name => Column(remade, name)));
        Assert.NotEqual(told.Select(name => Column(old, name)), told.Select(name => Column(remade, name)));

        static string Heavy(IReadOnlyList<TargetPart> bodies) => WeaponMeasures.Of(HeavyMix(), CarbineBench.Middle(), bodies).ToLine("heavy");
    }

    [Fact]
    public void NoBodyOfTheFifteenIsTurnedInsideOut() => Assert.All(WeaponListTests.Listed, row =>
    {
        var (mix, recipe) = (row.Line.Mix, row.Line.Recipe);
        Assert.All(mix.Frame.Assemble(mix.Frame.Range.As(recipe), mix.Parts, mix.Finish), body => Assert.True(ShapeChecks.SignedVolume(body.Mesh) > 0, body.Name));
        Assert.True(int.Parse(Column(WeaponMeasures.Of(mix, recipe).ToLine(row.Name), "volume_cm3"), CultureInfo.InvariantCulture) > 0);
    });

    private static CarbineMix HeavyMix() => CarbineMix.Of(CarbineLibrary.Examples.Single(e => e.Name == "heavy"));

    private static IReadOnlyList<TargetPart> HeavyBodies()
    {
        var mix = HeavyMix();
        return mix.Frame.Assemble(mix.Frame.Range.As(CarbineBench.Middle()), mix.Parts, mix.Finish);
    }

    private static Mesh Changed(Mesh mesh, Func<Vector3, Vector3> change) =>
        mesh with { Positions = [.. mesh.Positions.Chunk(3).Select(at => change(new(at[0], at[1], at[2]))).SelectMany(at => new[] { at.X, at.Y, at.Z })] };

    private static (string Surface, string Volume) SurfaceAndVolume(params Mesh[] meshes)
    {
        var line = WeaponMeasures.Of(HeavyMix(), CarbineBench.Middle(), [.. meshes.Select(m => new TargetPart("any", m, Treatment.HeatedSteel))]).ToLine("any");
        return (Column(line, "surface_cm2"), Column(line, "volume_cm3"));
    }

    private static WeaponMeasures Standard() => WeaponMeasures.Of(CarbineMix.Of(CarbineLibrary.Examples[0]), CarbineBench.Middle());

    private static string Column(string line, string name) => line.Split('\t')[Array.IndexOf(WeaponMeasures.Header.Split('\t'), name)];

    private static string NumbersOf(string name)
    {
        var line = WeaponListTests.Listed.Single(row => row.Name == name).Line;
        var told = WeaponMeasures.Of(line.Mix, line.Recipe).ToLine(name).Split('\t');
        return string.Join(' ', told.Skip(1).Where((_, at) => WeaponMeasures.Header.Split('\t')[at + 1] != "made_of"));
    }
}
