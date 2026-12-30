namespace Gametest.Logic.Outposts;

/// <summary>What a plot at the outpost holds.</summary>
public enum OutpostSort
{
    /// <summary>The weigh house, with the buyer's counter under its deep roof.</summary>
    WeighHouse,

    /// <summary>The depot, with the lockers along its front.</summary>
    Depot,

    /// <summary>A house to sleep and eat in.</summary>
    BunkHouse,

    /// <summary>The generator's shed.</summary>
    Shed,

    /// <summary>The mast, with lamps, antenna and flag line.</summary>
    Mast,

    /// <summary>The board with the orders, under a roof of its own.</summary>
    Board,

    /// <summary>The gate toward the land.</summary>
    Gate,

    /// <summary>The plate that crawlers stand on.</summary>
    Plate,

    /// <summary>The bank: the head of the shaft that the cells hang in.</summary>
    Bank,
}

/// <summary>A rectangle on the ground, in whole centimetres from the outpost's middle, east and north.</summary>
public readonly record struct OutpostArea(int WestCm, int SouthCm, int EastCm, int NorthCm)
{
    /// <summary>How long it is from west to east.</summary>
    public int WideCm => EastCm - WestCm;

    /// <summary>How long it is from south to north.</summary>
    public int DeepCm => NorthCm - SouthCm;

    /// <summary>How far a point is from it, in centimetres; 0 within it.</summary>
    public double From(double xCm, double zCm)
    {
        var (dx, dz) = (Math.Max(Math.Max(WestCm - xCm, xCm - EastCm), 0), Math.Max(Math.Max(SouthCm - zCm, zCm - NorthCm), 0));
        return Math.Sqrt((dx * dx) + (dz * dz));
    }
}

/// <summary>A piece of ground that something stands on.</summary>
/// <param name="Key">Its name.</param>
/// <param name="Sort">What it holds.</param>
/// <param name="On">The ground it takes, its roof's eaves not counted.</param>
/// <param name="AtXCm">Where its floor is level with the ground: at its door.</param>
/// <param name="AtZCm">See <paramref name="AtXCm"/>.</param>
public sealed record OutpostPlot(string Key, OutpostSort Sort, OutpostArea On, int AtXCm, int AtZCm);

/// <summary>Something that stops a body: a wall, a post, a crate. As high as this over the ground that it stands on.</summary>
public readonly record struct OutpostSolid(string Of, OutpostArea On, int HighCm);

/// <summary>A way in: its middle on the ground, how wide and high it is, and which way one goes in.</summary>
public readonly record struct OutpostDoor(string Of, int XCm, int ZCm, int WideCm, int HighCm, int InX, int InZ);

/// <summary>A roof: what it covers, how high its eaves and its ridge are over its plot's floor, and whether the ridge runs from west to east.</summary>
public readonly record struct OutpostRoof(string Of, OutpostArea Over, int EavesCm, int RidgeCm, bool RunsEast);

/// <summary>One of the outpost's five places where something is done: where the feet are to stand.</summary>
public readonly record struct OutpostStand(string Name, int XCm, int ZCm);

/// <summary>
/// The outpost's plan: what stands where, what is solid, where one goes in, and what is roofed. It is the truth, and all that is seen is dressing on it (concept 17.3): a form may be made
/// finer, and never moves a wall. The rules need nothing but this.
/// </summary>
/// <remarks>
/// In whole centimetres from the town's middle, x east and z north; the town is a circle of 60 m round it. The five places are those of the rules' own list (<c>Outpost.Spots</c>, 23 December 2026). The land
/// falls from west to east, some four metres from the depot to the gate, and each plot has its floor at its own door. The weather comes from the west-south-west, and all backs are turned to it.
/// </remarks>
public static class OutpostPlan
{
    /// <summary>A person in a heavy suit with a pack is no broader than this.</summary>
    public const int BodyCm = 110;

    /// <summary>The town's radius, as the rules have it.</summary>
    public const int TownCm = 6_000;

    /// <summary>How far one reaches what one stands at, as the rules have it.</summary>
    public const int ReachCm = 300;

    /// <summary>The board, the counter, the locker, the gate and the bank, as the rules have them.</summary>
    public static IReadOnlyList<OutpostStand> Stands { get; } =
    [
        new("board", 3_000, -1_500), new("counter", -500, 1_500), new("locker", -1_500, -2_000), new("gate", 5_400, -2_400), new("bank", 1_000, 2_800),
    ];

