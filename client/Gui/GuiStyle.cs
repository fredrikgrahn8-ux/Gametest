using Godot;

namespace Gametest.Client.Gui;

/// <summary>What a mark says with its tone. A tone is never alone: a word, a form or a place says the same.</summary>
internal enum GuiTone
{
    /// <summary>What is to be read.</summary>
    White,

    /// <summary>What matters less, or is not ready.</summary>
    Dimmed,

    /// <summary>Do this now.</summary>
    Now,

    /// <summary>Words on the orange.</summary>
    OnNow,

    /// <summary>The part of a line that is not reached yet.</summary>
    Unreached,
}

/// <summary>The sizes of text; there are no others.</summary>
internal enum GuiText
{
    /// <summary>What it is, and the time that is left.</summary>
    Title,

    /// <summary>The same in a list where nothing is chosen: a title in the lighter weight.</summary>
    QuietTitle,

    /// <summary>The names in the unfolded row.</summary>
    Name,

    /// <summary>The name of an ability that is not ready, or of an empty place: the same in the lighter weight.</summary>
    QuietName,

    /// <summary>Facts and reasons.</summary>
    Small,

    /// <summary>The name of a key, in its outline.</summary>
    Key,

    /// <summary>The name of the key at rest.</summary>
    RestingKey,

    /// <summary>The heading of the bag.</summary>
    Heading,
}

/// <summary>
/// The one place that holds the interface's colours, text sizes, typeface, distances and time (design, 22 December 2026:
/// "The quiet screen"). A test is red when any other file under <c>client/Gui</c> holds one of its own. The typeface is
/// Barlow Semi Condensed by the Barlow Project Authors under the SIL Open Font License (<c>client/fonts/OFL.txt</c>),
/// taken unchanged from google/fonts at a04e6ec, <c>ofl/barlowsemicondensed</c>.
/// </summary>
internal static class GuiStyle
{
    /// <summary>The height that the sizes below are given for; they follow the window's.</summary>
    public const float DesignHeight = 1080f;

    /// <summary>
    /// The smallest a text may be on any screen, in its pixels. In a low window the small sizes stop here, and take a
    /// larger share of the picture instead.
    /// </summary>
    public const int ReadablePixels = 15;

    /// <summary>The time to come and to go.</summary>
    public const float ComeAndGoSeconds = 0.18f;

    /// <summary>How much of the world the open bag takes away.</summary>
    public const float BagVeil = 0.65f;

    /// <summary>The whole darkening, behind words.</summary>
    public const float ShadeWords = 1f;

    /// <summary>How much of the world the inside of a key's outline hides, so that its name is read on any ground.</summary>
    public const float KeyDark = 0.45f;

    /// <summary>How strong the outline of a dimmed key is; its name is as strong as other dimmed words.</summary>
    public const float DimmedOutline = 0.6f;

    /// <summary>The share of the darkening behind keys, dots and arrows.</summary>
    public const float ShadeMarks = 0.35f;

    /// <summary>The most marks with a darkening in one part of the screen.</summary>
    public const int ShadesMost = 24;

    /// <summary>
    /// The darkening of the quiet screen. It has two parts: one close to the words, which carries their contrast, and a
    /// wide faint one round it, which takes away the edge.
    /// </summary>
    public static readonly GuiShade ShadeQuiet = new(new Vector2(0.46f, 0.22f), new Vector2(14, 46), new Vector2(11, 20), 16);

    /// <summary>The darkening when there is more to read at once: with Alt held, or two things. It keeps closer to the words.</summary>
    public static readonly GuiShade ShadeFull = new(new Vector2(0.56f, 0.15f), new Vector2(7, 44), new Vector2(7, 17), 9);

