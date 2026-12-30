using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>How the game stands with its server and its ground.</summary>
/// <param name="Up">Whether there is a connection, or one is being made.</param>
/// <param name="Welcomed">Whether a server has let the player in.</param>
/// <param name="GroundReady">Whether the ground is made.</param>
/// <param name="Standing">Whether the player stands in the world.</param>
/// <param name="Faulty">Whether the game cannot go on.</param>
/// <param name="SilentMs">How long ago the world was last heard of, in milliseconds.</param>
/// <param name="Covered">Whether nothing on the screen can be read: the screen that a match begins with covers it, or the picture stands still behind it.</param>
/// <param name="XCm">Where the player is, in centimetres.</param>
/// <param name="ZCm">See <paramref name="XCm"/>.</param>
public readonly record struct Link(bool Up, bool Welcomed, bool GroundReady, bool Standing, bool Faulty, long SilentMs, bool Covered = false, int XCm = 0, int ZCm = 0)
{
    /// <summary>Whether this window was in the world before, and comes back: where nobody answers now, its line is lost.</summary>
    public bool WasIn { get; init; }
}

/// <summary>Which moments of the match are words on the quiet screen, and when. Not thread-safe.</summary>
public sealed class GameSays
{
    /// <summary>From how long a silence the server is said to be silent.</summary>
    public const long SilentFromMs = 2_000;

    /// <summary>
    /// How long the server has to begin a safe run that is asked for again before the reason it gave last is said again:
    /// it tells a job only when something in it changes, and a second refusal for the same reason changes nothing.
    /// </summary>
    public const long AnswersWithinMs = 500;

    /// <summary>
    /// How long the place where one wakes is waited for as if one still lay there, when the condition has come and says that one is up,
    /// in milliseconds. After that one is more likely up where one fell (<see cref="UpIs.AsBefore"/>), and can go on.
    /// </summary>
    public const long PlaceIsNearMs = 500;

    private readonly WordNow words = new();

    // Whether the last that was said of a shot was why an aim ended.
    private bool endedAnAim;
    private bool troubled;

    // One wakes far from where one lay, and the ground there may have to be made first: that word would hide this one.
    private readonly Waking waking = new();
    private int leftBackpack;
    private DistressState layAs;
    private long upAtMs;

    // The backpacks that this player's own hand has been at. The answer can be lost with its server, and then nobody says whose hand emptied it.
    private readonly HashSet<int> handled = [];
    private long? askedAtMs;

    // The turn that the last coming back was told with, and whether that is still to be said.
    private uint backUntil;
    private bool isBack;
    private JobNow? job;

    /// <summary>The word that stands now, or null.</summary>
    /// <param name="nowMs">The time.</param>
    public Word? Now(long nowMs) => words.Now(nowMs);

    /// <summary>Says a word that passes.</summary>
    /// <param name="word">The word.</param>
    /// <param name="nowMs">The time.</param>
    public void Say(Word word, long nowMs) => words.Say(word, nowMs);

    /// <summary>
    /// The player is hit. In a fight the suit's own line tells it, and it is not said: what is said meanwhile stands, but for that one is whole.
    /// </summary>
    /// <param name="took">What the hit took of the suit.</param>
    /// <param name="inFight">Whether the world has a fight.</param>
    /// <param name="nowMs">The time.</param>
    public void TakeHit(int took, bool inFight, long nowMs)
    {
        if (inFight)
        {
            words.TakeBack(WordKind.WholeAgain);
        }
        else
        {
            Say(new Word(WordKind.Hit, took), nowMs);
        }
    }

    /// <summary>What is shown of a press in a fight: why it did not go, where there is something to do about it. One that goes takes that back.</summary>
    /// <param name="shown">What is shown.</param>
    /// <param name="nowMs">The time.</param>
    public void Take(PressShown shown, long nowMs)
    {
        if (shown.Went)
        {
            words.TakeBack(WordKind.NotFired);
        }
        else if (GuiWords.NotFired(shown.Why) is not null)
        {
            Say(new Word(WordKind.NotFired, (int)shown.Why), nowMs);
            endedAnAim = shown.EndsAim;
        }
    }

    /// <summary>Whether somebody is marked, once a picture: that nobody is goes with it.</summary>
    /// <param name="isMarked">Whether somebody is.</param>
    /// <param name="nowMs">The time.</param>
    public void LookAtMark(bool isMarked, long nowMs) => NoLonger(FightRefusal.NobodyMarked, isMarked, nowMs);