    /// <summary>The plots.</summary>
    public static IReadOnlyList<OutpostPlot> Plots { get; } =
    [
        new("weigh", OutpostSort.WeighHouse, new(-1_350, 1_660, 250, 2_500), -500, 1_600),
        new("depot", OutpostSort.Depot, new(-2_800, -2_950, -1_760, -1_050), -1_500, -2_000),
        new("bunk-south", OutpostSort.BunkHouse, new(300, -3_050, 1_500, -2_350), 900, -2_300),
        new("bunk-north", OutpostSort.BunkHouse, new(1_250, 1_400, 1_950, 2_500), 1_600, 1_350),
        new("shed", OutpostSort.Shed, new(-2_650, 150, -2_050, 850), -2_000, 500),
        new("mast", OutpostSort.Mast, new(-1_860, 1_010, -1_640, 1_230), -1_750, 1_120),
        new("board", OutpostSort.Board, new(3_160, -1_734, 3_200, -1_266), 3_000, -1_500),
        new("gate", OutpostSort.Gate, new(5_320, -2_780, 5_480, -2_020), 5_400, -2_400),
        new("plate", OutpostSort.Plate, new(2_900, 200, 4_300, 1_250), 3_600, -100),
        new("bank", OutpostSort.Bank, new(730, 2_900, 1_270, 3_490), 1_000, 2_800),
    ];

    /// <summary>The roofs.</summary>
    public static IReadOnlyList<OutpostRoof> Roofs { get; } =
    [
        new("weigh", new(-1_355, 1_660, 255, 2_575), 370, 900, true),
        new("weigh", new(-1_430, 1_230, 330, 1_660), 390, 426, true),
        new("depot", new(-2_870, -3_010, -1_330, -990), 316, 1_045, false),
        new("bunk-south", new(240, -3_110, 1_560, -2_290), 322, 850, true),
        new("bunk-north", new(1_190, 1_330, 2_010, 2_570), 332, 835, false),
        new("shed", new(-2_710, 90, -1_960, 910), 260, 355, false),
    ];

    /// <summary>The ways in.</summary>
    public static IReadOnlyList<OutpostDoor> Doors { get; } =
    [
        new("weigh", -80, 1_660, 120, 215, 0, 1),
        new("depot", -1_760, -1_260, 300, 290, -1, 0),
        new("bunk-south", 1_050, -2_350, 115, 210, 0, -1),
        new("bunk-north", 1_600, 1_400, 115, 210, 0, 1),
        new("shed", -2_050, 500, 110, 205, -1, 0),
        new("gate", 5_400, -2_400, 460, 1_000, -1, 0),
    ];

    /// <summary>The low walls against the wind, each from one end to the other, and how high.</summary>
    public static IReadOnlyList<(int FromXCm, int FromZCm, int ToXCm, int ToZCm, int HighCm)> WindWalls { get; } =
    [
        (-3_250, -3_000, -3_250, 2_300, 150),
        (-3_250, 2_300, -2_300, 2_900, 150),
        (-3_250, -3_000, -2_900, -3_350, 150),
        (5_400, -1_990, 5_400, -900, 115),
        (5_400, -3_900, 5_400, -2_810, 115),
    ];

    /// <summary>How high the low walls along the yard's edges are.</summary>
    public const int TerraceCm = 42;

    /// <summary>The low walls where the yard ends toward the valley: one sits on them. There is a way through between them wherever one goes.</summary>
    public static IReadOnlyList<OutpostArea> Terraces { get; } =
    [
        new(2_090, -640, 2_130, -330), new(2_090, 280, 2_130, 1_060), new(-1_330, 1_010, -980, 1_045),
    ];

    /// <summary>The lander's two legs before the weigh house, at the ends of its deep roof; between them it stands on nothing.</summary>
    internal static int[] WeighPosts { get; } = [-1_330, 230];

    /// <summary>The posts of the depot's, along the lockers.</summary>
    internal static int[] DepotPosts { get; } = [-2_975, -2_470, -1_560, -1_025];

    // Half of how thick a wall against the wind is.
    private const int WallHalfCm = 20;

    /// <summary>The middle of the bank's shaft.</summary>
    internal const int BankXCm = 1_000;

    /// <summary>See <see cref="BankXCm"/>.</summary>
    internal const int BankZCm = 3_220;

    /// <summary>All that stops a body.</summary>
    public static IReadOnlyList<OutpostSolid> Solids { get; } = ComposeSolids();

    /// <summary>What <see cref="Solids"/> is made of: the houses, the walls against the wind, the terraces and what has been put down, composed anew at each call.</summary>
    internal static IReadOnlyList<OutpostSolid> ComposeSolids() => [.. Built(), .. Walls(), .. Terraces.Select(t => new OutpostSolid("terrace", t, TerraceCm + 6)), .. Things()];

