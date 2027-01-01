using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;

namespace Gametest.Rules.Sounds;

/// <summary>
/// A fight, for the ear, made of what is there: the shots of others from where they stand, what lands on somebody, what comes
/// of it, and what strikes a thing that somebody is behind. A graze, a hit and a bite are one recording at three pitches and three levels, as the plate gives; a body has none of the
/// plate in it. In a world with no fight only a hit on the own suit is told of, and it is the one in the middle.
/// </summary>
public static class FightSounds
{
    /// <summary>The loudness of a hit on the own suit. On another it is no louder, and as much weaker as a shot is from there.</summary>
    public const double HitLufs = -19;

    /// <summary>
    /// With no more shots of others than this in a second each is heard as if it were alone, wherever they stand, and so is what they do:
    /// three rounds, its tail and its mechanics. That is a fight of four, and more. With each one above it all of them give way by a step, and those that
    /// have others nearer than themselves by one more for each of these: so nothing is heard to change from one to the next.
    /// </summary>
    public const int MostWhole = 6;

    /// <summary>So loud, in one second, may be what lands on this player or comes of its own shots: as three hits on the own suit, and no more than a little over. Then a new one is made weaker by what the rest add to it.</summary>
    public const double OwnLufs = HitLufs + 5;

    // One that is so much weaker than another takes nothing from it, and is not one of those that it gives way for.
    private const double HidesDb = 10;

    // By so much a step gives way the bang, which is what tells of a shot; and all that comes after it, and the hits. With twenty a second it is then no louder than twenty of the shots outside a fight.
    private const double BangStepDb = 0.2;
    private const double RestStepDb = 1;

    // What has given way by so much is no longer heard under the bangs, and takes no voice.
    private const double GoneDb = 12;

    // An own bite has given way when it is made weaker by as much as this: then its chips are gone.
    private const double CrowdFromDb = 1;

    // Whoever takes aim. It is as loud close by as at the own ear, and rises an octave from first to last.
    private const double AimLufs = -26;
    private const double AimPitchFirst = 0.8;
    private const double AimPitchLast = 1.6;

    private const double GrazeDb = -6;
    private const double GrazePitch = 1.45;
    private const double BiteDb = 2;
    private const double BitePitch = 0.8;

    // What strikes a thing is under what lands on somebody there. What is solid gives as something heavy does, and what is thin as something small.
    private const double StruckDb = -6;
    private const double SolidPitch = 0.7;
    private const double ThinPitch = 1.4;

    // The chips of plate, under the bite.
    private const double ChipsDb = -6;

    // Low, and with none of what rattles on after it.
    private const double BodyPitch = 0.85;
    private const double BodyHz = 900;

    // The plate gives way over the hit: just after its beginning, or the one would hide the other.
    private const double SpentDb = -2;
    private const double SpentAfterMs = 60;

    /// <summary>What goes on: a tone for each who takes aim, from where he stands.</summary>
    /// <param name="seen">What the client knows now.</param>
    /// <returns>The tones, no louder than a hit from there; one that is for a shot at this player comes first. A window that plays only what is its own has this player's.</returns>
    public static IEnumerable<SoundLayer> Loops(SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        foreach (var aim in seen.Aims.Where(a => (a.Place is null || !seen.OwnOnly) && !seen.Bodies.Any(b => b.Id == a.Id && b.Body == BodyState.Downed)))
        {
            if (At(aim.Place, 0, seen) is { } at)
            {
                yield return at with
                {
                    Sound = Sound.AimTone,
                    Lufs = Math.Min(AimLufs, at.Lufs),
                    Pitch = AimPitchFirst + ((AimPitchLast - AimPitchFirst) * Math.Clamp(aim.Share, 0, 1)),
                    Key = $"aim-{aim.Id}",
                    ComesFirst = aim.AtYou,
                };
            }
        }
    }

