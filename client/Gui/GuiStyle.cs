using Gametest.Rules.Gui;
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

    /// <summary>
    /// Half as strong: the light that goes along the line of the start, and what the chosen thing is of what the bag weighs.
    /// </summary>
    Light,

    /// <summary>The piece of a line that has just gone: between what is left and what was not there.</summary>
    Gone,
}

/// <summary>The sizes of text; there are no others.</summary>
internal enum GuiText
{
    /// <summary>What it is, and what a key does.</summary>
    Title,

    /// <summary>The same in a list where nothing is chosen: a title in the lighter weight.</summary>
    QuietTitle,

    /// <summary>The names of abilities, and what a step costs.</summary>
    Name,

    /// <summary>The name of an ability that is not ready, the same in the lighter weight.</summary>
    QuietName,

    /// <summary>Facts and reasons.</summary>
    Small,

    /// <summary>The name of a key, in its outline.</summary>
    Key,

    /// <summary>The name of the key at rest.</summary>
    RestingKey,

    /// <summary>The name of a key in a sentence.</summary>
    KeyInWords,

    /// <summary>The heading of the bag.</summary>
    Heading,

    /// <summary>What must be answered now, with the time that is left.</summary>
    Danger,

    /// <summary>What the key does about it: less than the danger, which is read first.</summary>
    WayOut,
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

    /// <summary>The narrowest shape of a window, width to height, whose height decides the sizes.</summary>
    public const float NarrowestShape = 1.6f;

    /// <summary>
    /// The smallest a text may be on any screen, in its pixels. In a low window the small sizes stop here, and take a
    /// larger share of the picture instead.
    /// </summary>
    public const int ReadablePixels = 17;

    /// <summary>A capital's height as a share of the text's size, in this typeface; the words are placed by it.</summary>
    public const float CapShare = 0.7f;

    /// <summary>How far the feet of the letters reach under the line, as a share of the text's size.</summary>
    public const float FootShare = 0.22f;

    /// <summary>The air round a key's name of several letters, as a share of the key's height.</summary>
    public const float KeyAirShare = 0.7f;

    /// <summary>The least of a side that a corner round the target reaches, so that it is a corner without a lock too.</summary>
    public const float LeastCorner = 0.15f;

    /// <summary>The parts that a countdown's line goes out in: one for each second of those the rules have.</summary>
    public const int Blocks = 10;

    /// <summary>The share of a block that must be left for it to be lit.</summary>
    public const float LeastBlock = 0.05f;

    /// <summary>The time to come and to go.</summary>
    public const float ComeAndGoSeconds = 0.18f;

    /// <summary>In which layer the start's screen is: in front of all else in the window.</summary>
    public const int StartLayer = 100;

    /// <summary>The time in which the start's screen goes.</summary>
    public const double StartGoneSeconds = 0.35;

    /// <summary>The share of the start's line that the light along it takes.</summary>
    public const float StartLightShare = 0.16f;

    /// <summary>The time in which that light goes along the line once.</summary>
    public const double StartLightSeconds = 1.6;

    /// <summary>The most that the start's screen moves on in a frame, however long the frame was.</summary>
    public const double StartFrameSeconds = 0.1;

    /// <summary>The most digits of a number that is typed: all the ore of a silo.</summary>
    public const int MostDigits = 4;

    /// <summary>How much of the world the open bag takes away.</summary>
    public const float BagVeil = 0.65f;

    /// <summary>How much of the open bag the question over it takes away.</summary>
    public const float AsksVeil = 0.92f;

    /// <summary>How strong the outline of a dimmed key is; its name is as strong as other dimmed words.</summary>
    public const float DimmedOutline = 0.6f;

    /// <summary>The share of the shadow round marks that are not words.</summary>
    public const float ShadowOfMarks = 0.3f;

    /// <summary>
    /// The lightest the world is left close to words, in relative luminance: blurred, so that it keeps its pattern, and in
    /// any one pixel. Dimmed white is 4.5 to 1 against 0.139.
    /// </summary>
    public static readonly Vector2 LightestBehindWords = new(0.104f, 0.106f);

    /// <summary>
    /// The shadow of the letters: whole this far from a letter, and then fading softly, in pixels at the design's height.
    /// It follows the letters and not the lines, so that it is no cloud behind them, and it has no edge of its own: whole
    /// for six pixels and gone six later it looked like dirt on light sand.
    /// </summary>
    public static readonly Vector2 Shadow = new(4.4f, 12);

