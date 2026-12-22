using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests.Gui;

// The third of the four locks: colours, text sizes and typefaces of the interface stand in client/Gui/GuiStyle.cs only.
public partial class OneStyleTests
{
    private const string StyleFile = "GuiStyle.cs";

    // Today's lines in Match.cs go with part 2 and after. A number here may only be made smaller. One more than on main
    // at 22 December 2026 for each: the line of the silo's hold (#119) was on its way in then.
    private const int MatchTextSizesAtMost = 18;
    private const int MatchTextColoursAtMost = 14;

    [Theory]
    [InlineData("var c = new Color(1, 1, 1);")]
    [InlineData("var c = Colors.White;")]
    [InlineData("Color white = new(1, 1, 1);")]
    [InlineData("var c = Color.FromHtml(\"ff6a2a\");")]
    [InlineData("var c = Color.Color8(255, 106, 42);")]
    [InlineData("""var c = "#ff6a2a";""")]
    [InlineData("""label.AddThemeFontSizeOverride("font_size", 24);""")]
    [InlineData("label.AddThemeFontOverride(name, font);")]
    [InlineData("DrawString(font, at, words, fontSize: 24);")]
    [InlineData("var settings = new LabelSettings { FontSize = 24 };")]
    [InlineData("var font = new SystemFont();")]
    [InlineData("var font = ThemeDB.FallbackFont;")]
    [InlineData("""var font = GD.Load<FontFile>("res://fonts/Other.ttf");""")]
    [InlineData("var box = new StyleBoxFlat();")]
    [InlineData("COLOR = vec4(1.0, 0.4, 0.2, 1.0);")]
    public void AStyleOfItsOwnIsFound(string line) => Assert.Single(Breaches(line));

    [Theory]
    [InlineData("var size = sizes.Title;")]
    [InlineData("// Orange is GuiStyle's: new Color(1, 1, 1) here is a breach.")]
    [InlineData("DrawRect(line.Box, GuiStyle.Of(line.Tone, alpha));")]
    [InlineData("var least = Contrast(behind, ink);")]
    public void WhatAsksTheStyleIsLeftAlone(string line) => Assert.Empty(Breaches(line));

    [Fact]
    public void OnlyTheStyleFileHoldsAStyle()
    {
        var files = Directory.EnumerateFiles(Path.Combine(ClientFolder(), "Gui"), "*", SearchOption.AllDirectories)
            .Where(f => Path.GetExtension(f) is ".cs" or ".gdshader" or ".gdshaderinc" or ".tscn" or ".tres" or ".theme" or ".gd")
            .ToList();
        Assert.Contains(files, f => Path.GetFileName(f) == StyleFile);
        Assert.Empty(files
            .Where(f => Path.GetFileName(f) != StyleFile)
            .SelectMany(f => Breaches(File.ReadAllText(f)).Select(b => $"{Path.GetFileName(f)}: {b}")));
    }

    [Fact]
    public void TheOldLinesInTheMatchOnlyGetFewer()
    {
        var lines = File.ReadAllLines(Path.Combine(ClientFolder(), "Match.cs"));
        Assert.InRange(lines.Count(l => l.Contains("\"font_size\"", StringComparison.Ordinal)), 0, MatchTextSizesAtMost);
        Assert.InRange(lines.Count(l => TextColour().IsMatch(l)), 0, MatchTextColoursAtMost);
        Assert.DoesNotContain(lines, l => Typeface().IsMatch(l));
    }

    // The lines that hold a style of their own; what stands in a comment does not count.
    private static IEnumerable<string> Breaches(string text) => text.Split('\n')
        .Select(l => Comment().Replace(l, string.Empty).Trim())
        .Where(l => Colour().IsMatch(l) || TextSize().IsMatch(l) || Typeface().IsMatch(l));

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

    [GeneratedRegex(@"\bnew\s+Color\s*\(|\bColors\.|\bColor\.(From|Color8|\w*Html)|\bColor\s+\w+\s*=\s*new|""#?[0-9a-fA-F]{6}([0-9a-fA-F]{2})?""|\bStyleBox|\b(vec3|vec4)\s*\(\s*[0-9.]+\s*,\s*[0-9.]+\s*,|theme_override_(colors|styles)")]
    private static partial Regex Colour();

    [GeneratedRegex(@"font_size|\bAddThemeFontSizeOverride\b|\b[Ff]ontSize\s*[:=]\s*[0-9]")]
    private static partial Regex TextSize();

    [GeneratedRegex(@"\bAddThemeFontOverride\b|\b(SystemFont|FontFile|FontVariation|FallbackFont)\b|res://fonts|\.(ttf|otf|woff2?)\b")]
    private static partial Regex Typeface();

    [GeneratedRegex(@"\bModulate\s*=.*\bColors?\.")]
    private static partial Regex TextColour();
}
