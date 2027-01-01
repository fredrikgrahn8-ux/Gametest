namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// The part of the opponent's mind that fights: when he does, whom he fires at and when, where his feet go meanwhile, and when he lets go.
/// It is asked before the watch in each turn, one row after the other: he lets go; he runs to a spot, or from one that he was driven out of
/// (<see cref="OpponentCover"/>), or comes round one who stays behind something; he stands through his aim; he stands at his spot, or goes back from it; he goes
/// round to find the other; he stands on for the heavy shot; he looks for a spot; he sets out to come round; he stops for the heavy shot; and else he goes to and
/// fro on a leg of his round, and fires the quick one on the way.
/// <para>
/// What a shot does, and when he can press again, is nowhere here: the rules say it to him as to anybody (<see cref="OpponentSelf"/>). What
/// sets one grade of him apart from another is in <see cref="OpponentFigures"/>; the numbers here are the same for all.
/// </para>
/// </summary>
public static class OpponentFight
{
    /// <summary>
    /// The lock on somebody at which the weapon is seen to go up, in percent, or more: that one's helmet warns then
    /// (<see cref="Helmet.WarnsAt"/>, the simple one), and the client draws the weapon raised when it does.
    /// </summary>
    public const int WeaponUpLockPercent = 50;

    /// <summary>
    /// How much of the time since he was last asked counts as warning, at most, in turns: a second. When the turns have stood still nobody
    /// has had the time to answer to it.
    /// </summary>
    public const int WarnsAtOnceTurns = 10;

    /// <summary>The lock he fires the quick shot at, in percent, or more.</summary>
    public const int QuickLockPercent = 50;

    /// <summary>The lock he takes aim for the heavy shot at, in percent, or more.</summary>
    public const int HeavyLockPercent = 80;

    /// <summary>How long after one of his presses he lets the next one wait, whatever came of it, in turns: half a second.</summary>
    public const int BetweenPressesTurns = 5;

    /// <summary>How long he has gone since he last stood when he stops for the heavy shot, in turns: a second.</summary>
    public const int GoesBeforeHeavyTurns = 10;

    /// <summary>How long he keeps to one who is outside and does not hit him, in turns: four seconds.</summary>
    public const int OutsideUnhitTurns = 40;

    /// <summary>How long one goes from him, and has not fired, when he holds his fire, in turns: two seconds.</summary>
    public const int LeavesTurns = 20;

    /// <summary>How far off one who goes from him must be, and more, for him to hold his fire, in centimetres.</summary>
    public const int LeavesBeyondCm = 2_000;

    /// <summary>How much nearer one has come for whom he held his fire when he does so no longer, in centimetres.</summary>
    public const int ComesNearerCm = 50;

    /// <summary>How long it is at least between two times that he turns back because he has lost sight of the other, in turns: two seconds.</summary>
    public const int TurnsBackAfterTurns = 20;

    // What comes into the memory of a turn before any row is asked: what became of his last press, how long he has warned, and who has been
    // outside, has begun again, or has been let be for long enough, since one of the two fell.
    internal static OpponentMoment Remembering(OpponentMoment now)
    {
        return now with
        {
            Memory = Warning(now) with
            {
                AskedIn = now.Turn,
                HeavyIn = HeavyIn(now),
                ActsFrom = now.Self.AimsUntil != 0 && now.Turn > now.Self.AimsUntil ? now.Self.ActsFrom + (now.Turn - now.Self.AimsUntil) : now.Memory.ActsFrom,
                Quiet = now.Memory.Quiet.Any(quiet => !IsStillQuiet(now, quiet)) ? [.. now.Memory.Quiet.Where(quiet => IsStillQuiet(now, quiet))] : now.Memory.Quiet,
            },
        };
    }

    // The turn of his last heavy shot. A press is one when the rules have begun its aim, and that he sees in the turn after it.
    internal static uint? HeavyIn(OpponentMoment now) =>
        now.Memory.Pressed is { Ability: FightAbility.CoveringFire, Turn: var aimed } && Math.Max(now.Self.AimsUntil, now.Self.HeavyFrom) > aimed ? aimed : now.Memory.HeavyIn;

