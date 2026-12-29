using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>What the player is shown of a press of its own in a fight.</summary>
/// <param name="Number">The number that the press was sent with; 0 for one that was never sent.</param>
/// <param name="Ability">What was pressed.</param>
/// <param name="Went">Whether it goes now. Else it did not, and what was shown of it is taken back.</param>
/// <param name="Why">Why it did not go. None for one that goes, and for one that was never answered: of that nobody knows, and nothing is said.</param>
public readonly record struct PressShown(byte Number, FightAbility Ability, bool Went, FightRefusal Why);

/// <summary>
/// The client's own presses in a fight. A press is shown at once, by the client's own clock and the figures of the file, and the
/// server decides: one that it refuses, or does not answer within <see cref="AnswerMs"/>, is taken back. One that comes a little too
/// early is sent at once and shown when it can go, as the server keeps it; one that comes earlier than that does nothing. Nothing of
/// what a shot does is known here. It reads no clock. Not thread-safe.
/// </summary>
/// <remarks>
/// What each ability waits for is kept by itself. That is enough while one is open; when a second is, they have the pause in common.
/// </remarks>
/// <param name="figures">The figures of the fight, as the server told them.</param>
public sealed class FightKeys(FightFigures figures)
{
    /// <summary>How long an answer is waited for from when the press could go, in milliseconds.</summary>
    public const long AnswerMs = 1_000;

    /// <summary>The figures of the fight.</summary>
    public FightFigures Figures => figures;

    // Those that are not answered, the oldest first. The last alone can still wait to be shown.
    private readonly List<Pressed> pressed = [];
    private readonly List<PressShown> toShow = [];

    // From when each ability goes, and the press that it was last said of or shown for.
    private readonly Dictionary<FightAbility, (long AtMs, long Press)> goesFrom = [];

    // What each number was last sent for, since an answer names no more than that. A press is known here by which in order it is, from 1,
    // for the numbers go round.
    private readonly (FightAbility Ability, long Press)[] sent = new (FightAbility, long)[byte.MaxValue + 1];
    private long presses;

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

        var goesAt = Math.Max(nowMs, GoesFrom(ability, nowMs));
        if (goesAt - nowMs > Ms(figures.PressKeptTurns) || pressed.Exists(p => !p.IsShown))
        {
            return null;
        }

        var number = (byte)((presses++ % byte.MaxValue) + 1);
        sent[number] = (ability, presses);
        pressed.Add(new(presses, number, ability, goesAt, IsShown: false));
        return new PressAbility((byte)ability, number);
    }

    /// <summary>The server's answer to a press. One that comes when the press has been taken back changes only for how long the key is dark.</summary>
    /// <param name="answer">The answer.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Answer(PressAnswer answer, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(answer);
        var (ability, press) = sent[answer.Number];
        if (press == 0)
        {
            return;
        }

        var at = pressed.FindIndex(p => p.Press == press);
        if (at >= 0)
        {
            var (wasShown, why) = (pressed[at].IsShown, (FightRefusal)answer.Why);
            pressed.RemoveAt(at);
            if (why != FightRefusal.None || !wasShown)
            {
                toShow.Add(new(answer.Number, ability, why == FightRefusal.None, why));
            }
        }

        // What it says of the pause was so before any later press, and holds whatever becomes of an older one.
        if (IsLast(ability, press))
        {
            goesFrom[ability] = (nowMs + Ms(answer.TurnsLeft), press);
        }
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
                goesFrom[press.Ability] = (press.GoesAtMs + PauseMs(press.Ability), press.Press);
                toShow.Add(new(press.Number, press.Ability, true, FightRefusal.None));
            }
            else if (press.IsShown && nowMs - press.GoesAtMs >= AnswerMs)
            {
                pressed.RemoveAt(i--);
                toShow.Add(new(press.Number, press.Ability, false, FightRefusal.None));

                // It takes its own pause with it, and no other's.
                if (IsLast(press.Ability, press.Press))
                {
                    goesFrom[press.Ability] = (Math.Min(GoesFrom(press.Ability, nowMs), nowMs), press.Press);
                }
            }
        }

        if (toShow.Count == 0)
        {
            return [];
        }

        PressShown[] shown = [.. toShow];
        toShow.Clear();
        return shown;
    }

    /// <summary>For how long the key of an ability is dark.</summary>
    /// <param name="ability">The ability.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The seconds, 0 when it can go.</returns>
    public double SecondsLeft(FightAbility ability, long nowMs) => Math.Max(0, GoesFrom(ability, nowMs) - nowMs) / 1_000.0;

    private static long Ms(int turns) => (long)turns * TurnClock.TurnMilliseconds;

    private long GoesFrom(FightAbility ability, long nowMs) => goesFrom.TryGetValue(ability, out var from) ? from.AtMs : nowMs;

    // Whether no later press of the ability waits, and none has said how long the key is dark.
    private bool IsLast(FightAbility ability, long press) =>
        !pressed.Exists(p => p.Ability == ability && p.Press > press) && goesFrom.GetValueOrDefault(ability).Press <= press;

    private long PauseMs(FightAbility ability)
    {
        var its = figures.Abilities[ability];
        return Ms(Math.Max(its.RecoveryTurns, its.Kind == FightKind.Reply ? figures.BetweenRepliesTurns : figures.PauseTurns));
    }

    private readonly record struct Pressed(long Press, byte Number, FightAbility Ability, long GoesAtMs, bool IsShown);
}
