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
    /// So many shots, or hits, in a second are as loud as they are. When they are more each new one is only its bang or its blow, and
    /// the weaker the more they are, so that a crowd is about as loud as these; and there are voices left for the rest.
    /// </summary>
    public const int Together = 2;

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
            blows.AddRange(Fired(shot, now));
        }

        foreach (var hit in now.Hits.Where(h => (h.OnOwn || !now.OwnOnly) && !before.Hits.Any(b => b.Id == h.Id)))
        {
            // What lands on this player, or from its own weapon, is always heard; of what is between others only the nearest.
            var like = now.Hits.Where(h => IsOwn(h) == IsOwn(hit)).ToList();
            if (IsOwn(hit) || like.Count(h => (Metres(h.Place), h.Id).CompareTo((Metres(hit.Place), hit.Id)) < 0) < Together)
            {
                blows.AddRange(like.Count <= Together ? Lands(hit, now) : Weaker(like.Count, Lands(hit, now).Take(1)));
            }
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

    // One by itself is heard whole. Of the second only its rounds are: what the land gives back is there already.
    private static IEnumerable<SoundLayer> Fired(ShotSeen shot, SoundSeen now)
    {
        var layers = ShotSounds.Of(shot, now).ToList();
        return now.Fires.Count switch
        {
            1 => layers,
            <= Together => layers.Where(l => l.Sound == layers[0].Sound),
            var count => Weaker(count, layers.Take(1)),
        };
    }

    private static IEnumerable<SoundLayer> Weaker(int count, IEnumerable<SoundLayer> layers) =>
        layers.Select(l => l with { Lufs = l.Lufs - (10 * Math.Log10(count / (double)Together)) });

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
            return new SoundLayer(Sound.SuitHit, HitLufs, DelayMs: lateMs);
        }

        return Loudness.At(Loudness.ReachMetres(Loud.ShotSound, seen.Conditions), metres) is { } heard
            ? new SoundLayer(Sound.SuitHit, Math.Min(HitLufs, heard), place, 1, Air.CutoffHz(metres, seen.Weather), lateMs + Air.DelayMs(metres))
            : null;
    }
}
