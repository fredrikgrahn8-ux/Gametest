namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// One turn of the opponent's mind, and what is asked of it again and again. What is asked of everybody in every turn is reckoned once, when the
/// turn begins: which way each is, and whether he sees or hears that one.
/// </summary>
/// <param name="Sees">What he is told.</param>
/// <param name="Memory">What he remembers.</param>
/// <param name="Round">The round he walks.</param>
/// <param name="Figures">His figures.</param>
/// <param name="Cover">What he knows of his place; null for one who never gets behind anything, and then he has no use of his figures for it.</param>
internal sealed record OpponentMoment(OpponentSees Sees, OpponentMemory Memory, WatchRound Round, OpponentFigures Figures, WatchCover? Cover = null)
{
    private const double CentiDegreesPerRadian = 18_000 / Math.PI;

    public uint Turn => Sees.Turn;

    public OpponentSelf Self => Sees.Self;

    public OpponentOther[] Others { get; } = Sees.Others as OpponentOther[] ?? [.. Sees.Others];

    /// <summary>Of each of <see cref="Others"/>, in the same order, what he makes of it from where he is.</summary>
    public Noticed[] Of { get; private init; } = [];

    public OpponentMoment TakesThemIn()
    {
        var of = new Noticed[Others.Length];
        for (var i = 0; i < of.Length; i++)
        {
            var other = Others[i];
            var isHeard = other.Pace is Pace.Stroll or Pace.Walk or Pace.Run;
            if (other.IsSeen || isHeard)
            {
                var towards = Towards(other);
                var isInView = IsInView(other, towards);
                of[i] = new(towards, isInView, isHeard && !isInView);
            }
        }

        return this with { Of = of };
    }

    // The one with a number, and nobody when he is not told of it.
    public OpponentOther Find(int id)
    {
        foreach (ref readonly var other in Others.AsSpan())
        {
            if (other.Id == id)
            {
                return other;
            }
        }

        return default;
    }

    // Whether so many turns have gone since that one.
    public bool IsPast(uint since, int turns) => Turn >= since + (long)turns;

    // He sees no farther to the sides than his figure, though no rule says so of anybody; but one who is near he sees wherever he faces.
    public bool IsInView(OpponentOther other) => other.IsSeen && IsInView(other, Towards(other));

    // One whom he does not see he hears, but not one who creeps.
    public bool Hears(OpponentOther other) => !IsInView(other) && other.Pace is Pace.Stroll or Pace.Walk or Pace.Run;

    public bool Notices(OpponentOther other) => IsInView(other) || Hears(other);

    public long AwaySquared(OpponentOther other) => Squared((other.XCm, other.ZCm), Self.XCm, Self.ZCm);

    // How far off a place is from where he is, to the nearest whole centimetre.
    public int AwayCm((int XCm, int ZCm) place) => LengthCm((long)place.XCm - Self.XCm, (long)place.ZCm - Self.ZCm);

    public static int LengthCm(long dxCm, long dzCm) => (int)Math.Round(Math.Sqrt((dxCm * dxCm) + (dzCm * dzCm)), MidpointRounding.AwayFromZero);

    public bool IsWithin(OpponentOther other, int cm) => AwaySquared(other) <= (long)cm * cm;

    // Whether the other is no more than so far outside what he keeps.
    public bool IsInside(OpponentOther other, int outsideCm = 0)
    {
        var cm = (long)Figures.KeepsWithinCm + outsideCm;
        return Squared((other.XCm, other.ZCm), Round.MiddleXCm, Round.MiddleZCm) <= cm * cm;
    }

    public int Towards(OpponentOther other) => Towards((other.XCm, other.ZCm));

    // What is where he is himself is before him.
    public int Towards((int XCm, int ZCm) place) => place == (Self.XCm, Self.ZCm)
        ? Self.HeadingCentiDegrees
        : Heading((long)place.XCm - Self.XCm, (long)place.ZCm - Self.ZCm);

    // The heading that faces along a way: h faces (sin h, -cos h).
    public static int Heading(long dxCm, long dzCm) => Turned((int)Math.Round(Math.Atan2(dxCm, -(double)dzCm) * CentiDegreesPerRadian, MidpointRounding.AwayFromZero));

    // The same way, above -18 000 to 18 000.
    public static int Turned(int centiDegrees)
    {
        var turned = ((centiDegrees % 36_000) + 36_000) % 36_000;
        return turned > 18_000 ? turned - 36_000 : turned;
    }

    private bool IsInView(OpponentOther other, int towards) => other.IsSeen
        && (IsWithin(other, Perceiving.NearCm) || Math.Abs(Turned(towards - Self.HeadingCentiDegrees)) <= Figures.SeesDegrees * 50);

    private static long Squared((int XCm, int ZCm) place, int xCm, int zCm)
    {
        long dx = (long)place.XCm - xCm;
        long dz = (long)place.ZCm - zCm;
        return (dx * dx) + (dz * dz);
    }
}

/// <summary>What he makes of one of those he is told of, from where he is. Of one he neither sees nor hears it is nothing.</summary>
/// <param name="TowardsCentiDegrees">The way to the other, in hundredths of a degree.</param>
/// <param name="IsInView">Whether he sees the other.</param>
/// <param name="IsHeard">Whether he hears the other and does not see it.</param>
internal readonly record struct Noticed(int TowardsCentiDegrees, bool IsInView, bool IsHeard)
{
    public bool IsNoticed => IsInView || IsHeard;
}