    // Whether he takes an aim that is not of this fight, or of none. The rules begin an aim over at whoever is marked while it lasts, and that one
    // would have the heavy shot with no warning: so he marks nobody until it has come to nothing. It has in the run of the turn that the shot was to
    // go in, or of the first after it, and then he is told of no aim.
    internal static bool HoldsAnOldAim(OpponentMoment now, OpponentFighting? fight) =>
        now.Self.AimsUntil != 0 && !(fight is not null && now.Memory.Pressed is { } pressed && pressed.Turn >= fight.Since);

    internal static (OpponentDoes, OpponentMemory)? Next(OpponentMoment now)
    {
        if ((now.Memory.Fight ?? Begins(now)) is not { } fight)
        {
            return null;
        }

        var turn = OpponentCover.Follows(Follows(now, fight));
        return LetsGo(turn)
            ?? OpponentCover.GoesThere(turn) ?? OpponentCover.RunsFromIt(turn) ?? OpponentCover.ComesRound(turn) ?? StandsThroughHisAim(turn) ?? OpponentCover.StandsThereOrGoesBack(turn)
            ?? GoesToFind(turn) ?? StandsOnForTheHeavy(turn) ?? OpponentCover.LooksForCover(turn)
            ?? ComesRoundOrFights(OpponentCover.AsksTheRound(turn));

        // What he has asked of his round he remembers, also when there was no place on it.
        static (OpponentDoes, OpponentMemory) ComesRoundOrFights(Turned turn) => OpponentCover.ComesRound(turn) ?? StopsForTheHeavy(turn) ?? GoesAndFires(turn);
    }

    private static bool IsStillQuiet(OpponentMoment now, OpponentQuiet quiet)
    {
        var other = now.Find(quiet.Id);
        return !now.IsPast(quiet.FellIn, now.Figures.QuietTurns)
            && quiet.Id != now.Sees.HitBy && !Threatens(other) && !(now.IsInView(other) && !now.IsInside(other));
    }

    private static bool Threatens(OpponentOther other) => other.LocksHim || other.TakesAimAtHim;

    // The weapon is seen to go up when his lock is half and not when he marks: from there the one he warns can know of it. The lock he is told
    // of is that of the turn he was last asked in. Once up it stays so for as long as he has that one marked, also when the lock sinks.
    private static OpponentMemory Warning(OpponentMoment now)
    {
        var memory = now.Memory;
        if (memory.Fight is not null || memory.Marks == 0 || now.Self.Marked != memory.Marks)
        {
            return memory with { WeaponUpSince = null, WarnedTurns = 0 };
        }

        var isUp = memory.WeaponUpSince is not null || now.Self.LockPercent >= WeaponUpLockPercent;
        if (!isUp)
        {
            return memory;
        }

        var passed = now.Turn > memory.AskedIn ? now.Turn - memory.AskedIn : 0;
        var counts = Math.Min(passed, WarnsAtOnceTurns);
        var other = now.Find(memory.Marks);
        var isWarned = now.IsInView(other) && now.IsInside(other) && !other.GoesFromHim;
        return memory with
        {
            WeaponUpSince = (memory.WeaponUpSince ?? memory.AskedIn) + (passed - counts),
            WarnedTurns = memory.WarnedTurns + (isWarned ? (int)counts : 0),
        };
    }

    // Rows 7 and 8. Hit by one he is told of, he fights that one, whomever he was warning; one who has been warned he fights when the warning is over.
    private static OpponentFighting? Begins(OpponentMoment now)
    {
        var (shooter, marked) = (now.Find(now.Sees.HitBy), now.Find(now.Memory.Marks));
        return shooter.Id != 0 && !shooter.IsDown ? With(shooter)
            : marked.Id != 0 && WarningIsOver(now, marked) ? With(marked)
            : null;

        OpponentFighting With(OpponentOther other) => new(other.Id, now.Turn) { SeenAt = (other.XCm, other.ZCm) };
    }

    private static bool WarningIsOver(OpponentMoment now, OpponentOther marked)
    {
        var (memory, figures) = (now.Memory, now.Figures);
        return Threatens(marked)
            || (memory.WeaponUpSince is { } since
                && (memory.WarnedTurns >= figures.WarnsTurns
                    || (now.IsPast(since, figures.WarnsAtLeastTurns) && now.IsInView(marked) && !marked.GoesFromHim && now.IsWithin(marked, figures.WarnsUntilCm - 1))));
    }

