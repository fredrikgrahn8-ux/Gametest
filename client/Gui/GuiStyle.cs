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
    public const int ReadablePixels = 17;

    /// <summary>The time to come and to go.</summary>
    public const float ComeAndGoSeconds = 0.18f;

    /// <summary>How much of the world the open bag takes away.</summary>
    public const float BagVeil = 0.65f;

    /// <summary>The whole darkening, behind words.</summary>
    public const float ShadeWords = 1f;

    /// <summary>How much of the world the inside of a key's outline hides, so that its name is read on any ground.</summary>
    public const float KeyDark = 0.55f;

    /// <summary>How strong the outline of a dimmed key is; its name is as strong as other dimmed words.</summary>
    public const float DimmedOutline = 0.6f;

    /// <summary>The share of the darkening behind keys, dots and arrows.</summary>
    public const float ShadeMarks = 0.35f;

    /// <summary>The most marks with a darkening in one part of the screen.</summary>
    public const int ShadesMost = 24;

    /// <summary>
    /// The lightest the world is left behind words, in relative luminance: blurred, so that it keeps its pattern, and in
    /// any one pixel. Dimmed white is 4.5 to 1 against 0.139.
    /// </summary>
    public static readonly Vector2 LightestBehindWords = new(0.11f, 0.116f);

    /// <summary>The darkening of the quiet screen, long and soft.</summary>
    public static readonly GuiShade ShadeQuiet = new(30, 16, 16);

    /// <summary>The darkening when there is more to read at once: with Alt held, or two things. It keeps closer to the words.</summary>
    public static readonly GuiShade ShadeFull = new(16, 7, 9);

    /// <summary>
    /// The darkening. It looks at the world behind it and takes away no more light than the words need: nothing
    /// from sand at dusk, some from sand at noon, most from the sun. Its shape is worked out for each pixel from the
    /// distance to the nearest lines of text: lines that lie close melt together, the strongest decides, and it fades out
    /// without an edge.
    /// </summary>
    public const string ShadeShader = """
        shader_type canvas_item;
        const int MOST = 24;
        uniform sampler2D world : hint_screen_texture, repeat_disable, filter_linear;
        uniform vec4 tone;
        uniform vec2 extent;
        uniform vec4 boxes[MOST];
        uniform float strengths[MOST];
        uniform int count;
        uniform float melt;
        uniform float half_way;
        uniform float softness;
        uniform vec2 lightest;
        uniform float blur;

        float brightness(vec2 at) {
            return dot(pow(textureLod(world, at, 0.0).rgb, vec3(2.2)), vec3(0.2126, 0.7152, 0.0722));
        }

        // The mean of two rings of four; the outer one is turned to stand between the inner one's.
        float brightness_around(vec2 at, vec2 pixel) {
            float sum = 0.0;
            for (int i = 0; i < 8; i++) {
                float turn = float(i) * PI / 4.0;
                sum += brightness(at + vec2(cos(turn), sin(turn)) * pixel * blur * (i % 2 == 0 ? 0.45 : 1.0));
            }

            return sum / 8.0;
        }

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
                float strong = strengths[i] * strengths[i];
                float weight = share * strong * strong;
                heavy += weight;
                strength += weight * strengths[i];
            }

            float away = -melt * log(max(near, 1e-20));
            float shape = strength / max(heavy, 1e-20) * min(1.12 / (1.0 + exp((away - half_way) / softness)), 1.0);
            if (shape < 0.005) {
                discard;
            }

            vec2 behind = vec2(brightness_around(SCREEN_UV, SCREEN_PIXEL_SIZE), brightness(SCREEN_UV));
            vec2 needed = 1.0 - pow(min(lightest / max(behind, vec2(1e-4)), vec2(1.0)), vec2(1.0 / 2.2));
            COLOR = vec4(tone.rgb, max(needed.x, needed.y) * shape);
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

/// <summary>The shape of the darkening, in pixels at the design's height.</summary>
/// <param name="HalfWay">How far from the words it is half of its most.</param>
/// <param name="Softness">How softly it goes from most to nothing.</param>
/// <param name="Melt">How close lines of text melt into one darkening.</param>
internal readonly record struct GuiShade(float HalfWay, float Softness, float Melt)
{
    /// <summary>A shape between this and another.</summary>
    public GuiShade Towards(GuiShade other, float share) => new(
        Mathf.Lerp(HalfWay, other.HalfWay, share), Mathf.Lerp(Softness, other.Softness, share), Mathf.Lerp(Melt, other.Melt, share));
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
    public float NarrowWidth => Math.Max(Px(430), MathF.Round(Of(GuiText.Small) * 16.5f));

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

    /// <summary>How far round a pixel the darkening looks at the world.</summary>
    public float ShadeBlur => 30 * Scale;

    /// <summary>How far outside the words the darkening is drawn; it is nothing by then.</summary>
    public float ShadeReach => 120 * Scale;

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
