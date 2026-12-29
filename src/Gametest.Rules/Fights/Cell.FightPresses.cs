using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// What is pressed in a fight, from the message to its answer. A press comes between two runs and is judged in the next one: it is
// handed to the rules, waits a little, or is refused. Of each person one press at most is kept, and at most FewAnswers are answered
// in a turn, so a flood of them costs nothing and grows nothing.
//
// Of what was handed over the rules alone say whether it went: they let go of a mark on one who is down first of all, and what was
// asked of the fighter before that may not hold any more.
public sealed partial class Cell
{
    /// <summary>
    /// How many turns a press at a run waits for states that show a run no more, before it is refused; at most as long as any press
    /// is kept. How fast one goes is reckoned from the last two states that came, and those are up to a tenth of a second old and more
    /// when the line is slow: whoever stops running and fires in the same movement would else be refused for what he did before it.
    /// Whoever lets go of what he works at and fires has the same turns, for the same reason (<see cref="HandsAreBusy"/>).
    /// </summary>
    public const int StopsRunningTurns = 3;

    // The most answers a person is sent in a turn: one to what he had waiting, and the rest to what never waits.
    private const int FewAnswers = 4;

    // The press that each has waiting, by who it is, so that they are judged in the same order everywhere.
    private readonly SortedDictionary<int, KeptPress> kept = [];

    // What was pressed since the last run and never waits, since another does, the ability is not open or its player asked to log out,
    // and how many of each person's are among them.
    private readonly List<(int PlayerId, KeptPress Press)> besides = [];
    private readonly Dictionary<int, int> besidesOf = [];

    // What the run that goes on hands to the rules, and what it has to answer.
    private readonly List<FightPress> presses = [];
    private readonly List<(int PlayerId, KeptPress Press, FightRefusal Why)> decided = [];
    private readonly List<(int PlayerId, PressAnswer Answer)> answers = [];
    private readonly List<int> stoppedByTown = [];

    /// <summary>
    /// A member presses an ability: it is judged in the next <see cref="RunFight"/>. One that comes too early, but no more than the
    /// file's time for it (<see cref="FightFigures.PressKeptTurns"/>), waits there until it can go, and so does one at somebody who is
    /// on his way between two servers. One who still runs, as far as is known here, has <see cref="StopsRunningTurns"/> to be seen to
    /// have stopped, and one whose hands are at work (<see cref="HandsAreBusy"/>) to be seen to have let go. Whatever else is pressed
    /// meanwhile is refused and forgotten. An ability that is not open is refused as such and never stands in the way of another. A
    /// logout that was asked for is broken off, whatever comes of the press. Ignored without <see cref="Fight"/> and for one who is not a member.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="ability">A <see cref="FightAbility"/> as a byte; it may be a number nobody knows.</param>
    /// <param name="number">The player's own number of the press, for the answer.</param>
    /// <param name="turn">The turn it came in.</param>
    public void Press(int playerId, byte ability, byte number, uint turn)
    {
        if (!fighters.ContainsKey(playerId))
        {
            return;
        }

        Stays(playerId);
        var press = new KeptPress((FightAbility)ability, number, turn);
        if (!IsOpen(press.Ability) || !kept.TryAdd(playerId, press))
        {
            NeverWaits(playerId, press);
        }
    }

    /// <summary>What the last <see cref="RunFight"/> has to answer: each press that went or was refused in it. One that waits has no answer yet.</summary>
    /// <returns>The answers, each for the one who pressed, until the next run.</returns>
    public IReadOnlyList<(int PlayerId, PressAnswer Answer)> AnswersToTell() => answers;

    /// <summary>Those whose press was refused in the last <see cref="RunFight"/> because they, or whom they had marked, stand in town.</summary>
    /// <returns>The players, until the next run.</returns>
    public IReadOnlyList<int> StoppedByTown() => stoppedByTown;

    // Which abilities one may press. The others are not in the game yet.
    private static bool IsOpen(FightAbility ability) => ability == FightAbility.ControlledBurst;

    // Refused in the next run, and forgotten. More of them than are answered in a turn are forgotten at once.
    private void NeverWaits(int playerId, KeptPress press)
    {
        var before = besidesOf.GetValueOrDefault(playerId);
        if (before < FewAnswers - 1)
        {
            besidesOf[playerId] = before + 1;
            besides.Add((playerId, press));
        }
    }

    // One who asks to log out has let go of what he pressed: it is told the pause, and nothing goes off while the clock counts.
    private void DropsPress(int playerId)
    {
        if (kept.Remove(playerId, out var press))
        {
            NeverWaits(playerId, press);
        }
    }

