using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>What the player is shown of a press of its own in a fight.</summary>
/// <param name="Number">The number that the press was sent with; 0 for one that was never sent.</param>
/// <param name="Ability">What was pressed.</param>
/// <param name="Went">Whether it goes now. Else it did not, and what was shown of it is taken back.</param>
/// <param name="Why">Why it did not go. None for one that goes, and for one that was never answered: of that nobody knows, and nothing is said.</param>
public readonly record struct PressShown(byte Number, FightAbility Ability, bool Went, FightRefusal Why)
{
    /// <summary>Whether it is the end of an aim that was taken, or shown before the server had answered. Else it is a press that did not go.</summary>
    public bool EndsAim { get; init; }
}

/// <summary>The aim that the player is seen to take. No shot has gone yet: that it did is the server's to say.</summary>
/// <param name="For">The heavy shot that it is for.</param>
/// <param name="FromMs">When it began, by the client's own clock, in milliseconds.</param>
/// <param name="GoesAtMs">When the shot is to go, in milliseconds. It is told a little after that.</param>
public readonly record struct OwnAim(FightAbility For, long FromMs, long GoesAtMs)
{
    /// <summary>How much of it has gone.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>From 0 to 1, and 1 for as long as the shot is waited for.</returns>
    public double Share(long nowMs) => GoesAtMs <= FromMs ? 1 : Math.Clamp((nowMs - FromMs) / (double)(GoesAtMs - FromMs), 0, 1);
}

/// <summary>
/// The client's own presses in a fight. A press is shown at once, by the client's own clock and the figures of the file, and the
/// server decides: one that it refuses, or does not answer within <see cref="AnswerMs"/> (for a heavy shot from when its aim is done),
/// is taken back. One that comes a little too early is sent at once and shown when it can go, as the server keeps it; one that comes
/// earlier than that does nothing. Nothing of what a shot does is known here. It reads no clock. Not thread-safe.
/// </summary>
/// <remarks>
/// Actions and heavy shots have one pause between them, and each ability has its own recovery beside it: a key is dark for the longer of
/// the two. A press of a heavy shot that goes is the beginning of an <see cref="Aim"/>, which ends when the shot is told
/// (<see cref="Fired"/>), when the server says that it came to nothing, or here: by a step of the player's own (<see cref="Feet"/>), by
/// hands that are put to work (<see cref="Hands"/>), by a fall or a logout (<see cref="Falls"/>), when all are made whole
/// (<see cref="MadeWhole"/>), or when nothing more is heard of it.
/// </remarks>
/// <param name="figures">The figures of the fight, as the server told them.</param>
public sealed class FightKeys(FightFigures figures)
{
    /// <summary>How long an answer is waited for from when the press could go, in milliseconds; for a heavy shot from when its aim is done.</summary>
    public const long AnswerMs = 1_000;

    /// <summary>The figures of the fight.</summary>
    public FightFigures Figures => figures;

    // Those that are not answered, the oldest first. The last alone can still wait to be shown.
    private readonly List<Pressed> pressed = [];
    private readonly List<PressShown> toShow = [];

    // From when the pause is over that all have in common but the replies, and from when each ability is ready by itself.
    private readonly Dictionary<FightAbility, Wait> readyFrom = [];
    private Wait pause = Wait.Nothing;

    // The last aim that began, also when it is not shown any more: the server may still say something of it.
    private Aimed? aimed;

    // When the player's own feet last stood still.
    private long stoodAtMs = long.MinValue;

    // What each number was last sent for, since an answer names no more than that. A press is known here by which in order it is, from 1,
    // for the numbers go round.
    private readonly (FightAbility Ability, long Press)[] sent = new (FightAbility, long)[byte.MaxValue + 1];
    private long presses;

    /// <summary>The aim that is shown now, or null.</summary>
    public OwnAim? Aim => aimed is { IsShown: true } its ? its.Aim : null;