    /// <summary>Whether the own hands are at work, once a picture: that they are goes when they are free. Where it is why an aim ended it stands its time: what it says has happened.</summary>
    /// <param name="areBusy">Whether they are.</param>
    /// <param name="nowMs">The time.</param>
    public void LookAtHands(bool areBusy, long nowMs) => NoLonger(FightRefusal.HandsBusy, !areBusy && !endedAnAim, nowMs);

    // Why a shot did not go, where that is over.
    private void NoLonger(FightRefusal why, bool isOver, long nowMs)
    {
        if (isOver && Now(nowMs) is { Kind: WordKind.NotFired } word && word.Number == (int)why)
        {
            words.TakeBack(WordKind.NotFired);
        }
    }

    /// <summary>What the outpost tells: what came of a press, and a buoy's call. The player's own noticing stands in its own place.</summary>
    /// <param name="message">The message.</param>
    /// <param name="playerId">The player.</param>
    /// <param name="placeOf">The place of another player by the id, 0 when it is not known.</param>
    /// <param name="nowMs">The time.</param>
    public void Take(IMessage message, int playerId, Func<int, byte> placeOf, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(placeOf);
        if (message is Protocol.Told told)
        {
            Say(new Word(WordKind.Deal) { Told = told, Place = told.Player == 0 ? (byte)0 : placeOf(told.Player) }, nowMs);
        }
        else if (message is BuoyCalls call && call.PlayerId != playerId)
        {
            Say(new Word(WordKind.BuoyCalls) { Calls = call }, nowMs);
        }
    }

    /// <summary>The player asks for what lies in a backpack, or for a thing.</summary>
    /// <param name="id">Its id.</param>
    public void Asks(int id) => handled.Add(id);

    /// <summary>What is told of the call for help and of the backpacks: that the player woke, and what came of a press.</summary>
    /// <param name="message">The message.</param>
    /// <param name="facts">What was known; it takes the message.</param>
    /// <param name="nowMs">The time.</param>
    public void Take(IMessage message, DistressFacts facts, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var (lay, was, had) = (facts.IsDown, facts.State, facts.OwnId);
        var wasNear = facts.Near?.Backpack == had;
        facts.Take(message, nowMs);
        if (message is Emptied emptied)
        {
            Say(new Word(WordKind.Emptied) { Emptied = emptied }, nowMs);
        }
        else if (facts.IsDown)
        {
            waking.Down();
        }
        else if (lay)
        {
            // An older one can lie elsewhere still: only a new one lies where this player fell.
            leftBackpack = facts.OwnId != 0 && facts.OwnId != had ? 1 : 0;
            (layAs, upAtMs) = (was, nowMs);
            waking.Up();
        }
        else if (had != 0 && facts.OwnId != had && !wasNear && !handled.Contains(had))
        {
            // It is gone, the player is nowhere near it and has had no hand in it.
            Say(new Word(WordKind.BackpackGone), nowMs);
        }
    }

    /// <summary>What is told of a fall where one practises: that all are whole again.</summary>
    /// <param name="told">What the server tells.</param>
    /// <param name="facts">What was known; it takes the message.</param>
    /// <param name="nowMs">The time.</param>
    public void Take(TrialNow told, TrialFacts facts, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var before = facts.WholeAtMs;
        facts.Take(told, nowMs);
        if (facts.WholeAtMs is null)
        {
            // Somebody has fallen since: it stands for longer than one lies there.
            words.TakeBack(WordKind.WholeAgain);
        }
        else if (facts.WholeAtMs != before)
        {
            Say(new Word(WordKind.WholeAgain), nowMs);
        }
    }

    /// <summary>
    /// What the server tells of the way out: that the player has come back where they were. It is said once for each coming back, and
    /// not in a town, where nobody minds the place; the server tells of it again for as long as the player is there.
    /// </summary>
    /// <param name="told">What it tells.</param>
    /// <param name="turn">The server's turn.</param>
    public void Take(LeavingNow told, uint turn)
    {
        ArgumentNullException.ThrowIfNull(told);
        if (told.ReadyAt != backUntil)
        {
            (backUntil, isBack) = (told.ReadyAt, told.SecondsHere > 0 && turn < told.ReadyAt);
        }
    }

