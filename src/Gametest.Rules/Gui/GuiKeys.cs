using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>How the key E is held, as far as the screen has to say something about it.</summary>
public enum EHeld
{
    /// <summary>It is up, or was pressed just now: a tap says nothing.</summary>
    No,

    /// <summary>It is down, and works.</summary>
    Works,

    /// <summary>It is down for work and does nothing now. It begins by itself where the card offers the player's own work.</summary>
    Waits,

    /// <summary>It is down for something else, which is done: it does nothing more until it is let go.</summary>
    Over,
}

/// <summary>
/// The key E in the match: a tap does what the card says, once, and it is held to work. A press on the card of the work,
/// or on the tool that it needs, works as soon as there is work to do and until the key is let go; a press on anything
/// else never does, so that a thing picked up beside the silo does not begin a step. A hold ends at a step that a comrade
/// has or has begun: such a step starts over for a new hand, and only a new press takes it.
/// <para>
/// A hold that has ended begins again by itself where the card offers the player's own work: at the lift, whose half step
/// stays when a second hand joins, and at a step in which no one else has work, which is either new or half done by the
/// player. Nothing of anybody's is lost by that. It does not while the player's own step counts down, since the countdown
/// would run again, nor during a safe run, which it would end; and never at a step to take over.
/// </para>
/// <para>
/// When what is chosen in the bag or beside it has left its side, the choice goes to another thing by itself. A press just after that
/// was meant for the first one, and does nothing. Nor does one just after something has opened or shut beside the bag, or a question
/// has come or gone: it was meant for what the key did before. While something is asked the key does nothing at all.
/// </para>
/// Not thread-safe.
/// </summary>
public sealed class EKey
{
    /// <summary>From how long the key is no tap, in milliseconds.</summary>
    public const long TapMs = 400;

    /// <summary>For how long after the choice in the bag went on by itself the chosen thing is neither carried over nor put on, and for how long what is asked is not answered by a click (<see cref="BagHand.Changed"/>), in milliseconds.</summary>
    public const long AfterChoiceMs = 500;

    private bool wasDown;
    private long downAtMs;

    // Whether the press was made for work: on its card, on the tool that it needs, or while a comrade is at the step.
    private bool forWork;
    private bool takesOver;

    // The bag as it was, and when the choice in it last went on by itself.
    private int? chosen;
    private IReadOnlyList<BagSlotHere> slots = [];
    private IReadOnlyList<BagSlotHere> beside = [];
    private long choiceWentOnAtMs = long.MinValue / 2;

    // Whether something was open beside the bag, what was asked about, and when either last changed.
    private (bool IsOpen, int? Asked) stood;
    private long stoodAtMs = long.MinValue / 2;

    /// <summary>Whether the key works now.</summary>
    public bool Works { get; private set; }

    /// <summary>How it is held, for the screen.</summary>
    public EHeld Held { get; private set; }

    /// <summary>Takes the key and what the screen shows, once a frame.</summary>
    /// <param name="down">Whether the key is down; false in a window without the keys.</param>
    /// <param name="items">What the quiet screen shows, or null when it is not up: the key is then another's, and a hold of it ends.</param>
    /// <param name="state">What the screen is made of.</param>
    /// <param name="nowMs">The time.</param>
    /// <returns>
    /// What a press that came with this frame does; none for no press, and for work, which is held. A press where nothing
    /// is for E asks for the nearest thing, so that the server says why not.
    /// </returns>
    public GuiDo Look(bool down, IReadOnlyList<GuiItem>? items, GuiState state, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(state);
        var pressed = down && !wasDown;
        wasDown = down;
        downAtMs = pressed ? nowMs : downAtMs;
        LookInBag(state, nowMs);
        var asks = state.ThrowsAway is not null;
        var does = items is null ? GuiDo.Wait : asks ? GuiDo.None : GuiNow.EDoes(items);
        if (pressed)
        {
            forWork = does is GuiDo.Work or GuiDo.TakeOver or GuiDo.TakeOut or GuiDo.Wait;
            takesOver = does == GuiDo.TakeOver;
        }

        // A hold is over at the open silo that E would open: a comrade may empty it, and the card is then the lock's repair.
        // The way out ends one for good too: what comes after it takes a new press.
        forWork &= down && items is not null && !asks && does is not (GuiDo.OpenBeside or GuiDo.LogOut or GuiDo.Stay or GuiDo.ComeBack);
        Works = forWork && WorksAt(does, pressed, state);
        Held = Works ? EHeld.Works
            : !down || nowMs - downAtMs < TapMs ? EHeld.No
            : forWork ? EHeld.Waits
            : EHeld.Over;
        return !pressed || does is GuiDo.Work or GuiDo.TakeOver or GuiDo.Wait ? GuiDo.None
            : does == GuiDo.None && !state.BagOpen ? GuiDo.PickUp
            : does is GuiDo.Cross or GuiDo.PutOn && nowMs - Math.Max(choiceWentOnAtMs, stoodAtMs) < AfterChoiceMs ? GuiDo.None
            : does;
    }

