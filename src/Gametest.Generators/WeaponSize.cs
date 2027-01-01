using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>
/// The eight numbers that a weapon of any frame is built from: in millimetres, but for the barrel's diameter in tenths of a millimetre
/// and the grip's rake in tenths of a degree, as in <see cref="CarbineRecipe"/>. Unlike a recipe it can be made
/// outside all limits; <see cref="Checked"/> asks whether the parts are made for it, and the frame has its own range within that.
/// </summary>
public sealed record WeaponSize(
    int BarrelMm,
    int BarrelDiameterTenthMm,
    int ReceiverMm,
    int ReceiverHeightMm,
    int StockMm,
    int GripAngleTenthDeg,
    int MagazineMm,
    int SightHeightMm)
{
    private static readonly string[] Names = ["barrel", "barrel's diameter in tenths", "receiver", "receiver's height", "stock", "grip's rake in tenths", "magazine", "sight's height"];

    // What the parts and the joints have been asked to stand: from the carbine's least to the rifle's most, whichever is further.
    private static readonly WeaponSize Shortest = new(280, 160, 220, 50, 200, 80, 60, 30);
    private static readonly WeaponSize Longest = new(700, 270, 300, 80, 330, 250, 240, 70);

    // The same for what has neither stock nor handguard: from the muzzle's joint, which is 60 long, and the tube sight's length up.
    private static readonly WeaponSize ShortestWithout = new(62, 160, 140, 36, 0, 80, 100, 30);
    private static readonly WeaponSize LongestWithout = new(120, 220, 180, 48, 0, 250, 150, 45);

    /// <summary>Refuses a size that the joints and the parts are not made for: see the remarks on <see cref="WeaponFrame"/>.</summary>
    /// <param name="isLong">Whether the weapon has a stock and a handguard. Without them the stock is nought, and all the limits are others.</param>
    /// <exception cref="ArgumentOutOfRangeException">A number is outside; the message names it, and tells from what to what it may be.</exception>
    public WeaponSize Checked(bool isLong = true)
    {
        var (own, least, most) = (Numbers(), (isLong ? Shortest : ShortestWithout).Numbers(), (isLong ? Longest : LongestWithout).Numbers());
        var who = isLong ? "The parts and the joints are made for long weapons: a frame's" : "Without a stock and a handguard a frame's";
        for (var i = 0; i < own.Count; i++)
        {
            if (own[i] < least[i] || own[i] > most[i])
            {
                throw new ArgumentOutOfRangeException(
                    Names[i], own[i], $"{who} {Names[i]} is from {least[i]} to {most[i]}, not {own[i]}.");
            }
        }

        return this;
    }

    /// <summary>The numbers in their order, which is that of <see cref="CarbineBench.Sliders"/>.</summary>
    public IReadOnlyList<int> Numbers() =>
        [BarrelMm, BarrelDiameterTenthMm, ReceiverMm, ReceiverHeightMm, StockMm, GripAngleTenthDeg, MagazineMm, SightHeightMm];

    /// <summary>The size with these numbers, in the order of <see cref="Numbers()"/>.</summary>
    /// <exception cref="ArgumentException">They are not eight.</exception>
    public static WeaponSize Of(IReadOnlyList<int> numbers) => numbers is [var barrel, var diameter, var receiver, var height, var stock, var rake, var magazine, var sight]
        ? new(barrel, diameter, receiver, height, stock, rake, magazine, sight)
        : throw new ArgumentException("A weapon's size is eight numbers.", nameof(numbers));

    /// <summary>A carbine's size: its recipe's numbers.</summary>
    public static WeaponSize Of(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        return new(
            r.BarrelMm, r.BarrelDiameterTenthMm, r.ReceiverMm, r.ReceiverHeightMm, r.StockMm, r.GripAngleTenthDeg, r.MagazineMm, r.SightHeightMm);
    }
}

/// <summary>How small, how large and how usual a frame's weapons are, number by number.</summary>
public sealed record WeaponRange(WeaponSize Least, WeaponSize Usual, WeaponSize Most)
{
    /// <summary>
    /// The size whose every number stands as far between the least, the usual and the most as the recipe's does in the carbine's own
    /// range: so what a recipe or the bench's sliders ask of the carbine can be asked of any frame.
    /// </summary>
    public WeaponSize As(CarbineRecipe recipe) => WeaponSize.Of([.. WeaponSize.Of(recipe).Numbers().Select((value, place) => Stands(place, value))]);

    /// <summary>
    /// The number in the carbine's range that stands where this one does in the frame's own: <see cref="As"/> gives the asked one back. Null when it is outside the frame's range.
    /// </summary>
    /// <param name="place">Which of the numbers, in their order.</param>
    /// <param name="asked">What it is to be on the frame.</param>
    public int? AsOnTheCarbine(int place, int asked)
    {
        var (low, high) = (Carbine.Least.Numbers()[place], Carbine.Most.Numbers()[place]);
        int Here(int value) => Stands(place, value);
        // Every whole number of the frame's is met, since no frame has more of them than the carbine; the nearest to the middle, of those that are.
        return Enumerable.Range(low, high - low + 1).Where(value => Here(value) == asked)
            .OrderBy(value => Math.Abs(value - Carbine.Usual.Numbers()[place])).Select(value => (int?)value).FirstOrDefault();
    }

    private int Stands(int place, int value)
    {
        var (low, middle, high) = (Carbine.Least.Numbers()[place], Carbine.Usual.Numbers()[place], Carbine.Most.Numbers()[place]);
        var (least, usual, most) = (Least.Numbers()[place], Usual.Numbers()[place], Most.Numbers()[place]);
        static double Between(int value, int from, int to, int first, int last) => first + (double)(value - from) * (last - first) / (to - from);
        return (int)Math.Round(
            value < middle ? Between(value, low, middle, least, usual) : Between(value, middle, high, usual, most), MidpointRounding.AwayFromZero);
    }

    /// <summary>The carbine's own range: the bench's sliders, and where they stand at first.</summary>
    public static WeaponRange Carbine { get; } = new(
        WeaponSize.Of([.. CarbineBench.Sliders.Select(s => s.Min)]), WeaponSize.Of(CarbineBench.Middle()), WeaponSize.Of([.. CarbineBench.Sliders.Select(s => s.Max)]));
}