    /// <summary>
    /// The shape of the shadow, from a picture of the marks alone: for each pixel the strongest mark near it, less the
    /// farther away it is. It is drawn once, when the marks change.
    /// </summary>
    public const string ShadowShapeShader = """
        shader_type canvas_item;
        render_mode blend_disabled;
        uniform sampler2D marks : filter_linear, repeat_disable;
        uniform vec2 pixel;
        uniform vec2 shadow;
        const int RINGS = 9;
        const int AROUND = 16;

        // How strong a mark is stands in its colour, and a thin stroke is no weaker than a thick one.
        float mark(vec2 at) {
            vec4 seen = texture(marks, at);
            return min(2.5 * seen.a, 1.0) * seen.r / max(seen.a, 0.001);
        }

        void fragment() {
            float share = mark(SCREEN_UV);
            for (int ring = 1; ring <= RINGS; ring++) {
                float away = float(ring) / float(RINGS) * (shadow.x + 1.7 * shadow.y);
                float fades = max(away - shadow.x, 0.0) / shadow.y;
                float left = exp(-1.6 * fades * fades);
                for (int i = 0; i < AROUND; i++) {
                    float turn = (float(i) + 0.5 * float(ring % 2)) * TAU / float(AROUND);
                    share = max(share, left * mark(SCREEN_UV + vec2(cos(turn), sin(turn)) * away * pixel));
                }
            }

            COLOR = vec4(1.0, 1.0, 1.0, share);
        }
        """;

    /// <summary>
    /// How dark the shadow is. It looks at the world behind it and takes away no more light than the words need: nothing
    /// from sand at dusk, some from sand at noon, most from the sun. It takes the screen for sRGB; with hdr_2d on the
    /// contrast would fall under the number.
    /// </summary>
    public const string ShadowShader = """
        shader_type canvas_item;
        uniform sampler2D world : hint_screen_texture, repeat_disable, filter_linear;
        uniform vec4 tone;
        uniform vec2 lightest;
        uniform float blur;

        float brightness(vec2 at) {
            return dot(pow(textureLod(world, at, 0.0).rgb, vec3(2.2)), vec3(0.2126, 0.7152, 0.0722));
        }

        void fragment() {
            vec2 soft = TEXTURE_PIXEL_SIZE;
            float share = 0.2 * (texture(TEXTURE, UV).a
                + texture(TEXTURE, UV + vec2(soft.x, 0.5 * soft.y)).a + texture(TEXTURE, UV + vec2(-0.5 * soft.x, soft.y)).a
                + texture(TEXTURE, UV + vec2(-soft.x, -0.5 * soft.y)).a + texture(TEXTURE, UV + vec2(0.5 * soft.x, -soft.y)).a);
            if (share < 0.004) {
                discard;
            }

            float around = 0.0;
            for (int i = 0; i < 6; i++) {
                float turn = float(i) * PI / 3.0;
                around += brightness(SCREEN_UV + vec2(cos(turn), sin(turn)) * SCREEN_PIXEL_SIZE * blur * (i % 2 == 0 ? 0.45 : 1.0));
            }

            vec2 behind = vec2(around / 6.0, brightness(SCREEN_UV));
            vec2 left = pow(min(lightest / max(behind, vec2(1e-4)), vec2(1.0)), vec2(1.0 / 2.2));
            COLOR = vec4(tone.rgb, 1.0 - pow(min(left.x, left.y), share));
        }
        """;

    private const string MediumPath = "res://fonts/BarlowSemiCondensed-Medium.ttf";
    private const string SemiBoldPath = "res://fonts/BarlowSemiCondensed-SemiBold.ttf";

    private static readonly Color WhiteColour = new(1f, 1f, 1f);
    private static readonly Color DimmedColour = Color.Color8(236, 231, 224);
    private static readonly Color OrangeColour = Color.Color8(255, 106, 42);
    private static readonly Color DarkColour = Color.Color8(12, 9, 6);

    private static readonly StyleBoxFlat KeyBox = new() { AntiAliasing = true };
    private static readonly StyleBoxFlat KeyShape = new() { AntiAliasing = true };

    private static readonly StringName ToneName = "tone";
    private static readonly StringName LightestName = "lightest";
    private static readonly StringName BlurName = "blur";
    private static readonly StringName MarksName = "marks";
    private static readonly StringName PixelName = "pixel";
    private static readonly StringName ShadowName = "shadow";
    private static ShaderMaterial? shadowMaterial;
    private static ShaderMaterial? shapeMaterial;
    private static FontVariation? medium;
    private static FontVariation? semiBold;

