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

    /// <summary>The same so much larger to every side.</summary>
    public OutpostArea Wider(int cm) => new(WestCm - cm, SouthCm - cm, EastCm + cm, NorthCm + cm);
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
        new("board", 3_000, -1_500), new("counter", -500, 1_500), new("locker", -1_500, -2_000), new("gate", 5_400, -2_400), new("bank", 1_500, 3_000),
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
        new("board", OutpostSort.Board, new(2_800, -1_430, 3_250, -1_290), 3_000, -1_500),
        new("gate", OutpostSort.Gate, new(5_320, -2_780, 5_480, -2_020), 5_400, -2_400),
        new("plate", OutpostSort.Plate, new(2_900, 200, 4_300, 1_250), 3_600, -100),
        new("bank", OutpostSort.Bank, new(1_230, 3_100, 1_770, 3_690), 1_500, 3_000),
    ];

    /// <summary>The roofs.</summary>
    public static IReadOnlyList<OutpostRoof> Roofs { get; } =
    [
        new("weigh", new(-1_355, 1_660, 255, 2_575), 370, 900, true),
        new("weigh", new(-1_430, 1_130, 330, 1_660), 302, 426, true),
        new("depot", new(-2_870, -3_010, -1_330, -990), 316, 1_045, false),
        new("bunk-south", new(240, -3_110, 1_560, -2_290), 322, 850, true),
        new("bunk-north", new(1_190, 1_330, 2_010, 2_570), 332, 835, false),
        new("shed", new(-2_710, 90, -1_960, 910), 260, 355, false),
        new("board", new(2_720, -1_610, 3_330, -1_250), 236, 300, true),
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
        new(2_090, -640, 2_130, -80), new(2_090, 280, 2_130, 1_060), new(1_560, -2_300, 1_600, -1_560), new(-1_330, 1_010, -980, 1_045),
    ];

    /// <summary>The posts of the weigh house's deep roof, along its front.</summary>
    internal static int[] WeighPosts { get; } = [-1_330, -930, -170, 230];

    /// <summary>The posts of the depot's, along the lockers.</summary>
    internal static int[] DepotPosts { get; } = [-2_975, -2_470, -1_560, -1_025];

    /// <summary>The middle of the bank's shaft.</summary>
    internal const int BankXCm = 1_500;

    /// <summary>See <see cref="BankXCm"/>.</summary>
    internal const int BankZCm = 3_420;

    /// <summary>All that stops a body.</summary>
    public static IReadOnlyList<OutpostSolid> Solids { get; } = [.. Built(), .. Walls(), .. Terraces.Select(t => new OutpostSolid("terrace", t, TerraceCm + 6)), .. Things()];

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
        foreach (var plot in Plots.Where(p => p.Sort is OutpostSort.WeighHouse or OutpostSort.Depot or OutpostSort.BunkHouse or OutpostSort.Shed))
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

        // The counter stands before the wall, and the scale beside it.
        yield return new("counter", new(-690, 1_590, -310, 1_660), 108);
        yield return new("scale", new(-270, 1_560, -190, 1_640), 135);
        yield return new("mast", Plot("mast").On, 1_000);
        yield return new("board", new(2_800, -1_390, 2_822, -1_300), 236);
        yield return new("board", new(3_228, -1_390, 3_250, -1_300), 236);
        yield return new("board", new(2_822, -1_350, 3_228, -1_320), 210);
        yield return new("gate", new(5_320, -2_100, 5_480, -2_020), 340);
        yield return new("gate", new(5_320, -2_780, 5_480, -2_640), 340);
        // The bank: its mouth between two cheeks, the bell behind that, and the low ring with fins that it stands in.
        yield return new("bank", new(BankXCm - 105, 3_100, BankXCm + 105, 3_300), 250);
        foreach (var solid in Drum("bank", BankXCm, BankZCm, 200, 340).Concat(Drum("bank", BankXCm, BankZCm, 270, 75)))
        {
            yield return solid;
        }
    }

    /// <summary>Something round, as three rectangles that lie over each other: nowhere more than a hand's breadth outside it.</summary>
    private static IEnumerable<OutpostSolid> Drum(string of, int xCm, int zCm, int radiusCm, int highCm)
    {
        var (narrow, square) = ((int)Math.Round(0.38 * radiusCm), (int)Math.Round(0.71 * radiusCm));
        foreach (var (wide, deep) in new[] { (radiusCm, narrow), (square, square), (narrow, radiusCm) })
        {
            yield return new(of, new(xCm - wide, zCm - deep, xCm + wide, zCm + deep), highCm);
        }
    }

    private static IEnumerable<OutpostSolid> Walls()
    {
        foreach (var (fromX, fromZ, toX, toZ, high) in WindWalls)
        {
            var length = Math.Sqrt(Math.Pow(toX - fromX, 2) + Math.Pow(toZ - fromZ, 2));
            var pieces = (int)Math.Ceiling(length / 100);
            for (var i = 0; i < pieces; i++)
            {
                yield return new("wall", Round((int)Math.Round(fromX + ((toX - fromX) * (i + 0.5) / pieces)), (int)Math.Round(fromZ + ((toZ - fromZ) * (i + 0.5) / pieces)), 50), high);
            }
        }
    }

    /// <summary>What has been put down and stays: benches, stacks, tanks. Crates that belong to somebody are the rules' own and not here.</summary>
    private static IEnumerable<OutpostSolid> Things() =>
    [
        new("stair", new(190, -3_120, 300, -2_620), 300),
        new("bench", new(3_290, -1_400, 3_460, -1_350), 46),
        new("bench-weigh", new(-1_180, 1_600, -980, 1_650), 46),
        new("stack", new(-1_590, 120, -1_450, 370), 95),
        new("stack", new(80, -1_780, 220, -1_580), 65),
        new("tank", new(-2_040, 900, -1_900, 1_000), 150),
        new("peat", new(1_570, -3_000, 1_690, -2_420), 130),
        new("firewood", new(1_110, 1_500, 1_200, 2_300), 120),
        new("sled", new(3_150, 500, 3_430, 1_020), 160),
        new("hut", new(2_190, 330, 2_440, 940), 270),
        new("drums", new(2_010, 1_470, 2_150, 1_740), 95),
        new("weighed", new(-1_310, 1_595, -1_170, 1_660), 65),
        new("weighed", new(80, 1_590, 230, 1_660), 140),
        new("stored", new(-1_760, -1_530, -1_705, -1_455), 65),
        new("stored", new(-1_760, -1_140, -1_700, -1_045), 70),
        new("stored", new(-1_760, -2_680, -1_700, -2_520), 35),
        new("compressor", new(-2_640, 30, -2_460, 120), 118),
        new("flue", new(-2_515, 850, -2_465, 920), 460),
        new("locker-door", new(-1_760, -1_985, -1_678, -1_925), 215),
        new("cans", new(-2_050, 370, -1_980, 425), 50),
        new("block", new(1_130, 2_330, 1_200, 2_400), 60),
        new("bin", new(-1_740, -1_020, -1_600, -920), 120),
        new("cart", new(1_790, 3_140, 1_870, 3_270), 100),
    ];

    private static OutpostArea Round(int xCm, int zCm, int cm) => new(xCm - cm, zCm - cm, xCm + cm, zCm + cm);
}
