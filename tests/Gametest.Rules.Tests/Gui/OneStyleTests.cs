using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests.Gui;

/// <summary>
/// The third of the four locks: how the interface looks stands in <c>client/Gui/GuiStyle.cs</c> and nowhere else. It is
/// not a list of what is forbidden, which always leaks, but of the few places that are allowed: every line of another
/// file that makes something to look at is counted, and each file has the number it has today. A new file has 0. A
/// number may only be made smaller.
/// </summary>
public partial class OneStyleTests
{
    private const string Gui = "Gui/";
    private const string StyleFile = Gui + "GuiStyle.cs";

    // In client/Gui: the view draws with the style's colours and sizes; the bench has its own buttons and stills.
    private static readonly Dictionary<string, int> InTheInterface = new(StringComparer.Ordinal)
    {
        [Gui + "GuiView.cs"] = 15,
        [Gui + "GuiBackdrop.cs"] = 3,
        [Gui + "GuiBench.cs"] = 3,
        [Gui + "GuiCheck.cs"] = 3,
    };

    // The rest of the client: today's lines and the test benches, which are older than the style. Match.cs has four more
    // than on main at 23 December 2026, for the line of the silo's hold (#119), which was on its way in then.
    private static readonly Dictionary<string, int> InTheRest = new(StringComparer.Ordinal)
    {
        ["Match.cs"] = 72,
        ["Match.tscn"] = 1,
        ["StartMenu.tscn"] = 12,
        ["Bench.cs"] = 12,
        ["RendererTest.tscn"] = 5,
        ["WalkGround.tscn"] = 3,
        ["CoarseView.cs"] = 1,
        ["CrateView.cs"] = 1,
        ["SiloView.cs"] = 1,
    };

    // The twelve that the review of 22 December 2026 got through the first lock, and some more.
    [Theory]
    [InlineData("Gui/Own.cs", "label.Modulate = new(1f, 0f, 0.8f);")]
    [InlineData("Gui/Own.cs", "SelfModulate = new Godot.Color(0f, 1f, 0f);")]
    [InlineData("Gui/Own.cs", """label.AddThemeColorOverride("font_color", new(0.2f, 1f, 0.2f));""")]
    [InlineData("Gui/Own.cs", """label.AddThemeStyleboxOverride("normal", box);""")]
    [InlineData("Gui/Own.cs", "DrawRect(box, GuiStyle.Of(GuiTone.Now), false, 6);")]
    [InlineData("Gui/Own.cs", "var own = GuiStyle.Of(GuiTone.White) with { R = 0.1f, G = 0.9f };")]
    [InlineData("Gui/Own.cs", """DrawString(font, at, "HELLO", HorizontalAlignment.Left, -1, 73);""")]
    [InlineData("Gui/Own.cs", "AddChild(new ColorRect { Color = new(0f, 0.4f, 1f) });")]
    [InlineData("Gui/Own.cs", """AddChild(new Label { Text = "HELLO" });""")]
    [InlineData("Gui/Own.tscn", """[node name="Own" type="Panel"]""")]
    [InlineData("Gui/Own.gdshader", "COLOR.r = 1.0;")]
    [InlineData("Hud.cs", """label.AddThemeFontSizeOverride("font_size", 71);""")]
    [InlineData("Hud.cs", "var box = new StyleBoxFlat();")]
    [InlineData("Hud.tscn", "modulate = Color(1, 0, 0.8, 1)")]
    [InlineData("Gui/Own.tres", "")]
    [InlineData("Gui/Own.cs", "var font = ThemeDB.FallbackFont;")]
    [InlineData("Gui/Own.cs", """var font = GD.Load<Font>("res://fonts/Other.ttf");""")]
    [InlineData("Gui/Own.cs", "var c = Colors.White;")]
    [InlineData("Gui/Own.cs", """var c = "#ff6a2a";""")]
    [InlineData("Gui/Own.cs", """var shader = new Shader { Code = "" };""")]
    [InlineData("Gui/Own.cs", "layer.DrawColoredPolygon(points, tone);")]
    public void AStyleOfItsOwnIsFound(string file, string line) => Assert.True(Places(file, line) > Allowed(file), line);

    // The same in a file that is allowed some: one more is one too many, and a number is the style's to give.
    [Theory]
    [InlineData("Gui/GuiView.cs", "ink.DrawRect(box, GuiStyle.Of(GuiTone.Now), false, 6);")]
    [InlineData("Gui/GuiView.cs", "var own = colour with { G = 0.9f };")]
    [InlineData("Gui/GuiLayout.cs", "var x = box.Position.X + 40;")]
    [InlineData("Gui/GuiLayout.cs", "var pixels = 73;")]
    [InlineData("Gui/GuiLayout.cs", "var wide = height * 0.7f;")]
    [InlineData("Gui/GuiBench.cs", """row.AddChild(new Label { Text = "HELLO" });""")]
    [InlineData("Match.cs", """line.AddThemeColorOverride("font_color", c); line.Modulate = c; line.SelfModulate = c; new Label(); new Label();""")]
    public void OneMoreIsOneTooMany(string file, string line) => Assert.True(Places(file, Read(file) + "\n" + line) > Allowed(file), line);

