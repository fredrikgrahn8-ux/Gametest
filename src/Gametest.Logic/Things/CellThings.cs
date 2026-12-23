namespace Gametest.Logic.Things;

/// <summary>
/// The two things that hold charge: a cell pack and a cassette, each a fixed <see cref="CrateRecipe"/>. These are the
/// AI's first figures of 20 December 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Cell pack / Cassette</description></listheader>
/// <item><term>Recipe (width, depth, height, wall mm, kg/m3, seed)</term><description>200, 200, 150, 30, 900, 3 / 400, 300, 200, 30, 900, 4</description></item>
/// <item><term>Weight</term><description>3812 g / 11 318 g</description></item>
/// <item><term>Volume</term><description>6000 ml / 24 000 ml</description></item>
/// <item><term>Footprint</term><description>400 cm2 / 1200 cm2</description></item>
/// <item><term>Cells</term><description>1 / 10</description></item>
/// <item><term>Capacity (1 cell = 1 kWh = 1000 Wh)</term><description>1000 Wh / 10 000 Wh</description></item>
/// </list>
/// </summary>
public static class CellThings
{
    /// <summary>The watt-hours in one cell.</summary>
    public const int WhPerCell = 1000;

    /// <summary>The cells in a cell pack.</summary>
    public const int PackCells = 1;

    /// <summary>The cells in a cassette.</summary>
    public const int CassetteCells = 10;

    /// <summary>The cell pack's recipe: 200 by 200 by 150 mm, a 30 mm wall, 900 kg per cubic metre, seed 3.</summary>
    public static CrateRecipe Pack { get; } = new(200, 200, 150, 30, 900, 3);

    /// <summary>The cassette's recipe: 400 by 300 by 200 mm, a 30 mm wall, 900 kg per cubic metre, seed 4.</summary>
    public static CrateRecipe Cassette { get; } = new(400, 300, 200, 30, 900, 4);

    /// <summary>The kind a recipe makes: the pack or the cassette when it equals theirs, a crate otherwise.</summary>
    public static ThingKind KindOf(CrateRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (recipe == Pack)
        {
            return ThingKind.Pack;
        }

        if (recipe == Cassette)
        {
            return ThingKind.Cassette;
        }

        if (recipe == GearThings.TestTool)
        {
            return ThingKind.Tool;
        }

        if (recipe == GearThings.TestSuit)
        {
            return ThingKind.Suit;
        }

        return recipe == GearThings.CuttingTorch ? ThingKind.Torch : ThingKind.Crate;
    }

    /// <summary>Whether a kind is a cell: a pack or a cassette.</summary>
    public static bool IsCell(ThingKind kind) => kind is ThingKind.Pack or ThingKind.Cassette;

    /// <summary>The charge a kind holds when full, in watt-hours; a crate holds none.</summary>
    public static int CapacityWh(ThingKind kind) => kind switch
    {
        ThingKind.Crate or ThingKind.Tool or ThingKind.Suit or ThingKind.Torch => 0,
        ThingKind.Pack => PackCells * WhPerCell,
        ThingKind.Cassette => CassetteCells * WhPerCell,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "kind is not a thing kind."),
    };
}
