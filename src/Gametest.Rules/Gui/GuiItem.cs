namespace Gametest.Rules.Gui;

/// <summary>What sort of thing is on the screen. Items of the same kind together are one thing.</summary>
public enum GuiKind
{
    /// <summary>What can be done here, or what is being done.</summary>
    Card,

    /// <summary>A countdown that must be answered; it takes the card's place.</summary>
    Countdown,

    /// <summary>Someone notices the player.</summary>
    Notice,

    /// <summary>The marked target and the lock on it.</summary>
    Target,

    /// <summary>One place of the unfolded row of abilities.</summary>
    Ability,

    /// <summary>The resting row of abilities: a mark, not counted among the things.</summary>
    Dots,

    /// <summary>
    /// The open bag: its heading, an item for each filled slot, the same for what stands beside it (<see cref="GuiItem.IsBeside"/>), the
    /// line that throws away while something is held, and last the chosen one's own line, or the question or the window that asks how many in its place. Or the
    /// locker's or the bank's rows.
    /// </summary>
    Bag,

    /// <summary>What the game says about the player for a moment: hit, refused, taken, or that it waits.</summary>
    Word,

    /// <summary>The steps of the job at hand and who does which: one item for each step, or only the comrade's.</summary>
    Steps,

    /// <summary>The player's own state: the suit and the lamp, and with Alt the keys that no card names.</summary>
    Self,

    /// <summary>
    /// Corners round what is marked and nothing more: round the thing (<see cref="GuiItem.Marks"/>), and round the person while the bag is open, when there is no
    /// <see cref="Target"/>. Like the resting dots it is a mark, and not counted among the things.
    /// </summary>
    Marked,
}

/// <summary>What the key E does with what is on the screen. The card that names the key is the only place that says it.</summary>
public enum GuiDo
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Picks the near thing up.</summary>
    PickUp,

    /// <summary>Takes the tool that the work needs out of the bag.</summary>
    TakeOut,

    /// <summary>Works, for as long as it is held.</summary>
    Work,

    /// <summary>Works on what only a press made for it begins: a step that someone else has begun, from its start, or a lock to mend with the ore on the back.</summary>
    TakeOver,

    /// <summary>Nothing, while a comrade is at the step: a hold ends here, so that it never takes their step.</summary>
    Wait,

    /// <summary>Gives the comrade the tool that their step can need.</summary>
    Give,

    /// <summary>Puts the chosen thing in its place: the tool in hand, the suit on.</summary>
    PutOn,

    /// <summary>Opens the bag with what stands beside it.</summary>
    OpenBeside,

    /// <summary>The chosen square goes over to the other side, bag or box.</summary>
    Cross,

    /// <summary>Asks whether something is to be thrown away for good. No key does it: it is answered by a click (<see cref="Spots.AnswerOf"/>).</summary>
    ThrowAway,

    /// <summary>Asks how many of a stack are to go over. No key of the match does it: the number, the slider and the two buttons are the window's own.</summary>
    HowMany,

    /// <summary>Says what hangs at the pointer, which a click lays down (<see cref="StackHand"/>). No key does.</summary>
    Hangs,

    /// <summary>Takes what fits out of a backpack that somebody left.</summary>
    Empty,

    /// <summary>Calls for help, once it has been held (<see cref="DistressFacts.Key"/> counts it).</summary>
    Call,

    /// <summary>Logs out, once it has been held (<see cref="LeavingFacts.Key"/> counts it).</summary>
    LogOut,

    /// <summary>Stays, while a logout counts: every press says so.</summary>
    Stay,

    /// <summary>Goes in again, from a window that has no connection.</summary>
    ComeBack,

    /// <summary>What the place at the outpost is for: takes the order, delivers, sells, or opens and closes the locker and the bank.</summary>
    Town,
}

/// <summary>Where on the screen an item stands.</summary>
public enum GuiPlace
{
    /// <summary>Doing: beside the player's own figure, over the abilities at the bottom right. The name is older than the place.</summary>
    BottomMiddle,

    /// <summary>Abilities: the bottom right.</summary>
    BottomRight,

    /// <summary>Who notices the player: the top, in the middle, whichever side it comes from. An arrow says the side.</summary>
    Danger,

    /// <summary>What the game says for a moment: under the danger, or in its place when there is none.</summary>
    Top,

    /// <summary>Beside the target.</summary>
    AtTarget,

    /// <summary>The bag's own list.</summary>
    Bag,

    /// <summary>The job's steps: at the left, over the player's own state, or over the card in a narrow window.</summary>
    Left,

    /// <summary>The player's own state: the bottom left.</summary>
    BottomLeft,
}