    // Before anybody lets go of a mark in the turn: whoever fired at one who has just walked into town is told of the town. One who
    // has just come back is told that he waits, there too.
    private void AskTheTown(uint turn)
    {
        stoppedByTown.Clear();
        stoppedByTown.AddRange(kept.Keys.Where(p => !IsJustBack(members[p], turn) && BarredFromShooting(p)));
    }

    // Every press that waits: handed over, refused, or left to wait.
    private void JudgePresses(uint turn)
    {
        presses.Clear();
        decided.Clear();
        foreach (var (playerId, press) in besides)
        {
            decided.Add((playerId, press, IsOpen(press.Ability) ? FightRefusal.Pause : FightRefusal.NoSuchAbility));
        }

        besides.Clear();
        besidesOf.Clear();
        var refused = decided.Count;
        foreach (var (playerId, press) in kept)
        {
            if (WhyNot(playerId, press, turn) is not { } why)
            {
                continue;
            }

            if (why == FightRefusal.None)
            {
                presses.Add(new(playerId, press.Ability));
            }
            else
            {
                decided.Add((playerId, press, why));
            }
        }

        for (; refused < decided.Count; refused++)
        {
            kept.Remove(decided[refused].PlayerId);
        }
    }

    // None for one that is handed over, and null for one that waits. That he has just come back is said before all else.
    private FightRefusal? WhyNot(int playerId, KeptPress press, uint turn)
    {
        if (IsJustBack(members[playerId], turn))
        {
            return FightRefusal.Pause;
        }

        if (stoppedByTown.Contains(playerId))
        {
            return FightRefusal.NobodyMarked;
        }

        var figures = Fight!.Figures;
        var why = fighters[playerId].MayPress(press.Ability, turn, figures);
        if (why is not (FightRefusal.NoSuchAbility or FightRefusal.Down) && HandsAreBusy(playerId))
        {
            why = FightRefusal.HandsBusy;
        }

        var until = press.Turn + (uint)figures.PressKeptTurns;
        if (why is FightRefusal.Runs or FightRefusal.HandsBusy)
        {
            // He may have stopped or let go just now: it waits to be seen, unless something else holds it longer than it is kept.
            var stops = press.Turn + (uint)Math.Min(StopsRunningTurns, figures.PressKeptTurns);
            return turn < stops && GoesFrom(playerId, press.Ability) <= until ? null : why;
        }

        if (why is not (FightRefusal.None or FightRefusal.Pause or FightRefusal.Recovers))
        {
            return why;
        }

        // After a stall nothing goes off that was pressed long ago: the one who pressed has given it up.
        if (turn > until)
        {
            return FightRefusal.Pause;
        }

        // Nor does anything go at one who is between two servers, for there is nobody to hit: it waits for him as for a pause.
        var waits = why == FightRefusal.None ? IsOnHisWay(fighters[playerId].Marked) : GoesFrom(playerId, press.Ability) <= until;
        return waits ? null : why;
    }

    // After the run: what came of those that were handed over, and how long each now has to wait.
    private void AnswerPresses(uint turn)
    {
        foreach (var told in fightEvents)
        {
            if (told.Kind is FightEventKind.Went or FightEventKind.Refused && kept.Remove(told.Who, out var press))
            {
                decided.Add((told.Who, press, told.Why));
            }
        }

        answers.Clear();
        foreach (var (playerId, press, why) in decided)
        {
            answers.Add((playerId, new(press.Number, (byte)why, TurnsLeft(playerId, press.Ability, turn))));
        }
    }

    // Asked when the turn is run, so that whatever is answered in it says the same of the same ability.
    private ushort TurnsLeft(int playerId, FightAbility ability, uint turn)
    {
        if (!IsOpen(ability))
        {
            return 0;
        }

        var from = Math.Max(GoesFrom(playerId, ability), members[playerId].ReadyAt);
        return from <= turn ? (ushort)0 : (ushort)Math.Min(from - turn, ushort.MaxValue);
    }

    // One who is no longer a member is answered nothing, and nothing of his goes off for whoever comes in under his number.
    private void ForgetPresses(int playerId)
    {
        kept.Remove(playerId);
        if (besidesOf.Remove(playerId))
        {
            besides.RemoveAll(b => b.PlayerId == playerId);
        }
    }

    // The turn from which an action is not held up by the pause nor by its own recovery. Every open ability is an action.
    private uint GoesFrom(int playerId, FightAbility ability)
    {
        var he = fighters[playerId];
        return Math.Max(he.ActsFrom, he.ReadyFrom(ability));
    }

    /// <summary>A press that has come and is not decided.</summary>
    /// <param name="Ability">What was pressed. It may be a number nobody knows.</param>
    /// <param name="Number">The player's own number of it.</param>
    /// <param name="Turn">The turn it came in.</param>
    private readonly record struct KeptPress(FightAbility Ability, byte Number, uint Turn);
}
