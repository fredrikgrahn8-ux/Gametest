using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A stock that is set to the shooter, and has no more in it than that takes: a slim beam, and from it a strut down to the butt, with daylight between. The cheek
/// lies on a piece on two pillars, and the butt is drawn out on two rods; a wheel, large enough for a glove, locks each.
/// </summary>
internal static class CarbinePreciseStock
{
    // The beam's middle under the bore, and half its height.
    private const double Low = 8;
    private const double Half = 8.5;

    // Ahead of the butt's rear end: the butt plate's front, and the block that the rods go into.
    private const double Plate = 21;
    private const double Block = 37;
    private const double Rod = 4.2;

    /// <summary>The library's entry. It does without the spine.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Stock("stock-precise", "precise stock", Build, Wears);

    private static double Toe(CarbineLayout m) => -m.Top - 32;

    // The block's length, and half a collar's.
    private const double BlockLong = 13;
    private const double Collar = 9.5;

    /// <summary>The pillars, as parts of the length; but on a short stock the rear one stays ahead of the block.</summary>
    private static (double Front, double Rear) Pillars(CarbineLayout m) =>
        (-0.5 * m.Stock, Math.Max(-0.73 * m.Stock, Block + BlockLong + Collar + 2 - m.Stock));

    /// <summary>The two rods that the butt slides on, over each other.</summary>
    private static (double Upper, double Lower) Rods(CarbineLayout m) => (-Low, Toe(m) + 11);

    /// <summary>The wheel between the rods, clear of both: as large as leaves it free to turn, and else broader than the block, so that a thumb finds it from either side.</summary>
    private static double ButtWheel(CarbineLayout m) => Math.Min(17, (Rods(m).Upper - Rods(m).Lower) / 2 - Rod - 0.8);


    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (s, top, toe) = (m.Stock, m.Top, Toe(m));
        var (block, plate) = (Block - s, Plate - s);

        // The beam fills the receiver's band, and draws together behind it.
        Section Beam(double x) => new(x, -Low - Half, Half - Low, half: 12, radiusTop: 3.5, radiusBottom: 3.5);
        Section Root(double x, double less) => new(x, -0.34 * m.Height + less, top - 3 - less, half: 18 - less, radiusTop: 5, radiusBottom: 5);
        yield return new("stock beam", Along(1, 1, Beam(block + 2), Beam(-0.22 * s), Root(-20, 2), Root(-6, 0)), Treatment.Painted);
        yield return new("stock strut", Along(1, 1,
            new Section(block + 4, toe + 3, toe + 17, half: 7.5, radiusTop: 2.5, radiusBottom: 2.5),
            new Section(-0.31 * s, -Low - Half - 3, -Low + 4, half: 7.5, radiusTop: 2.5, radiusBottom: 2.5)), Treatment.AnodisedMetal);
        yield return new("stock block", Along(1, 1,
            new Section(block, toe, 6, half: 13.5, radiusTop: 4, radiusBottom: 4), new Section(block + BlockLong, toe, 6, half: 13.5, radiusTop: 4, radiusBottom: 4)), Treatment.AnodisedMetal);

        // The butt on its rods, and between it and the block the wheel that locks it.
        var (upper, lower) = Rods(m);
        yield return new("butt rods", Join([.. new[] { upper, lower }.Select(y =>
            Round(Axis.X, (0, y, 0), 8, (plate - 2, Rod), (block + 4, Rod)))]), Treatment.PolishedSteel);
        yield return new("butt wheel", Wheel(Axis.X, (0, (upper + lower) / 2, 0), ButtWheel(m), plate + 1.2, block + 1), Treatment.BlackAnodisedMetal);
        Section Rear(double x, double less) => new(x, toe - 5 + less, top + 1 - less, half: 17 - less, radiusTop: 6, radiusBottom: 6);
        yield return new("butt plate", Along(1, 1, Rear(plate - 7, 0), Rear(plate, 1.5)), Treatment.AnodisedMetal);
        yield return new("butt pad", Along(2, 2, Rear(-s, 4), Rear(4 - s, 0.8), Rear(plate - 6, 0.8)), Treatment.Rubber);

        // The cheek piece is a cushion, round to the cheek and to the hand under it, on two pillars, each in a collar on the beam. Between it and the beam is daylight.
        var (front, rear) = Pillars(m);
        Section Cheek(double x, double less) => new(
            x, top - 12 + 0.6 * less, top + 5 - less, HalfBottom: 15.5 - 0.6 * less, HalfTop: 16.5 - 0.6 * less, RadiusTop: 9.5 - 0.95 * less, RadiusBottom: 4 - 0.3 * less);
        yield return new("cheek piece", Along(3, 1,
            Cheek(rear - 25, 5.5), Cheek(rear - 19, 1.3), Cheek((front + rear) / 2, 0), Cheek(front + 16, 1), Cheek(front + 24, 5.5)), Treatment.Moulded);
        yield return new("cheek pillars", Join([.. new[] { front, rear }.Select(x =>
            Round(Axis.Y, (x, 0, 0), 8, (-Low, 4.6), (top - 8, 4.6)))]), Treatment.PolishedSteel);
        yield return new("cheek collars", Join([.. new[] { front, rear }.Select(x => Upright(1,
            new(-Low, x, Collar, 13.2, 3), new(4.4, x, Collar - 1, 12.4, 3)))]), Treatment.AnodisedMetal);
        yield return new("cheek wheel", Wheel(Axis.Z, (front, -Low + 1, 0), 11, 12.5, 26), Treatment.BlackAnodisedMetal);
        yield return new("stock bolts", Bolt((rear, -Low + 1), 4, -15.5, 15.5), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (s, top, toe) = (m.Stock, m.Top, Toe(m));
        var (front, rear) = Pillars(m);
        return
        [
            .. CarbineWear.Butt(m, toe - 5, top + 1),
            CarbineWear.Touch("cheek", At(rear - 14, top), At(front + 8, top), 28, 0.9),
            CarbineWear.Touch("cheek wheel", At(front, 1 - Low, 22), At(front, 1 - Low, 26), 15, 0.8),
            CarbineWear.Touch("butt wheel", At(Plate + 9 - s, (toe + 3) / 2, 13), At(Plate + 9 - s, (toe + 3) / 2, -13), 16, 0.8),
            CarbineWear.Knock("stock strut", At(-0.45 * s, -Low - 24), At(Block + 6 - s, toe + 2), 18, 0.4),
            CarbineWear.Rub("left stock", At(-0.8 * s, -Low, -13), At(-24, -Low, -14), 22, 0.5),
            CarbineWear.Dirt("stock block", At(Block + 6 - s, toe + 4), At(Block + 6 - s, 0), 18, 0.7),
            CarbineWear.Dirt("cheek collars", At(rear, 4), At(front, 4), 15, 0.6),
        ];
    }
}