    /// <summary>
    /// The shape of the darkening, worked out for each pixel from the distance to the nearest lines of text: lines that
    /// lie close melt together, the strongest decides, and it fades out without an edge.
    /// </summary>
    public const string ShadeShader = """
        shader_type canvas_item;
        const int MOST = 24;
        uniform vec4 tone;
        uniform vec2 extent;
        uniform vec4 boxes[MOST];
        uniform float strengths[MOST];
        uniform int count;
        uniform float melt;
        uniform vec2 most;
        uniform vec2 half_way;
        uniform vec2 softness;

        void fragment() {
            vec2 at = UV * extent;
            float near = 0.0;
            float heavy = 0.0;
            float strength = 0.0;
            for (int i = 0; i < count; i++) {
                vec2 off = abs(at - boxes[i].xy) - boxes[i].zw;
                float away = length(max(off, vec2(0.0))) + min(max(off.x, off.y), 0.0);
                float share = exp(-away / melt);
                near += share;
                float weight = share * pow(strengths[i], 4.0);
                heavy += weight;
                strength += weight * strengths[i];
            }

            float away = -melt * log(max(near, 1e-20));
            vec2 hides = most * strength / max(heavy, 1e-20) / (1.0 + exp((vec2(away) - half_way) / softness));
            COLOR = vec4(tone.rgb, 1.0 - (1.0 - hides.x) * (1.0 - hides.y));
        }
        """;

    private const string MediumPath = "res://fonts/BarlowSemiCondensed-Medium.ttf";
    private const string SemiBoldPath = "res://fonts/BarlowSemiCondensed-SemiBold.ttf";

    private static readonly Color WhiteColour = new(1f, 1f, 1f);
    private static readonly Color DimmedColour = Color.Color8(236, 231, 224);
    private static readonly Color OrangeColour = Color.Color8(255, 106, 42);
    private static readonly Color DarkColour = Color.Color8(12, 9, 6);

    private static readonly StyleBoxFlat KeyBox = new() { AntiAliasing = true };

    private static FontVariation? medium;
    private static FontVariation? semiBold;

    /// <summary>A tone's colour.</summary>
    public static Color Of(GuiTone tone, float alpha = 1f) => tone switch
    {
        GuiTone.White => WhiteColour with { A = alpha },
        GuiTone.Dimmed => DimmedColour with { A = alpha },
        GuiTone.Now => OrangeColour with { A = alpha },
        GuiTone.OnNow => DarkColour with { A = alpha },
        _ => WhiteColour with { A = 0.35f * alpha },
    };

    /// <summary>The darkening's colour, hiding the given share of the world.</summary>
    public static Color Dark(float share) => DarkColour with { A = share };

    /// <summary>Plain black or plain white, for the measuring to draw on.</summary>
    public static Color Plain(bool light) => light ? WhiteColour : new Color(0f, 0f, 0f);

    /// <summary>The typeface, in one of its two weights, with figures of one width so that a count does not shake.</summary>
    public static Font Typeface(GuiText text) => text is GuiText.Small or GuiText.QuietTitle or GuiText.QuietName
        ? medium ??= Load(MediumPath)
        : semiBold ??= Load(SemiBoldPath);

    /// <summary>A key: an outline, or filled when it is the one to press now.</summary>
    public static void DrawKey(CanvasItem on, Rect2 box, GuiTone tone, float line, float alpha)
    {
        ArgumentNullException.ThrowIfNull(on);
        KeyBox.SetCornerRadiusAll((int)MathF.Round(box.Size.Y / 6f));
        KeyBox.SetBorderWidthAll((int)line);
        KeyBox.BorderColor = Of(tone, tone == GuiTone.Dimmed ? DimmedOutline * alpha : alpha);
        KeyBox.BgColor = tone == GuiTone.Now ? Of(tone, alpha) : Dark(KeyDark * alpha);
        on.DrawStyleBox(KeyBox, box);
    }

    private static FontVariation Load(string path) => new()
    {
        BaseFont = GD.Load<FontFile>(path),
        OpentypeFeatures = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("tnum")] = 1 },
    };
}

