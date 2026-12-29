using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Whoever is handed over while a shot is told. His old server lets him go before it tells the turn, and the new one may have told the
// shot before he came. So he has with him which of the last turns' shots he has been told of and which not (HandOver.Shots), and the
// new server goes by that for him alone: those he has been told of it does not tell him again, and the rest it does, as soon as it knows
// what they did, and after two turns whether it does or not. He is told by the same rule as everybody else (Cell.FightTold.cs), by
// what he sees and hears where he is then.
public sealed partial class Cell
{
    // What was told here in the last turns, with what it did, whoever saw it.
    private readonly Dictionary<ShotKey, FightShot> shotsOfLate = [];

    // Those of this turn that are told to somebody who brought them, and to nobody else.
    private readonly List<FightShot> shotsBrought = [];

    // The turn of the last run: it is not told yet as long as the tick has not come to it.
    private uint ranIn;

    private static ShotKey KeyOf(FightShot shot) => new(shot.Who, shot.Turn);

    private static ShotKey KeyOf(LoudSound sound) => new(sound.PlayerId, sound.Turn);

    // Where a shot was fired and when, for the ear. Null when nothing has been heard of it here.
    private LoudSound? SoundOf(ShotKey shot)
    {
        foreach (var sound in shotsTaken)
        {
            if (KeyOf(sound) == shot)
            {
                return sound;
            }
        }

        return null;
    }

    // What one takes along who is let go now; null without a fight. Those of the last turns go along for as long as a list may still
    // bring them to the new server.
    private ShotsBrought? ShotsThatGoWith(Member member)
    {
        if (Fight is null)
        {
            return null;
        }

        var isTold = Turn >= ranIn;
        var now = Math.Max(Turn, ranIn);
        var since = now < ShotGoesAlongTurns ? 0 : now - ShotGoesAlongTurns + 1;
        var notTold = new Dictionary<ShotKey, FightShot>();
        foreach (var shot in member.BroughtAndNotTold(isTold).Concat(shotsThatWait).Concat(isTold ? [] : shotsToTell))
        {
            if (!member.WasTold(KeyOf(shot), isTold))
            {
                notTold.TryAdd(KeyOf(shot), shot);
            }
        }

        // What is only heard here is done with as well, once it has been.
        var told = shotsOfLate.Keys.Concat(shotsTaken.Select(KeyOf)).Except(shotsToHear.Select(KeyOf))
            .Union(member.AllBrought.Where(k => member.WasTold(k, isTold)));
        return new(since, [.. notTold.Values], [.. told.Where(k => k.Turn >= since && !notTold.ContainsKey(k))]);
    }

    // Before the turn's run, so that what he brings is told in it if it can be. What was told here while he was on his way he has missed.
    private void TakeUpShots(Member member, ShotsBrought? brought)
    {
        if (Fight is null || brought is null)
        {
            return;
        }

        foreach (var key in brought.Told)
        {
            member.Brings(key, null);
        }

        foreach (var shot in brought.NotTold)
        {
            member.Brings(KeyOf(shot), shot);
        }

        foreach (var (key, shot) in shotsOfLate)
        {
            if (key.Turn >= brought.Since)
            {
                member.Brings(key, shot);
            }
        }
    }

    private void RememberShots(uint turn)
    {
        foreach (var (key, _) in shotsOfLate)
        {
            if (IsOld(key, turn))
            {
                shotsOfLate.Remove(key);
            }
        }

        foreach (var shot in shotsToTell)
        {
            shotsOfLate[KeyOf(shot)] = shot;
        }
    }

    private void TellWhatWasBrought(uint turn)
    {
        shotsBrought.Clear();
        foreach (var member in members.Values)
        {
            member.TellsWhatItBrought(turn, shotsOfLate, shotsBrought);
        }
    }

    // What he brought and is told of now, by the ear: whom he sees he is told of by ShotsToTell.
    private IEnumerable<LoudSound> SoundsBrought(int playerId, Member member) =>
        member.BroughtToTell
            .Where(s => s.Who != playerId && !member.SeesInShot(PlaceInShots(s.Who)))
            .Select(s => SoundOf(KeyOf(s)))
            .OfType<LoudSound>();

    private static bool IsOld(ShotKey shot, uint turn) => shot.Turn + ShotIsNewsForTurns <= turn;

    private sealed partial class Member
    {
        // By shot, what he was told of it: null when that is done with. Null for one who has brought nothing, which is nearly everybody.
        private Dictionary<ShotKey, FightShot?>? brought;

        /// <summary>All the shots that it came here with, told or not.</summary>
        public IEnumerable<ShotKey> AllBrought => brought?.Keys ?? Enumerable.Empty<ShotKey>();

        /// <summary>It comes with a shot; null for one that it has been told of. What it has come with already stands.</summary>
        public void Brings(ShotKey key, FightShot? shot) => (brought ??= []).TryAdd(key, shot);

        /// <summary>Whether it came with this shot, so that it is told of it by itself or not at all.</summary>
        public bool Brought(ShotKey key) => brought?.ContainsKey(key) == true;

        /// <summary>Whether it came with this sound of a shot.</summary>
        public bool Brought(LoudSound sound) => brought is not null && Brought(KeyOf(sound));

        /// <summary>Whether it came with this shot and has been told of it.</summary>
        /// <param name="key">The shot.</param>
        /// <param name="isTold">Whether this turn has been told.</param>
        public bool WasTold(ShotKey key, bool isTold) =>
            brought is not null && brought.TryGetValue(key, out var shot) && shot is null && (isTold || !BroughtToTell.Exists(s => KeyOf(s) == key));

        /// <summary>What it came with and is told of in this turn.</summary>
        public List<FightShot> BroughtToTell { get; } = [];

        /// <summary>What it came with and has not been told of.</summary>
        /// <param name="isTold">Whether this turn has been told.</param>
        public IEnumerable<FightShot> BroughtAndNotTold(bool isTold) =>
            (brought?.Values.OfType<FightShot>() ?? []).Concat(isTold ? [] : BroughtToTell);

        /// <summary>
        /// Which it is told of in the turn that is run: those of which it is known what they did, by what it brought or by what was told
        /// here, and those that nobody has said it of in time.
        /// </summary>
        public void TellsWhatItBrought(uint turn, Dictionary<ShotKey, FightShot> known, List<FightShot> all)
        {
            BroughtToTell.Clear();
            if (brought is null)
            {
                return;
            }

            foreach (var (key, shot) in brought)
            {
                if (shot is not { } waits)
                {
                    if (IsOld(key, turn))
                    {
                        brought.Remove(key);
                    }

                    continue;
                }

                var isKnown = known.TryGetValue(key, out var here);
                if (isKnown || waits.Heft != 0 || waits.Turn + WordComesInTurns <= turn)
                {
                    BroughtToTell.Add(waits.Heft == 0 && isKnown ? here : waits);
                    brought[key] = null;
                }
            }

            all.AddRange(BroughtToTell);
            brought = brought.Count == 0 ? null : brought;
        }
    }
}