    // What the turn tells of the one he fights.
    private static Turned Follows(OpponentMoment now, OpponentFighting fight)
    {
        var other = now.Find(fight.Id);
        var isSeen = now.IsInView(other);
        var hits = now.Sees.HitBy == fight.Id;
        fight = fight with
        {
            SeenIn = isSeen || (other.IsSeen && OpponentCover.HasHisBackTurned(now)) ? now.Turn : fight.SeenIn,
            SeenAt = isSeen ? (other.XCm, other.ZCm) : fight.SeenAt,
            HasHeardSince = !isSeen && (now.Hears(other) || fight.HasHeardSince),
            OutsideSince = !isSeen ? fight.OutsideSince : now.IsInside(other) ? null : fight.OutsideSince ?? now.Turn,
            HitIn = hits ? now.Turn : fight.HitIn,
            FiredIn = hits || other.HasFired ? now.Turn : fight.FiredIn,
            AwaySince = isSeen && other.GoesFromHim ? fight.AwaySince ?? now.Turn : null,
            HasFired = fight.HasFired || (now.Memory.Pressed is { Ability: FightAbility.ControlledBurst, Turn: var pressed } && pressed >= fight.Since && now.Self.ActsFrom > pressed),
        };
        var held = fight.HoldsFireAt is not null;
        fight = fight with { HoldsFireAt = HoldsFireAt(now, fight, other, isSeen) };
        if (held && fight.HoldsFireAt is null && fight.AwaySince is not null)
        {
            // It has come nearer or fired, and may still seem to go from him: the two seconds begin over.
            fight = fight with { AwaySince = now.Turn };
        }

        // He faces what he sees or hears of it. What has gone silent was in that direction; what has gone out of his sight, at that place.
        var towards = now.Notices(other) ? now.Towards(other) : fight.HasHeardSince ? now.Memory.TowardsCentiDegrees : now.Towards(fight.SeenAt);
        var marks = HoldsAnOldAim(now, fight) ? 0 : fight.Id;
        return new(now with { Memory = now.Memory with { Marks = marks, TowardsCentiDegrees = towards, LooksSince = null } }, fight, other, isSeen);
    }

    // Row 11. It begins when one goes, and lasts until that one fires or has come nearer. How much nearer is what the steps of that one have done,
    // each measured from where he is now, so his own steps never end it; what it has come nearer is taken back when it goes on.
    private static (int XCm, int ZCm, int NearerCm)? HoldsFireAt(OpponentMoment now, OpponentFighting fight, OpponentOther other, bool isSeen)
    {
        if (fight.FiredIn is { } fired && !now.IsPast(fired, LeavesTurns))
        {
            return null;
        }

        if (!isSeen)
        {
            return fight.HoldsFireAt;
        }

        if (fight.HoldsFireAt is { } was)
        {
            var nearer = Math.Max(0, was.NearerCm + now.AwayCm((was.XCm, was.ZCm)) - now.AwayCm((other.XCm, other.ZCm)));
            return nearer < ComesNearerCm ? (other.XCm, other.ZCm, nearer) : null;
        }

        return fight.AwaySince is { } since && now.IsPast(since, LeavesTurns) && !now.IsWithin(other, LeavesBeyondCm) ? (other.XCm, other.ZCm, 0) : null;
    }

    // Rows 9 and 15. What he sees is as old as he is late, and so is the fall.
    private static (OpponentDoes, OpponentMemory)? LetsGo(Turned turn)
    {
        var (now, fight, other, isSeen) = turn;
        var hasFallen = isSeen && other.IsDown;
        if (!hasFallen
            && !now.IsPast(fight.SeenIn ?? fight.Since, now.Figures.GivesUpTurns)
            && !(fight.OutsideSince is { } since && now.IsPast(Math.Max(since, fight.HitIn ?? 0), OutsideUnhitTurns)))
        {
            return null;
        }

        var memory = now.Memory with
        {
            Marks = 0,
            Fight = null,
            Cover = OpponentCover.Leaves(now.Memory.Cover, now.Turn) with { Sits = null, Asked = null, ComesTo = null, Keeps = null },
            Quiet = hasFallen ? [.. now.Memory.Quiet, new(fight.Id, now.Turn - (uint)now.Figures.SeesLateTurns)] : now.Memory.Quiet,
        };
        return OpponentMind.BeginsToLook(now with { Memory = memory }, fight.Id, memory.TowardsCentiDegrees);
    }

