namespace Gametest.Logic.Things;

/// <summary>
/// The frozen measures of a crate, which come from its recipe alone. Weight, volume and footprint are worked out in
/// integer arithmetic and rounded half away from zero once, to whole grams, millilitres and square centimetres.
/// </summary>
/// <param name="WidthMm">The outer width, as the recipe gives it.</param>
/// <param name="DepthMm">The outer depth, as the recipe gives it.</param>
/// <param name="HeightMm">The outer height, as the recipe gives it.</param>
/// <param name="WeightG">The weight of the walls: outer minus inner volume, times the density.</param>
/// <param name="VolumeMl">The outer volume in millilitres.</param>
/// <param name="FootprintCm2">The ground it covers in square centimetres.</param>
public sealed record CrateMeasures(int WidthMm, int DepthMm, int HeightMm, int WeightG, int VolumeMl, int FootprintCm2)
{
    /// <summary>The measures of a recipe.</summary>
    public static CrateMeasures Of(CrateRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        long w = recipe.WidthMm;
        long d = recipe.DepthMm;
        long h = recipe.HeightMm;
        long wall2 = 2L * recipe.WallMm;
        long outer = w * d * h;
        long inner = (w - wall2) * (d - wall2) * (h - wall2);

        // Grams = cubic millimetres x kg per cubic metre / 1e6; Ml = mm3 / 1e3; Cm2 = mm2 / 1e2.
        int weight = (int)Rounded((outer - inner) * recipe.DensityKgM3, 1_000_000);
        int volume = (int)Rounded(outer, 1_000);
        int footprint = (int)Rounded(w * d, 100);
        return new CrateMeasures(recipe.WidthMm, recipe.DepthMm, recipe.HeightMm, weight, volume, footprint);
    }

    private static long Rounded(long numerator, long divisor) => (numerator + (divisor / 2)) / divisor;
}