    /// <summary>A tone's colour.</summary>
    public static Color Of(GuiTone tone, float alpha = 1f) => tone switch
    {
        GuiTone.White => WhiteColour with { A = alpha },
        GuiTone.Dimmed => DimmedColour with { A = alpha },
        GuiTone.Now => OrangeColour with { A = alpha },
        GuiTone.OnNow => DarkColour with { A = alpha },
        GuiTone.Light => DimmedColour with { A = 0.5f * alpha },
        GuiTone.Gone => DimmedColour with { A = 0.8f * alpha },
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

    /// <summary>What the marks are drawn with for their shadow: a grey as light as the shadow is strong.</summary>
    public static Color ShadowOf(float share) => new(share, share, share);

    /// <summary>The shadow's material in a window of the given sizes.</summary>
    public static ShaderMaterial ShadowMaterial(GuiSizes sizes)
    {
        shadowMaterial ??= new ShaderMaterial { Shader = new Shader { Code = ShadowShader } };
        shadowMaterial.SetShaderParameter(ToneName, DarkColour);
        shadowMaterial.SetShaderParameter(LightestName, LightestBehindWords);
        shadowMaterial.SetShaderParameter(BlurName, sizes.ShadowLooksRound);
        return shadowMaterial;
    }

    /// <summary>The material that shapes the shadow from a picture of the marks.</summary>
    public static ShaderMaterial ShadowShapeMaterial(GuiSizes sizes, Texture2D marks)
    {
        shapeMaterial ??= new ShaderMaterial { Shader = new Shader { Code = ShadowShapeShader } };
        shapeMaterial.SetShaderParameter(MarksName, marks);
        shapeMaterial.SetShaderParameter(PixelName, Vector2.One / sizes.Window);
        shapeMaterial.SetShaderParameter(ShadowName, sizes.Shadow);
        return shapeMaterial;
    }

    /// <summary>The round shape of a key, filled, for its shadow.</summary>
    public static void DrawKeyShape(CanvasItem on, Rect2 box, Color colour)
    {
        ArgumentNullException.ThrowIfNull(on);
        KeyShape.SetCornerRadiusAll((int)MathF.Round(box.Size.Y / 6f));
        KeyShape.BgColor = colour;
        on.DrawStyleBox(KeyShape, box);
    }

    /// <summary>A key: an outline, or filled when it is the one to press now.</summary>
    public static void DrawKey(CanvasItem on, Rect2 box, GuiTone tone, float line, float alpha)
    {
        ArgumentNullException.ThrowIfNull(on);
        KeyBox.SetCornerRadiusAll((int)MathF.Round(box.Size.Y / 6f));
        KeyBox.SetBorderWidthAll((int)line);
        KeyBox.BorderColor = Of(tone, tone == GuiTone.Dimmed ? DimmedOutline * alpha : alpha);
        KeyBox.DrawCenter = tone == GuiTone.Now;
        KeyBox.BgColor = Of(tone, alpha);
        on.DrawStyleBox(KeyBox, box);
    }

    private static FontVariation Load(string path) => new()
    {
        BaseFont = GD.Load<FontFile>(path),
        OpentypeFeatures = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("tnum")] = 1 },
    };
}

/// <summary>
/// The name over a head or a thing in the world: in the quiet screen's own letters, small, and hidden by what stands before
/// it, so that it lies over nobody near by; or as it was made, which is what the old screen has.
/// </summary>
/// <param name="label">The label.</param>
internal sealed class NameLook(Label3D label)
{
    private const int DrawnAt = 52;
    private const int Outline = 12;

    private readonly (Font? Font, int FontSize, float PixelSize, bool FixedSize, bool NoDepthTest, int OutlineSize, Color OutlineColour) made =
        (label.Font, label.FontSize, label.PixelSize, label.FixedSize, label.NoDepthTest, label.OutlineSize, label.OutlineModulate);

    private bool isQuiet;

