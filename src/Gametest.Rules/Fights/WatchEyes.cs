using Gametest.Logic;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>
/// The eyes and ears of the one who keeps watch: from the messages that the cell makes for his number, as it makes them for every window,
/// to what his mind is handed. They hold nothing else, and what they say is as old as they are late, the shots too.
/// <para>
/// They say no more than his mind may know. Of one whom he only hears there is the direction and the pace;
/// how one goes is read over a second and not between two messages, since a client's states come unevenly; and nothing is said of a suit,
/// of what somebody has in the hands or does.
/// </para>
/// </summary>
/// <param name="lateTurns">How many turns after a message he sees what is in it, 0 or more.</param>
public sealed class WatchEyes(int lateTurns)
{
    /// <summary>
    /// How one goes is read off the way over at least so many turns, a second. Until a second of somebody has been seen, that one is still
    /// and goes nowhere; so it is again when it was gone, or lay there.
    /// </summary>
    public const int PaceOverTurns = 10;

    // Who is so much farther off than a second ago goes from him, in centimetres.
    private const int GoesFromCm = 50;

    // A sound is put so far off in its direction, in centimetres.
    private const int SoundAtCm = 1_000;

    // What has been told and is not old enough yet, the oldest first.
    private readonly Queue<(WorldState Told, ShotsTold? Shots)> waits = new();

    // Who has fired and who has hit him, in what he has seen since he was last asked. A shot whose shooter he is not told is not in them.
    private readonly HashSet<int> fired = [];
    private readonly List<int> hits = [];

    // Where each in what he sees has been, from the newest place that is a second old up to the last, the oldest first.
    private Dictionary<int, List<(State At, uint Turn)>> ways = [];
    private WorldState? seen;
    private uint? newest;
    private bool isHit;

    /// <summary>Takes what the cell has told him. A message that is no newer than the last is not taken.</summary>
    /// <param name="told">The message.</param>
    /// <param name="shots">What he is told of the shots of the same turn; null when that is nothing.</param>
    public void Take(WorldState told, ShotsTold? shots = null)
    {
        ArgumentNullException.ThrowIfNull(told);
        if (told.Turn <= newest)
        {
            return;
        }

        newest = told.Turn;
        waits.Enqueue((told, shots));
    }

    /// <summary>What he is told in a turn: what the newest message says that is old enough, and nothing before there is one.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="self">What he knows of himself, which is not late.</param>
    /// <returns>
    /// All that his mind may know. A hit is said once, also when it was in a message between two that were asked for, and so is a shot. Of
    /// several who have hit him it is the one he has marked, and else the last.
    /// </returns>
    public OpponentSees Now(uint turn, OpponentSelf self)
    {
        while (waits.TryPeek(out var next) && next.Told.Turn + (long)lateTurns <= turn)
        {
            waits.Dequeue();
            See(next.Told, next.Shots);
        }

        var hitBy = hits.Contains(self.Marked) ? self.Marked : hits.LastOrDefault();
        var sees = new OpponentSees(turn, self, isHit, [.. (seen?.Others ?? []).Select(o => AsHeKnows(o, self))], hitBy);
        isHit = false;
        hits.Clear();
        fired.Clear();
        return sees;
    }

    private void See(WorldState told, ShotsTold? shots)
    {
        seen = told;
        isHit |= told.You is { HitDamage: > 0 };
        foreach (var shot in (shots?.Shots ?? []).Where(s => s.Shooter != 0))
        {
            fired.Add(shot.Shooter);
            if (shot is { Target: Watch.Id, Heft: > 0 })
            {
                hits.Add(shot.Shooter);
            }
        }

        var before = ways;
        ways = [];
        foreach (var other in told.Others.Where(o => !LiesThere(o)))
        {
            var way = before.GetValueOrDefault(other.PlayerId) ?? [];
            Cell.AddToWay(way, other.State, told.Turn, PaceOverTurns);
            ways[other.PlayerId] = way;
        }
    }

    private OpponentOther AsHeKnows(Other other, OpponentSelf self)
    {
        var isSeen = IsSeen(other);
        var him = new State(self.XCm, self.ZCm, 0);
        var (xCm, zCm) = isSeen ? (other.State.XCm, other.State.ZCm) : TowardsASound(him, other.State);
        var (pace, goesFromHim) = Goes(other, him);
        return new(
            other.PlayerId, isSeen, xCm, zCm, pace, isSeen && goesFromHim, LiesThere(other), LocksHim: other.WarnPercent > 0, TakesAimAtHim: other.AimsAtYou,
            HasFired: fired.Contains(other.PlayerId));
    }

    private (Pace Pace, bool FromHim) Goes(Other other, State him)
    {
        if (!ways.TryGetValue(other.PlayerId, out var way))
        {
            return default;
        }

        var ((was, since), (at, turn)) = (way[0], way[^1]);
        return turn - since < PaceOverTurns
            ? default
            : (Paces.AsSeen(Cell.SpeedOverTurns(was, at, turn - since), other.Strolls), Cell.DistanceCm(him, at) - (long)Cell.DistanceCm(him, was) >= GoesFromCm);
    }

    // The message says of one who is not seen that it does not tell what is in the hands, and of whoever is seen it tells it.
    private static bool IsSeen(Other other) => other.Hands != (byte)HandsHold.NotTold;

    private static bool LiesThere(Other other) => IsSeen(other) && other.Body == (byte)BodyState.Downed;

    private static (int XCm, int ZCm) TowardsASound(State him, State from)
    {
        double dx = (long)from.XCm - him.XCm;
        double dz = (long)from.ZCm - him.ZCm;
        var away = Math.Sqrt((dx * dx) + (dz * dz));
        return away == 0 ? (him.XCm, him.ZCm) : (him.XCm + Part(dx), him.ZCm + Part(dz));

        int Part(double of) => (int)Math.Round(of * SoundAtCm / away);
    }
}
