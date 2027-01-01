using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Who is told of a shot. Whoever fired it, or sees who did, is told so (ShotsTold), and does not hear it as well; everybody else hears
// it as roughly as in every other world (Cell.Hearing.cs), and is told besides, without the shooter, when it is hit or sees who is.
// Whom it was fired at, and what it did to him, is told to whoever fired it, to him, and to whoever sees him. What took of it on its way
// (By) is told to whoever is told both of them.
// Whom one sees is what Perceived has worked out in the same turn, and it is asked of nothing else.
//
// Nobody is told of harm that was not taken. Of one who stands here it was taken in the run. Of one on another server only that
// server knows: it sends the shot back without its harm when it has taken it. Until then the shot waits, and is neither told nor
// heard; after two turns, which is there and back, it is told as one that did nothing. So it is told once and in one way. Whoever is
// handed over meanwhile has it with him (Cell.FightBrought.cs).
public sealed partial class Cell
{
    // How long after a shot the word of the target's server is waited for.
    private const uint WordComesInTurns = 2;

    // The shots that are told after the coming tick and those that wait. Of both, and of the words that have come since the last run,
    // the heft and what took of it are what may be told, and the harm is 0.
    private readonly List<FightShot> shotsToTell = [];
    private readonly List<FightShot> shotsThatWait = [];
    private readonly List<FightShot> wordsThatCame = [];

    // Everybody who fired, or was fired at, in what is told in this turn: its place in each member's own row (Member.SeesInShot).
    private readonly Dictionary<int, int> inShots = [];

    /// <summary>
    /// Which other servers show their players whoever stands at a place: they are sent the shots that are fired there, or hit there.
    /// None as long as it is not set.
    /// </summary>
    public Func<State, IReadOnlySet<int>>? NeighboursNear { get; set; }

    /// <summary>
    /// What each member is told of the shots it sees fired, or sees hit, after the <see cref="Tick"/> of a turn; to be sent reliably. A
    /// shot from this server at one who stands here is told in the turn it is fired in, and one that has to do with another server at
    /// most two turns later, as long as the copies arrive. What the one who keeps <see cref="Watch"/> is told is in <see cref="WatchIsTold"/>.
    /// </summary>
    /// <returns>A message for each other member that is told of any, until the next <see cref="RunFight"/>.</returns>
    public IReadOnlyList<(int PlayerId, ShotsTold Message)> ShotsToTell()
    {
        if (shotsToTell.Count == 0 && shotsBrought.Count == 0)
        {
            return [];
        }

        ShotToTell[] shots = [.. shotsToTell.Select(ToTell)];
        var messages = new List<(int, ShotsTold)>(members.Count);
        var told = new List<ToldShot>(shots.Length);
        foreach (var (playerId, member) in members)
        {
            if (!IsWatch(playerId) && AllToldTo(playerId, member, shots, told) is { } message)
            {
                messages.Add((playerId, message));
            }
        }

        return messages;
    }

    // What one member is told of the turn's shots and of those it brought; null when it is told of none. The list is the caller's, and is
    // begun anew here.
    private ShotsTold? AllToldTo(int playerId, Member member, ShotToTell[] shots, List<ToldShot> told)
    {
        told.Clear();
        foreach (var (shot, key, who, at) in shots)
        {
            if (!member.Brought(key) && ToldTo(playerId, member, shot, who, at) is { } one)
            {
                told.Add(one);
            }
        }

        foreach (var brought in member.BroughtToTell)
        {
            var (shot, _, who, at) = ToTell(brought);
            if (ToldTo(playerId, member, shot, who, at) is { } one)
            {
                told.Add(one);
            }
        }

        return told.Count == 0 ? null : new(Turn, [.. told]);
    }

    private ShotToTell ToTell(FightShot s) => new(
        new ToldShot(s.Who, s.At, s.Ability, s.Heft, (byte)Math.Min(TurnsSince(s.Turn, Turn), byte.MaxValue), s.By),
        KeyOf(s),
        PlaceInShots(s.Who),
        PlaceInShots(s.At));

    // What one member is told of one shot, whose two are at these places in its row: the shooter when it is him or sees him, and the target
    // with what the shot did when it is either of the two or sees the target. What took of it is said of the two together. A shot that did
    // nothing is nothing without its shooter.
    private static ToldShot? ToldTo(int playerId, Member member, ToldShot shot, int who, int at)
    {
        var knowsTarget = playerId == shot.Shooter || playerId == shot.Target || member.SeesInShot(at);
        if (playerId == shot.Shooter || member.SeesInShot(who))
        {
            return knowsTarget ? shot : shot with { Target = 0, Heft = (byte)FightHeft.None, By = 0 };
        }

        return shot.Heft != 0 && knowsTarget ? shot with { Shooter = 0, By = 0 } : null;
    }

