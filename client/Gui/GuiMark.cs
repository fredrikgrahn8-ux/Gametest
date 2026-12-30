using Godot;

namespace Gametest.Client.Gui;

/// <summary>The part of the screen a mark belongs to.</summary>
internal enum GuiPart
{
    /// <summary>The card or the countdown, or the card over it.</summary>
    Doing,

    /// <summary>Someone notices the player.</summary>
    Notice,

    /// <summary>The target.</summary>
    Target,

    /// <summary>The abilities, at rest or unfolded.</summary>
    Abilities,

    /// <summary>The open bag.</summary>
    Bag,

    /// <summary>What the game says for a moment.</summary>
    Word,

    /// <summary>The job's steps and who does which.</summary>
    Steps,

    /// <summary>The player's own state.</summary>
    Self,

    /// <summary>The corners round what is marked.</summary>
    Marked,

    /// <summary>What the pointer is on, beside it.</summary>
    Pointed,

    /// <summary>The screen before the match, while it is made ready.</summary>
    Start,
}

/// <summary>
/// One thing to draw: a line of words, a key, a line, a dot or a corner. When the next layout has a mark of the same
/// name in the same part, that mark takes this one's place at once; otherwise it goes, and fades only when nothing takes
/// the place of its part.
/// </summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is, in the view's pixels.</param>
/// <param name="Tone">Its tone.</param>
internal abstract record GuiMark(GuiPart Part, string Name, Rect2 Box, GuiTone Tone)
{
    /// <summary>The share of the style's shadow that lies round it.</summary>
    public float Shadow { get; init; }

    /// <summary>Whether it is of the question that stands over the open bag, and is drawn over all else.</summary>
    public bool OnTop { get; init; }
}

/// <summary>A line of words. The box holds the words from the top of the capitals to the foot of the line.</summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is.</param>
/// <param name="Tone">Its tone.</param>
/// <param name="Words">The words.</param>
/// <param name="Text">The size and weight.</param>
/// <param name="Pixels">The size in pixels.</param>
internal sealed record WordsMark(GuiPart Part, string Name, Rect2 Box, GuiTone Tone, string Words, GuiText Text, int Pixels)
    : GuiMark(Part, Name, Box, Tone);

/// <summary>The outline of a key.</summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is.</param>
/// <param name="Tone">Its tone; it is filled for "do this now".</param>
internal sealed record KeyMark(GuiPart Part, string Name, Rect2 Box, GuiTone Tone) : GuiMark(Part, Name, Box, Tone);

/// <summary>A straight line, filled: the line of progress or a hairline.</summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is.</param>
/// <param name="Tone">Its tone.</param>
internal sealed record LineMark(GuiPart Part, string Name, Rect2 Box, GuiTone Tone) : GuiMark(Part, Name, Box, Tone);

/// <summary>The dark ground of the question over the open bag: what is under it is hardly seen.</summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is.</param>
internal sealed record VeilMark(GuiPart Part, string Name, Rect2 Box) : GuiMark(Part, Name, Box, GuiTone.OnNow);

/// <summary>A dot: filled for an ability one has, a ring for a place to fill.</summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is.</param>
/// <param name="Tone">Its tone.</param>
/// <param name="Filled">Whether it is filled.</param>
internal sealed record DotMark(GuiPart Part, string Name, Rect2 Box, GuiTone Tone, bool Filled) : GuiMark(Part, Name, Box, Tone);

/// <summary>An arrow beside a word: the side something comes from.</summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is.</param>
/// <param name="Tone">Its tone.</param>
/// <param name="From">One end of its base.</param>
/// <param name="Tip">Its tip.</param>
/// <param name="To">The other end.</param>
internal sealed record ArrowMark(GuiPart Part, string Name, Rect2 Box, GuiTone Tone, Vector2 From, Vector2 Tip, Vector2 To)
    : GuiMark(Part, Name, Box, Tone);

/// <summary>Two lines that meet: a corner round the target or the marked thing, round the chosen square of the open bag, or round the button that the pointer is on.</summary>
/// <param name="Part">Its part of the screen.</param>
/// <param name="Name">Its name within the part.</param>
/// <param name="Box">Where it is.</param>
/// <param name="Tone">Its tone.</param>
/// <param name="From">The first line's end.</param>
/// <param name="Corner">Where they meet.</param>
/// <param name="To">The second line's end.</param>
internal sealed record CornerMark(GuiPart Part, string Name, Rect2 Box, GuiTone Tone, Vector2 From, Vector2 Corner, Vector2 To)
    : GuiMark(Part, Name, Box, Tone);
