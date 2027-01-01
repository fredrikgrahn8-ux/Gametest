namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// The mind of the one who keeps watch: what he is told, what he remembers and his figures go in, and what he wants to do comes out, with
/// what he remembers then. It holds nothing itself, and the same is always answered the same: no dice, no clock, whole numbers, and every
/// time is the number of a turn that has come or not.
/// <para>
/// He asks one row after the other in each turn, and the first that holds is what he does: he is down; he fights (<see cref="OpponentFight"/>);
/// he keeps the one he has marked; he lets go of that one; he marks one who comes in; he looks at one whom he notices; he goes back to his
/// round when he has left it (<see cref="OpponentCover"/>); he walks his round.
/// </para>
/// </summary>
public static class OpponentMind
{
    /// <summary>How long he keeps the one he has marked without seeing that one, in turns: two seconds.</summary>
    public const int UnseenTurns = 20;

    /// <summary>How far outside what he keeps the one he has marked may go before he lets go, in centimetres.</summary>
    public const int OutsideCm = 200;

    /// <summary>What he does in a turn.</summary>
    /// <param name="sees">What he is told.</param>
    /// <param name="memory">What he remembers: <see cref="OpponentMemory.Begins"/> the first time, and since then what was answered last.</param>
    /// <param name="round">The round he walks.</param>
    /// <param name="figures">His figures.</param>
    /// <param name="cover">What he knows of his place, or null: without it, or without figures for it (<see cref="OpponentFigures.Cover"/>), he never gets behind anything.</param>
    /// <returns>What he wants to do, and what he is to be handed as his memory in the next turn.</returns>
    public static (OpponentDoes Does, OpponentMemory Memory) Next(
        OpponentSees sees, OpponentMemory memory, WatchRound round, OpponentFigures figures, WatchCover? cover = null)
    {
        ArgumentNullException.ThrowIfNull(sees);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(figures);
        cover = figures.Cover is null ? null : cover;
        var covering = cover is null ? memory.Cover : OpponentCover.Comes(sees, memory, round, figures.Cover!);
        var spot = cover is not null && covering.Leg is { } leg ? RoundWalk.NearestOn(round, leg, sees.Self.XCm, sees.Self.ZCm) : RoundWalk.Nearest(round, sees.Self.XCm, sees.Self.ZCm);
        var isAtPost = RoundWalk.IsAtPost(round, spot) && (cover is null || covering.Leg is null);
        var now = new OpponentMoment(sees, memory with { Spot = spot, AtPostSince = isAtPost ? memory.AtPostSince ?? sees.Turn : null, Cover = covering }, round, figures, cover);
        return LiesDown(now) ?? Awake(OpponentFight.Remembering(Noticing(now.TakesThemIn())));

        static (OpponentDoes, OpponentMemory) Awake(OpponentMoment now) =>
            OpponentFight.Next(now) ?? KeepsTheMark(now) ?? LetsGo(now) ?? MarksOneInside(now) ?? Looks(now) ?? OpponentCover.GoesBack(now)
            ?? WalksTheRound(now);
    }

    // Row 1. When he gets up he begins anew, but for whom he fought when he fell (row 15) and for when he fired the heavy shot (row 12).
    private static (OpponentDoes, OpponentMemory)? LiesDown(OpponentMoment now) => now.Self.IsDown
        ? (Stands(now.Self.HeadingCentiDegrees), OpponentMemory.Begins(now.Turn) with
        {
            Spot = now.Memory.Spot,
            HeavyIn = OpponentFight.HeavyIn(now),
            Quiet = now.Memory.Fight is { } fight ? [.. now.Memory.Quiet, new(fight.Id, now.Turn)] : now.Memory.Quiet,
        })
        : null;

    // Row 2. While he does not see the other there is no place to ask of. A mark on one who falls goes by the rules themselves (FightTurn).
    private static (OpponentDoes, OpponentMemory)? KeepsTheMark(OpponentMoment now)
    {
        var memory = now.Memory;
        if (memory.Marks == 0)
        {
            return null;
        }

        var other = now.Find(memory.Marks);
        if (!now.IsInView(other))
        {
            return now.IsPast(memory.MarkSeenIn, UnseenTurns) ? null : (Stands(memory.TowardsCentiDegrees, memory.Marks), memory);
        }

        return !other.IsDown && now.IsWithin(other, now.Figures.LowersBeyondCm) && now.IsInside(other, OutsideCm)
            ? (Stands(memory.TowardsCentiDegrees, memory.Marks), memory with { MarkSeenIn = now.Turn })
            : null;
    }

    // Row 3.
    private static (OpponentDoes, OpponentMemory)? LetsGo(OpponentMoment now) => now.Memory.Marks == 0
        ? null
        : BeginsToLook(now with { Memory = now.Memory with { Marks = 0 } }, now.Memory.Marks, now.Memory.TowardsCentiDegrees);

    // Row 4. Of two as near, the one with the lower number. Not one whom he has fought to the end, while it is quiet between them (row 15). While
    // an aim of the fight before lasts it waits, and he goes on looking at the one he let go of.
    private static (OpponentDoes, OpponentMemory)? MarksOneInside(OpponentMoment now)
    {
        if (OpponentFight.HoldsAnOldAim(now, fight: null))
        {
            return null;
        }

        var (inside, away) = (default(OpponentOther), long.MaxValue);
        for (var i = 0; i < now.Others.Length; i++)
        {
            ref readonly var other = ref now.Others[i];
            if (!now.Of[i].IsInView || other.IsDown || now.Memory.IsQuietFor(other.Id))
            {
                continue;
            }

            var itsAway = now.AwaySquared(other);
            if ((itsAway < away || (itsAway == away && other.Id < inside.Id)) && now.IsWithin(other, now.Figures.RaisesWithinCm) && now.IsInside(other))
            {
                (inside, away) = (other, itsAway);
            }
        }

        if (inside.Id == 0)
        {
            return null;
        }

        var towards = now.Towards(inside);
        return (
            Stands(towards, inside.Id),
            now.Memory with { Marks = inside.Id, MarkSeenIn = now.Turn, TowardsCentiDegrees = towards, LooksSince = null });
    }

