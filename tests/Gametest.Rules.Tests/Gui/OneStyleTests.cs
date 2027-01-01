using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests.Gui;

/// <summary>
/// The third of the four locks: how the interface looks stands in <c>client/Gui/GuiStyle.cs</c> and nowhere else. For the
/// other files in that folder this says what is allowed, and all else is red. For the rest of the client, which is older
/// than the style, each file has a count of the places that make interface: it may fall and not rise. It stops habit, not
/// intent: a look fetched by uid, spelt with escapes or handed over as text from another project is for a reviewer to see.
/// </summary>
public partial class OneStyleTests
{
    private const string Gui = "Gui/";
    private const string StyleFile = Gui + "GuiStyle.cs";
    private const string DrawingFile = Gui + "GuiView.cs";

    // The one that paints a picture of its own, dot by dot: the machine's pointer is one, and no surface to draw on.
    private const string PaintingFile = Gui + "GuiPointer.cs";

    // What may be made with "new" in the interface's folder: a bare surface to draw on, a place, a list, and its own parts.
    private static readonly HashSet<string> MayBeMade = new(StringComparer.Ordinal)
    {
        "Control", "SubViewport", "BackBufferCopy",
        "Vector2", "Rect2", "List", "Dictionary", "HashSet",
        "GuiLayout", "GuiSizes", "GuiView", "Shown", "WordsMark", "KeyMark", "LineMark", "VeilMark", "BagButtons", "DotMark", "ArrowMark", "CornerMark", "StartNow",
    };

    // The one exception: the bench's own tools and the measuring, with buttons and lists of the engine's. They are never on
    // the screen in a match, which OnlyTheBenchHasTheBenchsTools asks. The last ones come with the visual drafts.
    private static readonly HashSet<string> TheBenchsOwn = new(StringComparer.Ordinal)
    {
        "Bench.cs", Gui + "GuiBench.cs", Gui + "GuiBackdrop.cs", Gui + "GuiCheck.cs",
        "TargetView.cs", "TargetPages.cs", "ThingsView.cs", "HandsView.cs", "FamilyView.cs", "PlaceView.cs", "PlaceControls.cs", "PlaceLayers.cs", "OutpostPage.cs",
        "MixPickers.cs", "MixLine.cs", "WearSlider.cs", "WearRow.cs", "PictureNotes.cs", "Audio/SoundBench.cs", "FigureChoice.cs", "PeopleTestPage.cs",
    };

    // The rest of the client, with the most places each may have; a file that is not here has none. Match.cs has room for
    // four more than on main at 23 December 2026, for the line of the silo's hold (#119), which was on its way in then.
    private static readonly Dictionary<string, int> AtMost = new(StringComparer.Ordinal)
    {
        ["Match.cs"] = 72,
        ["Match.tscn"] = 1,
        ["StartMenu.tscn"] = 19,
        ["RendererTest.tscn"] = 5,
        ["WalkGround.tscn"] = 7,
        ["CoarseView.cs"] = 1,
        ["CrateView.cs"] = 1,
        ["SiloView.cs"] = 1,
    };

