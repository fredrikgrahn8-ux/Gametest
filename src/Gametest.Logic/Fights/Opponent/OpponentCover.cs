using Gametest.Logic.Places;

namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// The part of the opponent's mind that gets behind something. Hurt in the open he looks at the nearest spot that covers him from where he sees the
/// other (<see cref="WatchCover"/>), runs there with the weapon down, and fires from it. He leaves it when his time there is up, when he has to go and
/// look for the other, or when that one has come round it: then he is driven out, and runs from it with the weapon down for a while, to that end of a
/// leg the spot serves which takes him farthest from that one. Else he goes straight back to the nearest place of the leg he left, from wherever he is.
/// <para>
/// And one who has stayed in one place for long, with something between the two, he comes round: along his round, the shorter way, with the weapon down, to the
/// nearest place from which the other stands in the open. There he goes to and fro where it does. When that is a few steps off he walks them, and keeps the weapon up.
/// </para>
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

    /// <summary>How far from one place the other may go and still have stayed there, in centimetres.</summary>
    public const int StaysWithinCm = 200;

    /// <summary>How often he asks his round for a place from which the other stands in the open, at most, in turns: once a second.</summary>
    public const int AsksEachTurns = 10;

    /// <summary>How much farther out he asks each time, each metre to each side, in centimetres. The whole round would be too much for one turn.</summary>
    public const int AsksFartherCm = 1_000;

    /// <summary>How long a stretch of the round is at least to go to and fro on, in centimetres.</summary>
    public const int KeepsToCm = 200;

    /// <summary>How far he goes to and fro on it each way from where he came to it, at most, in centimetres.</summary>
    public const int KeepsToEachWayCm = 800;

    /// <summary>How far off a place is, at most, to which he goes at the calm walk and with the weapon up, in centimetres. Farther off he runs.</summary>
    public const int WalksWithinCm = 300;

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

        if (cover.ComesTo is { } to)
        {
            var at = RoundWalk.Nearest(round, self.XCm, self.ZCm);
            return cover with { Nearest = Headway(cover.ComesBack ? RoundWalk.AheadCm(round, to, at) : RoundWalk.AheadCm(round, at, to)) };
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

        var headway = Headway(away);
        return headway.Turns >= NoHeadwayTurns ? Leaves(cover, turn) with { StuckIn = turn } : cover with { Nearest = headway };

        // Only turns that he is asked in count as such in which he has come no nearer.
        (int Cm, int Turns) Headway(int left) => cover.Nearest is not { } nearest || left <= nearest.Cm - ThereCm
            ? (left, 0)
            : (nearest.Cm, nearest.Turns + (turn > memory.AskedIn ? 1 : 0));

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
    internal static bool HasHisBackTurned(OpponentMoment now) => now.Cover is not null
        && (now.Memory.Cover is { Leg: not null, Spot: not null, ThereSince: null } or { ComesTo: not null } || IsDrivenOut(now));

    // What becomes of his time at a spot, of the time after he has been driven out, and of his way round one who stays.
    internal static OpponentFight.Turned Follows(OpponentFight.Turned turn)
    {
        if (turn.Now.Cover is not { } place || turn.Now.Figures.Cover is not { } figures)
        {
            return turn;
        }

        turn = SeesWhetherItStays(turn);
        var (now, fight, _, _) = turn;
        var cover = now.Memory.Cover;
        if (cover.ComesTo is not null)
        {
            return StillComes(turn, place);
        }

        if (cover.DrivenOutIn is not null)
        {
            // He has turned round: that he does not see the other then is no reason to turn back. When it is over he takes the leg he has come to.
            return IsDrivenOut(now)
                ? turn with { Fight = fight with { TurnedIn = now.Turn } }
                : With(cover with { DrivenOutIn = null }) with { Fight = fight with { Leg = null, Back = cover.RunsBack, Searches = false } };
        }

        if (cover is { Spot: { } spot, Leg: null, LooksSince: { } since })
        {
            // Put on another leg as he looked, from which there is no way to it, he means it no longer.
            return now.IsPast(since, figures.LooksBeforeTurns) && !(OpponentFight.OnHisLeg(turn).Fight.Leg is { } leg && spot.Legs.Contains(leg))
                ? With(Leaves(cover, now.Turn))
                : turn;
        }

        if (cover.ThereSince is not { } there)
        {
            return turn;
        }

        // He does not flee from one who leaves, for whom he holds his fire: when that is over the second begins.
        var isOpen = fight.HoldsFireAt is null && place.Of(fight.SeenAt.XCm, fight.SeenAt.ZCm, now.Self.XCm, now.Self.ZCm) == Covered.Open;
        cover = cover with { OpenSince = isOpen ? cover.OpenSince ?? now.Turn : null };
        if (OpponentFight.HasToLook(turn))
        {
            return With(Leaves(cover, now.Turn));
        }

        if (cover.OpenSince is { } open && now.IsPast(open, OpenTurns))
        {
            var (leg, back) = WayOut(now, cover.Spot!, cover.Leg!.Value, fight.SeenAt, figures);
            return With(Leaves(cover, now.Turn) with { DrivenOutIn = now.Turn, Leg = leg, RunsBack = back });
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

            turn = goesOn with { Now = Remembers(now, cover with { Leg = goesOn.Fight.Leg, Nearest = (now.AwayCm(place), 0) }) };
        }

        return Runs(turn, place, now.Towards(place));
    }

    // Row 20, when he has been driven out: to the end of the leg that he has chosen, and on along the round. Straight to the nearest place of the leg he
    // left would often be towards the one who did it.
    internal static (OpponentDoes, OpponentMemory)? RunsFromIt(OpponentFight.Turned turn)
    {
        var (now, fight, _, _) = turn;
        if (!IsDrivenOut(now))
        {
            return null;
        }

        var (round, spot, back) = (now.Round, now.Memory.Spot, now.Memory.Cover.RunsBack);
        turn = turn with { Fight = fight with { Back = back } };
        if (now.Memory.Cover.Leg is not { } leg)
        {
            return Runs(turn, to: null, OpponentFight.AlongTheRound(round, OpponentFight.LegFrom(round, spot, back), back));
        }

        var end = RoundWalk.At(round, EndOf(round, leg, back));
        return Runs(turn, end, now.Towards(end));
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

    // Row 18. Not while he holds his fire; while he stands for his long burst it is not asked.
    internal static (OpponentDoes, OpponentMemory)? LooksForCover(OpponentFight.Turned turn)
    {
        var (now, fight, other, isSeen) = turn;
        if (now.Cover is not { } place || now.Figures.Cover is not { } figures
            || !isSeen
            || fight.HoldsFireAt is not null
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

        return GoesThere(turn with { Now = Remembers(now, now.Memory.Cover with { Spot = spot, LooksSince = now.Turn, Keeps = null }) });
    }

    // Row 19. He goes by where he sees the other, and by nothing when he does not see that one.
    private static OpponentFight.Turned SeesWhetherItStays(OpponentFight.Turned turn)
    {
        var (now, fight, _, isSeen) = turn;
        if (!isSeen)
        {
            return turn;
        }

        if (now.Memory.Cover.Sits is { } sits)
        {
            var (dx, dz) = ((long)fight.SeenAt.XCm - sits.XCm, (long)fight.SeenAt.ZCm - sits.ZCm);
            if ((dx * dx) + (dz * dz) <= (long)StaysWithinCm * StaysWithinCm)
            {
                return turn;
            }
        }

        return turn with { Now = Remembers(now, now.Memory.Cover with { Sits = (fight.SeenAt.XCm, fight.SeenAt.ZCm, now.Turn), Asked = null, Keeps = null }) };
    }

    // It is over when the other has left its place, as far as he sees; when the other, where he last saw it, stands in the open from where he is, and for far
    // enough about it to go to and fro; when he is there; and when he has got nowhere for as long as he looks for one in vain. Out of his sight on the
    // way he goes on there, and then looks for it. However it ends, the other may stay for as long again. He has turned round: that he does not see the
    // other then is no reason to turn back.
    private static OpponentFight.Turned StillComes(OpponentFight.Turned turn, WatchCover place)
    {
        var (now, fight, _, _) = turn;
        var (round, spot, cover) = (now.Round, now.Memory.Spot, now.Memory.Cover);
        turn = turn with { Fight = fight with { TurnedIn = now.Turn } };
        var hasLeft = cover.Sits!.Value.Since == now.Turn;
        var stretch = !hasLeft && IsOpenFrom(now, place, spot: null, fight) ? StretchInTheOpen(now, place, fight, spot) : null;
        var isStuck = cover.Nearest is { } nearest && nearest.Turns >= now.Figures.GivesUpTurns;
        if (!hasLeft && !isStuck && stretch is null && spot != cover.ComesTo && RoundWalk.GoesBack(round, spot, cover.ComesTo!.Value) == cover.ComesBack)
        {
            return turn;
        }

        return turn with
        {
            Now = Remembers(now, cover with { ComesTo = null, Nearest = null, StuckIn = isStuck ? now.Turn : cover.StuckIn, Asked = null, Keeps = stretch, Sits = cover.Sits.Value with { Since = now.Turn } }),
            Fight = turn.Fight with { Leg = null, Back = cover.ComesBack, Searches = false },
        };
    }

    // Under way he is asked for nothing else, and presses nothing.
    internal static (OpponentDoes, OpponentMemory)? ComesRound(OpponentFight.Turned turn)
    {
        var (now, fight, _, _) = turn;
        if (now.Cover is null || now.Memory.Cover is not { ComesTo: not null, ComesBack: var back })
        {
            return null;
        }

        var along = OpponentFight.AlongTheRound(now.Round, OpponentFight.LegFrom(now.Round, now.Memory.Spot, back), back);
        return Runs(turn with { Fight = fight with { Leg = null, Back = back, Searches = false } }, to: null, along);
    }

    // When the other has stayed for long enough, and is covered from him now: the nearest place of his round from which it stands in the open, and the
    // shorter way there. He asks for it outwards both ways, some of the round at a time. One for whom he holds his fire he does not come round.
    internal static OpponentFight.Turned AsksTheRound(OpponentFight.Turned turn)
    {
        var (now, fight, _, isSeen) = turn;
        var cover = now.Memory.Cover;
        if (now.Cover is not { } place || now.Figures.Cover is not { } figures
            || !isSeen
            || fight.HoldsFireAt is not null
            || now.Self.AimsUntil != 0
            || cover.Sits is not { } sits || !now.IsPast(sits.Since, figures.SitsTurns)
            || (cover.Asked is { } last && !now.IsPast(last.In, AsksEachTurns))
            || place.Of(now.Self.XCm, now.Self.ZCm, fight.SeenAt.XCm, fight.SeenAt.ZCm) is not (Covered.Thin or Covered.Solid))
        {
            return turn;
        }

        // What he asked some time ago he asked from elsewhere, and begins over.
        var half = RoundWalk.WholeCm(now.Round) / 2;
        var (from, cm) = cover.Asked is { } asked && asked.Cm < half && !now.IsPast(asked.In, 2 * AsksEachTurns) ? (asked.From, asked.Cm) : (now.Memory.Spot, 0);
        Span<int> open = [0, 0];
        for (var farthest = Math.Min(cm + AsksFartherCm, half); cm < farthest;)
        {
            cm = Math.Min(cm + 100, farthest);
            foreach (var back in (ReadOnlySpan<bool>)[false, true])
            {
                // What he comes to he is to go to and fro on: open in three metres on end, or in two and far enough to both sides of them.
                ref var metres = ref open[back ? 1 : 0];
                var isOpen = IsOpenFrom(now, place, On(cm, back), fight);
                if (metres == 2 && (isOpen || 100 + OpenFor(now, place, fight, On(cm - 200, back), !back, 50) + OpenFor(now, place, fight, On(cm - 100, back), back, 50) >= KeepsToCm))
                {
                    return SetsOut(On(cm - 200, back), isNear: from == now.Memory.Spot && cm - 200 <= WalksWithinCm);
                }

                metres = isOpen ? metres + 1 : 0;
            }
        }

        // The last metres he asks again the next time if they were open.
        var again = cm < half ? 100 * Math.Max(open[0], open[1]) : 0;
        return turn with { Now = Remembers(now, cover with { Asked = (from, cm - again, now.Turn) }) };

        RoundSpot On(int cm, bool back) => RoundWalk.Step(now.Round, from, cm, back, stopsAtPosts: false);

        OpponentFight.Turned SetsOut(RoundSpot to, bool isNear) => turn with
        {
            Now = Remembers(now, isNear && StretchInTheOpen(now, place, fight, to) is { } stretch
                ? cover with { Asked = null, Keeps = stretch, Sits = sits with { Since = now.Turn } }
                : cover with { Asked = null, ComesTo = to, ComesBack = RoundWalk.GoesBack(now.Round, now.Memory.Spot, to), Keeps = null }),
        };
    }

    // The stretch of the round about a place, from all of which the other stands in the open: to the metre, and its ends nearer. Null when it is too short to go
    // to and fro on.
    private static (RoundSpot From, int Cm)? StretchInTheOpen(OpponentMoment now, WatchCover place, OpponentFighting fight, RoundSpot about)
    {
        var (before, after) = (OpenFor(now, place, fight, about, back: true, 100), OpenFor(now, place, fight, about, back: false, 100));

        // It ends a step sooner, for he turns when he is past the end.
        const int StepCm = (FootSpeeds.StrollCmPerSecond / 10) + 1;
        var end = RoundWalk.Step(now.Round, about, before, back: true, stopsAtPosts: false);
        return before + after < KeepsToCm
            ? null
            : (RoundWalk.Step(now.Round, end, StepCm, back: false, stopsAtPosts: false), before + after - (2 * StepCm));
    }

    // How far it is open one way from a place where it is: metre by metre, and then half as far each time; or no metre of it, when he knows that the first is not.
    private static int OpenFor(OpponentMoment now, WatchCover place, OpponentFighting fight, RoundSpot from, bool back, int farther)
    {
        var open = 0;
        while (farther > 5 && open < KeepsToEachWayCm)
        {
            var isOpen = IsOpenFrom(now, place, RoundWalk.Step(now.Round, from, open + farther, back, stopsAtPosts: false), fight);
            open += isOpen ? farther : 0;
            farther = isOpen && farther == 100 ? 100 : farther / 2;
        }

        return open;
    }

    // Whether the other stands in the open, where he last saw it, from a place of the round or from where he is.
    private static bool IsOpenFrom(OpponentMoment now, WatchCover place, RoundSpot? spot, OpponentFighting fight)
    {
        var (xCm, zCm) = spot is { } on ? RoundWalk.At(now.Round, on) : (now.Self.XCm, now.Self.ZCm);
        return place.Of(xCm, zCm, fight.SeenAt.XCm, fight.SeenAt.ZCm) == Covered.Open;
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

    private static RoundSpot EndOf(WatchRound round, int leg, bool back) => new(back ? leg : (leg + 1) % round.Corners.Count, 0);

    // The way on which he has come farthest from the other when the time is over: straight to an end of a leg that the spot serves, for those ways are
    // clear (CoverSpot.Legs), and then along the round. Of ways as far the leg he left comes first, and on before back. At the car there are six at most.
    private static (int Leg, bool Back) WayOut(OpponentMoment now, CoverSpot spot, int left, (int XCm, int ZCm) other, OpponentCoverFigures figures)
    {
        var cm = FootSpeeds.WalkCmPerSecond * figures.DrivenOutTurns / 10;
        var (best, bestCm) = ((Leg: left, Back: false), AwayAfter(left, back: false));
        Asks(left, back: true);
        foreach (var leg in spot.Legs)
        {
            if (leg != left)
            {
                Asks(leg, back: false);
                Asks(leg, back: true);
            }
        }

        return best;

        void Asks(int leg, bool back)
        {
            var away = AwayAfter(leg, back);
            (best, bestCm) = away > bestCm ? ((leg, back), away) : (best, bestCm);
        }

        int AwayAfter(int leg, bool back)
        {
            var from = EndOf(now.Round, leg, back);
            var end = RoundWalk.At(now.Round, from);
            var away = now.AwayCm(end);
            var (xCm, zCm) = away < cm
                ? RoundWalk.At(now.Round, RoundWalk.Step(now.Round, from, cm - away, back, stopsAtPosts: false))
                : (now.Self.XCm + (((long)end.XCm - now.Self.XCm) * cm / away), now.Self.ZCm + (((long)end.ZCm - now.Self.ZCm) * cm / away));
            return OpponentMoment.LengthCm(xCm - other.XCm, zCm - other.ZCm);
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
