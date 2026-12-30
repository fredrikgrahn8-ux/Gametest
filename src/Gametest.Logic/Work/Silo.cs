namespace Gametest.Logic.Work;

/// <summary>
/// The silo: where it stands, how far a hand reaches it, and the four steps of working it. These are the AI's
/// first figures of 20 December 2026, not the owner's; the lift's anchor figure is of 21 December 2026 (see the
/// paragraph below the table).
/// <list type="table">
/// <listheader><term>Step</term><description>fast / quiet / safe: seconds, sound, vibration; then the ore the fast way loses; then the hands it needs</description></listheader>
/// <item><term>break the casing</term><description>40 s, 150, 40 / 220 s, 20, 5 / 120 s, 60, 20; no ore; one hand</description></item>
/// <item><term>bypass the lock</term><description>30 s, 20, 5 / 165 s, 5, 1 / 90 s, 10, 3; no ore; one hand; fast breaks the lock (with Repairs)</description></item>
/// <item><term>free the ore tank</term><description>30 s, 120, 100 / 165 s, 15, 10 / 90 s, 50, 40; fast loses 100 ore, a tenth; one hand</description></item>
/// <item><term>lift aboard</term><description>20 s, 60, 120 / 110 s, 10, 15 / 60 s, 30, 50; no ore; two hands; fast on one anchor point</description></item>
/// </list>
/// The order (<see cref="Before"/>): break the casing first; bypass the lock and free the ore tank after the casing,
/// side by side; lift aboard after both.
/// The AI's first figures of 21 December 2026, not the owner's: the fast lift's price is one anchor point (quiet and
/// safe: two), and no ore; at the lift's finish the ore left in the silo is taken by the hands that lifted it
/// (<see cref="Split"/>): one hand takes it all; of two, the lower id takes <c>ore - ore / 2</c> and the other
/// <c>ore / 2</c>, so the odd ore goes to the lower id.
/// The lock is worn 30 percent (<see cref="Numbers"/>); below 50 percent its alarm counts down in the fast and the
/// safe way, half way through the step, for 10 seconds. The casing's wall is 12 mm; from 10 mm it binds on the cut in
/// the fast and the safe way, a quarter into the step, for 10 seconds, and unanswered the step is done over.
/// <list type="table">
/// <listheader><term>Disturbance</term><description>step; ways; when it comes; start; countdown; answer; unanswered</description></listheader>
/// <item><term>the casing binds on the cut</term><description>1, break the casing; fast, safe; the wall 10 mm or more; a quarter (fast 10 s, safe 30 s); 10 s; Cool the Cut (cutting torch); the step is done over from 0 s</description></item>
/// <item><term>the lock's countdown</term><description>2, bypass the lock; fast, safe; the lock worn below 50 %; half (fast 15 s, safe 45 s); 10 s; Freeze the Counter (breaching tool); the alarm, 1000 for 60 s</description></item>
/// </list>
/// </summary>
public static class Silo
{
    /// <summary>The ore the silo holds.</summary>
    public const int Ore = 1000;

    /// <summary>
    /// The squares of the silo as a box, once it is open: one for all its ore, and the others for things, which share a square
    /// as in a backpack. Any weight. The AI's first figure of 27 December 2026.
    /// </summary>
    public const int Squares = 16;

    /// <summary>The id of the silo's thing account, <c>thing:1000000</c>.</summary>
    public const int ThingId = 1_000_000;

    /// <summary>The centre's east position in centimetres.</summary>
    public const int XCm = -110_000;

    /// <summary>The centre's north position in centimetres.</summary>
    public const int ZCm = -300;

    /// <summary>The width in centimetres.</summary>
    public const int WidthCm = 300;

    /// <summary>The depth in centimetres.</summary>
    public const int DepthCm = 300;

    /// <summary>The height in centimetres.</summary>
    public const int HeightCm = 600;