    /// <summary>Has the name look quiet, or as it was made.</summary>
    /// <param name="quiet">Whether the quiet screen is up.</param>
    /// <param name="seenBy">The camera, whose angle decides how large it is drawn.</param>
    public void Be(bool quiet, Camera3D seenBy)
    {
        ArgumentNullException.ThrowIfNull(seenBy);
        if (quiet)
        {
            var sizes = new GuiSizes(seenBy.GetViewport().GetVisibleRect().Size);
            label.PixelSize = sizes.Of(GuiText.KeyInWords) / sizes.Window.Y * 2 * MathF.Tan(Mathf.DegToRad(seenBy.Fov) / 2) / DrawnAt;
        }

        if (quiet == isQuiet)
        {
            return;
        }

        isQuiet = quiet;
        (label.Font, label.FontSize, label.FixedSize, label.NoDepthTest) = quiet ? (GuiStyle.Typeface(GuiText.Name), DrawnAt, true, false) : (made.Font, made.FontSize, made.FixedSize, made.NoDepthTest);
        (label.OutlineSize, label.OutlineModulate) = quiet ? (Outline, GuiStyle.Dark(GuiStyle.BagVeil)) : (made.OutlineSize, made.OutlineColour);
        label.PixelSize = quiet ? label.PixelSize : made.PixelSize;
    }

    /// <summary>How the name is moved for its last line to end so far above its place; for the quiet look, whose size on the screen is the same from everywhere.</summary>
    /// <param name="pixels">How far above, in the window's pixels.</param>
    /// <param name="lines">How many lines it has.</param>
    public Vector2 Above(float pixels, int lines)
    {
        var sizes = new GuiSizes(label.GetViewport().GetVisibleRect().Size);
        return new(0, (((label.Font.GetHeight(DrawnAt) * lines) + (label.LineSpacing * (lines - 1))) / 2) + (pixels * DrawnAt / sizes.Of(GuiText.KeyInWords)));
    }
}