    // Whoever chooses another leaves the old slot filled. Whoever drags the chosen thing to an empty one empties it, but then
    // the same things lie on that side as before.
    private void LookInBag(GuiState state, long nowMs)
    {
        var there = state.Beside?.Slots ?? [];
        if (chosen is { } before && state.ChosenSlot is { } now && now != before)
        {
            var (then, side) = Spots.IsInBag(before) ? (slots, state.Slots) : (beside, there);
            var isEmptied = side.All(s => s.Index != before) && !SameThings(then, side);
            choiceWentOnAtMs = isEmptied ? nowMs : long.MinValue / 2;
        }

        (chosen, slots, beside) = (state.ChosenSlot, state.Slots, there);
        var stands = (state.Beside is not null, state.ThrowsAway?.Index);
        (stood, stoodAtMs) = (stands, stands == stood ? stoodAtMs : nowMs);
    }

    private static bool SameThings(IReadOnlyList<BagSlotHere> before, IReadOnlyList<BagSlotHere> now)
    {
        var left = before.Select(s => s with { Index = 0 }).ToList();
        return before.Count == now.Count && now.All(s => left.Remove(s with { Index = 0 }));
    }

    private bool WorksAt(GuiDo does, bool pressed, GuiState state)
    {
        // Taken over, the step is the player's own as soon as the server has said so; until then it is still the comrade's.
        takesOver &= does is not (GuiDo.Work or GuiDo.Wait);
        return does switch
        {
            GuiDo.Wait => false,
            GuiDo.TakeOver => takesOver,
            GuiDo.Work => pressed || Works || state is { Countdown: null or { Comrades: true }, Silo: null or { ByItself: false } },
            _ => Works,
        };
    }
}

/// <summary>What the number keys do in a frame.</summary>
/// <param name="Slot">The ability of the tool in hand that is pressed, 1 or 2; 0 for none.</param>
/// <param name="Fires">Whether a shot is fired at the marked player.</param>
/// <param name="TakesOut">Whether the tool that answers what counts is taken out.</param>
/// <param name="Covers">Whether <i>Covering Fire</i> is pressed.</param>
public readonly record struct NumbersPressed(int Slot, bool Fires, bool TakesOut = false, bool Covers = false);

/// <summary>The keys 1, 2 and 3 in the match. Not thread-safe.</summary>
public sealed class NumberKeys
{
    /// <summary>How long after a press that went to a countdown no shot is fired, in milliseconds: a second press in a hurry is no shot.</summary>
    public const long AfterCountdownMs = 1_000;

    /// <summary>When 1 or 2 was last pressed for a countdown.</summary>
    public long SpentAtMs { get; private set; } = long.MinValue / 2;