    // The rest of row 12: also in the turn the shot goes in, for a step in it would break the aim. The rules know of a press in the turn after it.
    private static (OpponentDoes, OpponentMemory)? StandsThroughHisAim(Turned turn)
    {
        var now = turn.Now;
        return (now.Self.AimsUntil != 0 && now.Turn <= now.Self.AimsUntil) || now.Memory.Pressed == (FightAbility.CoveringFire, now.Turn)
            ? Stands(turn, stopsSince: null)
            : null;
    }

    // Row 10. The way round is chosen once, or he would go to and fro where the other was last; and he goes on past that place. The stretch that he kept to
    // is forgotten: he does not see the other from there any longer, and would be drawn back to it each time that he had found that one.
    private static (OpponentDoes, OpponentMemory)? GoesToFind(Turned turn)
    {
        var (now, fight, other, _) = turn;
        if (!HasToLook(turn))
        {
            return null;
        }

        var (round, spot) = (now.Round, now.Memory.Spot);
        var back = fight.Searches ? fight.Back : RoundWalk.GoesBack(round, spot, RoundWalk.Nearest(round, fight.SeenAt.XCm, fight.SeenAt.ZCm));
        return Goes(
            turn with
            {
                Now = now with { Memory = now.Memory with { Cover = now.Memory.Cover with { Keeps = null } } },
                Fight = fight with { Searches = true, Back = back, Leg = null },
            },
            now.Self.OnlyWalks ? OpponentGoes.Strolls : OpponentGoes.Jogs,
            now.Hears(other) ? now.Memory.TowardsCentiDegrees : AlongTheRound(round, LegFrom(round, spot, back), back));
    }

    internal static bool HasToLook(Turned turn) => turn.Now.IsPast(turn.Fight.SeenIn ?? turn.Fight.Since, turn.Now.Figures.LooksForTurns);

    // Row 12. It is asked anew in each turn that he stands before the press: when one of it holds no longer, he goes on.
    private static (OpponentDoes, OpponentMemory)? StopsForTheHeavy(Turned turn)
    {
        var (now, fight, other, _) = turn;
        var hasGone = fight.StopsSince is not null || (fight.GoesSince is { } goes && now.IsPast(goes, GoesBeforeHeavyTurns));
        if (!MayPress(turn)
            || now.Self.LockPercent < HeavyLockPercent
            || now.Turn < now.Self.HeavyFrom
            || (now.Memory.HeavyIn is { } last && !now.IsPast(last, now.Figures.HeavyEveryTurns))
            || !fight.HasFired
            || !hasGone
            || other.TakesAimAtHim)
        {
            return null;
        }

        var since = fight.StopsSince ?? now.Turn;
        return now.IsPast(since, now.Figures.StandsBeforeAimTurns)
            ? Presses(Stands(turn, stopsSince: null), FightAbility.CoveringFire, now.Turn)
            : Stands(turn, since);
    }

    // Row 12 before row 18: what he has begun he does to the end. In the turn when he no longer stands for it he may look for cover.
    private static (OpponentDoes, OpponentMemory)? StandsOnForTheHeavy(Turned turn) => turn.Fight.StopsSince is null ? null : StopsForTheHeavy(turn);

    // Rows 13 and 14: what he fires on the way, and the way.
    private static (OpponentDoes, OpponentMemory) GoesAndFires(Turned turn)
    {
        var (now, fight, _, isSeen) = turn;
        if (!isSeen && fight.SeenIn is { } seen && (fight.TurnedIn is not { } turned || (seen > turned && now.IsPast(turned, TurnsBackAfterTurns))))
        {
            fight = fight with { Back = !fight.Back, TurnedIn = now.Turn };
        }

        turn = OnHisLeg(turn with { Fight = fight });
        return FiresTheQuick(turn, Goes(turn, OpponentGoes.Strolls, now.Memory.TowardsCentiDegrees));
    }