    // A shot of the run: told now, or when the server of the one it was fired at has said what came of it. It goes to every neighbour
    // near enough, and its harm to that one server. What took of it is asked for the places that the run judged it by, and here alone.
    private void Tells(FightEvent went)
    {
        if (went is not { At: { } at, Ability: { } ability })
        {
            return;
        }

        var (from, to) = (stands[went.Who].At, stands[at].At);
        var shot = new FightShot(went.Who, went.Number, went.Turn, at, went.HarmTenths, (byte)ability, (byte)went.Heft, (byte)CoveredFrom(from, to));
        shotsKnown.Add((shot.Who, shot.Number, shot.Turn));
        // At one who is between two servers nothing goes off: a press waits (Cell.FightPresses.cs), and an aim that is done is stopped (GetsThere in Cell.Fight.cs). Should it ever, nobody has taken anything of it here.
        if (shot.HarmTenths == 0 || !across.TryGetValue(at, out var he))
        {
            var taken = IsOnHisWay(at) ? NotTaken(shot) : shot with { HarmTenths = 0 };
            shotsToTell.Add(taken);
            GoesPast(taken, from, to);
            return;
        }

        var waits = NotTaken(shot);
        shotsThatWait.Add(waits);
        shotsAcross.Add((he.Server, shot));
        GoesPast(waits, from, to, he.Server);
    }

    // What may be said of a shot whose harm nobody has said to be taken: that it was fired.
    private static FightShot NotTaken(FightShot shot) => shot with { HarmTenths = 0, Heft = 0, By = 0 };

    // One from another server that has no harm for anybody here. Where the one it was fired at is not here either, nobody but that one's
    // server knows whether it did any.
    private void SeesGoPast(FightShot shot) => (shot.Heft != 0 || members.ContainsKey(shot.At) ? shotsToTell : shotsThatWait).Add(shot);

    // Those that have waited long enough, or need not wait any more.
    private void TellWhatWaited(uint turn)
    {
        foreach (var word in wordsThatCame)
        {
            if (shotsThatWait.RemoveAll(s => (s.Who, s.Number, s.Turn) == (word.Who, word.Number, word.Turn)) > 0)
            {
                shotsToTell.Add(word);
            }
        }

        wordsThatCame.Clear();
        shotsToTell.AddRange(shotsThatWait.Where(s => s.Turn + WordComesInTurns <= turn));
        shotsThatWait.RemoveAll(s => s.Turn + WordComesInTurns <= turn);
    }

    // To every neighbour that shows somebody at one of the two places, but for the one that has it already.
    private void GoesPast(FightShot shot, State from, State to, int but = 0)
    {
        if (NeighboursNear is null)
        {
            return;
        }

        foreach (var server in NeighboursNear(from).Union(NeighboursNear(to)))
        {
            if (server != but)
            {
                shotsAcross.Add((server, shot));
            }
        }
    }

    // Before each member's others are gone through: which of them it is to be noted of whether the member sees them, by their order in
    // what is seen, each with its place in the member's row. Null when nothing is told in this turn.
    private int[]? AskWhoIsSeen(Other[] seen)
    {
        if (shotsToTell.Count == 0 && shotsBrought.Count == 0)
        {
            return null;
        }

        foreach (var shot in shotsToTell.Concat(shotsBrought))
        {
            inShots.TryAdd(shot.Who, inShots.Count);
            inShots.TryAdd(shot.At, inShots.Count);
        }

        foreach (var member in members.Values)
        {
            member.SeesNobodyInShots(inShots.Count);
        }

        return [.. seen.Select(o => PlaceInShots(o.PlayerId))];
    }

    private int PlaceInShots(int playerId) => inShots.TryGetValue(playerId, out var place) ? place : -1;

    // Whether the shot that is heard is one that is told in this turn: by whom, as a place in each member's row, and -1 when it is not.
    private int ToldWithShooter(LoudSound sound) => shotsToTell.Exists(s => (s.Who, s.Turn) == (sound.PlayerId, sound.Turn)) ? PlaceInShots(sound.PlayerId) : -1;

    private bool Waits(LoudSound sound) => shotsThatWait.Exists(s => (s.Who, s.Turn) == (sound.PlayerId, sound.Turn));

    // A shot as it is told to whoever may know all of it, and the places of its two in each member's row.
    private readonly record struct ShotToTell(ToldShot Shot, ShotKey Key, int Who, int At);

    private sealed partial class Member
    {
        private bool[] seesInShots = [];

        /// <summary>Whether it sees the one at this place among those the turn's shots are about (<see cref="PlaceInShots"/>); it does not for -1.</summary>
        public bool SeesInShot(int place) => place >= 0 && place < seesInShots.Length && seesInShots[place];

        /// <summary>It sees that one.</summary>
        public void SeesOneInShot(int place) => seesInShots[place] = true;

        /// <summary>Before it is gone through whom it sees: nobody yet, of so many.</summary>
        public void SeesNobodyInShots(int count)
        {
            if (seesInShots.Length < count)
            {
                seesInShots = new bool[count];
            }

            Array.Clear(seesInShots);
        }
    }
}
