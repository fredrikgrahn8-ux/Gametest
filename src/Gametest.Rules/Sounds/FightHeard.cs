using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Sounds;

/// <summary>What the ear asks of the things that stand in a fight.</summary>
/// <param name="Rounds">What becomes of each round of a shot: the same that the picture asks.</param>
/// <param name="Place">Where a round of this shot strikes that this takes; null when it strikes no thing.</param>
public sealed record StruckThings(RoundsTaken Rounds, Func<ShotSeenNow, TakenBy, SoundPlace?> Place);

/// <summary>
/// What the ear is told of a fight, from what is shown of it (<see cref="ShotsShown"/>) and how those who stand there are. Each shot
/// is taken as it is when it is first seen, as the eye does: that the one who fired is there, and the one it lands on. Where it is
/// fired, where it lands and whether the suit was spent before it are then settled. It makes no sound itself
/// (<see cref="FightSounds"/>), and reads no clock. Not thread-safe.
/// </summary>
public sealed class FightHeard
{
    /// <summary>
    /// A hit that is told of no later than this after a suit was spent, in milliseconds, can be the one that spent it. How one is and
    /// what hit one come in messages of their own, up to two turns from each other at a border, and an own hit waits besides until its
    /// last round has landed.
    /// </summary>
    public const long SpentBeforeMs = 500;

    /// <summary>And one that was told of no longer than this before it, in milliseconds: how one is comes in the same turn, or in the next when it is lost.</summary>
    public const long SpentAfterMs = 250;

    private readonly Dictionary<long, Taken> known = [];

    // Everybody who was there at the last look.
    private readonly Dictionary<int, Suit> suits = [];

    /// <summary>What stands there and takes of the shots; null where nothing is asked.</summary>
    public StruckThings? Things { get; set; }

    /// <summary>One look.</summary>
    /// <param name="seen">What the client knows of all else.</param>
    /// <param name="shots">What is shown of the shots now.</param>
    /// <param name="bodies">How those who stand there are, this player too. Of one who is not among them nothing is heard.</param>
    /// <param name="ownId">The player's own number: its light shot is heard at the press, and is not among these. Whether a heavy one goes is not known then: that is heard when it is told, as it is seen.</param>
    /// <param name="weapon">What everybody fires.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The same, with what is heard of the fight.</returns>
    public SoundSeen Look(SoundSeen seen, IReadOnlyList<ShotSeenNow> shots, IReadOnlyList<BodySeen> bodies, int ownId, ShotSeen weapon, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(seen);
        ArgumentNullException.ThrowIfNull(shots);
        ArgumentNullException.ThrowIfNull(bodies);
        foreach (var gone in known.Keys.Except(shots.Select(s => s.Number)).ToArray())
        {
            known.Remove(gone);
        }

        LookAtSuits(bodies, nowMs);

        // In the order that they land: of two at one suit the first is the one that spent it.
        foreach (var shot in shots.OrderBy(LandsAtMs))
        {
            if (!known.TryGetValue(shot.Number, out var taken))
            {
                known[shot.Number] = taken = new Taken(shot, ownId);
            }

            TakeShot(taken, shot, bodies, weapon, nowMs);
            TakeHit(taken, shot, bodies, ownId, nowMs);
            TakeStruck(taken, shot, ownId, nowMs);
            taken.IsNew = false;
        }

        // One that was told of just before, when nothing newer can have, spent the suit. An own shot on its way there can: its hit is not shown before it lands.
        foreach (var (id, suit) in suits.Where(s => s.Value is { IsSpentByOne: false } && s.Value.SpentAtMs - s.Value.HitAtMs <= SpentAfterMs))
        {
            suit.IsSpentByOne = !shots.Any(s => s.Fires && s.Shooter == ownId && s.Target == id && nowMs < LandsAtMs(s));
        }

        return seen with
        {
            Fires = [.. known.Values.Select(k => k.Fires).OfType<ShotSeen>()],
            Hits = [.. known.Values.Select(k => k.Hits).OfType<HitSeen>()],
            Struck = [.. known.Values.Select(k => k.Struck).OfType<StruckSeen>()],
            Bodies = [.. bodies.Select(b => b with { LateMs = LandsInMs(shots, b.Id, nowMs) })],
        };
    }

    // How one who was not there at the last look came by it is not known: then it was before.
    private void LookAtSuits(IReadOnlyList<BodySeen> bodies, long nowMs)
    {
        foreach (var gone in suits.Keys.Except(bodies.Select(b => b.Id)).ToArray())
        {
            suits.Remove(gone);
        }

        foreach (var body in bodies)
        {
            var isSpent = body.Body != BodyState.Healthy;
            if (!suits.TryGetValue(body.Id, out var suit))
            {
                suits[body.Id] = new Suit { SpentAtMs = isSpent ? nowMs : null, IsSpentByOne = isSpent };
            }
            else if (!isSpent)
            {
                (suit.SpentAtMs, suit.IsSpentByOne) = (null, false);
            }
            else
            {
                suit.SpentAtMs ??= nowMs;
            }
        }
    }