    // To and fro on a leg, or on the stretch of the round that he keeps to; from elsewhere he goes to the nearer end of that.
    internal static Turned OnHisLeg(Turned turn)
    {
        var (fight, round, spot) = (turn.Fight, turn.Now.Round, turn.Now.Memory.Spot);
        if (turn.Now.Memory.Cover.Keeps is { } keeps)
        {
            var ahead = RoundWalk.AheadCm(round, keeps.From, spot);
            var isPast = ahead >= keeps.Cm && ahead - keeps.Cm <= RoundWalk.WholeCm(round) - ahead;
            var back = isPast || (fight.Back && ahead > 0 && ahead < keeps.Cm);
            return turn with { Fight = fight with { Leg = LegFrom(round, spot, back), Back = back, Searches = false } };
        }

        // A step may end a little past a corner: that is the end of the leg too. Anywhere else he has been put, and takes the leg he is on.
        var leg = fight.Leg ?? LegFrom(round, spot, fight.Back);
        var isAtTheEnd = spot.Leg == Beside(round, leg, 1);
        var isAtTheStart = spot == new RoundSpot(leg, 0) || spot.Leg == Beside(round, leg, -1);
        return turn with { Fight = fight with { Leg = isAtTheEnd || isAtTheStart ? leg : spot.Leg, Back = isAtTheEnd || (fight.Back && !isAtTheStart), Searches = false } };
    }

    // Row 13.
    internal static (OpponentDoes, OpponentMemory) FiresTheQuick(Turned turn, (OpponentDoes, OpponentMemory) done) =>
        MayPress(turn) && turn.Now.Self.LockPercent >= QuickLockPercent ? Presses(done, FightAbility.ControlledBurst, turn.Now.Turn) : done;

    // What both keys wait for. His own waiting begins when the pause is over, also the pause that a late shot would have had.
    private static bool MayPress(Turned turn)
    {
        var (now, fight, _, isSeen) = turn;
        return isSeen
            && fight.HoldsFireAt is null
            && now.Self.Marked == fight.Id
            && now.IsPast(Math.Max(now.Self.ActsFrom, now.Memory.ActsFrom), now.Figures.WaitsTurns)
            && (now.Memory.Pressed is not { } last || now.IsPast(last.Turn, BetweenPressesTurns));
    }

    internal static (OpponentDoes, OpponentMemory) Stands(Turned turn, uint? stopsSince) => (
        OpponentMind.Stands(turn.Now.Memory.TowardsCentiDegrees, turn.Now.Memory.Marks),
        turn.Now.Memory with { Fight = turn.Fight with { GoesSince = null, StopsSince = stopsSince } });

    internal static (OpponentDoes, OpponentMemory) Goes(Turned turn, OpponentGoes how, int heading) => (
        new(how, turn.Fight.Back, heading, turn.Now.Memory.Marks),
        turn.Now.Memory with { Fight = turn.Fight with { GoesSince = turn.Fight.GoesSince ?? turn.Now.Turn, StopsSince = null } });

    private static (OpponentDoes, OpponentMemory) Presses((OpponentDoes Does, OpponentMemory Memory) done, FightAbility ability, uint turn) =>
        (done.Does with { Presses = ability }, done.Memory with { Pressed = (ability, turn) });

    // The leg that he goes along from a place: from a corner it is the one before it when he goes back.
    internal static int LegFrom(WatchRound round, RoundSpot spot, bool back) => back && spot.CmAlong == 0 ? Beside(round, spot.Leg, -1) : spot.Leg;

    private static int Beside(WatchRound round, int leg, int by) => (leg + by + round.Corners.Count) % round.Corners.Count;

    internal static int AlongTheRound(WatchRound round, int leg, bool back)
    {
        var (from, to) = (round.Corners[leg], round.Corners[Beside(round, leg, 1)]);
        var way = back ? -1L : 1L;
        return OpponentMoment.Heading(way * ((long)to.XCm - from.XCm), way * ((long)to.ZCm - from.ZCm));
    }

    // A turn of a fight: what he is told of the one he fights, and whether he sees that one.
    internal readonly record struct Turned(OpponentMoment Now, OpponentFighting Fight, OpponentOther Other, bool IsSeen);
}
