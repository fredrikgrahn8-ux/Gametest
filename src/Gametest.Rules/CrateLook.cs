using System.Globalization;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;

namespace Gametest.Rules;

/// <summary>How a crate is named on screen.</summary>
public static class CrateLook
{
    private const int GramsPerTenthKilogram = 100;
    private const int TenthsPerKilogram = 10;

    /// <summary>The label of a crate: "crate, 5.8 kg", kilograms to one decimal, rounded half up, in integers.</summary>
    /// <param name="measures">The crate's frozen measures.</param>
    /// <returns>The label.</returns>
    public static string Label(CrateMeasures measures)
    {
        ArgumentNullException.ThrowIfNull(measures);
        var tenths = (measures.WeightG + (GramsPerTenthKilogram / 2)) / GramsPerTenthKilogram;
        var whole = tenths / TenthsPerKilogram;
        var decimalPart = tenths % TenthsPerKilogram;
        return string.Create(CultureInfo.InvariantCulture, $"crate, {whole}.{decimalPart} kg");
    }

    /// <summary>The name of a kind of thing: "crate", "cell pack", "cassette", "breaching tool", "cutting torch" or "test suit".</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The kind is not a thing kind.</exception>
    public static string Name(ThingKind kind) => kind switch
    {
        ThingKind.Crate => "crate",
        ThingKind.Pack => "cell pack",
        ThingKind.Cassette => "cassette",
        ThingKind.Tool => "breaching tool",
        ThingKind.Torch => "cutting torch",
        ThingKind.Suit => "test suit",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "kind is not a thing kind."),
    };

    /// <summary>The label of what lies on the ground: a backpack is told by its name alone, for what lies in it is told to whoever stands there.</summary>
    /// <param name="id">The thing's id.</param>
    /// <param name="recipe">Its recipe.</param>
    /// <returns>"backpack", or as <see cref="Label(CrateRecipe)"/>.</returns>
    public static string Label(int id, CrateRecipe recipe) => Backpacks.Is(id) ? "backpack" : Label(recipe);

    /// <summary>The label of a thing from its recipe: its name and its weight, as <see cref="Label(CrateMeasures)"/>.</summary>
    /// <param name="recipe">The thing's recipe.</param>
    /// <returns>The label, such as "cassette, 11.0 kg".</returns>
    public static string Label(CrateRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var crate = Label(CrateMeasures.Of(recipe));
        return string.Concat(Name(CellThings.KindOf(recipe)), crate.AsSpan("crate".Length));
    }
}