/// <summary>The shape of the darkening; distances are in pixels at the design's height.</summary>
/// <param name="Most">How much of the world each part hides at its most.</param>
/// <param name="HalfWay">How far from the words each part is half of its most.</param>
/// <param name="Softness">How softly each part goes from most to nothing.</param>
/// <param name="Melt">How close lines of text melt into one darkening.</param>
internal readonly record struct GuiShade(Vector2 Most, Vector2 HalfWay, Vector2 Softness, float Melt)
{
    /// <summary>A shape between this and another.</summary>
    public GuiShade Towards(GuiShade other, float share) => new(
        Most.Lerp(other.Most, share), HalfWay.Lerp(other.HalfWay, share), Softness.Lerp(other.Softness, share), Mathf.Lerp(Melt, other.Melt, share));
}

/// <summary>The style's sizes and distances in a window, in its pixels. All follow the window's height.</summary>
/// <param name="Window">The window's size.</param>
internal readonly record struct GuiSizes(Vector2 Window)
{
    /// <summary>The empty edge at the right and the left.</summary>
    public float EdgeX => Px(65);

    /// <summary>The empty edge at the bottom.</summary>
    public float EdgeY => Px(61);

    /// <summary>Where the card begins: always here, so that nothing moves when its words come and go.</summary>
    public float CardTop => MathF.Round(Window.Y * 0.7f);

    /// <summary>The card's width, unless its words need more.</summary>
    public float CardWidth => Px(576);

    /// <summary>The width of the unfolded abilities, unless their words need more.</summary>
    public float AbilitiesWidth => Px(504);

    /// <summary>The widest the words of a notice or of a target are.</summary>
    public float NarrowWidth => Px(430);

    /// <summary>Where a notice at the side stands.</summary>
    public float NoticeTop => MathF.Round(Window.Y * 0.44f);

    /// <summary>The bag's left edge and top.</summary>
    public Vector2 BagAt => new(Px(173), Px(150));

    /// <summary>The bag's width.</summary>
    public float BagWidth => Px(690);

    /// <summary>Between a key and its words.</summary>
    public float KeyGap => Px(19);

    /// <summary>Between two facts, and between two abilities.</summary>
    public float FactGap => Px(26);

    /// <summary>Between things that do not belong together.</summary>
    public float ThingGap => Px(38);

    /// <summary>Between a title and what follows it.</summary>
    public float PartGap => Px(12);

    /// <summary>The thickness of the line of progress.</summary>
    public float Line => Math.Max(2, Px(5));

    /// <summary>The thickness of a hairline.</summary>
    public float Hairline => Math.Max(1, Px(2));

    /// <summary>The thickness of a key's outline.</summary>
    public float KeyLine => Math.Max(1, Px(3));

    /// <summary>A dot's width.</summary>
    public float Dot => Math.Max(6, Px(14));

    /// <summary>Between two dots.</summary>
    public float DotGap => Px(12);

    /// <summary>How far outside the words the darkening is drawn; it is nothing by then.</summary>
    public float ShadeReach => 150 * Scale;

    /// <summary>How much larger than at the design's height everything is.</summary>
    public float Scale => Window.Y / GuiStyle.DesignHeight;

    /// <summary>A text's size, in whole pixels and never rounded up, so that a low window is not fuller than a high one.</summary>
    public int Of(GuiText text) => Math.Max(GuiStyle.ReadablePixels, (int)(Scale * text switch
    {
        GuiText.Title or GuiText.QuietTitle => 41,
        GuiText.Name or GuiText.QuietName => 28,
        GuiText.Small => 26,
        GuiText.Key => 31,
        GuiText.RestingKey => 22,
        _ => 54,
    } + 0.01f));

    /// <summary>The height of a line of text, with the air to the next.</summary>
    public float LineOf(GuiText text) => MathF.Round(Of(text) * (text == GuiText.Small ? 1.28f : 1.2f));

    /// <summary>A key's height, which is also its width when its name is one letter.</summary>
    public float KeyHeight(GuiText text) => MathF.Round(Of(text) * 1.68f);

    private float Px(float atDesignHeight) => MathF.Round(atDesignHeight * Scale);
}