    /// <summary>Whether an ability takes aim: a press of it that goes is the beginning of an aim, and no shot.</summary>
    /// <param name="ability">The ability.</param>
    public bool IsHeavy(FightAbility ability) => figures.Of(ability)?.Kind == FightKind.Heavy;

    /// <summary>The player presses the key of an ability, once.</summary>
    /// <param name="ability">The ability.</param>
    /// <param name="known">Why it does not go, as far as the client can see for itself: then it is not sent, and that is said. None otherwise.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>What to send, or null for nothing.</returns>
    public PressAbility? Press(FightAbility ability, FightRefusal known, long nowMs)
    {
        if (known != FightRefusal.None)
        {
            toShow.Add(new(0, ability, false, known));
            return null;
        }

        var goesAt = GoesFrom(ability, nowMs);
        if (goesAt - nowMs > Ms(figures.PressKeptTurns) || pressed.Exists(p => !p.IsShown))
        {
            return null;
        }

        var number = (byte)((presses++ % byte.MaxValue) + 1);
        sent[number] = (ability, presses);
        pressed.Add(new(presses, number, ability, nowMs, goesAt, IsShown: false));
        return new PressAbility((byte)ability, number);
    }

    /// <summary>
    /// The server's answer to a press, or to the aim that one began, which has the number 0: it came to nothing, or it goes and has begun
    /// over at whoever is marked now. One that comes when the press has been taken back, or the aim is over, changes only for how long the
    /// key is dark.
    /// </summary>
    /// <param name="answer">The answer.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Answer(PressAnswer answer, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(answer);
        var (why, until) = ((FightRefusal)answer.Why, nowMs + Ms(answer.TurnsLeft));
        if (answer.Number == 0)
        {
            if (why == FightRefusal.None)
            {
                AimBeginsOver(nowMs, until);
            }
            else
            {
                AimEnds(why, until);
            }

            return;
        }

        var (ability, press) = sent[answer.Number];
        if (press == 0)
        {
            return;
        }

        var at = pressed.FindIndex(p => p.Press == press);
        var wasShown = at >= 0 && pressed[at].IsShown;
        var pressedAtMs = at >= 0 ? pressed[at].AtMs : 0;
        if (at >= 0)
        {
            pressed.RemoveAt(at);
            if (why != FightRefusal.None || !wasShown)
            {
                toShow.Add(new(answer.Number, ability, why == FightRefusal.None, why) { EndsAim = why != FightRefusal.None && aimed?.Press == press });
            }
        }

        if (why == FightRefusal.None)
        {
            // It says for how long the key is dark, so it says when the press went.
            Waits(ability, press, until - Ms(LongestTurns(ability)));
            if (at >= 0 && !wasShown)
            {
                TakesAim(ability, press, pressedAtMs, nowMs);
            }

            return;
        }

        aimed = aimed?.Press == press ? null : aimed;
        if (MovesReady(ability, press))
        {
            readyFrom[ability] = new(until, press);
        }