    // Where the one who fired is not at hand it is asked again, for as long as any round of it is on its way.
    private static void TakeShot(Taken taken, ShotSeenNow shot, IReadOnlyList<BodySeen> bodies, ShotSeen weapon, long nowMs)
    {
        // At the first look nothing of it is over: it was there to be seen no earlier.
        var since = nowMs - shot.AtMs;
        if (taken.IsShotSettled || (!taken.IsNew && since >= ShotsShown.FiresMs(shot.Ability)))
        {
            taken.IsShotSettled = true;
        }
        else if (Find(bodies, shot.Shooter) is { } by)
        {
            (taken.Fires, taken.IsShotSettled) = (weapon with { Id = (int)shot.Number, Place = by.Place, Rounds = ShotsShown.RoundsOf(shot.Ability), SinceMs = taken.IsNew ? Math.Min(since, ShotsShown.FlashMs) : since }, true);
        }
    }

    // And of a hit where the one it lands on is not, for as long as its spark is seen. What lands on this player is heard whoever fired
    // it; of all else nothing is while the one who fired is not at hand, as nothing is drawn of it.
    private void TakeHit(Taken taken, ShotSeenNow shot, IReadOnlyList<BodySeen> bodies, int ownId, long nowMs)
    {
        if (taken.IsHitSettled || (!taken.IsNew && nowMs - shot.AtMs >= ShotsShown.Lasts(shot, _ => false)))
        {
            taken.IsHitSettled = true;
        }
        else if (Find(bodies, shot.Target) is { } target && (!shot.Fires || target.Id == ownId || Find(bodies, shot.Shooter) is not null))
        {
            taken.Hits = new HitSeen((int)shot.Number, shot.Heft!.Value, IsOnBody(suits[target.Id], nowMs), target.Id == ownId, target.Place, LandsAtMs(shot) - nowMs, shot.Shooter == ownId);
            taken.IsHitSettled = true;
        }
    }

    // Of the rounds that have been fired, as the picture has them: each is settled then and not before, for until it goes the server may say otherwise. It is on its way for a while yet, so it is
    // not late for the ear. The first that is taken is heard, and no other after it. Where the two are at hand late, or he is named late, one whose spark is over is not heard, as it is not seen.
    private void TakeStruck(Taken taken, ShotSeenNow shot, int ownId, long nowMs)
    {
        if (Things is not { } things || !shot.Fires || taken.Struck is not null)
        {
            return;
        }

        for (var round = 0; round < ShotsShown.RoundsOf(shot.Ability) && taken.Struck is null; round++)
        {
            var strikesInMs = shot.AtMs + (round * ShotsShown.RoundMs) + ShotsShown.FlightMs - nowMs;
            if (strikesInMs is <= ShotsShown.FlightMs and > -ShotsShown.StruckMs && things.Rounds.Of(shot, round) is { } by && things.Place(shot, by) is { } place)
            {
                taken.Struck = new StruckSeen((int)shot.Number, by.Stood.By, place, strikesInMs, shot.Shooter == ownId || shot.Target == ownId);
            }
        }
    }

    // One hit spends a suit, and is on the suit; every other after that is on the body.
    private static bool IsOnBody(Suit suit, long nowMs)
    {
        if (suit.SpentAtMs is not { } spent)
        {
            suit.HitAtMs = nowMs;
            return false;
        }

        var isOnBody = suit.IsSpentByOne || nowMs - spent >= SpentBeforeMs;
        suit.IsSpentByOne = true;
        return isOnBody;
    }

    private static BodySeen? Find(IReadOnlyList<BodySeen> bodies, int id) => bodies.Where(b => b.Id == id).Select(b => (BodySeen?)b).FirstOrDefault();

    // The newest that is shown at that one, or, where none is yet, one that is told of in a moment.
    private static double LandsInMs(IReadOnlyList<ShotSeenNow> shots, int id, long nowMs) =>
        Math.Max(0, shots.Where(s => s.Target == id).Select(s => (long?)LandsAtMs(s)).Max() - nowMs ?? ShotsShown.LandsMs);

    private static long LandsAtMs(ShotSeenNow shot) => shot.AtMs + (shot.Fires ? ShotsShown.LandsMs : 0);

    // What the ear has been told of a shot, and whether there is more to come.
    private sealed class Taken(ShotSeenNow shot, int ownId)
    {
        public ShotSeen? Fires { get; set; }

        public HitSeen? Hits { get; set; }

        public StruckSeen? Struck { get; set; }

        public bool IsNew { get; set; } = true;

        public bool IsShotSettled { get; set; } = !shot.Fires || (shot.Shooter == ownId && ShotsShown.RoundsOf(shot.Ability) == ShotsShown.Rounds);

        public bool IsHitSettled { get; set; } = shot.Heft is null or FightHeft.None;
    }

    // Somebody's suit: since when it is spent, null while it is not; when it was last hit while it was whole; and whether the hit that spent it has been told of.
    private sealed class Suit
    {
        public long? SpentAtMs { get; set; }

        public long? HitAtMs { get; set; }

        public bool IsSpentByOne { get; set; }
    }
}