    /// <summary>The yard and the ways to it: where the ground is laid with slabs, or worn bare; as rectangles whose edges are not to be taken to the letter.</summary>
    public static IReadOnlyList<OutpostArea> Laid { get; } =
    [
        new(-1_760, -2_650, -930, -930), new(-930, -1_650, 2_060, -930), new(-690, -930, 270, 700), new(-1_410, 700, 270, 1_700), new(270, 700, 1_230, 940), new(1_230, 700, 1_950, 1_420), new(510, -2_370, 1_470, -1_650),
    ];

    /// <summary>All of the yard: what is not laid with slabs is trodden earth and gravel.</summary>
    public static OutpostArea Yard { get; } = new(-1_760, -2_650, 2_080, 1_700);

    /// <summary>The middle line of the way from the yard out through the gate, and on over the land.</summary>
    public static IReadOnlyList<(int XCm, int ZCm)> Way { get; } =
    [
        (2_060, -1_330), (2_700, -1_800), (3_600, -2_050), (4_700, -2_330), (5_400, -2_400), (6_100, -2_470), (7_400, -2_800), (9_500, -3_700),
    ];

    /// <summary>The way in to the plate, from the way to the gate.</summary>
    public static IReadOnlyList<(int XCm, int ZCm)> PlateWay { get; } =
    [
        (5_000, -2_360), (4_500, -1_950), (4_150, -1_200), (3_950, -300), (3_900, 700),
    ];

    /// <summary>The plot of this name.</summary>
    public static OutpostPlot Plot(string key) => Plots.First(p => p.Key == key);

    /// <summary>Whether a round body of this breadth has room with its middle at a point.</summary>
    public static bool HasRoom(double xCm, double zCm, int bodyCm = BodyCm) => Solids.All(s => s.On.From(xCm, zCm) >= bodyCm / 2.0);

    /// <summary>The houses themselves. Under the deep roofs only the posts stand in the way.</summary>
    private static IEnumerable<OutpostSolid> Built()
    {
        // The lander is drawn in at both ends: there it is not as deep as where its bay is.
        var lander = Plot("weigh").On;
        yield return new("weigh", new(lander.WestCm + 60, lander.SouthCm, lander.EastCm - 60, lander.NorthCm), Roofs.First(r => r.Of == "weigh").EavesCm);
        yield return new("weigh", new(lander.WestCm, lander.SouthCm + 45, lander.EastCm, lander.NorthCm - 45), Roofs.First(r => r.Of == "weigh").EavesCm);
        foreach (var plot in Plots.Where(p => p.Sort is OutpostSort.Depot or OutpostSort.BunkHouse or OutpostSort.Shed))
        {
            yield return new(plot.Key, plot.On, Roofs.First(r => r.Of == plot.Key).EavesCm);
        }

        foreach (var x in WeighPosts)
        {
            yield return new("weigh", Round(x, 1_190, 14), 260);
        }

        foreach (var z in DepotPosts)
        {
            yield return new("depot", new(-1_400, z - 22, -1_350, z + 22), 270);
        }

        // The counter stands before the wall, on it the drum that ore is tried in, and the scale beside it.
        yield return new("counter", new(-690, 1_590, -310, 1_660), 108);
        yield return new("counter", new(-437, 1_628, -363, 1_660), 170);
        yield return new("scale", new(-270, 1_560, -190, 1_640), 135);
        // The mast's drum, and what stands on it round its foot.
        yield return new("mast", new(-1_818, 1_055, -1_662, 1_195), 1_000);
        foreach (var solid in Drum("mast", -1_750, 1_120, 106, 55))
        {
            yield return solid;
        }

        // The board stands across the way in, from one post to the other: one reads it from the yard as from the gate.
        yield return new("board", new(3_168, -1_732, 3_192, -1_708), 565);
        yield return new("board", new(3_168, -1_292, 3_192, -1_268), 565);
        yield return new("board", new(3_165, -1_732, 3_195, -1_268), 226);
        yield return new("gate", new(5_320, -2_100, 5_480, -2_020), 340);
        yield return new("gate", new(5_320, -2_780, 5_480, -2_640), 340);
        // The bank: its mouth between two cheeks, the bell behind that, and the low ring with fins that it stands in.
        yield return new("bank", new(BankXCm - 105, 2_900, BankXCm + 105, 3_100), 250);
        foreach (var solid in Drum("bank", BankXCm, BankZCm, 200, 340).Concat(Drum("bank", BankXCm, BankZCm, 270, 95)))
        {
            yield return solid;
        }
    }