    // The ways that got through the two locks before this one, and some more; each in a file of its own.
    [Theory]
    [InlineData("Gui/Own.cs", "AddChild(new Line2D { DefaultColor = new(1f, 0f, 0.8f), Width = 17 });")]
    [InlineData("Gui/Own.cs", "line.DefaultColor = tone;")]
    [InlineData("Gui/Own.cs", """button.Set("modulate", "lime");""")]
    [InlineData("Gui/Own.cs", """button.Set("theme_override_font_sizes/font_size", size);""")]
    [InlineData("Gui/Own.cs", """AddChild(new Button { Text = "HELLO" });""")]
    [InlineData("Gui/Own.cs", "private readonly ProgressBar bar = new();")]
    [InlineData("Gui/Own.cs", "AddChild(new Sprite2D());")]
    [InlineData("Gui/Own.cs", """picture.Texture = GD.Load<Texture2D>("res://own.png");""")]
    [InlineData("Gui/Own.cs", "const float Wide = 73;")]
    [InlineData("Gui/Own.cs", "KeyBox.BgColor = new(1f, 0f, 1f);")]
    [InlineData("Gui/Own.cs", "label.Modulate = new(1f, 0f, 0f);")]
    [InlineData("Gui/Own.cs", "SelfModulate = new Godot.Color(0f, 1f, 0f);")]
    [InlineData("Gui/Own.cs", """label.AddThemeStyleboxOverride("normal", box);""")]
    [InlineData("Gui/Own.cs", "DrawRect(box, GuiStyle.Of(GuiTone.Now));")]
    [InlineData("Gui/Own.cs", "layer.DrawColoredPolygon(points, tone);")]
    [InlineData("Gui/Own.cs", "var own = GuiStyle.Of(GuiTone.White) with { R = 0, G = 1 };")]
    [InlineData("Gui/Own.cs", "AddChild(new ColorRect());")]
    [InlineData("Gui/Own.cs", "var font = ThemeDB.FallbackFont;")]
    [InlineData("Gui/Own.cs", "var c = Colors.White;")]
    [InlineData("Gui/Own.cs", "layer.Material = own;")]
    [InlineData("Gui/Own.cs", """var shader = new Shader { Code = "" };""")]
    [InlineData("Gui/Own.tscn", "")]
    [InlineData("Gui/Own.gdshader", "COLOR.r = 1.0;")]
    [InlineData("Gui/Own.tres", "")]
    [InlineData("Gui/GuiView.cs", "ink.DrawRect(box, GuiStyle.Of(GuiTone.Now), false, 6);")]
    [InlineData("Gui/Own.cs", "badge.SetPixel(x, y, GuiStyle.Of(GuiTone.Now));")]
    [InlineData("Gui/Own.cs", "badge.SetPixelv(at, GuiStyle.Of(GuiTone.Now));")]
    [InlineData("Gui/Own.cs", "var badge = Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgba8);")]
    [InlineData("Gui/GuiView.cs", "badge.SetPixel(x, y, GuiStyle.Of(GuiTone.Now));")]
    [InlineData("Gui/GuiLayout.cs", "var wide = height * 0.7f;")]
    [InlineData("Hud.cs", """label.AddThemeFontSizeOverride("font_size", 71);""")]
    [InlineData("Hud.cs", "var box = new StyleBoxFlat();")]
    [InlineData("Hud.cs", "AddChild(new Button());")]
    [InlineData("Hud.cs", "private readonly ProgressBar bar = new();")]
    [InlineData("Hud.cs", "AddChild(new Line2D { Width = 17 });")]
    [InlineData("Hud.cs", "AddChild(new Sprite2D());")]
    [InlineData("Hud.cs", """button.Set("modulate", "lime");""")]
    [InlineData("Hud.tscn", "modulate = Color(1, 0, 0.8, 1)")]
    [InlineData("Hud.tscn", """[node name="Own" type="Line2D" parent="."]""")]
    public void AStyleOfItsOwnIsFound(string file, string line) => Assert.NotNull(Wrong(file, line));

    [Theory]
    [InlineData("Gui/GuiLayout.cs", "var middle = y + (sizes.LineOf(GuiText.Small) * (i + 0.5f)); // 40 and new Color(1, 1, 1)")]
    [InlineData("Gui/GuiLayout.cs", """marks.Add(new LineMark(part, "line 40", box, GuiTone.White));""")]
    [InlineData("Gui/Own.cs", "layer.Material = GuiStyle.ShadowMaterial(sizes);")]
    [InlineData("Gui/GuiView.cs", "ink.DrawRect(box, GuiStyle.Of(GuiTone.Now));")]
    [InlineData("Gui/GuiPointer.cs", "picture.SetPixel(x, y, GuiStyle.Of(GuiTone.White, ink));")]
    [InlineData("HandsView.cs", "AddChild(new Button());")]
    [InlineData("Own.cs", "material.AlbedoColor = new Color(0.4f, 0.4f, 0.4f);")]
    public void WhatAsksTheStyleAndWhatIsNoInterfaceIsLeftAlone(string file, string line) => Assert.Null(Wrong(file, line));

