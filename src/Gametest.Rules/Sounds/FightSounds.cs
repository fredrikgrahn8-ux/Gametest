using Gametest.Logic;
using Gametest.Logic.Fights;

namespace Gametest.Rules.Sounds;

/// <summary>
/// A fight, for the ear, made of what is there: the shots of others from where they stand, what lands on somebody, and what comes
/// of it. A graze, a hit and a bite are one recording at three pitches and three levels, as the plate gives; a body has none of the
/// plate in it. In a world with no fight only a hit on the own suit is told of, and it is the one in the middle.
/// </summary>
public static class FightSounds
{
    /// <summary>The loudness of a hit on the own suit. On another it is no louder, and as much weaker as a shot is from there.</summary>
    public const double HitLufs = -19;

    /// <summary>
    /// Of the shots of one second so many are heard round by round, those that are nearest, and of one farther off only the first bang
    /// is. Of the hits between others so many are heard at all. What lands on this player, or comes of its own shot, always is.
    /// </summary>
    public const int Nearest = 3;

    /// <summary>With more shots than this in a second no burst is told from the next: of each only the first bang is heard, and of what hits others than this player nothing but what it did itself. That is a fight of nine and more who fire as fast as they can.</summary>
    public const int MostWithBursts = 6;

    /// <summary>
    /// So loud may what others do to each other in one second be together, the first bangs and the hits each for themselves: as a hit
    /// on the own suit. What they are over it a new one is made weaker for, but only by what the rest add to it: so
    /// nobody far away makes one close by weaker, and one by itself is what it is.
    /// </summary>
    public const double OthersLufs = HitLufs;

    /// <summary>And so loud, by the same rule, what lands on this player or comes of its own shots: as three hits on the own suit, and no more than a little over.</summary>
    public const double OwnLufs = HitLufs + 5;

    // It is a crowd when one is made weaker by as much as this. Then only the bang of it is heard, or the blow.
    private const double CrowdFromDb = 1;

    // What others do gives way by twice what the sum is over, so that a crowd leaves room for what is one's own.
    private const double OthersGive = 2;

    private const double GrazeDb = -6;
    private const double GrazePitch = 1.45;
    private const double BiteDb = 2;
    private const double BitePitch = 0.8;

    // The chips of plate, under the bite.
    private const double ChipsDb = -6;

    // Low, and with none of what rattles on after it.
    private const double BodyPitch = 0.85;
    private const double BodyHz = 900;

    // The plate gives way over the hit: just after its beginning, or the one would hide the other.
    private const double SpentDb = -2;
    private const double SpentAfterMs = 60;