        // It says the longer of the two, so of one with a recovery it says nothing of the pause but that it is no longer.
        if (MovesPause(ability, press))
        {
            pause = new(figures.Abilities[ability].RecoveryTurns == 0 ? until : Math.Min(pause.AtMs, wasShown ? nowMs : until), press);
        }
    }

    /// <summary>
    /// How the player's own feet stand, once a picture. A step ends the aim that is shown, at once; but only when they have stood still
    /// since the press, for whoever stops and presses in the same movement has his last step left in them, and the server waits for that.
    /// The keys wait for what the server says.
    /// </summary>
    /// <param name="stand">Whether they stand still.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Feet(bool stand, long nowMs)
    {
        stoodAtMs = stand ? nowMs : stoodAtMs;
        if (aimed is { IsShown: true } its)
        {
            aimed = its with { IsShown = stand || stoodAtMs < its.PressedAtMs };
        }
    }

    /// <summary>
    /// Whether the player's own hands are at work, as each state says that is sent: so the server hears of it when the aim that is shown
    /// ends here. The player ends it himself, and the keys wait as they did. What the server says of it is said when it comes.
    /// </summary>
    /// <param name="areBusy">Whether they are.</param>
    public void Hands(bool areBusy) => aimed = areBusy && aimed is { } its ? its with { IsShown = false } : aimed;

    /// <summary>The server tells of the player's own heavy shot: it went, and the aim is over.</summary>
    public void Fired() => aimed = null;

    /// <summary>The player has fallen, or asks to log out: the aim is over, and nothing more comes of it. The keys wait as before.</summary>
    public void Falls() => aimed = null;

    /// <summary>
    /// All are made whole: nothing waits any more, and the aim is over. A press that is not answered yet keeps its own, for the server
    /// answers first what it judged before that.
    /// </summary>
    public void MadeWhole()
    {
        aimed = aimed is { } its && IsJudged(its.Press) ? null : aimed;
        pause = IsJudged(pause.Press) ? Wait.Nothing : pause;
        foreach (var ability in readyFrom.Where(r => IsJudged(r.Value.Press)).Select(r => r.Key).ToArray())
        {
            readyFrom.Remove(ability);
        }

        bool IsJudged(long press) => !pressed.Exists(p => p.Press == press);
    }

    /// <summary>What is to be shown now, each thing once. To be asked once a picture.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>Each press that goes now, and each that is taken back or never went.</returns>
    public IReadOnlyList<PressShown> Take(long nowMs)
    {
        for (var i = 0; i < pressed.Count; i++)
        {
            var press = pressed[i];
            if (!press.IsShown && nowMs >= press.GoesAtMs)
            {
                pressed[i] = press with { IsShown = true };
                Waits(press.Ability, press.Press, press.GoesAtMs);
                TakesAim(press.Ability, press.Press, press.AtMs, press.GoesAtMs);
                toShow.Add(new(press.Number, press.Ability, true, FightRefusal.None));
            }
            else if (press.IsShown && nowMs - press.GoesAtMs >= Ms(AimTurns(press.Ability)) + AnswerMs)
            {
                pressed.RemoveAt(i--);
                toShow.Add(new(press.Number, press.Ability, false, FightRefusal.None));

                // It takes its own pause with it, and no other's.
                if (MovesReady(press.Ability, press.Press))
                {
                    readyFrom[press.Ability] = new(Math.Min(ReadyFrom(press.Ability).AtMs, nowMs), press.Press);
                }

                if (MovesPause(press.Ability, press.Press))
                {
                    pause = new(Math.Min(pause.AtMs, nowMs), press.Press);
                }
            }
        }

        // The server that knew of the aim may have fallen: nobody stands and aims for ever.
        if (aimed is { IsAwaited: true } its && nowMs - its.Aim.GoesAtMs >= AnswerMs)
        {
            aimed = its with { IsShown = false, IsAwaited = false };
        }

        if (toShow.Count == 0)
        {
            return [];
        }

        PressShown[] shown = [.. toShow];
        toShow.Clear();
        return shown;
    }

    /// <summary>For how long the key of an ability is dark: the longer of the pause and its own recovery.</summary>
    /// <param name="ability">The ability.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The seconds, 0 when it can go.</returns>
    public double SecondsLeft(FightAbility ability, long nowMs) => (GoesFrom(ability, nowMs) - nowMs) / 1_000.0;

    private static long Ms(int turns) => (long)turns * TurnClock.TurnMilliseconds;

    private bool IsReply(FightAbility ability) => figures.Abilities[ability].Kind == FightKind.Reply;

    private int AimTurns(FightAbility ability) => figures.Abilities[ability].AimTurns; // 0 for all but a heavy

    // How long the key of an ability is dark from when a press of it goes.
    private int LongestTurns(FightAbility ability) =>
        Math.Max(figures.Abilities[ability].RecoveryTurns, IsReply(ability) ? figures.BetweenRepliesTurns : AimTurns(ability) + figures.PauseTurns);

    private Wait ReadyFrom(FightAbility ability) => readyFrom.GetValueOrDefault(ability, Wait.Nothing);

    private long GoesFrom(FightAbility ability, long nowMs) =>
        Math.Max(nowMs, Math.Max(ReadyFrom(ability).AtMs, IsReply(ability) ? nowMs : pause.AtMs));

    // Whether no later press waits for its answer that has the same wait, and none has said how long that is.
    private bool MovesReady(FightAbility ability, long press) => !pressed.Exists(p => p.Ability == ability && p.Press > press) && ReadyFrom(ability).Press <= press;

    private bool MovesPause(FightAbility ability, long press) => !IsReply(ability) && !pressed.Exists(p => !IsReply(p.Ability) && p.Press > press) && pause.Press <= press;

    // What comes after a press that went. A reply is ready by its recovery and the time between two replies.
    private void Waits(FightAbility ability, long press, long fromMs)
    {
        if (MovesReady(ability, press))
        {
            readyFrom[ability] = new(fromMs + Ms(IsReply(ability) ? LongestTurns(ability) : figures.Abilities[ability].RecoveryTurns), press);
        }

        // It is counted from when the shot goes.
        if (MovesPause(ability, press))
        {
            pause = new(fromMs + Ms(AimTurns(ability) + figures.PauseTurns), press);
        }
    }

    private void TakesAim(FightAbility ability, long press, long pressedAtMs, long fromMs)
    {
        if (IsHeavy(ability))
        {
            aimed = new(new(ability, fromMs, fromMs + Ms(AimTurns(ability))), press, pressedAtMs, IsShown: true, IsAwaited: true);
        }
    }

    // The server says that the whole of the aim is left again. That is counted from now, so it is never over here before it is there; and one
    // that is shown no more is not shown again. The pause goes along with its end, and the recovery is counted anew: it is what the answer says.
    private void AimBeginsOver(long nowMs, long untilMs)
    {
        if (aimed is not { } its)
        {
            return;
        }

        var ability = its.Aim.For;
        aimed = its with { Aim = new(ability, nowMs, nowMs + Ms(AimTurns(ability))) };
        if (MovesReady(ability, its.Press))
        {
            readyFrom[ability] = new(untilMs, its.Press);
        }

        if (MovesPause(ability, its.Press))
        {
            pause = pause with { AtMs = nowMs + Ms(AimTurns(ability) + figures.PauseTurns) };
        }
    }

    // The server says that the aim came to nothing. One that was broken has the pause from when it began, and one that stood its time out keeps it.
    private void AimEnds(FightRefusal why, long untilMs)
    {
        if (aimed is not { } its)
        {
            return;
        }

        aimed = null;
        var ability = its.Aim.For;
        if (its.IsAwaited)
        {
            toShow.Add(new(0, ability, false, why) { EndsAim = true });
        }

        if (MovesReady(ability, its.Press))
        {
            readyFrom[ability] = new(untilMs, its.Press);
        }

        if (why == FightRefusal.Broke && MovesPause(ability, its.Press))
        {
            pause = pause with { AtMs = pause.AtMs - Ms(AimTurns(ability)) };
        }
    }

    private readonly record struct Pressed(long Press, byte Number, FightAbility Ability, long AtMs, long GoesAtMs, bool IsShown);

    /// <summary>Until when something waits.</summary>
    /// <param name="AtMs">When it is over.</param>
    /// <param name="Press">The press that it was last said of or shown for.</param>
    private readonly record struct Wait(long AtMs, long Press)
    {
        public static Wait Nothing => new(long.MinValue / 2, 0);
    }

    /// <summary>An aim, and what has become of it.</summary>
    /// <param name="Aim">The aim.</param>
    /// <param name="Press">The press that began it.</param>
    /// <param name="PressedAtMs">When that was made: it can have waited before the aim began.</param>
    /// <param name="IsShown">Whether it is shown still.</param>
    /// <param name="IsAwaited">Whether the player is told what comes of it.</param>
    private readonly record struct Aimed(OwnAim Aim, long Press, long PressedAtMs, bool IsShown, bool IsAwaited);
}
