using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Generators.Tests;

/// <summary>What stands twice, once in a shader and once here, is held together: the numbers of the two, in the order that they stand.</summary>
public partial class HighlandShaderTests
{
    internal static string Read(string path, [CallerFilePath] string here = "") => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", path));

    internal static string Shader(string name) => Read($"client/materials/{name}");

    /// <summary>A file of the client's, as text: it is not built here.</summary>
    internal static string Client(string name) => Read($"client/{name}");

    /// <summary>The giant's heading in the sky.</summary>
    internal static double GiantDegrees() => Numbers(From(Read("src/Gametest.Rules/RingedGiant.cs"), "double Heading = "))[0];

    /// <summary>The way that the layers in the mountains' cliffs lean, and how much they fall for each metre along it.</summary>
    internal static ((double X, double Z) Way, double Falls) LayersOfTheMountains()
    {
        var shader = Shader("highland_ground.gdshaderinc");
        var way = SignedNumber.Matches(From(shader, "const vec2 TO_GIANT = vec2(")).Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        return ((way[0], way[1]), Numbers(From(shader, "float layer = at.y + "))[0]);
    }

    private static string Generator(string name) => Read($"src/Gametest.Generators/{name}.cs");

    // What the two call by different names, and what only one of them needs.
    private static readonly (string Theirs, string Here)[] Names =
    [
        ("lump.x", "lx"), ("lump.y", "ly"), ("lump.z", "lz"), ("lump.w", "lw"), ("fine.x", "fx"), ("fine.y", "fy"), ("fine.z", "fz"), ("fine.w", "fw"), ("traits.b", "red"),
        ("mark.g", "mark.burnt"), ("mark.b", "mark.lush"), ("math.", ""),
    ];

    /// <summary>A line of arithmetic as the two would both write it: without brackets and spaces, in small letters, and with the same names. So a sign or a field is held as well as a number.</summary>
    private static string Same(string text)
    {
        var plain = text.ToLowerInvariant();
        foreach (var (theirs, here) in Names)
        {
            plain = plain.Replace(theirs, here, StringComparison.Ordinal);
        }

        return EmptyDecimals.Replace(Brackets.Replace(plain, ""), "$1");
    }

    [GeneratedRegex(@"(?<![\w.])\d+(\.\d+)?")]
    private static partial Regex Number { get; }

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex SignedNumber { get; }

    [GeneratedRegex(@"\bsun\.LightEnergy = ")]
    private static partial Regex EnergyGiven { get; }

    [GeneratedRegex(@"[\s();]")]
    private static partial Regex Brackets { get; }

    [GeneratedRegex(@"(\d)\.0(?!\d)")]
    private static partial Regex EmptyDecimals { get; }

    // A surface's weight in the ground's shader.
    [GeneratedRegex(@"(?:consider\(vec4\(|vec4 first = vec4\()(.*)\)(?:, first, second\))?;")]
    private static partial Regex Weight { get; }

