using Gametest.Logic.Places;

namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// The part of the opponent's mind that gets behind something. Hurt in the open he looks at the nearest spot that covers him from where he sees the
/// other (<see cref="WatchCover"/>), runs there with the weapon down, and fires from it. He leaves it when his time there is up, when he has to go and
/// look for the other, or when that one has come round it: then he is driven out, and runs from it with the weapon down for a while. And from wherever
/// he has come to he goes straight back to the leg of his round that he left.
/// <para>
/// He is told where the other is no more than else. On a way, with his back turned, he knows that the other is there when he is told so, and not where.
/// </para>
/// </summary>
public static class OpponentCover
{
    /// <summary>How long a spot has not covered him when he is driven out of it, in turns: a second.</summary>
    public const int OpenTurns = 10;

    /// <summary>How near the other a spot may be, in centimetres: he does not run up to anybody.</summary>
    public const int NotNearerCm = 800;

    /// <summary>In how many turns that he is asked in he has come no nearer to a spot when he gives up the way there: a second.</summary>
    public const int NoHeadwayTurns = 10;

    /// <summary>How much nearer is nearer, and how near a place he is there, in centimetres.</summary>
    public const int ThereCm = 5;

    /// <summary>He jogs a way when he faces it, or no farther from it than this, in hundredths of a degree; until then he walks.</summary>
    public const int FacesCentiDegrees = 4_500;

    // What the turn tells before anything is asked: what has hurt him, and where he has come to.
    internal static OpponentCovering Comes(OpponentSees sees, OpponentMemory memory, WatchRound round, OpponentCoverFigures figures)
    {
        var (turn, self, cover) = (sees.Turn, sees.Self, memory.Cover);
        if (sees.HitPercent > 0 || cover.Hits.Count > 0)
        {
            // A turn that comes twice tells of the same hit.
            var now = Math.Max(sees.HitPercent, cover.Hits.Where(h => h.Turn == turn).Sum(h => h.Percent));
            var before = cover.Hits.Where(h => h.Turn != turn && turn < h.Turn + (long)figures.HurtOverTurns);
            cover = cover with { Hits = now > 0 ? [.. before, (turn, now)] : [.. before] };
        }

        if (cover.Leg is not { } leg)
        {
            return cover;
        }

        if (cover.Spot is not { } spot)
        {
            return AwayCm(RoundWalk.At(round, RoundWalk.NearestOn(round, leg, self.XCm, self.ZCm))) <= ThereCm ? cover with { Leg = null } : cover;
        }

        if (cover.ThereSince is not null)
        {
            return cover;
        }

        var away = AwayCm((spot.XCm, spot.ZCm));
        if (away <= ThereCm)
        {
            return cover with { ThereSince = turn, LooksSince = null, Nearest = null };
        }

        if (cover.Nearest is not { } nearest || away <= nearest.Cm - ThereCm)
        {
            return cover with { Nearest = (away, 0) };
        }

        var turns = nearest.Turns + (turn > memory.AskedIn ? 1 : 0);
        return turns >= NoHeadwayTurns ? Leaves(cover, turn) : cover with { Nearest = (nearest.Cm, turns) };

        int AwayCm((int XCm, int ZCm) place) => OpponentMoment.LengthCm((long)place.XCm - self.XCm, (long)place.ZCm - self.ZCm);
    }

    // He means no spot any longer. If he was off his round for it, it is as long as his figure says until he goes for one again.
    internal static OpponentCovering Leaves(OpponentCovering cover, uint turn) => cover with
    {
        Spot = null,
        LooksSince = null,
        Nearest = null,
        ThereSince = null,
        OpenSince = null,
        DrivenOutIn = null,
        LeftIn = cover.Spot is not null && cover.Leg is not null ? turn : cover.LeftIn,
    };

    // While he runs he faces the way he goes, and would lose whoever stands in plain view behind him.
    internal static bool HasHisBackTurned(OpponentMoment now) =>
        now.Cover is not null && (now.Memory.Cover is { Leg: not null, Spot: not null, ThereSince: null } || IsDrivenOut(now));