    /// <summary>What begins now.</summary>
    /// <param name="before">The last look.</param>
    /// <param name="now">What the client knows now.</param>
    /// <returns>What begins now. A window that plays only what is its own has what lands on this player.</returns>
    public static IReadOnlyList<SoundLayer> Of(SoundSeen before, SoundSeen now)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);
        if (now is { Fires.Count: 0, Hits.Count: 0, Bodies.Count: 0 })
        {
            return [];
        }

        List<SoundLayer> blows = [];
        foreach (var shot in now.Fires.Where(s => !now.OwnOnly && !before.Fires.Any(b => b.Id == s.Id)))
        {
            blows.AddRange(Fired([.. ShotSounds.Of(shot, now)], shot, now));
        }

        foreach (var hit in now.Hits.Where(h => (h.OnOwn || !now.OwnOnly) && !before.Hits.Any(b => b.Id == h.Id)))
        {
            blows.AddRange(Struck([.. Lands(hit, now)], hit, now));
        }

        // Of one who was not there at the last look it is not known when it came to that.
        var were = before.Bodies.ToDictionary(b => b.Id, b => b.Body);
        foreach (var body in now.Bodies.Where(b => b.Place is null || !now.OwnOnly))
        {
            if (were.TryGetValue(body.Id, out var was))
            {
                blows.AddRange(GivesWay(was, body, now));
            }
        }

        return blows;
    }

    // The nearest is heard whole, but in a crowd, and the next ones round by round: what the land gives back is there already.
    private static IEnumerable<SoundLayer> Fired(List<SoundLayer> layers, ShotSeen shot, SoundSeen now)
    {
        if (layers.Count == 0)
        {
            return layers;
        }

        var nearer = now.Fires.Count(s => (Metres(s.Place), s.Id).CompareTo((Metres(shot.Place), shot.Id)) < 0);
        var over = Over(false, layers[0].Lufs, now.Fires.SelectMany(s => ShotSounds.Of(s, now).Take(1)));
        return layers.Where((l, i) => i == 0 || (nearer == 0 && over < CrowdFromDb) || (nearer < Nearest && now.Fires.Count <= MostWithBursts && l.Sound == layers[0].Sound)).Select(l => l with { Lufs = l.Lufs - over });
    }

    // By how loud hits are and not by how they strike, so that a graze, a hit and a bite are as far from each other in a crowd as they are alone.
    private static IEnumerable<SoundLayer> Struck(List<SoundLayer> layers, HitSeen hit, SoundSeen now)
    {
        var like = now.Hits.Where(h => IsOwn(h) == IsOwn(hit)).ToList();
        var isHeard = IsOwn(hit) || (now.Fires.Count <= MostWithBursts && like.Count(h => (Metres(h.Place), h.Id).CompareTo((Metres(hit.Place), hit.Id)) < 0) < Nearest);
        if (!isHeard || At(hit.Place, 0, now) is not { } at)
        {
            return [];
        }

        var over = Over(IsOwn(hit), at.Lufs, like.Select(h => At(h.Place, 0, now)).OfType<SoundLayer>());
        return layers.Where((_, i) => i == 0 || over < CrowdFromDb).Select(l => l with { Lufs = l.Lufs - over });
    }

    // How much weaker one is made: by what all of the last second are together over the most they may be, or over itself where that is louder.
    private static double Over(bool isOwn, double itself, IEnumerable<SoundLayer> all) =>
        (isOwn ? 1 : OthersGive) * Math.Max(0, (10 * Math.Log10(all.Sum(l => Math.Pow(10, l.Lufs / 10)))) - Math.Max(isOwn ? OwnLufs : OthersLufs, itself));

    private static bool IsOwn(HitSeen hit) => hit.OnOwn || hit.ByOwn;

    private static double Metres(SoundPlace? place) => place?.Metres ?? 0;

    private static IEnumerable<SoundLayer> Lands(HitSeen hit, SoundSeen seen)
    {
        if (hit.Heft == FightHeft.None || At(hit.Place, hit.LateMs, seen) is not { } at)
        {
            return [];
        }

        return (hit.OnBody, hit.Heft) switch
        {
            (true, _) => [at with { Sound = Sound.SetDown, Pitch = BodyPitch, CutoffHz = Math.Min(at.CutoffHz, BodyHz) }],
            (_, FightHeft.Graze) => [at with { Lufs = at.Lufs + GrazeDb, Pitch = GrazePitch }],
            (_, FightHeft.Bite) => [at with { Lufs = at.Lufs + BiteDb, Pitch = BitePitch }, at with { Sound = Sound.GearHeavy, Lufs = at.Lufs + BiteDb + ChipsDb, Pitch = BitePitch }],
            _ => [at],
        };
    }

    private static IEnumerable<SoundLayer> GivesWay(BodyState was, BodySeen body, SoundSeen seen)
    {
        if (was == body.Body || body.Body == BodyState.Healthy || was == BodyState.Downed || At(body.Place, body.LateMs, seen) is not { } at)
        {
            return [];
        }

        return body.Body == BodyState.Downed
            ? [at with { Sound = Sound.CrateDown }]
            : [at with { Sound = Sound.ToolDown, Lufs = at.Lufs + SpentDb, DelayMs = at.DelayMs + SpentAfterMs }];
    }

    // The hit in the middle, at a place; null where not even the shot is heard.
    private static SoundLayer? At(SoundPlace? place, double lateMs, SoundSeen seen)
    {
        if (place is not { Metres: var metres })
        {
            return new SoundLayer(Sound.SuitHit, HitLufs, DelayMs: Math.Max(0, lateMs));
        }

        return Loudness.At(Loudness.ReachMetres(Loud.ShotSound, seen.Conditions), metres) is { } heard
            ? new SoundLayer(Sound.SuitHit, Math.Min(HitLufs, heard), place, 1, Air.CutoffHz(metres, seen.Weather), Math.Max(0, lateMs + Air.DelayMs(metres)))
            : null;
    }
}