    private static double[] Numbers(string text) => [.. Number.Matches(text).Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture))];

    /// <summary>The line that holds a piece of text, from there on.</summary>
    private static string From(string text, string start)
    {
        var at = text.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, $"'{start}' is not there");
        return text[(at + start.Length)..text.IndexOf('\n', at)];
    }

    [Fact]
    public void TheGroundIsCoveredAlikeInTheShaderAndHere()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        var weights = Weight.Matches(shader).Select(m => m.Groups[1].Value).Take(6).ToArray();
        string[] names = ["grass", "moss", "earth", "gravel", "granite", "rock"];
        Assert.Equal(names.Length, weights.Length);
        Assert.Equal(Same(From(shader, "float bare = ")), Same(From(here, "var bare = ")));
        foreach (var (name, weight) in names.Zip(weights))
        {
            // The shader's last three are the surface's number, its repeats in a metre and its bumps.
            Assert.Equal(Same(string.Join(',', weight.Split("), first")[0].Split(',')[..^3])), Same(From(here, $"var {name} = ")));
        }
    }

    [Fact]
    public void TheKnollsAreTheSameInTheShaderAndHere()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        Assert.Equal(Same(From(shader, "float knolls = ")), Same(From(here, "var knolls = ")));
        Assert.Equal(Same(From(shader, "knolls *= ")), Same(From(here, "knolls *= ")));
    }

    [Fact]
    public void TheFieldsOfChanceAreReadAtTheSamePlaces()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        Assert.Equal([211, 3], Numbers(From(shader, "broad_ = textureLod(chance, at.xz")));
        Assert.Equal([211, 211, 3], Numbers(From(here, "var broad = chance.At(x")));
        foreach (var name in new[] { "lump", "fine" })
        {
            var (theirs, ours) = (Numbers(From(shader, $"vec4 {name} = texture(chance, (mat2(vec2("))[..5], Numbers(From(here, $"var {name} = chance.At(")));
            // Theirs: two columns, and how large; ours: two rows, each with how large.
            Assert.Equal([ours[0], ours[3], ours[1], ours[4], ours[2]], theirs);
        }
    }

    [Fact]
    public void TheFinestOfTheFieldsIsLaidOverTheOtherAlike()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        Assert.Equal([0.55, 1, 40, 60, 1.13, 0.5], Numbers(From(shader, "		fine += ")));
        Assert.Equal([0.5, 0.55, 0.5], Numbers(From(here, "double Fine(double coarse, double small) => ")));
        Assert.Contains("chance.At(z / 1.13, x / 1.13)", here, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRainStandsInTheSameHollowsInTheShaderAndHere()
    {
        var (shader, here) = (Shader("land_weather.gdshaderinc"), Generator("LandFeet"));
        // The shader is given the three as one: how much of a hollow it is, how high the picture is, and how worn.
        Assert.Equal(
            Same(From(shader, "float level = wet * (")).Replace("of.x", "hollow", StringComparison.Ordinal).Replace("of.z", "worn", StringComparison.Ordinal).Replace("facing.y", "facing", StringComparison.Ordinal),
            Same(From(here, "var level = wet * (")).Replace("highlandground.smooth", "smoothstep", StringComparison.Ordinal));
        Assert.Equal([0, 0.07, 0.34], Numbers(From(shader, "float water = "))[..3]);
        Assert.Contains("level - (0.34 * PictureHeight)", here, StringComparison.Ordinal);
        Assert.Equal([0.35, 0.02], Numbers(From(Shader("highland_ground.gdshaderinc"), "float worn = mark.r + ")));
    }

    [Fact]
    public void TheWayOverThePlainIsTheSameInTheShaderAndHere()
    {
        var shader = Shader("highland.gdshaderinc");
        Assert.Equal([HighlandWay.Start.X, HighlandWay.Start.Z], Signed(From(shader, "const vec2 WAY_FROM = vec2(")));
        Assert.Equal([HighlandWay.Silo.X, HighlandWay.Silo.Z], Signed(From(shader, "const vec2 WAY_TO = vec2(")));
        Assert.Equal([HighlandWay.Bend], Signed(From(shader, "const float WAY_BEND = ")));

        static double[] Signed(string text) => [.. SignedNumber.Matches(text).Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture))];
    }

    /// <summary>
    /// The ground near the camera is drawn into the sun's shadow map as a body that is closed all round, or a low sun shines in under its edge and lights people from the knees down; what is farther off is
    /// <see cref="LandHorizon"/>'s, which begins where that is still there.
    /// </summary>
    [Fact]
    public void TheNearGroundCastsShadowsAsAClosedBody()
    {
        var shader = Shader("land_terrain.gdshaderinc");
        Assert.Equal([LandHorizon.FarMetres], Numbers(From(shader, "const float CASTS_METRES = ")));
        Assert.True(LandHorizon.NearMetres < LandHorizon.FarMetres);
        Assert.Contains("vec4 ends = land_ends(IN_SHADOW_PASS);", shader, StringComparison.Ordinal);
        Assert.Contains("place.y -= is_beyond ? 500.0 : 0.0;", shader, StringComparison.Ordinal);
    }

    /// <summary>The sun is weakened by the hills where one looks, for people and houses. What the land's shaders know of the hills themselves is divided by that, or the land would lose the sun twice; and
    /// the light without gloss, which has lost nothing, is not given anything again: far slopes shone white of it.</summary>
    [Fact]
    public void TheLandDoesNotLoseTheSunTwice()
    {
        Assert.Contains("* (1.0 - clouds_take * cloud) / sun_here;", Shader("highland.gdshaderinc"), StringComparison.Ordinal);
        Assert.Contains("sun_seen = sun_past_the_ground(root.xz) / hills_here;", Shader("highland_grass.gdshaderinc"), StringComparison.Ordinal);
        Assert.Contains("max(sun_seen, 0.0) * (SPECULAR_AMOUNT > 0.0 ? 1.0 : sun_here)", Shader("highland_ground.gdshaderinc"), StringComparison.Ordinal);
        Assert.Contains("LightSpecular = 0, LightCullMask = ThingsLayer", Client("LandLight.cs"), StringComparison.Ordinal);
        Assert.Contains("Math.Max(before.Shine * (1 - now.Overcast), LeastShine)", Client("LandLight.cs"), StringComparison.Ordinal);
    }

    /// <summary>What the hills leave of the sun is not a matter of the graphics' level: nobody is to see another sooner in middle than in rich.</summary>
    [Fact]
    public void TheHillsTakeAsMuchOfTheSunAtEveryLevel()
    {
        var light = Client("LandLight.cs");
        var follows = light[light.IndexOf("public void Follow(", StringComparison.Ordinal)..light.IndexOf("public void Dispose()", StringComparison.Ordinal)];
        Assert.DoesNotContain("quality", follows, StringComparison.OrdinalIgnoreCase);
        // What SunShare has worked out is what the sun and the shaders get, and nothing else.
        Assert.Contains("SunShare.At(energy, HighlandWeather.Left(maps.Field, looksAt.X, looksAt.Z, gone, take), hills);", follows, StringComparison.Ordinal);
        Assert.Contains("var hills = left.Follow(looksAt.X, looksAt.Z, (toSun.X, toSun.Y, toSun.Z), ShinesFrom, delta);", follows, StringComparison.Ordinal);
        Assert.Single(EnergyGiven.Matches(light));
        Assert.Contains("sun.LightEnergy = share.Energy;", follows, StringComparison.Ordinal);
        Assert.Contains("take, share);", follows, StringComparison.Ordinal);
        var maps = Client("PlaceMaps.cs");
        Assert.Contains("clouds = (gone, take, sun.Told);", maps, StringComparison.Ordinal);
        // By the names that SunShare has for them, each of them made once.
        Assert.Contains("SunNames = SunShare.At(1, 1, 1).Told.ToDictionary(t => t.Name, t => new StringName(t.Name));", maps, StringComparison.Ordinal);
        Assert.Matches(@"foreach \(var \(name, value\) in clouds\.Sun\)\s*\{\s*reader\(SunNames\[name\], value\);\s*\}", maps);
    }

    /// <summary>A pale cap of a pixel or two, shining, was a white point far brighter than anything else by day. At fourteen metres it has no gloss left and no lighter tone than dry ground.</summary>
    [Fact]
    public void ASmallPaleCapIsNoLamp()
    {
        var shader = Shader("land_fungus.gdshader");
        Assert.Equal([4, 14], Numbers(From(shader, "small = ramp(")));
        Assert.Contains("* sun * (1.0 - small);", shader, StringComparison.Ordinal);
        Assert.Contains("tone *= mix(1.0, min(0.14 / max(dot(tone, vec3(0.35, 0.5, 0.15)), 0.01), 1.0), small);", shader, StringComparison.Ordinal);
    }

    /// <summary>No bed ends in less than a pixel: its border would be a flight of steps, and creep when one walks.</summary>
    [Fact]
    public void NoBedsBorderIsNarrowerThanAPixel()
    {
        var shader = Shader("highland_ground.gdshaderinc");
        foreach (var (edge, of) in new[] { ("fallen_edge", "fallen"), ("dust_edge", "dust"), ("bed_edge", "fine.y") })
        {
            Assert.Matches($@"float {edge} = 0\.\d \* min\(fwidth\({of.Replace(".", "\\.", StringComparison.Ordinal)}\)", shader);
            Assert.Matches($@"ramp\(-?0\.\d - {edge}, 0\.\d \+ {edge}, ", shader);
        }

        Assert.Contains("goes_over = max(goes_over, 0.6 * min(fwidth(ahead), 1.0));", shader, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCloudsShadowIsTheSameInTheShaderAndHere()
    {
        var (shader, here) = (From(Shader("highland.gdshaderinc"), "float cloud = smoothstep("), From(Generator("HighlandWeather"), "return 1 - (take * HighlandGround.Smooth("));
        Assert.Equal([0.56, 0.74, 540, 1], Numbers(shader));
        Assert.Equal([0.56, 0.74, 540, 540, 1], Numbers(here));
    }

    /// <summary>
    /// The rows of wind combs, and the bare stretch behind each, are seen where the combs stand and the grass does not: the ground's shader draws them, and <see cref="LandCombs"/> and <see cref="LandHappened"/> say where
    /// things grow.
    /// </summary>
    [Fact]
    public void TheRowsOfCombsAreTheSameInTheShaderAndHere()
    {
        var (shader, here) = (Shader("highland.gdshaderinc"), Generator("LandCombs"));
        Assert.Equal([0.47, 0.56, 470, 0.37, 1], Numbers(From(shader, "float region = smoothstep(")));
        Assert.Equal([0.47, 0.56, 470, 0.37, 470, 0.37, 1], Numbers(From(here, "var region = HighlandGround.Smooth(")));
        Assert.Equal([LandCombs.RowMetres, 2.4, 97, 1], Numbers(From(shader, "float phase = fract(dot(place, WIND) / ")));
        Assert.Equal([2.4, 97, 97, 1], Numbers(From(here, "/ RowMetres) + ")));
        var (row, lee) = (Numbers(From(shader, "return lie.x * vec2(")), Numbers(From(here, "return (region * (")));
        Assert.Equal([0, 0.04, 0.17, 0.24, 0.17, 0.26, 1, 0.35, 0.62], row);
        Assert.Equal(row, lee);
        // For a place beside, the shader goes on from where it is between two rows, and asks for nothing more.
        Assert.Equal([LandCombs.RowMetres], Numbers(From(shader, "float phase = fract(lie.y + dot(beside, WIND) / ")));
    }

    /// <summary>The ground's shader asks how worn the old way is only so near to it as it can be, and what stands on the ground shades it only so far out as that is seen.</summary>
    [Fact]
    public void NothingIsLeftOutThatWouldBeSeen()
    {
        var (common, shader) = (Shader("highland.gdshaderinc"), Shader("highland_ground.gdshaderinc"));
        Assert.Contains("if (abs(at.y - stead.y - WAY_PAST) > WAY_LARGE.x + WAY_SMALL.x + 5.0) {", common, StringComparison.Ordinal);
        var bends = Enumerable.Range(-2_200, 4_400).Max(x => Math.Abs(LandWay.At(LandWay.Silo.X + x) - LandWay.Silo.Z - LandWay.Past));
        // A pixel is at the most three metres wide there, and the wheel's edge is drawn out as much.
        Assert.InRange(bends + 0.98 + 0.36 + 3, 30, LandWay.Large + LandWay.Small + 5);

        var silo = Numbers(From(shader, "if (max(own.x, own.y) < "))[0];
        var beside = Math.Max(silo - 1.35, 0);
        Assert.Equal([1.35, 0], Numbers(From(shader, "float beside = length(max(own - vec2(")));
        Assert.True(beside > 1.7 && 0.38 * Math.Exp(-7 * (silo - 1.37 - 0.12)) < 1 / 512.0, $"{silo}");
        var most = Numbers(From(shader, "smoothstep(0.4, "))[0];
        Assert.Equal([most, most], Numbers(From(shader, "if (dot(off, off) < ")));
    }

    /// <summary>What has happened there is worked out only where there is any of it. Where that begins it is still nothing, or it would have an edge as cut out with scissors.</summary>
    [Theory]
    [InlineData("if (broken > ", "pale = ramp(", "broken);")]
    [InlineData("if (scar.g > ", "glassy = ramp(", "scar.g);")]
    [InlineData("if (scar.b > ", "float bed = ramp(", "scar.b);")]
    public void WhatHasHappenedBeginsWithNothing(string asks, string gives, string by)
    {
        var shader = Shader("highland_ground.gdshaderinc");
        var last = "ramp(" + From(shader, gives);
        last = last[last.LastIndexOf("ramp(", StringComparison.Ordinal)..];
        Assert.EndsWith(by, last.TrimEnd(), StringComparison.Ordinal);
        Assert.InRange(Numbers(From(shader, asks))[0], 0, Numbers(last)[0]);
    }

    /// <summary>A vein is nothing here as faint as this, and never was: with more it would lose its thin ends.</summary>
    [Fact]
    public void AVeinIsLeftOutOnlyWhereThereIsNone() => Assert.InRange(Numbers(From(Shader("highland_ground.gdshaderinc"), "if (scar.a > "))[0], 0, 0.02);

    /// <summary>The clouds' dome has its middle in the camera. Drawn with the rest that one sees through it came last, and wiped out what hangs before it.</summary>
    [Fact]
    public void TheSkyIsDrawnBeforeAllElseThatOneSeesThrough()
    {
        var sky = Client("HighlandSky.cs");
        double Of(string shader) => double.Parse(Priorities.Match(From(sky, $"WornSurfaces.ShaderAt({shader})")).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var (moon, cloud) = (Of("MoonShader"), Of("CloudShader"));
        Assert.True(moon < cloud && cloud < 0, $"{moon} {cloud}");
        foreach (var path in Directory.EnumerateFiles(Path.Combine(Root(), "client"), "*.cs").Where(p => Path.GetFileName(p) != "HighlandSky.cs"))
        {
            var text = File.ReadAllText(path);
            Assert.All(Priorities.Matches(text), m => Assert.True(int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) > cloud, $"{Path.GetFileName(path)}: {m.Value}"));
        }
    }

    /// <summary>A strand is thinner than a pixel from some way off, and would be a row of dashes there.</summary>
    [Fact]
    public void AStrandIsNeverThinnerThanAPixel()
    {
        var shader = Shader("land_strand.gdshader");
        Assert.Contains("VERTEX += NORMAL * max(needs - HALF, 0.0);", shader, StringComparison.Ordinal);
        // From its middle to its edge, in pixels: a half and a little more.
        Assert.InRange(Numbers(From(shader, "float needs = "))[0], 0.5, 1);
    }

    [Fact]
    public void WhereNothingGrowsBackIsTheSameInTheShaderAndHere()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("LandStead"));
        double Here(string name) => Numbers(From(here, $"private const double {name} = "))[0];
        Assert.Equal([Here("RimBares"), Here("GlassBares")], Numbers(From(shader, "mark.r = max(mark.r, max(")).Where(n => n > 0));
        Assert.Equal([Here("LeeBares"), Here("RowBares")], Numbers(From(shader[shader.IndexOf("vec2 combs = ", StringComparison.Ordinal)..], "mark.r = max(mark.r, max(")));
        // Neither where something else has happened: from so bare on they are fewer, and so much barer there are none.
        Assert.Equal([1, 0.1, 0.5], Numbers(From(shader, "float left_alone = (1.0 - only_earth) * (")));
        Assert.Equal([0.1, 0.4, 0, 1], Numbers(From(here, "var left = 1 - Math.Clamp(")));
    }

    /// <summary>What a graphics card may answer with anything: a power of what is less than nothing, and the way of what has no length. One maker's cards draw it as it was meant, and another's draw black blocks.</summary>
    [Fact]
    public void NothingIsAskedOfAGraphicsCardThatItNeedNotAnswer()
    {
        // These are never less than nothing by what they are.
        string[] known = ["facing", "of.z", "to_sun", "colour.rgb / vec3(0.25, 0.132, 0.085)", "near_metres / max(away, near_metres)"];
        foreach (var path in Directory.EnumerateFiles(Path.Combine(Root(), "client", "materials"), "*land*.gdshader*").Where(p => !p.EndsWith(".uid", StringComparison.Ordinal)))
        {
            var lines = File.ReadAllLines(path).Select(l => l.Split("//")[0]).ToArray();
            Assert.All(lines.SelectMany(l => Powers.Matches(l).Select(m => First(l, m.Index + m.Length))), b => Assert.True(b.StartsWith("max(", StringComparison.Ordinal) || known.Contains(b), $"{Path.GetFileName(path)}: pow of '{b}'"));
            Assert.All(lines.SelectMany(l => Crossed.Matches(l).Select(m => First(l, m.Index + "normalize(".Length))), b => Assert.True(b.Contains("1e-5", StringComparison.Ordinal) || b == "cross(axis, giant)", $"{Path.GetFileName(path)}: the way of '{b}'"));
        }

        // All up to the comma or bracket that ends it.
        static string First(string line, int from)
        {
            var (at, open) = (from, 0);
            for (; at < line.Length && (open > 0 || line[at] is not (',' or ')')); at++)
            {
                open += line[at] switch { '(' => 1, ')' => -1, _ => 0 };
            }

            return line[from..at];
        }
    }

    private static string Root([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "..");

    [GeneratedRegex(@"RenderPriority = (-?\d+)")]
    private static partial Regex Priorities { get; }

    [GeneratedRegex(@"\bpow\(")]
    private static partial Regex Powers { get; }

    [GeneratedRegex(@"\bnormalize\(cross\(")]
    private static partial Regex Crossed { get; }
}