    /// <summary>
    /// The silo's solid: the ground plan of the form that is drawn, side for side. Nobody walks through it, and it stops
    /// sight and shots (<see cref="HeightCm"/> high).
    /// </summary>
    public static Obstacle Solid { get; } = new(XCm - (WidthCm / 2), ZCm - (DepthCm / 2), XCm + (WidthCm / 2), ZCm + (DepthCm / 2));

    /// <summary>How far from the centre a hand reaches the silo, in centimetres.</summary>
    public const int ReachCm = 350;

    /// <summary>The silo's figures that are not times: its lock is worn 30 percent and its casing's wall is 12 mm.</summary>
    public static SiloNumbers Numbers { get; } = new(30, 12);

    /// <summary>The four steps, in order, each in its three ways.</summary>
    public static IReadOnlyList<JobStep> Steps { get; } =
    [
        Step("break the casing", (40, 150, 40), (220, 20, 5), (120, 60, 20)),
        Step("bypass the lock", (30, 20, 5), (165, 5, 1), (90, 10, 3), fastBreaks: true),
        Step("free the ore tank", (30, 120, 100), (165, 15, 10), (90, 50, 40), fastOre: 100),
        Step("lift aboard", (20, 60, 120), (110, 10, 15), (60, 30, 50), hands: 2, oneAnchor: true),
    ];

    /// <summary>
    /// The order of the steps: for each step, the indexes of the steps that must be done before it. The casing first;
    /// the lock and the vessel after the casing; the lift after the lock and the vessel.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<int>> Before { get; } = [[], [0], [0], [1, 2]];

    /// <summary>The seconds of all the steps together in one way.</summary>
    /// <param name="way">The way.</param>
    /// <returns>The sum of the steps' seconds in that way.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public static int TotalSeconds(WorkWay way) => Steps.Sum(s => s.In(way).Seconds);

    /// <summary>The ore all the steps together lose in one way.</summary>
    /// <param name="way">The way.</param>
    /// <returns>The sum of the steps' ore lost in that way.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public static int OreLost(WorkWay way) => Steps.Sum(s => s.OreLost(way));

    /// <summary>Whether a point is within reach: its ground distance to the centre is at most <see cref="ReachCm"/>.</summary>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">North position in centimetres.</param>
    /// <returns>True when in reach.</returns>
    public static bool InReach(int xCm, int zCm)
    {
        long dx = (long)xCm - XCm;
        long dz = (long)zCm - ZCm;
        if (Math.Abs(dx) > ReachCm || Math.Abs(dz) > ReachCm)
        {
            return false;
        }

        return (dx * dx) + (dz * dz) <= (long)ReachCm * ReachCm;
    }

    /// <summary>Splits the ore between the hands that lifted it; the odd ore goes to the first.</summary>
    /// <param name="ore">The ore, 0 or more.</param>
    /// <param name="hands">The hands, 1 or 2.</param>
    /// <returns>One share for each hand.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ore"/> is below 0 or <paramref name="hands"/> is not 1 or 2.</exception>
    public static IReadOnlyList<int> Split(int ore, int hands)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ore);
        return hands switch
        {
            1 => [ore],
            2 => [ore - (ore / 2), ore / 2],
            _ => throw new ArgumentOutOfRangeException(nameof(hands), hands, "one hand or two"),
        };
    }

    /// <summary>Half of a pile of ore; the odd ore is in the half.</summary>
    /// <param name="ore">The ore, 0 or more.</param>
    /// <returns>The half.</returns>
    public static int HalfOf(int ore) => (ore + 1) / 2;

    private static JobStep Step(
        string name,
        (int Seconds, int Sound, int Vibration) fast,
        (int Seconds, int Sound, int Vibration) quiet,
        (int Seconds, int Sound, int Vibration) safe,
        int fastOre = 0,
        int hands = 1,
        bool oneAnchor = false,
        bool fastBreaks = false) =>
        new(
            new(name, fast.Seconds, fast.Sound, fast.Vibration),
            new(name, quiet.Seconds, quiet.Sound, quiet.Vibration),
            new(name, safe.Seconds, safe.Sound, safe.Vibration),
            fastOre,
            hands,
            oneAnchor,
            fastBreaks);
}
