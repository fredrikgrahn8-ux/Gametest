namespace Gametest.Logic.Things;

/// <summary>
/// The two things that hold charge: a cell pack and a cassette, each a fixed <see cref="CrateRecipe"/>. The pack is small
/// enough for a hand and weighs a kilogram, and the cassette is ten of them in a casing: the owner's yes of 23 December
/// 2026, in place of the first figures of 20 December 2026 (3.8 kg and 6 l, 11.3 kg and 24 l). The recipe is a hollow box, so
/// the pack's thick wall and high density are what makes it solid.
/// <list type="table">
/// <listheader><term>Figure</term><description>Cell pack / Cassette</description></listheader>
/// <item><term>Recipe (width, depth, height, wall mm, kg/m3, seed)</term><description>62, 34, 88, 16, 5490, 3 / 200, 160, 125, 30, 3560, 4</description></item>
/// <item><term>Weight</term><description>1000 g / 11 000 g</description></item>
/// <item><term>Volume</term><description>186 ml / 4000 ml</description></item>
/// <item><term>Footprint</term><description>21 cm2 / 320 cm2</description></item>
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

    /// <summary>The cell pack's recipe: 62 by 34 by 88 mm, a 16 mm wall, 5490 kg per cubic metre, seed 3.</summary>
    public static CrateRecipe Pack { get; } = new(62, 34, 88, 16, 5490, 3);

    /// <summary>The cassette's recipe: 200 by 160 by 125 mm, a 30 mm wall, 3560 kg per cubic metre, seed 4.</summary>
    public static CrateRecipe Cassette { get; } = new(200, 160, 125, 30, 3560, 4);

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