/// <summary>One item on the screen: its kind, its place and its words.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Place">The place.</param>
/// <param name="Key">The key that acts, or empty when no key does. A key is a mark and not a word.</param>
/// <param name="Title">What it is, or empty.</param>
/// <param name="Facts">Short facts in the order they are read. For <see cref="GuiKind.Dots"/> the keys of the filled places.</param>
/// <param name="Why">The words for one who is new, or null. A key in them stands in brackets: "Press [E]."</param>
/// <param name="Progress">
/// The line, 0 to 1, or null for none: how far the work has come, the time that is left of a countdown, the lock, or what the
/// open bag weighs of the most that it holds.
/// </param>
public sealed record GuiItem(
    GuiKind Kind, GuiPlace Place, string Key, string Title, IReadOnlyList<string> Facts, string? Why, float? Progress)
{
    private static readonly char[] Spaces = [' ', '\n'];

    /// <summary>What stands over the facts at the far end: how far off the danger of a countdown is heard; empty for nothing.</summary>
    public string Reach { get; init; } = string.Empty;

    /// <summary>What <see cref="Key"/> does, on a countdown and a question: the title is the danger, or what is asked, and not the way out. Empty for others.</summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>What the key of <see cref="Action"/> does when it takes the tool out first; none when it answers.</summary>
    public GuiDo KeyDoes { get; init; }

    /// <summary>A line of its own under the facts: the way chosen and what it costs, or that the work goes by itself.</summary>
    public string Aside { get; init; } = string.Empty;

    /// <summary>The key that changes it, or empty.</summary>
    public string AsideKey { get; init; } = string.Empty;

    /// <summary>The side that it comes from, for the arrow; null for none.</summary>
    public GuiSide? Side { get; init; }

    /// <summary>Whether the key is held and not tapped; it is said beside the key, and counts as a word.</summary>
    public bool Hold { get; init; }

    /// <summary>Whether the key is down and must be let go before it does anything.</summary>
    public bool LetGo { get; init; }

    /// <summary>What is said before the key: "hold", and first to let go of it where it is down for nothing.</summary>
    public string KeySays => (LetGo, Hold) switch
    {
        (true, true) => "let go, then hold",
        (true, false) => "let go, then",
        (false, true) => "hold",
        _ => string.Empty,
    };

    /// <summary>
    /// What is learned by being shown this, as <see cref="Learned"/> counts it: the sentence that explains, with "#" for
    /// its numbers, or the name of an ability; empty for nothing.
    /// </summary>
    public string Learns { get; init; } = string.Empty;

    /// <summary>Whether words are kept back that Alt brings out.</summary>
    public bool HasMore { get; init; }

    /// <summary>Whether its key is the one to press now. At most one item on the screen says so.</summary>
    public bool Now { get; init; }

    /// <summary>What E does while this is shown. It can work without naming the key, as when a hand waits its turn.</summary>
    public GuiDo Does { get; init; }

    /// <summary>Whether the wheel chooses the way while this is shown.</summary>
    public bool HasWays { get; init; }

    /// <summary>Whether the player's own figure lies on the ground under it: it stands higher then, and not over the body.</summary>
    public bool OverOneWhoLies { get; init; }

    /// <summary>The square that it stands in, by <see cref="Spots"/>; null for what stands in none.</summary>
    public int? Slot { get; init; }

    /// <summary>Whether it is of what stands beside the bag: its heading, which has no square, or one of its squares.</summary>
    public bool IsBeside { get; init; }

    /// <summary>Whether it is the square whose thing is chosen; the line of its own that says more stands in no square.</summary>
    public bool Chosen { get; init; }

    /// <summary>
    /// Where the line would go to, 0 to 1, without what is chosen in the open bag, or once that has changed places with what is
    /// in the hand; it can be farther on than <see cref="Progress"/> then. Null for nothing to say of it.
    /// </summary>
    public float? Rest { get; init; }

    /// <summary>What the corners are round, for <see cref="GuiKind.Marked"/>: the thing, or a person whoever it is; nothing for others.</summary>
    public Pointed Marks { get; init; }

    /// <summary>Where the line stood, 0 to 1, before what has just gone of it: that piece is pale for a moment. Null when nothing has.</summary>
    public float? Pale { get; init; }

    /// <summary>How far that piece reaches now, 0 to 1: it runs out towards <see cref="Progress"/>. Null when there is none.</summary>
    public float? PaleNow { get; init; }

    /// <summary>Whether it is a button that does nothing now, and is drawn so.</summary>
    public bool Dim { get; init; }

    /// <summary>Whether it is an ability that can be used at once.</summary>
    public bool Ready { get; init; }

    /// <summary>How many words are read, a number and its unit as two. A key is a mark and not a word, and so is a dot.</summary>
    public int Words => Count(KeySays) + Count(Title) + (Kind == GuiKind.Dots ? 0 : Facts.Sum(Count)) + Count(Why ?? string.Empty)
        + Count(Reach) + Count(Action) + Count(Aside);

    private static int Count(string text) =>
        text.Split(Spaces, StringSplitOptions.RemoveEmptyEntries).Count(w => !w.StartsWith('['));
}
