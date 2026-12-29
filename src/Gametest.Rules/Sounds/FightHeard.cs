using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Sounds;

/// <summary>
/// What the ear is told of a fight, from what is shown of it (<see cref="ShotsShown"/>) and how those who stand there are. Each shot
/// is taken as it is when it is first looked at: where it was fired, where it lands and whether the suit was spent before it. It
/// makes no sound itself (<see cref="FightSounds"/>), and reads no clock. Not thread-safe.
/// </summary>
public sealed class FightHeard
{
    /// <summary>
    /// A suit that was spent no longer ago than this, in milliseconds, was spent by the hit itself. How one is and what hit one come
    /// in messages of their own, up to two turns from each other at a border, and an own hit waits besides until its last round has
    /// landed. Whoever fires cannot fire again so soon.
    /// </summary>
    public const long BySameHitMs = 500;

    private readonly Dictionary<long, (ShotSeen? Fires, HitSeen? Hits)> known = [];

    // Everybody who was there at the last look: since when the suit is spent; null while it is not.
    private readonly Dictionary<int, long?> spentAtMs = [];

    /// <summary>One look.</summary>
    /// <param name="seen">What the client knows of all else.</param>
    /// <param name="shots">What is shown of the shots now.</param>
    /// <param name="bodies">How those who stand there are, this player too. Of one who is not among them nothing is heard.</param>
    /// <param name="ownId">The player's own number: its shot is heard at the press, and is not among these.</param>
    /// <param name="weapon">What everybody fires.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The same, with what is heard of the fight.</returns>
    public SoundSeen Look(SoundSeen seen, IReadOnlyList<ShotSeenNow> shots, IReadOnlyList<BodySeen> bodies, int ownId, ShotSeen weapon, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(seen);
        ArgumentNullException.ThrowIfNull(shots);
        ArgumentNullException.ThrowIfNull(bodies);
        LookAtSuits(bodies, nowMs);
        foreach (var gone in known.Keys.Except(shots.Select(s => s.Number)).ToArray())
        {
            known.Remove(gone);
        }

        foreach (var shot in shots.Where(s => !known.ContainsKey(s.Number)))
        {
            known[shot.Number] = Heard(shot, bodies, ownId, weapon, nowMs);
        }

        return seen with
        {
            Fires = [.. known.Values.Select(k => k.Fires).OfType<ShotSeen>()],
            Hits = [.. known.Values.Select(k => k.Hits).OfType<HitSeen>()],
            Bodies = [.. bodies.Select(b => b with { LateMs = LandsInMs(shots, b.Id, nowMs) })],
        };
    }

    // How one who was not there at the last look came by it is not known: then it was before.
    private void LookAtSuits(IReadOnlyList<BodySeen> bodies, long nowMs)
    {
        foreach (var gone in spentAtMs.Keys.Except(bodies.Select(b => b.Id)).ToArray())
        {
            spentAtMs.Remove(gone);
        }

        foreach (var body in bodies)
        {
            var since = spentAtMs.TryGetValue(body.Id, out var known) ? known ?? nowMs : nowMs - BySameHitMs;
            spentAtMs[body.Id] = body.Body == BodyState.Healthy ? null : since;
        }
    }

    // What lands on this player is heard whoever fired it; of all else nothing is where the one who fired is not at hand, as nothing is drawn of it.
    private (ShotSeen? Fires, HitSeen? Hits) Heard(ShotSeenNow shot, IReadOnlyList<BodySeen> bodies, int ownId, ShotSeen weapon, long nowMs)
    {
        var by = Find(shot.Shooter);
        if (shot.Fires && by is null && shot.Target != ownId)
        {
            return default;
        }

        ShotSeen? fires = shot.Fires && shot.Shooter != ownId && by is { } he ? weapon with { Id = (int)shot.Number, Place = he.Place, Rounds = ShotsShown.Rounds } : null;
        HitSeen? hits = shot.Heft is { } heft and not FightHeft.None && Find(shot.Target) is { } target
            ? new HitSeen((int)shot.Number, heft, nowMs - spentAtMs[target.Id] >= BySameHitMs, target.Id == ownId, target.Place, Math.Max(0, LandsAtMs(shot) - nowMs), shot.Shooter == ownId)
            : null;
        return (fires, hits);

        BodySeen? Find(int id) => bodies.Where(b => b.Id == id).Select(b => (BodySeen?)b).FirstOrDefault();
    }

    // The newest that is shown at that one, or, where none is yet, one that is told of in a moment.
    private static double LandsInMs(IReadOnlyList<ShotSeenNow> shots, int id, long nowMs) =>
        Math.Max(0, shots.Where(s => s.Target == id).Select(s => (long?)LandsAtMs(s)).Max() - nowMs ?? ShotsShown.LandsMs);

    private static long LandsAtMs(ShotSeenNow shot) => shot.AtMs + (shot.Fires ? ShotsShown.LandsMs : 0);
}