    /// <summary>
    /// With the old screen, as before: 2 and 3 are the tool's two abilities and 1 fires. With the quiet one 1 and 2 are
    /// the two abilities, as it shows them, and 3 is the second always. 1 fires instead while the screen shows someone
    /// marked, and never otherwise. It belongs to a countdown only where that names it: then it answers, or takes the tool out when the
    /// screen says so, and 2 is as 1, since it was the key for it. Just after such a press it fires at no one. Where 1 is the burst of a
    /// fight, 2 is the heavy shot and no ability of the tool's; of both at once 1 alone goes.
    /// </summary>
    /// <param name="one">Whether 1 was pressed.</param>
    /// <param name="two">Whether 2 was pressed.</param>
    /// <param name="three">Whether 3 was pressed.</param>
    /// <param name="tool">Whether a tool is in hand.</param>
    /// <param name="items">What the quiet screen shows, or null when the old one is up.</param>
    /// <param name="nowMs">The time.</param>
    /// <param name="burst">Whether 1 is <i>Controlled Burst</i> also where the screen shows nobody marked (<see cref="GuiState.OneIsBurst"/>); in the open bag it is not.</param>
    public NumbersPressed Look(bool one, bool two, bool three, bool tool, IReadOnlyList<GuiItem>? items, long nowMs, bool burst = false)
    {
        if (items is null)
        {
            // There 2 is the tool's as before, so it is the heavy shot with empty hands alone.
            return new(tool ? Slots(two, three) : 0, one, Covers: two && !one && burst && !tool);
        }

        var (counts, answers) = (items.Any(GuiNow.IsAnsweredWithOne), one || two);
        SpentAtMs = counts && answers ? nowMs : SpentAtMs;
        if (answers && GuiNow.OneDoes(items) == GuiDo.TakeOut)
        {
            return new(0, false, true);
        }

        // For whoever is marked it is a shot, and no ability.
        var isShot = !counts && (items.Any(i => i.Kind == GuiKind.Target) || (burst && !items.Any(i => i.Kind == GuiKind.Bag)));
        var (shoots, covers) = (one && isShot, two && isShot && burst);
        var first = counts ? answers : one && !shoots;
        var mayShoot = nowMs - SpentAtMs >= AfterCountdownMs;
        return new(tool ? Slots(first, (two && !covers) || three) : 0, shoots && mayShoot, Covers: covers && !shoots && mayShoot);
    }

    private static int Slots(bool first, bool second) => first ? 1 : second ? 2 : 0;
}

/// <summary>What the wheel does.</summary>
public enum WheelDo
{
    /// <summary>Moves the camera, as it always has.</summary>
    Zoom,

    /// <summary>Chooses in the open bag and beside it.</summary>
    Choose,

    /// <summary>Nothing at all: something is asked, and it stands until it is answered, or a part of a stack hangs at the pointer.</summary>
    Keep,

    /// <summary>Chooses the way of the work.</summary>
    Way,
}

/// <summary>What Esc does. Of what is up it is the first in this order, and one press does one.</summary>
public enum EscDoes
{
    /// <summary>The way out's own (<see cref="LeavingFacts.Escape"/>): it takes the card away or stops what counts, and with nothing else to close it shows the card.</summary>
    WayOut,

    /// <summary>Shuts the window that asks how many, which lies on top of all in the bag.</summary>
    ShutsSplit,

    /// <summary>Lets go of what the mouse holds in the bag, where it lay, and of what hangs at the pointer, and ends a drag that turns the view.</summary>
    LetsGo,

    /// <summary>Says no to what is asked.</summary>
    Declines,

    /// <summary>Shuts what is open beside the bag, and leaves the bag open.</summary>
    ShutsBeside,

    /// <summary>Shuts the locker's or the bank's rows.</summary>
    ShutsRows,

    /// <summary>Shuts the bag.</summary>
    ShutsBag,

    /// <summary>Lets go of all that is marked.</summary>
    Unmarks,
}

/// <summary>The keys that remember nothing.</summary>
public static class GuiKeys
{
    /// <summary>What the wheel does with what the quiet screen shows.</summary>
    /// <param name="items">The items.</param>
    public static WheelDo Wheel(IReadOnlyList<GuiItem> items) =>
        items.Any(i => i.Does is GuiDo.ThrowAway or GuiDo.HowMany or GuiDo.Hangs) ? WheelDo.Keep : items.Any(i => i.Kind == GuiKind.Bag) ? WheelDo.Choose : items.Any(i => i.HasWays) ? WheelDo.Way : WheelDo.Zoom;

    /// <summary>
    /// What Esc does: it closes what is on top, and with nothing to close it lets go of who is marked. The card of the way out goes first
    /// while it is up or counts, since that is where it is urgent; Esc shows it only when there is nothing else to close.
    /// </summary>
    /// <param name="leavingIsUpOrCounts">Whether the way out has the key (<see cref="LeavingFacts.TakesEscape"/>).</param>
    /// <param name="holds">Whether the mouse holds a square of the bag, or a part of one hangs at the pointer, or it turns the view.</param>
    /// <param name="asks">Whether something is asked.</param>
    /// <param name="beside">Whether something is open beside the bag.</param>
    /// <param name="rows">Whether the rows of the locker or the bank are open.</param>
    /// <param name="bag">Whether the bag is open.</param>
    /// <param name="marked">Whether anything is marked, or asked to be.</param>
    /// <param name="splits">Whether it is asked how many of a stack.</param>
    public static EscDoes Esc(bool leavingIsUpOrCounts, bool holds, bool asks, bool beside, bool rows, bool bag, bool marked, bool splits = false) =>
        leavingIsUpOrCounts ? EscDoes.WayOut
        : splits ? EscDoes.ShutsSplit
        : holds ? EscDoes.LetsGo
        : asks ? EscDoes.Declines
        : beside ? EscDoes.ShutsBeside
        : rows ? EscDoes.ShutsRows
        : bag ? EscDoes.ShutsBag
        : marked ? EscDoes.Unmarks
        : EscDoes.WayOut;

