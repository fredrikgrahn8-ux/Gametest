namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// The mind of the one who keeps watch: what he is told, what he remembers and his figures go in, and what he wants to do comes out, with
/// what he remembers then. It holds nothing itself, and the same is always answered the same: no dice, no clock, whole numbers, and every
/// time is the number of a turn that has come or not.
/// <para>
/// He asks one row after the other in each turn, and the first that holds is what he does: he is down; he keeps the one he has marked; he
/// lets go of that one; he marks one who comes in; he looks at one whom he notices; he walks his round.
/// </para>
/// </summary>
public static class OpponentMind
{
    /// <summary>How long he keeps the one he has marked without seeing that one, in turns: two seconds.</summary>
    public const int UnseenTurns = 20;

    /// <summary>How far outside what he keeps the one he has marked may go before he lets go, in centimetres.</summary>
    public const int OutsideCm = 200;

    private const double CentiDegreesPerRadian = 18_000 / Math.PI;

    /// <summary>What he does in a turn.</summary>
    /// <param name="sees">What he is told.</param>
    /// <param name="memory">What he remembers: <see cref="OpponentMemory.Begins"/> the first time, and since then what was answered last.</param>
    /// <param name="round">The round he walks.</param>
    /// <param name="figures">His figures.</param>
    /// <returns>What he wants to do, and what he is to be handed as his memory in the next turn.</returns>
    public static (OpponentDoes Does, OpponentMemory Memory) Next(OpponentSees sees, OpponentMemory memory, WatchRound round, OpponentFigures figures)
    {
        ArgumentNullException.ThrowIfNull(sees);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(figures);
        var spot = RoundWalk.Nearest(round, sees.Self.XCm, sees.Self.ZCm);
        var now = new Moment(sees, memory with { Spot = spot, AtPostSince = RoundWalk.IsAtPost(round, spot) ? memory.AtPostSince ?? sees.Turn : null }, round, figures);
        return LiesDown(now) ?? Awake(Noticing(now));

        static (OpponentDoes, OpponentMemory) Awake(Moment now) =>
            KeepsTheMark(now) ?? LetsGo(now) ?? MarksOneInside(now) ?? Looks(now) ?? WalksTheRound(now);
    }

    // Row 1. When he gets up he begins anew.
    private static (OpponentDoes, OpponentMemory)? LiesDown(Moment now) => now.Sees.Self.IsDown
        ? (Stands(now.Sees.Self.HeadingCentiDegrees), OpponentMemory.Begins(now.Turn) with { Spot = now.Memory.Spot })
        : null;

    // Row 2. While he does not see the other there is no place to ask of. A mark on one who falls goes by the rules themselves (FightTurn).
    private static (OpponentDoes, OpponentMemory)? KeepsTheMark(Moment now)
    {
        var memory = now.Memory;
        if (memory.Marks == 0)
        {
            return null;
        }

        var other = now.Others.FirstOrDefault(o => o.Id == memory.Marks && now.IsInView(o));
        if (other.Id == 0)
        {
            return now.IsPast(memory.MarkSeenIn, UnseenTurns) ? null : (Stands(memory.TowardsCentiDegrees, memory.Marks), memory);
        }

        return !other.IsDown && now.IsWithin(other, now.Figures.LowersBeyondCm) && now.IsInside(other, OutsideCm)
            ? (Stands(memory.TowardsCentiDegrees, memory.Marks), memory with { MarkSeenIn = now.Turn })
            : null;
    }

    // Row 3.
    private static (OpponentDoes, OpponentMemory)? LetsGo(Moment now) => now.Memory.Marks == 0
        ? null
        : BeginsToLook(now with { Memory = now.Memory with { Marks = 0 } }, now.Memory.Marks, now.Memory.TowardsCentiDegrees);

    // Row 4. Of two as near, the one with the lower number.
    private static (OpponentDoes, OpponentMemory)? MarksOneInside(Moment now)
    {
        var inside = now.Others
            .Where(o => now.IsInView(o) && !o.IsDown && now.IsWithin(o, now.Figures.RaisesWithinCm) && now.IsInside(o))
            .OrderBy(now.AwaySquared).ThenBy(o => o.Id)
            .FirstOrDefault();
        if (inside.Id == 0)
        {
            return null;
        }

        var towards = Towards(now.Sees.Self, inside);
        return (
            Stands(towards, inside.Id),
            now.Memory with { Marks = inside.Id, MarkSeenIn = now.Turn, TowardsCentiDegrees = towards, LooksSince = null });
    }

    // Row 5. A look lasts its time, whoever else is noticed meanwhile: his own turning brings others into his view, and would else take him from the
    // steps he turns for. They wait for the end of it, the earliest first, and are looked at then where they were last noticed, unless that is so
    // long ago that he has forgotten them. Of those from the same turn the ones he sees come first, the nearest of them before the others; of a
    // sound he has no distance.
    private static (OpponentDoes, OpponentMemory)? Looks(Moment now)
    {
        var memory = now.Memory;
        if (memory.LooksSince is { } since && !now.IsPast(since, now.Figures.LooksTurns))
        {
            return (Stands(memory.TowardsCentiDegrees), memory);
        }

        var next = memory.Knows
            .Where(k => k.WaitsSince is not null)
            .OrderBy(k => k.WaitsSince).ThenBy(k => AwaySquared(k.Id)).ThenBy(k => k.Id)
            .FirstOrDefault();
        return next.Id == 0 ? null : BeginsToLook(now, next.Id, next.TowardsCentiDegrees);

        long AwaySquared(int id)
        {
            var other = now.Others.FirstOrDefault(o => o.Id == id && now.IsInView(o));
            return other.Id == 0 ? long.MaxValue : now.AwaySquared(other);
        }
    }

