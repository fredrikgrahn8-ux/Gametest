namespace Gametest.Logic.Things;

/// <summary>
/// The things that go in a place: a test tool, a test suit and a cutting torch, each a fixed <see cref="CrateRecipe"/>. These are
/// the AI's first figures of 20 December 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Test tool / Test suit / Cutting torch</description></listheader>
/// <item><term>Recipe (width, depth, height, wall mm, kg/m3, seed)</term><description>400, 200, 150, 10, 1609, 5 / 500, 300, 300, 20, 600, 6 / 500, 200, 150, 10, 1592, 7</description></item>
/// <item><term>Weight</term><description>5001 g / 8342 g / 5999 g</description></item>
/// <item><term>Volume</term><description>12 000 ml / 45 000 ml / 15 000 ml</description></item>
/// <item><term>Footprint</term><description>800 cm2 / 1500 cm2 / 1000 cm2</description></item>
/// <item><term>Goes in</term><description>the tool hand only / the chest plate only / the tool hand only</description></item>
/// </list>
/// </summary>
public static class GearThings
{
    /// <summary>The test tool's recipe: 400 by 200 by 150 mm, a 10 mm wall, 1609 kg per cubic metre, seed 5.</summary>
    public static CrateRecipe TestTool { get; } = new(400, 200, 150, 10, 1609, 5);

    /// <summary>The test suit's recipe: 500 by 300 by 300 mm, a 20 mm wall, 600 kg per cubic metre, seed 6.</summary>
    public static CrateRecipe TestSuit { get; } = new(500, 300, 300, 20, 600, 6);

    /// <summary>The cutting torch's recipe: 500 by 200 by 150 mm, a 10 mm wall, 1592 kg per cubic metre, seed 7.</summary>
    public static CrateRecipe CuttingTorch { get; } = new(500, 200, 150, 10, 1592, 7);
}