    /// <summary>The key B: it opens the bag and closes it, but not while the hands work, and not for one who lies there: the bag closes then.</summary>
    /// <param name="pressed">Whether it was pressed.</param>
    /// <param name="open">Whether the bag is open.</param>
    /// <param name="works">Whether work is held.</param>
    /// <param name="lies">Whether the player lies there in a world where one gets up again.</param>
    /// <returns>Whether the bag is open now, and what is said about a press that did nothing.</returns>
    public static (bool Open, WordKind? Says) Bag(bool pressed, bool open, bool works, bool lies = false) =>
        lies ? (false, null) : works ? (false, pressed ? WordKind.BagAtWork : null) : (open != pressed, null);
}

/// <summary>
/// What the game says for a moment, and for how long. A new word takes the place of one that matters no more than it, and one that lasts stands until it is
/// taken back. Not thread-safe.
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
        WordKind.Refused or WordKind.NotFired or WordKind.BagAtWork => 3_000,
        WordKind.NotByItself => 6_000,
        WordKind.Deal or WordKind.Look => 5_000,
        WordKind.BuoyCalls => 5_000,
        WordKind.BuoysAhead => 12_000,
        WordKind.Trouble or WordKind.Plainer => 10_000,
        WordKind.BackpackGone or WordKind.Emptied or WordKind.Woke or WordKind.WholeAgain or WordKind.BackHere => DistressFacts.NewsMs,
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
            passing = Now(nowMs) is { } now && StandsForMs(now.Kind) > 0 && Stays(now, word) ? passing : (word, nowMs + stands);
        }
        else
        {
            lasting[word.Kind] = word;
        }
    }

    private static bool Stays(Word now, Word word) => now.Kind > word.Kind && !(IsLongNews(now.Kind) && IsAnswer(word)) && !Mends(word, now) && !SaysTheHandsAreBusy(word);

    // They stand for so long that somebody goes on with something else meanwhile: a key pressed then is answered.
    private static bool IsLongNews(WordKind kind) => kind is WordKind.BackpackGone or WordKind.Emptied or WordKind.Woke or WordKind.WholeAgain or WordKind.BackHere;

    // Whoever is hit at work answers with a press, and is to read then what it waits for: the key that else says it has given way to the word that stands.
    private static bool SaysTheHandsAreBusy(Word word) => word is { Kind: WordKind.NotFired, Number: (int)FightRefusal.HandsBusy };

    // What the hit took is given back.
    private static bool Mends(Word word, Word now) => (word.Kind, now.Kind) == (WordKind.WholeAgain, WordKind.Hit);

    // What another did for the player, and what came of being away, answers no key.
    private static bool IsAnswer(Word word) => word.Kind is WordKind.Look or WordKind.Refused or WordKind.NotFired or WordKind.BagAtWork or WordKind.NotByItself
        || (word is { Kind: WordKind.Deal, Told.What: var what } && (ToldWhat)what is not (ToldWhat.DeliveredForYou or ToldWhat.OrderIsBack));

    /// <summary>Nobody can read a word now: the time of the one that passes begins anew.</summary>
    /// <param name="nowMs">The time.</param>
    public void Wait(long nowMs) => passing = passing is { } p ? (p.Word, nowMs + StandsForMs(p.Word.Kind)) : null;

    /// <summary>Takes back a word that lasts, or one that passes and is no longer so.</summary>
    /// <param name="kind">Its kind.</param>
    public void TakeBack(WordKind kind)
    {
        lasting.Remove(kind);
        passing = passing?.Word.Kind == kind ? null : passing;
    }

    /// <summary>The word that stands now, or null: what lasts comes before what passes.</summary>
    /// <param name="nowMs">The time.</param>
    public Word? Now(long nowMs) =>
        lasting.Count > 0 ? lasting[lasting.Keys.Max()] : passing is { } p && nowMs < p.UntilMs ? p.Word : null;
}