    // What becomes of his time at a spot, and of the time after he has been driven out.
    internal static OpponentFight.Turned Follows(OpponentFight.Turned turn)
    {
        var (now, fight, _, _) = turn;
        if (now.Cover is not { } place || now.Figures.Cover is not { } figures)
        {
            return turn;
        }

        var cover = now.Memory.Cover;
        if (cover.DrivenOutIn is not null)
        {
            // He has turned round: that he does not see the other then is no reason to turn back. When it is over he takes the leg he has come to.
            return IsDrivenOut(now)
                ? turn with { Fight = fight with { TurnedIn = now.Turn } }
                : With(cover with { DrivenOutIn = null }) with { Fight = fight with { Leg = null, Back = cover.RunsBack, Searches = false } };
        }

        if (cover.ThereSince is not { } there)
        {
            return turn;
        }

        var isOpen = place.Of(fight.SeenAt.XCm, fight.SeenAt.ZCm, now.Self.XCm, now.Self.ZCm) == Covered.Open;
        cover = cover with { OpenSince = isOpen ? cover.OpenSince ?? now.Turn : null };
        if (OpponentFight.HasToLook(turn))
        {
            return With(Leaves(cover, now.Turn));
        }

        if (cover.OpenSince is { } open && now.IsPast(open, OpenTurns))
        {
            return With(Leaves(cover, now.Turn) with { DrivenOutIn = now.Turn, RunsBack = RunsBack(now, fight.SeenAt, figures) });
        }

        return With(now.IsPast(there, figures.StaysTurns) ? Leaves(cover, now.Turn) : cover);

        OpponentFight.Turned With(OpponentCovering becomes) => turn with { Now = Remembers(now, becomes) };
    }

    // Row 16, and the look before it. Once he means a spot he goes there, whatever he sees meanwhile.
    internal static (OpponentDoes, OpponentMemory)? GoesThere(OpponentFight.Turned turn)
    {
        var now = turn.Now;
        if (now.Cover is null || now.Memory.Cover is not { Spot: { } spot, ThereSince: null } cover)
        {
            return null;
        }

        var place = (spot.XCm, spot.ZCm);
        if (cover.Leg is null)
        {
            var goesOn = OpponentFight.OnHisLeg(turn);
            if (cover.LooksSince is { } since && !now.IsPast(since, now.Figures.Cover!.LooksBeforeTurns))
            {
                return OpponentFight.Goes(WithTheWeaponDown(goesOn), OpponentGoes.Strolls, now.Towards(place));
            }

            // He was put on another leg as he looked, and from there is no way to it.
            if (goesOn.Fight.Leg is not { } leg || !spot.Legs.Contains(leg))
            {
                return null;
            }

            turn = goesOn with { Now = Remembers(now, cover with { Leg = leg, Nearest = (now.AwayCm(place), 0) }) };
        }

        return Runs(turn, place, now.Towards(place));
    }

    // Row 20, when he has been driven out: to the leg, and then along it from the one who did it.
    internal static (OpponentDoes, OpponentMemory)? RunsFromIt(OpponentFight.Turned turn)
    {
        var (now, fight, _, _) = turn;
        if (!IsDrivenOut(now))
        {
            return null;
        }

        var (round, spot, back) = (now.Round, now.Memory.Spot, now.Memory.Cover.RunsBack);
        turn = turn with { Fight = fight with { Back = back } };
        if (now.Memory.Cover.Leg is null)
        {
            return Runs(turn, to: null, OpponentFight.AlongTheRound(round, OpponentFight.LegFrom(round, spot, back), back));
        }

        var home = RoundWalk.At(round, spot);
        return Runs(turn, home, now.Towards(home));
    }

    // Row 17, and row 20 in a fight: at the spot he stands, and from it he goes back at the calm walk. He faces the other and fires the quick one.
    internal static (OpponentDoes, OpponentMemory)? StandsThereOrGoesBack(OpponentFight.Turned turn)
    {
        var now = turn.Now;
        if (now.Cover is null || now.Memory.Cover is not { Leg: not null } cover)
        {
            return null;
        }

        if (cover.ThereSince is not null)
        {
            return OpponentFight.FiresTheQuick(turn, OpponentFight.Stands(turn, stopsSince: null));
        }

        var (does, memory) = OpponentFight.Goes(turn, OpponentGoes.Strolls, now.Memory.TowardsCentiDegrees);
        return OpponentFight.FiresTheQuick(turn, (does with { To = RoundWalk.At(now.Round, now.Memory.Spot) }, memory));
    }