    // A file may have what it has, and less; a line more than its number is red, and says where and what to do.
    [Fact]
    public void ANumberMayFallAndNotRise()
    {
        string Lines(int count) => string.Join('\n', Enumerable.Repeat("line.SelfModulate = c;", count));
        Assert.Null(Wrong("Match.cs", Lines(AtMost["Match.cs"])));
        Assert.Null(Wrong("Match.cs", Lines(3)));
        var told = Wrong("Match.cs", Lines(AtMost["Match.cs"] + 1));
        Assert.Contains("Match.cs has 73 places that make interface, and at most 72 are allowed", told, StringComparison.Ordinal);
        Assert.Contains("ask GuiStyle", Wrong(Gui + "Own.cs", "\nvar a = new Button();"), StringComparison.Ordinal);
        Assert.Contains("client/Gui/Own.cs, line 2: \"new Button\"", Wrong(Gui + "Own.cs", "\nvar a = new Button();"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheClientHasOneStyle()
    {
        var files = Files().ToList();
        Assert.Superset(new HashSet<string> { StyleFile, DrawingFile, Gui + "GuiLayout.cs", "Match.cs" }, files.ToHashSet());
        var wrong = files.Select(f => Wrong(f, Read(f))).OfType<string>().ToList();
        if (wrong.Count > 0)
        {
            Assert.Fail(string.Join('\n', wrong));
        }
    }

    [Fact]
    public void OnlyTheBenchHasTheBenchsTools()
    {
        var tools = new Regex($@"\b(?:{string.Join('|', TheBenchsOwn.Where(f => f != "Bench.cs").Select(Path.GetFileNameWithoutExtension))})\b");
        Assert.All(["Match.cs", "Match.tscn", "Player.cs", "StartMenu.cs", StyleFile, DrawingFile], f => Assert.DoesNotMatch(tools, Code(Read(f))));
    }

    // What is wrong in a file and what to do about it, or null.
    private static string? Wrong(string file, string text)
    {
        if (file == StyleFile || TheBenchsOwn.Contains(file))
        {
            return null;
        }

        var lines = text.Split('\n');
        if (file.StartsWith(Gui, StringComparison.Ordinal))
        {
            var found = file.EndsWith(".cs", StringComparison.Ordinal)
                ? lines.SelectMany((l, i) => InTheInterface(file, l).Select(w => $"client/{file}, line {i + 1}: \"{w.What}\". {w.Allowed}")).ToList()
                : [$"client/{file}: only C# is allowed in client/Gui. A scene, a theme or a shader would be a second place for the style: ask GuiStyle, and draw it in GuiView."];
            return found.Count == 0 ? null : string.Join('\n', found);
        }

        var at = lines.SelectMany((l, i) => MakesInterface().Matches(NoComment(l)).Select(_ => i + 1)).ToList();
        var most = AtMost.GetValueOrDefault(file);
        return at.Count <= most ? null
            : $"client/{file} has {at.Count} places that make interface, and at most {most} are allowed (lines {string.Join(", ", at)}). "
            + "Say it through GuiNow and GuiView instead, which ask GuiStyle how it looks. A tool for the bench is named in TheBenchsOwn.";
    }

    private static IEnumerable<(string What, string Allowed)> InTheInterface(string file, string line)
    {
        var code = Code(line);
        foreach (var made in Made().Matches(code).Where(m => !MayBeMade.Contains(m.Groups["type"].Value)))
        {
            yield return (made.Value, "Only these are made here: " + string.Join(", ", MayBeMade) + ". For anything with a look, ask GuiStyle.");
        }

        foreach (Match look in Looks().Matches(code))
        {
            yield return (look.Value, "Colours, typefaces, boxes and materials are GuiStyle's: ask GuiStyle for a tone (GuiStyle.Of) or a text (GuiText).");
        }

        foreach (Match named in ByName().Matches(code))
        {
            yield return (named.Value, "Nothing is set or fetched by its name in text here: set the property itself, and ask GuiStyle for what it should be.");
        }

        foreach (Match number in Numbers().Matches(code))
        {
            yield return (number.Value, "Only 0, 0.5, 1 and 2 are written here. A size or a strength is GuiStyle's: ask GuiStyle or GuiSizes, or give it a name there.");
        }

        if (file != DrawingFile && Draws().Match(code) is { Success: true } draws)
        {
            yield return (draws.Value, "Only GuiView draws: add a mark in GuiLayout, and ask GuiStyle for its tone.");
        }

        if (file != PaintingFile && Paints().Match(code) is { Success: true } paints)
        {
            yield return (paints.Value, "No picture is painted here, but the pointer's in GuiPointer: add a mark in GuiLayout, and GuiView draws it.");
        }
    }

    private static string NoComment(string line) => Comment().Replace(line, string.Empty);

    // Without comments, and with every text empty.
    private static string Code(string text) => string.Join('\n', text.Split('\n').Select(l => Texts().Replace(NoComment(l), "\"\"")));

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

    [GeneratedRegex(@"""(?:\\.|[^""\\])*""")]
    private static partial Regex Texts();

    // "new Button", and "Button own = new(".
    [GeneratedRegex(@"\bnew\s+(?:\w+\.)*(?<type>[A-Z]\w*)|\b(?<type>[A-Z]\w*)(?:<[^=;]*>)?\??\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex Made();

    // The members and types that carry a look, whoever has them; a material or a picture may come from GuiStyle.
    [GeneratedRegex(@"\b\w*(?:Color(?!ed)|Modulate|Theme|Style[Bb]ox|(?<!Off)Font|LabelSettings|Shader|Gradient)\w*|\b(?:Material|Texture|Icon)\s*=(?!=)(?!\s*GuiStyle\.)|\b[RGBHSV]8?\s*=(?!=)")]
    private static partial Regex Looks();

    [GeneratedRegex(@"\b(?:Set|SetDeferred|SetIndexed|Call|CallDeferred|TweenProperty|Load)(?:<\w*>)?\s*\(")]
    private static partial Regex ByName();

    [GeneratedRegex(@"(?<![\w.])(?!(?:0|1|2|0\.5)f?(?![\w.]))\d+(?:\.\d+)?f?\b")]
    private static partial Regex Numbers();

    [GeneratedRegex(@"\bDraw\w+\s*\(")]
    private static partial Regex Draws();

    [GeneratedRegex(@"\bSetPixelv?\s*\(|\bImage\.Create\w*\s*\(")]
    private static partial Regex Paints();

    // What an interface is made of; the colours of the world's own things are not counted.
    [GeneratedRegex(@"\bAddTheme\w*Override\b|\b(?:Self)?Modulate\b|(?i:stylebox)|\bLabelSettings\b|(?:\bnew\s+|type="")(?:\w*(?:Label|Button|Panel|PanelContainer|ColorRect|TextureRect|NinePatchRect|ProgressBar|Line2D|Polygon2D|Sprite2D)|LineEdit|TextEdit|ItemList|Theme|SystemFont|FontVariation)\b|\b(?:\w*Button|\w*Label|ProgressBar|Line2D|Sprite2D|Polygon2D)\s+\w+\s*=\s*new\s*\(|""font_size""|theme_override_|\bmodulate\s*=|\.Set(?:Deferred|Indexed)?\(\s*""\w*(?:modulate|theme|color|style)|\bDraw(?:String|StringOutline|MultilineString|Char|Rect|Circle|Arc|Line|MultiLine\w*|DashedLine|Polyline\w*|Polygon|ColoredPolygon|StyleBox|Texture\w*)\(")]
    private static partial Regex MakesInterface();
}
