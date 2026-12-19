namespace Gametest.Logic;

/// <summary>
/// The carbine's recipe: eight numbers and a seed. Lengths are in millimetres, the barrel diameter in tenths of a
/// millimetre and the grip angle in tenths of a degree. A number outside its range is refused with the name the
/// owner's recipe list gives its column, such as <c>barrel_cm</c>.
/// </summary>
public sealed record CarbineRecipe
{
    /// <summary>Makes a recipe; every number must be inside its range, the limits included.</summary>
    public CarbineRecipe(
        int barrelMm,
        int barrelDiameterTenthMm,
        int receiverMm,
        int receiverHeightMm,
        int stockMm,
        int gripAngleTenthDeg,
        int magazineMm,
        int sightHeightMm,
        int seed)
    {
        BarrelMm = Checked(barrelMm, 280, 440, "barrel_cm");
        BarrelDiameterTenthMm = Checked(barrelDiameterTenthMm, 160, 260, "barrel_diameter_mm");
        ReceiverMm = Checked(receiverMm, 220, 300, "receiver_cm");
        ReceiverHeightMm = Checked(receiverHeightMm, 50, 80, "receiver_height_cm");
        StockMm = Checked(stockMm, 200, 280, "stock_cm");
        GripAngleTenthDeg = Checked(gripAngleTenthDeg, 100, 250, "grip_angle_deg");
        MagazineMm = Checked(magazineMm, 120, 240, "magazine_cm");
        SightHeightMm = Checked(sightHeightMm, 30, 70, "sight_height_cm");
        Seed = Checked(seed, 0, int.MaxValue, "seed");
    }

    /// <summary>The barrel's length in millimetres, 280 to 440.</summary>
    public int BarrelMm { get; }

    /// <summary>The barrel's outer diameter in tenths of a millimetre, 160 to 260.</summary>
    public int BarrelDiameterTenthMm { get; }

    /// <summary>The receiver's length in millimetres, 220 to 300.</summary>
    public int ReceiverMm { get; }

    /// <summary>The receiver's height in millimetres, 50 to 80.</summary>
    public int ReceiverHeightMm { get; }

    /// <summary>The stock's length in millimetres, 200 to 280.</summary>
    public int StockMm { get; }

    /// <summary>The grip's rake in tenths of a degree, 100 to 250.</summary>
    public int GripAngleTenthDeg { get; }

    /// <summary>The magazine's length in millimetres, 120 to 240.</summary>
    public int MagazineMm { get; }

    /// <summary>The sight's height above the receiver in millimetres, 30 to 70.</summary>
    public int SightHeightMm { get; }

    /// <summary>The seed for anything the recipe leaves to chance, 0 or more.</summary>
    public int Seed { get; }

    private static int Checked(int value, int low, int high, string name)
    {
        if (value < low || value > high)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be from {low} to {high} in the library's units (mm, tenths of a mm, tenths of a degree).");
        }

        return value;
    }
}