    // Row 6.
    private static (OpponentDoes, OpponentMemory) WalksTheRound(Moment now)
    {
        var (round, memory) = (now.Round, now.Memory);
        var from = round.Corners[memory.Spot.Leg];
        if (memory.AtPostSince is { } since && !now.IsPast(since, now.Figures.StandsTurns))
        {
            return (Stands(Heading((long)from.XCm - round.MiddleXCm, (long)from.ZCm - round.MiddleZCm)), memory);
        }

        var to = round.Corners[(memory.Spot.Leg + 1) % round.Corners.Count];
        return (new(OpponentGoes.Strolls, Back: false, Heading((long)to.XCm - from.XCm, (long)to.ZCm - from.ZCm), Marks: 0), memory);
    }

    // What the turn tells of others goes into the memory before anything is asked: also who is to be looked at. That is whoever has not been
    // noticed for a while, and whoever is heard and has not been looked at for as long.
    private static Moment Noticing(Moment now)
    {
        var memory = now.Memory;
        var noticed = now.Others.Where(now.Notices).ToList();
        var lately = memory.Knows.Where(k => !now.IsPast(k.NoticedIn, now.Figures.LooksAgainTurns)).ToList();
        List<OpponentKnows> knows = [.. lately.Where(k => noticed.All(o => o.Id != k.Id))];
        foreach (var other in noticed)
        {
            var towards = Towards(now.Sees.Self, other);
            var known = lately.FirstOrDefault(k => k.Id == other.Id);
            var isToBeLookedAt = known.Id == 0 || (now.Hears(other) && known.LookedIn is { } looked && now.IsPast(looked, now.Figures.LooksAgainTurns));
            knows.Add(new(other.Id, now.Turn, towards, known.LookedIn, known.WaitsSince ?? (isToBeLookedAt ? now.Turn : null)));
            if (other.Id == (memory.Marks != 0 ? memory.Marks : memory.LooksAt))
            {
                memory = memory with { TowardsCentiDegrees = towards };
            }
        }

        return now with { Memory = memory with { Knows = knows } };
    }

    private static (OpponentDoes, OpponentMemory) BeginsToLook(Moment now, int id, int towards) => (
        Stands(towards),
        now.Memory with
        {
            LooksAt = id,
            LooksSince = now.Turn,
            TowardsCentiDegrees = towards,
            Knows = [.. now.Memory.Knows.Select(k => k.Id == id ? k with { LookedIn = now.Turn, WaitsSince = null } : k)],
        });

    private static OpponentDoes Stands(int heading, int marks = 0) => new(OpponentGoes.Stands, Back: false, heading, marks);

    // One who is where he is himself is before him.
    private static int Towards(OpponentSelf self, OpponentOther other) => (other.XCm, other.ZCm) == (self.XCm, self.ZCm)
        ? self.HeadingCentiDegrees
        : Heading((long)other.XCm - self.XCm, (long)other.ZCm - self.ZCm);

    // The heading that faces along a way: h faces (sin h, -cos h).
    private static int Heading(long dxCm, long dzCm) => Turned((int)Math.Round(Math.Atan2(dxCm, -(double)dzCm) * CentiDegreesPerRadian, MidpointRounding.AwayFromZero));

    // The same way, above -18 000 to 18 000.
    private static int Turned(int centiDegrees)
    {
        var turned = ((centiDegrees % 36_000) + 36_000) % 36_000;
        return turned > 18_000 ? turned - 36_000 : turned;
    }

    // One turn, and what is asked of it again and again.
    private sealed record Moment(OpponentSees Sees, OpponentMemory Memory, WatchRound Round, OpponentFigures Figures)
    {
        public uint Turn => Sees.Turn;

        public IReadOnlyList<OpponentOther> Others => Sees.Others;

        // Whether so many turns have gone since that one.
        public bool IsPast(uint since, int turns) => Turn >= since + (long)turns;

        // He sees no farther to the sides than his figure, though no rule says so of anybody; but one who is near he sees wherever he faces.
        public bool IsInView(OpponentOther other) => other.IsSeen
            && (IsWithin(other, Perceiving.NearCm) || Math.Abs(Turned(Towards(Sees.Self, other) - Sees.Self.HeadingCentiDegrees)) <= Figures.SeesDegrees * 50);

        // One whom he does not see he hears, but not one who creeps.
        public bool Hears(OpponentOther other) => !IsInView(other) && other.Pace is Pace.Stroll or Pace.Walk or Pace.Run;

        public bool Notices(OpponentOther other) => IsInView(other) || Hears(other);

        public long AwaySquared(OpponentOther other) => Squared(other, Sees.Self.XCm, Sees.Self.ZCm);

        public bool IsWithin(OpponentOther other, int cm) => AwaySquared(other) <= (long)cm * cm;

        // Whether the other is no more than so far outside what he keeps.
        public bool IsInside(OpponentOther other, int outsideCm = 0)
        {
            var cm = (long)Figures.KeepsWithinCm + outsideCm;
            return Squared(other, Round.MiddleXCm, Round.MiddleZCm) <= cm * cm;
        }

        private static long Squared(OpponentOther other, int xCm, int zCm)
        {
            long dx = (long)other.XCm - xCm;
            long dz = (long)other.ZCm - zCm;
            return (dx * dx) + (dz * dz);
        }
    }
}
