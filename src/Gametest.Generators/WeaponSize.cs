using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>
/// The eight numbers that a weapon of any frame is built from: in millimetres, but for the barrel's diameter in tenths of a millimetre
/// and the grip's rake in tenths of a degree, as in <see cref="CarbineRecipe"/>. Unlike a recipe it has no limits of its own: those are the frame's.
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
    /// <summary>The numbers in their order.</summary>
    public IReadOnlyList<int> Numbers =>
        [BarrelMm, BarrelDiameterTenthMm, ReceiverMm, ReceiverHeightMm, StockMm, GripAngleTenthDeg, MagazineMm, SightHeightMm];

    /// <summary>The size with these numbers, in the order of <see cref="Numbers"/>.</summary>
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
    public WeaponSize As(CarbineRecipe recipe)
    {
        var asked = WeaponSize.Of(recipe).Numbers;
        var (low, middle, high) = (Carbine.Least.Numbers, Carbine.Usual.Numbers, Carbine.Most.Numbers);
        var (least, usual, most) = (Least.Numbers, Usual.Numbers, Most.Numbers);
        static double Between(int value, int from, int to, int first, int last) => first + (double)(value - from) * (last - first) / (to - from);
        return WeaponSize.Of([.. asked.Select((value, i) => (int)Math.Round(
            value < middle[i]
                ? Between(value, low[i], middle[i], least[i], usual[i])
                : Between(value, middle[i], high[i], usual[i], most[i]),
            MidpointRounding.AwayFromZero))]);
    }

    /// <summary>The carbine's own range: the bench's sliders, and where they stand at first.</summary>
    public static WeaponRange Carbine { get; } = new(
        WeaponSize.Of([.. CarbineBench.Sliders.Select(s => s.Min)]), WeaponSize.Of(CarbineBench.Middle()), WeaponSize.Of([.. CarbineBench.Sliders.Select(s => s.Max)]));
}