    [Theory]
    [InlineData("Gui/GuiLayout.cs", "var middle = y + (sizes.LineOf(GuiText.Small) * (i + 0.5f));")]
    [InlineData("Gui/GuiLayout.cs", "// Orange is the style's: new Color(1, 1, 1) here is a breach, and so is 40.")]
    [InlineData("Gui/GuiLayout.cs", "marks.Add(new LineMark(part, name, box, GuiTone.White));")]
    [InlineData("Own.cs", "material.AlbedoColor = new Color(0.4f, 0.4f, 0.4f);")]
    public void WhatAsksTheStyleAndWhatIsNoInterfaceAreLeftAlone(string file, string line) => Assert.Equal(0, Places(file, line));

    [Fact]
    public void NoFileHasMoreThanItHasToday()
    {
        var files = Files().ToList();
        Assert.Contains(StyleFile, files);
        Assert.Contains(Gui + "GuiLayout.cs", files);
        Assert.Contains("Match.cs", files);
        Assert.Empty(files
            .Where(f => f != StyleFile)
            .Select(f => (File: f, Places: Places(f, Read(f)), Allowed: Allowed(f)))
            .Where(f => f.Places > f.Allowed)
            .Select(f => $"{f.File}: {f.Places} places that make something to look at, and {f.Allowed} are allowed"));
    }

    // A number that is higher than it need be leaves room for one more.
    [Fact]
    public void TheNumbersOfTheInterfaceAreExact() =>
        Assert.All(InTheInterface, f => Assert.Equal(f.Value, Places(f.Key, Read(f.Key))));

    private static int Allowed(string file) => InTheInterface.GetValueOrDefault(file, InTheRest.GetValueOrDefault(file));

    // How many places in a file make something to look at. Comments do not count.
    private static int Places(string file, string text)
    {
        var lines = text.Split('\n').Select(l => Comment().Replace(l, string.Empty)).ToList();
        if (!file.StartsWith(Gui, StringComparison.Ordinal))
        {
            return lines.Sum(l => InterfaceInTheRest().Count(l));
        }

        // Only C# is allowed there: a scene, a theme or a shader would be a second place for the style.
        if (!file.EndsWith(".cs", StringComparison.Ordinal))
        {
            return 1 + lines.Count;
        }

        var numbers = file is Gui + "GuiView.cs" or Gui + "GuiLayout.cs" ? lines.Sum(l => Numbers().Count(l)) : 0;
        return numbers + lines.Sum(l => Style().Count(l));
    }

    private static IEnumerable<string> Files()
    {
        var client = ClientFolder();
        return Directory.EnumerateFiles(client, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(client, f).Replace('\\', '/'))
            .Where(f => !f.StartsWith("addons/", StringComparison.Ordinal) && !f.StartsWith(".godot/", StringComparison.Ordinal))
            .Where(f => !f.Contains("/bin/", StringComparison.Ordinal) && !f.Contains("/obj/", StringComparison.Ordinal))
            .Where(f => f.StartsWith(Gui, StringComparison.Ordinal)
                ? !f.EndsWith(".uid", StringComparison.Ordinal)
                : Path.GetExtension(f) is ".cs" or ".tscn" or ".tres" or ".theme" or ".gd" or ".gdshader" or ".gdshaderinc");
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(ClientFolder(), file));

    private static string ClientFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "client");
    }

    [GeneratedRegex(@"(^|\s)//.*$")]
    private static partial Regex Comment();

    // Anything that has a look: colours, themes, boxes, typefaces, shaders, the engine's own controls, and drawing.
    [GeneratedRegex(@"\bColors?\b|Modulate\b|\b\w*Theme\w*|(?i:stylebox)|\b\w*(?<!Off)Font\w*(?!Size\b)|\bLabel\w*|\bRichText\w*|\bPanel\w*|\b\w*ColorRect\b|\bNinePatch\w*|\bTexture(Rect|Button|ProgressBar)\b|\bShader\w*|\bCanvasItemMaterial\b|\bGradient\w*|\b[RGBAHSV8]{1,2}\s*=(?!=)|\.\bDraw\w*\s*\(|\bDraw(?!Veil|Shadow|Ink|MarksAlone)\w+\s*\(|""#?[0-9a-fA-F]{6}([0-9a-fA-F]{2})?""|\.(ttf|otf|woff2?|tres|theme|gdshader)\b")]
    private static partial Regex Style();

    // Numbers that are sizes or strengths. Halves and wholes, and one and two of something, are not.
    [GeneratedRegex(@"(?<![\w.""])(?!(?:0|1|2|0\.5)f?(?![\w.]))\d+(?:\.\d+)?f?\b")]
    private static partial Regex Numbers();

    // What an interface is made of; the colours of the world's own things are not counted.
    [GeneratedRegex(@"\bAddTheme\w*Override\b|\b(?:Self)?Modulate\b|(?i:stylebox)|\bLabelSettings\b|\bnew\s+(?:Label|RichTextLabel|Panel\w*|ColorRect|NinePatchRect|TextureRect|Theme|SystemFont|FontVariation)\b|""font_size""|theme_override_|\bmodulate\s*=|type=""(?:Label|RichTextLabel|Panel\w*|ColorRect|NinePatchRect|TextureRect|Theme|StyleBox\w*|FontVariation|SystemFont)""|\bDraw(?:String|StringOutline|MultilineString|Char|Rect|Circle|Arc|Line|MultiLine\w*|DashedLine|Polyline\w*|Polygon|ColoredPolygon|StyleBox|Texture\w*)\(")]
    private static partial Regex InterfaceInTheRest();
}