    // Row 20 when he fights nobody.
    internal static (OpponentDoes, OpponentMemory)? GoesBack(OpponentMoment now)
    {
        if (now.Cover is null || now.Memory.Cover.Leg is null)
        {
            return null;
        }

        var home = RoundWalk.At(now.Round, now.Memory.Spot);
        return (new(OpponentGoes.Strolls, Back: false, now.Towards(home), Marks: 0, To: home), now.Memory);
    }

    // Row 18. Not while he holds his fire, or stands for his long burst: what he has begun he does to the end.
    internal static (OpponentDoes, OpponentMemory)? LooksForCover(OpponentFight.Turned turn)
    {
        var (now, fight, other, isSeen) = turn;
        if (now.Cover is not { } place || now.Figures.Cover is not { } figures
            || !isSeen
            || fight.HoldsFireAt is not null
            || fight.StopsSince is not null
            || now.Self.AimsUntil != 0
            || now.Memory.Cover.Hits.Sum(h => h.Percent) < figures.HurtPercent
            || (now.Memory.Cover.LeftIn is { } left && !now.IsPast(left, figures.RestsTurns))
            || now.IsWithin(other, figures.BeyondCm)
            || place.Of(other.XCm, other.ZCm, now.Self.XCm, now.Self.ZCm) != Covered.Open
            || OpponentFight.OnHisLeg(turn).Fight.Leg is not { } leg
            || Nearest(now, place, figures, other, leg) is not { } spot)
        {
            return null;
        }

        return GoesThere(turn with { Now = Remembers(now, now.Memory.Cover with { Spot = spot, LooksSince = now.Turn }) });
    }

    private static CoverSpot? Nearest(OpponentMoment now, WatchCover place, OpponentCoverFigures figures, OpponentOther other, int leg)
    {
        var (nearest, nearestCm) = (default(CoverSpot), figures.WithinCm);
        foreach (var spot in place.Spots)
        {
            var away = now.AwayCm((spot.XCm, spot.ZCm));
            if (spot.Legs.Contains(leg)
                && (nearest is null ? away <= nearestCm : away < nearestCm)
                && OpponentMoment.LengthCm((long)other.XCm - spot.XCm, (long)other.ZCm - spot.ZCm) >= NotNearerCm
                && place.Of(other.XCm, other.ZCm, spot.XCm, spot.ZCm) is Covered.Thin or Covered.Solid)
            {
                (nearest, nearestCm) = (spot, away);
            }
        }

        return nearest;
    }

    private static bool IsDrivenOut(OpponentMoment now) =>
        now.Cover is not null && now.Memory.Cover.DrivenOutIn is { } since && !now.IsPast(since, now.Figures.Cover!.DrivenOutTurns);

    // The way round on which he has come farther from the other when the time is over.
    private static bool RunsBack(OpponentMoment now, (int XCm, int ZCm) other, OpponentCoverFigures figures)
    {
        var cm = FootSpeeds.WalkCmPerSecond * figures.DrivenOutTurns / 10;
        return AwayAfter(back: true) > AwayAfter(back: false);

        int AwayAfter(bool back)
        {
            var (xCm, zCm) = RoundWalk.At(now.Round, RoundWalk.Step(now.Round, now.Memory.Spot, cm, back, stopsAtPosts: false));
            return OpponentMoment.LengthCm((long)xCm - other.XCm, (long)zCm - other.ZCm);
        }
    }

    // With the weapon down, and the way he goes before him.
    private static (OpponentDoes, OpponentMemory) Runs(OpponentFight.Turned turn, (int XCm, int ZCm)? to, int heading)
    {
        var self = turn.Now.Self;
        var jogs = !self.OnlyWalks && Math.Abs(OpponentMoment.Turned(heading - self.HeadingCentiDegrees)) <= FacesCentiDegrees;
        var (does, memory) = OpponentFight.Goes(WithTheWeaponDown(turn), jogs ? OpponentGoes.Jogs : OpponentGoes.Strolls, heading);
        return (does with { To = to }, memory);
    }

    private static OpponentFight.Turned WithTheWeaponDown(OpponentFight.Turned turn) =>
        turn with { Now = turn.Now with { Memory = turn.Now.Memory with { Marks = 0 } } };

    private static OpponentMoment Remembers(OpponentMoment now, OpponentCovering cover) => now with { Memory = now.Memory with { Cover = cover } };
}