/// <summary>The style's sizes and distances in a window, in its pixels. All follow the window's height.</summary>
/// <param name="Window">The window's size.</param>
internal readonly record struct GuiSizes(Vector2 Window)
{
    /// <summary>The empty edge at the right and the left.</summary>
    public float EdgeX => Px(65);

    /// <summary>The empty edge at the bottom.</summary>
    public float EdgeY => Px(61);

    /// <summary>
    /// Where the card begins: always here, so that nothing moves when its words come and go. All but the longest end over the
    /// abilities, which stand under it. In a window so narrow that the figure has no room beside it, it stands under the feet.
    /// </summary>
    public float CardTop => MathF.Max(Window.Y - EdgeY - KeyHeight(GuiText.Key) - PartGap - Px(250), CardLeft < (Window.X / 2) + (Window.Y * 0.1f) ? Window.Y * 0.772f : 0);

    /// <summary>Where it begins while the figure lies on the ground: over the body, which lies near the lower edge, whichever way it fell.</summary>
    public float CardTopOverOneWhoLies => Math.Min(CardTop, Window.Y * 0.6f);

    /// <summary>
    /// The card's left edge: beside the player's own figure and not over it. It is as far to the right as the window lets it
    /// be, but in a very wide one no farther from the figure than in the usual shape.
    /// </summary>
    public float CardLeft => MathF.Round(Math.Min(Window.X - EdgeX - CardWidth, (Window.X / 2) + (Window.Y * 0.3f)));

    /// <summary>The card's left edge when the figure stands in the right half, as it does with the camera over the left shoulder: as far from the middle on the other side.</summary>
    public float CardLeftOfFigure => MathF.Round(Math.Max(EdgeX, Window.X - CardLeft - CardWidth));

    /// <summary>The card's width, unless its words need more.</summary>
    public float CardWidth => Px(576);

    /// <summary>The width of the unfolded abilities, unless their words need more.</summary>
    public float AbilitiesWidth => Px(504);

    /// <summary>The widest the reasons on a card are, when nothing stands in their way.</summary>
    public float WhyWidth => MathF.Round(Of(GuiText.Small) * 30f);

    /// <summary>The widest the words of a notice or of a target are.</summary>
    public float NarrowWidth => Math.Max(Px(430), MathF.Round(Of(GuiText.Small) * 16.5f));

    /// <summary>The widest the words over the dots are.</summary>
    public float DotsWhyWidth => Px(285);

    /// <summary>The bag's left edge and top.</summary>
    public Vector2 BagAt => new(Px(173), Px(150));

    /// <summary>The backpack's width: eight squares side by side.</summary>
    public float BagWidth => Px(1024);

    /// <summary>The width of the locker's and the bank's rows, which stand in the bag's place.</summary>
    public float RowsWidth => Px(690);

    /// <summary>How wide the slider and its number are together, in the window that asks how many.</summary>
    public float SplitWidth => Px(520);

    /// <summary>The narrowest that a square of the backpack is: where eight have no room there are four in a row.</summary>
    public float SlotAtLeast => Px(120);

    /// <summary>How high a square of the backpack is.</summary>
    public float SlotHigh => Px(104);

    /// <summary>The lowest that a square is with something open beside the bag, in a low window: a name of two words is read in it.</summary>
    public float SlotLowest => (2 * LineOf(GuiText.Small)) + (2 * SmallGap);

    /// <summary>The length of the line that shows how much of the suit is left.</summary>
    public float SelfLine => Px(180);

    /// <summary>Between a key and its words.</summary>
    public float KeyGap => Px(19);

    /// <summary>Between two facts, with a dot in the middle.</summary>
    public float FactGap => Px(34);

    /// <summary>The air between a key in a sentence and a sign that follows it.</summary>
    public float KeyAir => Px(1);

    /// <summary>The dot between two facts.</summary>
    public float FactDot => Math.Max(3, Px(5));

    /// <summary>Between an ability's name and whether it is ready.</summary>
    public float WordGap => Px(20);

    /// <summary>An arrow's length, and its width at the foot; it is as high as the words beside it.</summary>
    public Vector2 Arrow => new(Px(18), Px(24));

    /// <summary>The dark edge round the pointer, which is seen on snow by it.</summary>
    public float PointerEdge => Math.Max(2, Px(2));

    /// <summary>The thickness of a countdown's line.</summary>
    public float UrgentLine => Math.Max(3, Px(5));

    /// <summary>Between things that do not belong together.</summary>
    public float ThingGap => Px(38);

    /// <summary>Between a title and what follows it.</summary>
    public float PartGap => Px(12);

    /// <summary>Between the lines of a countdown, which are close together so that all of it is seen at once.</summary>
    public float SmallGap => Px(7);

    /// <summary>Between two blocks of a countdown's line.</summary>
    public float BlockGap => Math.Max(3, Px(12));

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

    /// <summary>How far round a pixel the shadow looks at the world.</summary>
    public float ShadowLooksRound => 30 * Scale;

    /// <summary>How far outside a mark its shadow reaches.</summary>
    public float ShadowReach => Shadow.X + (2 * Shadow.Y);

    /// <summary>
    /// The shadow in this window. It is never whole for less than it is at the design's height, since a letter's edge is
    /// as many pixels wide in a small window as in a large one.
    /// </summary>
    public Vector2 Shadow => new(GuiStyle.Shadow.X * Math.Max(1, Scale), GuiStyle.Shadow.Y * Scale);

    /// <summary>
    /// How much larger than at the design's height everything is. It follows the height; in a window narrower than 16 to
    /// 10, as each of two side by side, it follows the window's area instead, so that the same share of it is covered.
    /// </summary>
    public float Scale => MathF.Min(Window.Y, MathF.Sqrt(Window.X * Window.Y / GuiStyle.NarrowestShape)) / GuiStyle.DesignHeight;

    /// <summary>A text's size, in whole pixels and never rounded up, so that a low window is not fuller than a high one.</summary>
    public int Of(GuiText text) => Math.Max(GuiStyle.ReadablePixels, (int)(Scale * text switch
    {
        GuiText.Title or GuiText.QuietTitle => 41,
        GuiText.Name or GuiText.QuietName => 28,
        GuiText.Small => 26,
        GuiText.Key => 31,
        GuiText.RestingKey or GuiText.KeyInWords => 22,
        GuiText.Danger => 46,
        GuiText.WayOut => 34,
        _ => 54,
    } + 0.01f));

    /// <summary>The height of a line of text, with the air to the next.</summary>
    public float LineOf(GuiText text) => MathF.Round(Of(text) * (text == GuiText.Small ? 1.28f : 1.2f));

    /// <summary>A key's height, which is also its width when its name is one letter.</summary>
    public float KeyHeight(GuiText text) => MathF.Round(Of(text) * 1.68f);

    /// <summary>What the open bag has of the window, and what it is made of there.</summary>
    /// <param name="at">Where it begins.</param>
    /// <param name="width">How wide it is.</param>
    /// <param name="bottom">Where all of it must end.</param>
    public BagRoom BagRoom(Vector2 at, float width, float bottom) => new(at.X, at.Y, width, bottom)
    {
        Gap = ThingGap,
        Heading = KeyHeight(GuiText.Key) + KeyGap,
        Weighs = Line + KeyGap,
        Row = KeyHeight(GuiText.Key) + (2 * KeyGap),
        Air = SmallGap,
        Line = Hairline,
        WideAtLeast = SlotAtLeast,
        HighAtLeast = SlotLowest,
        High = SlotHigh,
    };

    private float Px(float atDesignHeight) => MathF.Round(atDesignHeight * Scale);
}