    /// <summary>What begins now.</summary>
    /// <param name="before">The last look.</param>
    /// <param name="now">What the client knows now.</param>
    /// <returns>What begins now. A window that plays only what is its own has what this player fires and what lands on it.</returns>
    public static IReadOnlyList<SoundLayer> Of(SoundSeen before, SoundSeen now)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);
        if (now is { Fires.Count: 0, Hits.Count: 0, Struck.Count: 0, Bodies.Count: 0 })
        {
            return [];
        }

        List<SoundLayer> blows = [];
        foreach (var shot in now.Fires.Where(s => (s.Place is null || !now.OwnOnly) && !before.Fires.Any(b => b.Id == s.Id)))
        {
            blows.AddRange(Fired([.. ShotSounds.Of(shot, now)], shot, now));
        }

        foreach (var hit in now.Hits.Where(h => (h.OnOwn || !now.OwnOnly) && !before.Hits.Any(b => b.Id == h.Id)))
        {
            blows.AddRange(Struck([.. Lands(hit, now)], hit, now));
        }

        foreach (var struck in now.Struck.Where(s => (s.IsOwn || !now.OwnOnly) && !before.Struck.Any(b => b.Id == s.Id)))
        {
            blows.AddRange(TakesOf(struck, now));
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

    private static IEnumerable<SoundLayer> Fired(List<SoundLayer> layers, ShotSeen shot, SoundSeen now)
    {
        // The own one gives way to nobody, and nobody to it.
        if (layers.Count == 0 || shot.Place is null)
        {
            return layers;
        }

        var steps = Steps(layers[0].Lufs, Bangs(now), now.Fires.Count(s => s.Place is not null && (Metres(s.Place), s.Id).CompareTo((Metres(shot.Place), shot.Id)) < 0));
        return Weaker(layers.Take(1), steps * BangStepDb).Concat(Weaker(layers.Skip(1), steps * RestStepDb));
    }

    // By how loud hits are and not by how they strike, so that a graze, a hit and a bite are as far from each other in a crowd as they are alone.
    private static IEnumerable<SoundLayer> Struck(List<SoundLayer> layers, HitSeen hit, SoundSeen now)
    {
        if (At(hit.Place, 0, now) is not { } at)
        {
            return [];
        }

        var like = now.Hits.Where(h => IsOwn(h) == IsOwn(hit)).ToList();
        var levels = like.Select(h => At(h.Place, 0, now)?.Lufs).OfType<double>().ToList();
        if (IsOwn(hit))
        {
            var over = Math.Max(0, (10 * Math.Log10(levels.Sum(l => Math.Pow(10, l / 10)))) - Math.Max(OwnLufs, at.Lufs));
            return Weaker(layers.Where((_, i) => i == 0 || over < CrowdFromDb), over);
        }

        var nearer = like.Count(h => (Metres(h.Place), h.Id).CompareTo((Metres(hit.Place), hit.Id)) < 0);
        return Weaker(layers, RestStepDb * Math.Max(Steps(at.Lufs, levels, nearer), Steps(at.Lufs, Bangs(now), nearer)));
    }

    // As a hit there, but for what it sounds of. In a crowd it gives way as the hits do, among its own like: of what is this player's own by how loud all of that is, and of the rest by how many there are.
    private static IEnumerable<SoundLayer> TakesOf(StruckSeen struck, SoundSeen now)
    {
        if (At(struck.Place, struck.LateMs, now) is not { } at)
        {
            return [];
        }

        SoundLayer[] layers = [at with { Sound = struck.By == Covered.Thin ? Sound.CrateDown : Sound.ToolDown, Lufs = at.Lufs + StruckDb, Pitch = struck.By == Covered.Thin ? ThinPitch : SolidPitch }];
        var like = now.Struck.Where(s => s.IsOwn == struck.IsOwn).ToList();
        var levels = like.Select(s => At(s.Place, 0, now)?.Lufs).OfType<double>().ToList();
        if (struck.IsOwn)
        {
            var all = levels.Select(l => l + StruckDb).Concat(now.Hits.Where(IsOwn).Select(h => At(h.Place, 0, now)?.Lufs).OfType<double>());
            return Weaker(layers, Math.Max(0, (10 * Math.Log10(all.Sum(l => Math.Pow(10, l / 10)))) - Math.Max(OwnLufs, at.Lufs)));
        }

        var nearer = like.Count(s => (Metres(s.Place), s.Id).CompareTo((Metres(struck.Place), struck.Id)) < 0);
        return Weaker(layers, RestStepDb * Math.Max(Steps(at.Lufs, levels, nearer), Steps(at.Lufs, Bangs(now), nearer)));
    }

    private static IEnumerable<double> Bangs(SoundSeen now) => now.Fires.Where(s => s.Place is not null).SelectMany(s => ShotSounds.Of(s, now).Take(1)).Select(l => l.Lufs);

    private static int Steps(double lufs, IEnumerable<double> all, int nearer)
    {
        var over = Math.Max(0, all.Count(l => l > lufs - HidesDb) - MostWhole);
        return over + Math.Min(over, nearer);
    }

    private static IEnumerable<SoundLayer> Weaker(IEnumerable<SoundLayer> layers, double byDb) =>
        byDb < GoneDb ? layers.Select(l => l with { Lufs = l.Lufs - byDb }) : [];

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
