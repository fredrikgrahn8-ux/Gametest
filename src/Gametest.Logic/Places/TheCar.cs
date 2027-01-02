using Gametest.Logic.Fights.Opponent;

namespace Gametest.Logic.Places;

/// <summary>
/// The place of the first fight: a lift car that fell from its line and broke in two, with its brake shoe between the
/// halves and its cargo round about. Thirteen things, all straight along x and z, and the only figures there are of them.
/// </summary>
public static class TheCar
{
    // The middle is frozen. It was chosen on 27 December 2026 along the lift's line, from 30 m before a first middle to 30 m past
    // it: of the places compared, here the rules' coarse ground and the eye's fine one agree best on who is seen over a low thing.
    private const int MiddleXCm = -136_707;
    private const int MiddleZCm = -40_336;
    private const int EdgeCm = 3_600;

    // In centimetres from the middle: its own middle along x and z, how wide it is along x, how deep along z, how high.
    private static readonly (string Name, int XCm, int ZCm, int WideCm, int DeepCm, int HighCm, Cover Cover)[] Plan =
    [
        ("K1", -500, 1_400, 800, 420, 340, Cover.Solid), // One half of the car.
        ("K2", 500, -1_500, 800, 420, 340, Cover.Solid), // The other half.
        ("M", 0, 0, 120, 320, 125, Cover.Solid), // The brake shoe.
        ("W1", -1_250, -100, 120, 240, 110, Cover.Thin),
        ("E1", 1_250, 100, 120, 240, 110, Cover.Thin),
        ("N1", 700, 1_000, 300, 80, 115, Cover.Thin),
        ("S1", -700, -1_000, 300, 80, 115, Cover.Thin),
        ("B1", 1_900, 1_400, 240, 120, 110, Cover.Thin),
        ("B2", -1_900, -1_400, 240, 120, 110, Cover.Thin),
        ("NW", -2_100, 800, 120, 240, 110, Cover.Thin),
        ("SE", 2_100, -800, 120, 240, 110, Cover.Thin),
        ("N2", 400, 2_500, 240, 120, 110, Cover.Thin),
        ("S2", -400, -2_500, 240, 120, 110, Cover.Thin),
    ];

    /// <summary>The place: the spots are at the crates W1 and E1, on the sides away from the middle.</summary>
    public static FightPlace Place { get; } = new(
        MiddleXCm, MiddleZCm, EdgeCm, InWorld(-1_380, -100), InWorld(1_380, 100),
        [
            .. Plan.Select(p =>
            {
                var (minX, minZ) = InWorld(p.XCm - (p.WideCm / 2), p.ZCm - (p.DeepCm / 2));
                return new StandingThing(p.Name, new Solid(new Obstacle(minX, minZ, minX + p.WideCm, minZ + p.DeepCm), p.HighCm, p.Cover));
            }),
        ]);

    /// <summary>The round of one who keeps watch here. The four posts are at the crates E1 and W1 and by the two halves.</summary>
    public static WatchRound Watch { get; } = new(
        MiddleXCm, MiddleZCm,
        [
            InWorld(1_450, 100), InWorld(1_300, 1_800), InWorld(150, 1_900), InWorld(-1_300, 1_900),
            InWorld(-1_500, 0), InWorld(-1_300, -1_800), InWorld(-150, -1_900), InWorld(1_300, -1_900),
        ]);

    /// <summary>The spots that one who keeps watch here can get behind: one at each thin thing, 60 cm out from the middle of the side that faces his round.</summary>
    public static IReadOnlyList<CoverSpot> Spots { get; } =
    [
        Spot("E1", 1_370, 100, 0, 7),
        Spot("W1", -1_370, -100, 3, 4),
        Spot("N1", 700, 1_100, 1),
        Spot("S1", -700, -1_100, 5),
        Spot("N2", 400, 2_380, 0, 1, 2),
        Spot("S2", -400, -2_380, 4, 5, 6),
        Spot("B1", 1_720, 1_400, 0, 1, 7),
        Spot("B2", -1_720, -1_400, 3, 4, 5),
        Spot("NW", -1_980, 800, 3, 4),
        Spot("SE", 1_980, -800, 0, 7),
    ];

    // From the middle, as the plan counts.
    private static CoverSpot Spot(string name, int xCm, int zCm, params int[] legs)
    {
        var (worldXCm, worldZCm) = InWorld(xCm, zCm);
        return new(name, worldXCm, worldZCm, legs);
    }

    private static (int XCm, int ZCm) InWorld(int xCm, int zCm) => (MiddleXCm + xCm, MiddleZCm + zCm);
}
