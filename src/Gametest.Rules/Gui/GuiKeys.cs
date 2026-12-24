namespace Gametest.Rules.Gui;

/// <summary>
/// The key E in the match: a tap does what the card says, once, and it is held to work. A press on the card of the work,
/// or on the tool that it needs, works as soon as there is work to do and until the key is let go; a press on anything
/// else never does, so that a thing picked up beside the silo does not begin a step. A hold ends at a step that a comrade
/// has or has begun: the server starts such a step over for a new hand, so it takes a press of its own. Not thread-safe.
/// </summary>
public sealed class EKey
{
    private bool wasDown;
    private bool mayWork;
    private bool takesOver;

    /// <summary>Whether the key works now.</summary>
    public bool Works { get; private set; }

    /// <summary>Whether the key went down in the last look.</summary>
    public bool Pressed { get; private set; }

    /// <summary>Takes the key and what E does now, once a frame.</summary>
    /// <param name="down">Whether the key is down; false in a window without the keys.</param>
    /// <param name="does">What the screen says that E does.</param>
    /// <param name="counts">
    /// Whether something counts down. A press that takes the tool out then never works: the countdown would run again,
    /// and out, before the tool is there.
    /// </param>
    /// <returns>What a press that came with this frame does; none for no press, and for work, which is held.</returns>
    public GuiDo Look(bool down, GuiDo does, bool counts = false)
    {
        Pressed = down && !wasDown;
        wasDown = down;
        if (Pressed)
        {
            mayWork = does is GuiDo.Work or GuiDo.TakeOver || (does == GuiDo.TakeOut && !counts);
            takesOver = does == GuiDo.TakeOver;
        }

        // Taken over, the step is the player's own as soon as the server has said so; until then it is still the comrade's.
        takesOver &= does != GuiDo.Work;
        mayWork &= down && does != GuiDo.Wait && (does != GuiDo.TakeOver || takesOver);
        Works = mayWork && (Works || does is GuiDo.Work or GuiDo.TakeOver);
        return Pressed && does is not (GuiDo.Work or GuiDo.TakeOver or GuiDo.Wait) ? does : GuiDo.None;
    }
}

/// <summary>What the number keys do in a frame.</summary>
/// <param name="Slot">The ability of the tool in hand that is pressed, 1 or 2; 0 for none.</param>
/// <param name="Fires">Whether a shot is fired at the marked player.</param>
/// <param name="TakesOut">Whether the tool that answers what counts is taken out.</param>
public readonly record struct NumbersPressed(int Slot, bool Fires, bool TakesOut = false)
{
    /// <summary>
    /// With the old screen, as before: 2 and 3 are the tool's two abilities and 1 fires. With the quiet one 1 and 2 are
    /// the two abilities, as it shows them, and 3 is the second always. 1 fires instead while the screen shows someone
    /// marked and nothing counts; with a tool in hand it never fires otherwise. While something counts, 1 takes the tool
    /// out when the screen says so, and 2 is as 1, since it was the key for it.
    /// </summary>
    /// <param name="one">Whether 1 was pressed.</param>
    /// <param name="two">Whether 2 was pressed.</param>
    /// <param name="three">Whether 3 was pressed.</param>
    /// <param name="oldScreen">Whether the old screen is up.</param>
    /// <param name="tool">Whether a tool is in hand.</param>
    /// <param name="shown">What the quiet screen is made of: only one who is marked on it is shot at.</param>
    /// <param name="takesOut">Whether the quiet screen says that 1 takes a tool out.</param>
    public static NumbersPressed Of(bool one, bool two, bool three, bool oldScreen, bool tool, GuiState shown, bool takesOut)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (oldScreen)
        {
            return new(tool ? Slots(two, three) : 0, one);
        }

        var counts = shown.Countdown is not null;
        if (takesOut && (one || two))
        {
            return new(0, false, true);
        }

        var uses = tool && (counts || shown.Target is null);
        return new(tool ? Slots((one && uses) || (two && counts), two || three) : 0, one && !uses && !counts);
    }

    private static int Slots(bool first, bool second) => first ? 1 : second ? 2 : 0;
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
        WordKind.Deal => 5_000,
        WordKind.BuoyCalls => 5_000,
        WordKind.Trouble or WordKind.Plainer => 10_000,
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
