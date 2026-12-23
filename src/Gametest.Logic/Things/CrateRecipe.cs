namespace Gametest.Logic.Things;

/// <summary>
/// A crate's recipe: six numbers. Lengths are in millimetres and the density in kilograms per cubic metre. A number
/// outside its range is refused with the name of its parameter. These are the AI's first figures, not the owner's. The
/// ranges reach down to a cell pack held in one hand and up to its density (<see cref="CellThings"/>, 23 December 2026).
/// </summary>
public sealed record CrateRecipe
{
    /// <summary>Makes a recipe; every number must be inside its range, the limits included, and the wall less than half of each side.</summary>
    public CrateRecipe(int widthMm, int depthMm, int heightMm, int wallMm, int densityKgM3, int seed)
    {
        WidthMm = Checked(widthMm, 30, 1200, nameof(widthMm));
        DepthMm = Checked(depthMm, 30, 1200, nameof(depthMm));
        HeightMm = Checked(heightMm, 80, 1000, nameof(heightMm));
        WallMm = Checked(wallMm, 6, 30, nameof(wallMm));
        DensityKgM3 = Checked(densityKgM3, 300, 6000, nameof(densityKgM3));
        Seed = Checked(seed, 0, int.MaxValue, nameof(seed));

        if (2 * wallMm >= widthMm || 2 * wallMm >= depthMm || 2 * wallMm >= heightMm)
        {
            throw new ArgumentOutOfRangeException(nameof(wallMm), wallMm, "wallMm must be less than half of the width, the depth and the height.");
        }
    }

    /// <summary>A plywood crate: 500 by 350 by 300 mm, a 12 mm wall, 600 kg per cubic metre, seed 1.</summary>
    public static CrateRecipe First { get; } = new(500, 350, 300, 12, 600, 1);

    /// <summary>A heavy crate: 900 by 400 by 180 mm, a 30 mm wall, 900 kg per cubic metre, seed 2; 27 475 g, the AI's first figures.</summary>
    public static CrateRecipe Heavy { get; } = new(900, 400, 180, 30, 900, 2);

    /// <summary>The outer width in millimetres, 30 to 1200.</summary>
    public int WidthMm { get; }

    /// <summary>The outer depth in millimetres, 30 to 1200.</summary>
    public int DepthMm { get; }

    /// <summary>The outer height in millimetres, 80 to 1000.</summary>
    public int HeightMm { get; }

    /// <summary>The wall's thickness in millimetres, 6 to 30 and less than half of each side.</summary>
    public int WallMm { get; }

    /// <summary>The material's density in kilograms per cubic metre, 300 to 6000.</summary>
    public int DensityKgM3 { get; }

    /// <summary>The seed for anything the recipe leaves to chance, 0 or more.</summary>
    public int Seed { get; }

    private static int Checked(int value, int low, int high, string name)
    {
        if (value < low || value > high)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be from {low} to {high}.");
        }

        return value;
    }
}
