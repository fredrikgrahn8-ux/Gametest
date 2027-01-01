using Gametest.Logic.Fights;
using Gametest.Logic.Places;

namespace Gametest.Rules.Fights;

/// <summary>What takes of a shot, as a window finds it: for the places where it showed the two then.</summary>
/// <param name="Stood">The degree, what does it, and where (<see cref="Struck.By"/>).</param>
/// <param name="From">Where the one who fired stood, in centimetres.</param>
/// <param name="To">Where the one he fired at did.</param>
public readonly record struct TakenBy(Stood Stood, (int XCm, int ZCm) From, (int XCm, int ZCm) To);

/// <summary>
/// What becomes of each round of the shots that are shown: settled once, by what is told and seen when it is first asked about, and the same for all who ask. The picture and the ear both ask here, each when the round
/// has been fired, so that what is seen to strike a thing is what is heard to. It reads no clock. Not thread-safe.
/// </summary>
/// <param name="figures">The figures of the fight.</param>
/// <param name="of">What takes of a shot as it is now, which may be nothing; null while the two are not at hand, or it is not known whom it was fired at. Then the round is not settled, and is asked about again.</param>
public sealed class RoundsTaken(FightFigures figures, Func<ShotSeenNow, TakenBy?> of)
{
    // By the shot's number. With each is when it was fired, and its rounds: null for one that is not settled.
    private readonly Dictionary<long, (long AtMs, (TakenBy? Taken, bool IsSettled)[] Rounds)> shots = [];

    /// <summary>What takes this round, which has been fired; null when it gets there, or is not settled.</summary>
    /// <param name="shot">The shot, as it is shown now.</param>
    /// <param name="round">Which of its rounds, from 0.</param>
    public TakenBy? Of(ShotSeenNow shot, int round)
    {
        var rounds = ShotsShown.RoundsOf(shot.Ability);
        if (shots.TryGetValue(shot.Number, out var known) && known.Rounds[round].IsSettled)
        {
            return known.Rounds[round].Taken;
        }

        if (of(shot) is not { } now)
        {
            return null;
        }

        if (known.Rounds is null)
        {
            // Nothing of a shot is shown for longer than that.
            foreach (var (number, old) in shots)
            {
                if (shot.AtMs - old.AtMs > 2 * ShotsShown.ShownMs)
                {
                    shots.Remove(number);
                }
            }

            shots[shot.Number] = known = (shot.AtMs, new (TakenBy?, bool)[rounds]);
        }

        TakenBy? taken = Struck.Takes(round, rounds, now.Stood.By, figures) ? now : null;
        known.Rounds[round] = (taken, true);
        return taken;
    }
}