    /// <summary>
    /// How the player lay there, for as long as it is on its way up: that one is up, the new condition and the new place come in
    /// messages of their own, and what one lay there with stands until the words of the waking take its place. Null otherwise.
    /// </summary>
    /// <param name="bodyIsDown">Whether the newest condition is that of one who is down.</param>
    /// <param name="nowMs">The time.</param>
    public DistressState? WakesFrom(bool bodyIsDown, long nowMs) => waking.IsAwaited && (bodyIsDown || nowMs - upAtMs < PlaceIsNearMs) ? layAs : null;

    /// <summary>Something beside the game went wrong. It is said once the ground is there, since that word would hide it.</summary>
    public void Trouble() => troubled = true;

    /// <summary>Once a frame: what is so for as long as it is so, and what has waited to be said.</summary>
    /// <param name="link">How the game stands.</param>
    /// <param name="nowMs">The time.</param>
    public void Look(in Link link, long nowMs)
    {
        if (link.Covered)
        {
            words.Wait(nowMs);
        }

        // Nothing connects again by itself, so without a connection the game does not look for a server.
        var silent = link is { Up: true, Welcomed: true, Standing: true } && link.SilentMs >= SilentFromMs;
        Lasts(WordKind.Lost, link is { Up: false, Faulty: false }, link.Welcomed || link.WasIn ? 0 : GuiWords.NeverAnswered);
        Lasts(WordKind.Connecting, link is { Up: true, Welcomed: false });
        Lasts(WordKind.MakingGround, link is { Welcomed: true, GroundReady: false, Faulty: false });
        Lasts(WordKind.Silent, silent, (int)(link.SilentMs / 1_000));
        Lasts(WordKind.Fault, link.Faulty);
        if (troubled && link.GroundReady)
        {
            troubled = false;
            Say(new Word(WordKind.Trouble), nowMs);
        }

        if (link is { GroundReady: true, Standing: true } && waking.Look(link.XCm, link.ZCm, stands: true, nowMs) == UpIs.Woken)
        {
            Say(new Word(WordKind.Woke, leftBackpack), nowMs);
        }

        // As with the waking: the word of the ground would hide it.
        if (isBack && link is { GroundReady: true, Standing: true })
        {
            isBack = false;
            Say(new Word(WordKind.BackHere), nowMs);
        }

        if (askedAtMs is { } asked && nowMs - asked >= AnswersWithinMs)
        {
            askedAtMs = null;
            SayWhyNot(nowMs);
        }

        void Lasts(WordKind kind, bool so, int number = 0)
        {
            if (so)
            {
                words.Say(new Word(kind, number), nowMs);
            }
            else
            {
                words.TakeBack(kind);
            }
        }
    }

    /// <summary>The player asks to have it all done safely.</summary>
    /// <param name="nowMs">The time.</param>
    public void AskedSafely(long nowMs) => askedAtMs = job is { Safely: false, SafelyWhy: not 0 } ? nowMs : null;

    /// <summary>The server tells of the job: that a safe run was refused or stopped, and that the ore is the player's.</summary>
    /// <param name="told">What it tells.</param>
    /// <param name="nowMs">The time.</param>
    public void Told(JobNow told, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(told);
        var before = job;
        job = told;
        if (told.Safely || told.SafelyWhy != (before?.SafelyWhy ?? 0))
        {
            askedAtMs = null;
            SayWhyNot(nowMs);
        }

        // Once, when the lift is done: what is fetched after it has a word of its own. Who comes to a silo that is open is told
        // what they hold, when it is known by then. A window that joins again hears of no ore first, and is told nothing.
        if (GuiMatch.IsLifted(told) && !GuiMatch.IsLifted(before) && told.Carried is { } carried && carried > (before?.Carried ?? 0))
        {
            Say(before is not null && told.Ore > 0 ? new Word(WordKind.OreTaken, carried - (before.Carried ?? 0)) { Left = told.Ore } : new Word(WordKind.OreTaken, carried), nowMs);
        }
    }

    /// <summary>Another cell tells of the job from here on, from its beginning.</summary>
    public void ForgetJob() => (job, askedAtMs) = (null, null);

    private void SayWhyNot(long nowMs)
    {
        if (job is { Safely: false, SafelyWhy: not 0 } refused)
        {
            var steps = refused.Job == (byte)JobKind.Repair ? LockRepair.Steps : Silo.Steps;
            var word = new Word(WordKind.NotByItself, refused.SafelyWhy, steps[Math.Min(JobText.StepOf(refused), steps.Count - 1)]);

            // Whoever stopped it is told nothing new. Said without words it would hide the next one, as that nothing is fired from hands at work.
            if (GuiWords.Said(word) is not null)
            {
                Say(word, nowMs);
            }
        }
    }
}
