namespace Gametest.Logic.Fights.Opponent;

/// <summary>One turn of the opponent's mind, and what is asked of it again and again.</summary>
/// <param name="Sees">What he is told.</param>
/// <param name="Memory">What he remembers.</param>
/// <param name="Round">The round he walks.</param>
/// <param name="Figures">His figures.</param>
internal sealed record OpponentMoment(OpponentSees Sees, OpponentMemory Memory, WatchRound Round, OpponentFigures Figures)
{
    private const double CentiDegreesPerRadian = 18_000 / Math.PI;

    public uint Turn => Sees.Turn;

    public OpponentSelf Self => Sees.Self;

    public IReadOnlyList<OpponentOther> Others => Sees.Others;

    // Whether so many turns have gone since that one.
    public bool IsPast(uint since, int turns) => Turn >= since + (long)turns;

    // He sees no farther to the sides than his figure, though no rule says so of anybody; but one who is near he sees wherever he faces.
    public bool IsInView(OpponentOther other) => other.IsSeen
        && (IsWithin(other, Perceiving.NearCm) || Math.Abs(Turned(Towards(other) - Self.HeadingCentiDegrees)) <= Figures.SeesDegrees * 50);

    // One whom he does not see he hears, but not one who creeps.
    public bool Hears(OpponentOther other) => !IsInView(other) && other.Pace is Pace.Stroll or Pace.Walk or Pace.Run;

    public bool Notices(OpponentOther other) => IsInView(other) || Hears(other);

    public long AwaySquared(OpponentOther other) => Squared((other.XCm, other.ZCm), Self.XCm, Self.ZCm);

    // How far off a place is from where he is, to the nearest whole centimetre.
    public int AwayCm((int XCm, int ZCm) place) => (int)Math.Round(Math.Sqrt(Squared(place, Self.XCm, Self.ZCm)), MidpointRounding.AwayFromZero);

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
    private static int Turned(int centiDegrees)
    {
        var turned = ((centiDegrees % 36_000) + 36_000) % 36_000;
        return turned > 18_000 ? turned - 36_000 : turned;
    }

    private static long Squared((int XCm, int ZCm) place, int xCm, int zCm)
    {
        long dx = (long)place.XCm - xCm;
        long dz = (long)place.ZCm - zCm;
        return (dx * dx) + (dz * dz);
    }
}
