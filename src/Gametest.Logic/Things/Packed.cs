namespace Gametest.Logic.Things;

/// <summary>A thing as the backpack counts it. Its size is not asked: the kind says how many lie in one slot.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="WeightG">Its weight in grams.</param>
public readonly record struct Packed(ThingKind Kind, int WeightG)
{
    /// <summary>The thing that a recipe makes.</summary>
    /// <param name="recipe">The recipe.</param>
    /// <returns>Its kind and its weight.</returns>
    public static Packed Of(CrateRecipe recipe) => new(CellThings.KindOf(recipe), CrateMeasures.Of(recipe).WeightG);
}