    /// <summary>Something round, as five rectangles that lie over each other: nowhere more than a hand's breadth outside it.</summary>
    private static IEnumerable<OutpostSolid> Drum(string of, int xCm, int zCm, int radiusCm, int highCm)
    {
        foreach (var (east, north) in new[] { (1.0, 0.25), (0.9, 0.44), (0.71, 0.71), (0.44, 0.9), (0.25, 1.0) })
        {
            var (wide, deep) = ((int)Math.Round(east * radiusCm), (int)Math.Round(north * radiusCm));
            yield return new(of, new(xCm - wide, zCm - deep, xCm + wide, zCm + deep), highCm);
        }
    }

    private static IEnumerable<OutpostSolid> Walls()
    {
        foreach (var (fromX, fromZ, toX, toZ, high) in WindWalls)
        {
            // Straight on, a piece is a metre long and lies a centimetre over the next, for the line where two only touch is inside neither; aslant they
            // are squares, less broad, and so close that no one gets through between two.
            var isStraight = fromX == toX;
            var length = Math.Sqrt(Math.Pow(toX - fromX, 2) + Math.Pow(toZ - fromZ, 2));
            var pieces = (int)Math.Ceiling(length / (isStraight ? 100 : 25));
            var (wide, deep) = isStraight ? (WallHalfCm, (int)Math.Ceiling(length / pieces / 2) + 1) : (WallHalfCm - 5, WallHalfCm - 5);
            for (var i = 0; i < pieces; i++)
            {
                var (x, z) = ((int)Math.Round(fromX + ((toX - fromX) * (i + 0.5) / pieces)), (int)Math.Round(fromZ + ((toZ - fromZ) * (i + 0.5) / pieces)));
                yield return new("wall", new(x - wide, z - deep, x + wide, z + deep), high);
            }
        }
    }

    /// <summary>
    /// What has been put down and stays: benches, stacks, tanks. Crates that belong to somebody are the rules' own and not here. What hangs on a short wall goes
    /// 25 cm into it: a step may cut a corner (<see cref="StepCheck.CornerCm"/>), and where two only touch it would cut one of each and go through between them.
    /// </summary>
    private static IEnumerable<OutpostSolid> Things() =>
    [
        // One goes under the stair where it is high, between the two posts of its landing.
        new("stair", new(190, -3_085, 300, -2_870), 300), new("stair", new(193, -2_777, 209, -2_761), 300), new("stair", new(193, -2_644, 209, -2_628), 300),
        new("bench", new(2_860, -1_205, 3_030, -1_155), 46),
        new("bench-weigh", new(-1_180, 1_600, -980, 1_650), 46),
        new("stack", new(-1_590, 120, -1_450, 370), 95),
        new("stack", new(-1_590, -120, -1_450, 70), 65),
        new("tank", new(-2_040, 900, -1_900, 1_000), 150),
        new("peat", new(1_570, -3_000, 1_690, -2_420), 130),
        new("firewood", new(1_110, 1_500, 1_200, 2_300), 120),
        // The sled stands a little aslant: its middle, its two ends, and its low bow.
        new("sled", new(3_170, 620, 3_410, 900), 165), new("sled", new(3_148, 608, 3_408, 720), 165), new("sled", new(3_175, 820, 3_440, 992), 165), new("sled-bow", new(3_155, 470, 3_382, 612), 55), new("sled-bow", new(3_205, 425, 3_330, 475), 45),
        new("hut", new(2_190, 330, 2_440, 940), 270),
        new("drums", new(2_010, 1_492, 2_150, 1_713), 95),
        new("weighed", new(-1_310, 1_595, -1_170, 1_660), 65),
        new("weighed", new(80, 1_590, 230, 1_660), 140),
        new("stored", new(-1_760, -1_530, -1_705, -1_455), 65),
        new("stored", new(-1_760, -1_140, -1_700, -1_045), 70),
        new("stored", new(-1_760, -2_685, -1_685, -2_535), 90),
        new("stored", new(-1_760, -2_590, -1_733, -2_510), 195),
        new("flue", new(-2_522, 825, -2_458, 882), 285),
        new("locker-door", new(-1_760, -1_995, -1_680, -1_965), 215),
        new("block", new(1_150, 2_348, 1_182, 2_380), 55),
        new("bin", new(-1_740, -1_020, -1_600, -920), 120),
        new("cart", new(1_290, 2_940, 1_370, 3_070), 100),
        new("signpost", new(2_100, -630, 2_120, -610), 395),
        // On the walls: bottles against fire, and the bench with what hangs over it.
        new("bottles", new(525, -2_350, 622, -2_312), 165),
        new("bottles", new(-1_760, -2_788, -1_728, -2_753), 160),
        new("bottles", new(1_925, 1_867, 1_985, 1_998), 170),
        new("bench-south", new(1_185, -2_350, 1_312, -2_306), 115),
    ];

    private static OutpostArea Round(int xCm, int zCm, int cm) => new(xCm - cm, zCm - cm, xCm + cm, zCm + cm);
}