    // Row 5. A look lasts its time, whoever else is noticed meanwhile: his own turning brings others into his view, and would else take him from the
    // steps he turns for. They wait for the end of it, the earliest first, and are looked at then where they were last noticed, unless that is so
    // long ago that he has forgotten them. Of those from the same turn the ones he sees come first, the nearest of them before the others; of a
    // sound he has no distance.
    private static (OpponentDoes, OpponentMemory)? Looks(OpponentMoment now)
    {
        var memory = now.Memory;
        if (memory.LooksSince is { } since && !now.IsPast(since, now.Figures.LooksTurns))
        {
            return (Stands(memory.TowardsCentiDegrees), memory);
        }

        var (next, away) = (default(OpponentKnows), long.MaxValue);
        foreach (var known in memory.Knows)
        {
            if (known.WaitsSince is not { } waits || (next.WaitsSince is { } first && waits > first))
            {
                continue;
            }

            var itsAway = AwaySquared(known.Id);
            if (waits < (next.WaitsSince ?? uint.MaxValue) || next.Id == 0 || itsAway < away || (itsAway == away && known.Id < next.Id))
            {
                (next, away) = (known, itsAway);
            }
        }

        return next.Id == 0 ? null : BeginsToLook(now, next.Id, next.TowardsCentiDegrees);

        long AwaySquared(int id)
        {
            var other = now.Find(id);
            return now.IsInView(other) ? now.AwaySquared(other) : long.MaxValue;
        }
    }

    // Row 6.
    private static (OpponentDoes, OpponentMemory) WalksTheRound(OpponentMoment now)
    {
        var (round, memory) = (now.Round, now.Memory);
        var from = round.Corners[memory.Spot.Leg];
        if (memory.AtPostSince is { } since && !now.IsPast(since, now.Figures.StandsTurns))
        {
            return (Stands(OpponentMoment.Heading((long)from.XCm - round.MiddleXCm, (long)from.ZCm - round.MiddleZCm)), memory);
        }

        var to = round.Corners[(memory.Spot.Leg + 1) % round.Corners.Count];
        return (new(OpponentGoes.Strolls, Back: false, OpponentMoment.Heading((long)to.XCm - from.XCm, (long)to.ZCm - from.ZCm), Marks: 0), memory);
    }

    // What the turn tells of others goes into the memory before anything is asked: also who is to be looked at. That is whoever has not been
    // noticed for a while, and whoever is heard and has not been looked at for as long. They stand in the memory as they were told of, and are
    // mostly told of in the same order: so each is looked for from where the last was found.
    private static OpponentMoment Noticing(OpponentMoment now)
    {
        var (memory, others) = (now.Memory, now.Others);
        var (known, at) = (memory.Knows, 0);
        var again = now.Figures.LooksAgainTurns;

        // Who runs to a spot has nobody marked, and still fights the same one.
        var turnsTo = memory.Marks != 0 ? memory.Marks : now.Cover is not null && memory.Fight is { } fight ? fight.Id : memory.LooksAt;
        Span<bool> isFound = known.Count <= 256 ? stackalloc bool[known.Count] : new bool[known.Count];
        var knows = new List<OpponentKnows>(Math.Max(known.Count, others.Length));
        for (var i = 0; i < others.Length; i++)
        {
            var of = now.Of[i];
            if (!of.IsNoticed)
            {
                continue;
            }

            var (id, was) = (others[i].Id, default(OpponentKnows));
            for (var tries = 0; tries < known.Count; tries++, at++)
            {
                at = at == known.Count ? 0 : at;
                if (known[at].Id == id)
                {
                    isFound[at] = true;
                    was = known[at++];
                    break;
                }
            }

            was = was.Id != 0 && now.IsPast(was.NoticedIn, again) ? default : was;
            var isToBeLookedAt = was.Id == 0 || (of.IsHeard && was.LookedIn is { } looked && now.IsPast(looked, again));
            knows.Add(new(id, now.Turn, of.TowardsCentiDegrees, was.LookedIn, was.WaitsSince ?? (isToBeLookedAt ? now.Turn : null)));
            if (id == turnsTo)
            {
                memory = memory with { TowardsCentiDegrees = of.TowardsCentiDegrees };
            }
        }

        for (var i = 0; i < known.Count; i++)
        {
            if (!isFound[i] && !now.IsPast(known[i].NoticedIn, again))
            {
                knows.Add(known[i]);
            }
        }

        return now with { Memory = memory with { Knows = knows } };
    }

    internal static (OpponentDoes, OpponentMemory) BeginsToLook(OpponentMoment now, int id, int towards) => (
        Stands(towards),
        now.Memory with
        {
            LooksAt = id,
            LooksSince = now.Turn,
            TowardsCentiDegrees = towards,
            Knows = [.. now.Memory.Knows.Select(k => k.Id == id ? k with { LookedIn = now.Turn, WaitsSince = null } : k)],
        });

    internal static OpponentDoes Stands(int heading, int marks = 0) => new(OpponentGoes.Stands, Back: false, heading, marks);
}
