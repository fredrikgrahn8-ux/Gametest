namespace Gametest.Rules.Gui;

/// <summary>
/// The key E in the match: a tap does what the card says, once, and it is held to work. A press on the card of the work,
/// or on the tool that it needs, works as soon as there is work to do and until the key is let go; a press on anything
/// else never does, so that a thing picked up beside the silo does not begin a step. Not thread-safe.
/// </summary>
public sealed class EKey
{
    private bool wasDown;
    private bool mayWork;

    /// <summary>Whether the key works now.</summary>
    public bool Works { get; private set; }

    /// <summary>Whether the key went down in the last look.</summary>
    public bool Pressed { get; private set; }

    /// <summary>Takes the key and what E does now, once a frame.</summary>
    /// <param name="down">Whether the key is down; false in a window without the keys.</param>
    /// <param name="does">What the screen says that E does.</param>
    /// <returns>What a press that came with this frame does; none for no press, and for work, which is held.</returns>
    public GuiDo Look(bool down, GuiDo does)
    {
        Pressed = down && !wasDown;
        wasDown = down;
        mayWork = down && (Pressed ? does is GuiDo.Work or GuiDo.TakeOut : mayWork);
        Works = mayWork && (Works || does == GuiDo.Work);
        return Pressed && does != GuiDo.Work ? does : GuiDo.None;
    }
}

/// <summary>What the number keys do in a frame.</summary>
/// <param name="Slot">The ability of the tool in hand that is pressed, 1 or 2; 0 for none.</param>
/// <param name="Fires">Whether a shot is fired at the marked player.</param>
public readonly record struct NumbersPressed(int Slot, bool Fires)
{
    /// <summary>
    /// With the old screen, as before: 2 and 3 are the tool's two abilities and 1 fires. With the quiet one 1 and 2 are
    /// the two abilities, as it shows them, and 1 fires while someone is marked and nothing counts. While something
    /// counts, 2 answers too, since it was the key for it, and 3 is the second ability always.
    /// </summary>
    /// <param name="one">Whether 1 was pressed.</param>
    /// <param name="two">Whether 2 was pressed.</param>
    /// <param name="three">Whether 3 was pressed.</param>
    /// <param name="oldScreen">Whether the old screen is up.</param>
    /// <param name="tool">Whether a tool is in hand.</param>
    /// <param name="marked">Whether someone is marked.</param>
    /// <param name="counts">Whether something counts down.</param>
    public static NumbersPressed Of(bool one, bool two, bool three, bool oldScreen, bool tool, bool marked, bool counts)
    {
        if (oldScreen)
        {
            return new(!tool ? 0 : two ? 1 : three ? 2 : 0, one);
        }

        var first = (one && (counts || !marked)) || (two && counts);
        return new(!tool ? 0 : first ? 1 : two || three ? 2 : 0, one && !(tool && (counts || !marked)));
    }
}

/// <summary>
/// What the game says for a moment, and for how long. A new word takes the place of one that matters no more than it, and
/// one that lasts stands until it is taken back. Not thread-safe.
/// </summary>
public sealed class WordNow
{
    private readonly Dictionary<WordKind, Word> lasting = [];
    private (Word Word, long UntilMs)? passing;

    /// <summary>How long a word of a kind stands, in milliseconds; 0 for one that lasts until it is taken back.</summary>
    /// <param name="kind">The kind.</param>
    public static long StandsForMs(WordKind kind) => kind switch
    {
        WordKind.Hit => 2_000,
        WordKind.Refused => 3_000,
        WordKind.NotByItself => 6_000,
        WordKind.OreTaken => 8_000,
        WordKind.Trouble => 10_000,
        _ => 0,
    };

    /// <summary>Says a word from now on.</summary>
    /// <param name="word">The word.</param>
    /// <param name="nowMs">The time.</param>
    public void Say(Word word, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(word);
        if (StandsForMs(word.Kind) is var stands and > 0)
        {
            passing = Now(nowMs) is { } now && StandsForMs(now.Kind) > 0 && now.Kind > word.Kind ? passing : (word, nowMs + stands);
        }
        else
        {
            lasting[word.Kind] = word;
        }
    }

    /// <summary>Takes back a word that lasts.</summary>
    /// <param name="kind">Its kind.</param>
    public void TakeBack(WordKind kind) => lasting.Remove(kind);

    /// <summary>The word that stands now, or null: what lasts comes before what passes.</summary>
    /// <param name="nowMs">The time.</param>
    public Word? Now(long nowMs) =>
        lasting.Count > 0 ? lasting[lasting.Keys.Max()] : passing is { } p && nowMs < p.UntilMs ? p.Word : null;
}
