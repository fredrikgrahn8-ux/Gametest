using System.Runtime.InteropServices;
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
/// how one goes is read over a second and not between two messages, since a client's states come unevenly; and nothing is said of a suit but his own,
/// nor of what somebody has in the hands or does.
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

    // What has been told and is not old enough yet, the oldest first: no more of it than he reads. What has been read through is used again.
    private readonly Queue<Picture> waits = new();
    private readonly Stack<Picture> spare = new();

    // Who has fired and who has hit him, in what he has seen since he was last asked. A shot whose shooter he is not told is not in them.
    private readonly HashSet<int> fired = [];
    private readonly List<int> hits = [];

    // Where each in what he sees has been. One who was not in the last picture, or lay there, begins anew.
    private readonly Dictionary<int, Way> ways = [];
    private Picture? seen;
    private uint? newest;
    private bool isHit;

    // How much of a whole suit the hits have taken that he has not been asked about yet, in percent.
    private int hitPercent;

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
        var picture = spare.TryPop(out var used) ? used : new();
        picture.Turn = told.Turn;

        // When the suit is gone there is nothing left to take of it, and any hit is all of it.
        picture.HitPercent = told.You is not { HitDamage: > 0 and var took } ? 0 : told.You.Suit == 0 ? 100 : took;
        picture.Shots = shots?.Shots ?? [];
        picture.People.Clear();
        foreach (var other in told.Others)
        {
            picture.People.Add(ThatHeReads(other));
        }

        waits.Enqueue(picture);
    }

    /// <summary>What he is told in a turn: what the newest message says that is old enough, and nothing before there is one.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="self">What he knows of himself, which is not late.</param>
    /// <returns>
    /// All that his mind may know. A hit is said once, also when it was in a message between two that were asked for, and so is a shot; what several took is said in one sum. Of
    /// several who have hit him it is the one he has marked, and else the last.
    /// </returns>
    public OpponentSees Now(uint turn, OpponentSelf self)
    {
        while (waits.TryPeek(out var next) && next.Turn + (long)lateTurns <= turn)
        {
            See(waits.Dequeue());
        }

        var hitBy = hits.Contains(self.Marked) ? self.Marked : hits.LastOrDefault();
        var others = new OpponentOther[seen?.People.Count ?? 0];
        for (var i = 0; i < others.Length; i++)
        {
            others[i] = AsHeKnows(seen!.People[i], self);
        }

        var sees = new OpponentSees(turn, self, isHit, others, hitBy, hitPercent);
        (isHit, hitPercent) = (false, 0);
        hits.Clear();
        fired.Clear();
        return sees;
    }

    // The message says of one who is not seen that it does not tell what is in the hands, and of whoever is seen it tells it.
    private static Person ThatHeReads(Other other)
    {
        var isSeen = other.Hands != (byte)HandsHold.NotTold;
        return new(other.PlayerId, other.State, isSeen, isSeen && other.Body == (byte)BodyState.Downed, other.Strolls, other.WarnPercent > 0, other.AimsAtYou);
    }

    private void See(Picture told)
    {
        isHit |= told.HitPercent > 0;
        hitPercent += told.HitPercent;
        foreach (var shot in told.Shots)
        {
            if (shot.Shooter == 0)
            {
                continue;
            }

            fired.Add(shot.Shooter);
            if (shot is { Target: Watch.Id, Heft: > 0 })
            {
                hits.Add(shot.Shooter);
            }
        }

        foreach (ref var person in CollectionsMarshal.AsSpan(told.People))
        {
            if (person.LiesThere)
            {
                continue;
            }

            if (!ways.TryGetValue(person.Id, out var way))
            {
                ways[person.Id] = way = new();
            }

            way.Goes(person.State, told.Turn, goesOn: way.Newest.Turn == seen?.Turn);
            person.Way = way;
        }

        if (ways.Count > told.People.Count)
        {
            foreach (var (id, way) in ways)
            {
                if (way.Newest.Turn != told.Turn)
                {
                    ways.Remove(id);
                }
            }
        }

        if (seen is not null)
        {
            spare.Push(seen);
        }

        seen = told;
    }

    private OpponentOther AsHeKnows(in Person other, OpponentSelf self)
    {
        var him = new State(self.XCm, self.ZCm, 0);
        var (xCm, zCm) = other.IsSeen ? (other.State.XCm, other.State.ZCm) : TowardsASound(him, other.State);
        var (pace, goesFromHim) = Goes(other, him);
        return new(
            other.Id, other.IsSeen, xCm, zCm, pace, goesFromHim, other.LiesThere, other.LocksHim, other.TakesAimAtHim, HasFired: fired.Contains(other.Id));
    }

    private static (Pace Pace, bool FromHim) Goes(in Person other, State him)
    {
        if (other.Way is not { } way)
        {
            return default;
        }

        var ((was, since), (at, turn)) = (way.Oldest, way.Newest);
        return turn - since < PaceOverTurns
            ? default
            : (Paces.AsSeen(Cell.SpeedOverTurns(was, at, turn - since), other.Strolls), other.IsSeen && Cell.DistanceCm(him, at) - (long)Cell.DistanceCm(him, was) >= GoesFromCm);
    }

    private static (int XCm, int ZCm) TowardsASound(State him, State from)
    {
        double dx = (long)from.XCm - him.XCm;
        double dz = (long)from.ZCm - him.ZCm;
        var away = Math.Sqrt((dx * dx) + (dz * dz));
        return away == 0 ? (him.XCm, him.ZCm) : (him.XCm + Part(dx), him.ZCm + Part(dz));

        int Part(double of) => (int)Math.Round(of * SoundAtCm / away);
    }

    // What he reads of a turn, out of the message of the world and that of its shots.
    private sealed class Picture
    {
        public uint Turn { get; set; }

        public int HitPercent { get; set; }

        public ToldShot[] Shots { get; set; } = [];

        public List<Person> People { get; } = [];
    }

    // What he reads of another in a turn, and, when that turn has been seen, where that one has been; not of one who lies there.
    private record struct Person(int Id, State State, bool IsSeen, bool LiesThere, bool Strolls, bool LocksHim, bool TakesAimAtHim)
    {
        public Way? Way { get; set; }
    }

    // Where one has been: the newest place that is a second old, and all that are newer, each of a turn of its own. So there are never more than one
    // for each turn of the second and one before them, and one more while it is added.
    private sealed class Way
    {
        private readonly (State At, uint Turn)[] places = new (State, uint)[PaceOverTurns + 2];
        private int first;
        private int count;

        public (State At, uint Turn) Oldest => places[first];

        public (State At, uint Turn) Newest => places[(first + count - 1 + places.Length) % places.Length];

        public void Goes(State at, uint turn, bool goesOn)
        {
            (first, count) = goesOn && count > 0 ? (first, count) : (0, 0);
            places[(first + count++) % places.Length] = (at, turn);
            while (count > 1 && turn - places[(first + 1) % places.Length].Turn >= PaceOverTurns)
            {
                (first, count) = ((first + 1) % places.Length, count - 1);
            }
        }
    }
}
