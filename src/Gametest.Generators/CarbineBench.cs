using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>One slider of the test bench: a recipe number the owner can move.</summary>
/// <param name="Key">The slider's key, such as <c>barrel-diameter</c>.</param>
/// <param name="Label">The owner's words for the number, such as "barrel diameter".</param>
/// <param name="Min">The lowest value, in the recipe's units.</param>
/// <param name="Max">The highest value, in the recipe's units.</param>
/// <param name="Scale">How many recipe units make one shown unit: 10 for tenths, otherwise 1.</param>
/// <param name="Unit">The shown unit, such as "mm" or "deg".</param>
public sealed record BenchSlider(string Key, string Label, int Min, int Max, int Scale, string Unit);

/// <summary>
/// What the carbine test bench decides without the engine: the sliders and their ranges, the middle recipe, one
/// slider's change, the four go-on forms, a hundred seeded random recipes, the list of recipes and the grid.
/// </summary>
public static class CarbineBench
{
    /// <summary>How many carbines "Random" stands side by side.</summary>
    public const int RandomCount = 100;

    // The slider that is only a stock's.
    internal const string StockKey = "stock";
    private const string MagazineKey = "magazine";
    private const string SightKey = "sight-height";

    /// <summary>The eight sliders in the recipe's order; ranges are the recipe's own, in its units.</summary>
    public static IReadOnlyList<BenchSlider> Sliders { get; } =
    [
        new("barrel", "barrel length", 280, 440, 1, "mm"),
        new("barrel-diameter", "barrel diameter", 160, 260, 10, "mm"),
        new("receiver", "receiver length", 220, 300, 1, "mm"),
        new("receiver-height", "receiver height", 50, 80, 1, "mm"),
        new(StockKey, "stock length", 200, 280, 1, "mm"),
        new("grip-angle", "grip angle", 100, 250, 10, "deg"),
        new(MagazineKey, "magazine length", 120, 240, 1, "mm"),
        new(SightKey, "sight height", 30, 70, 1, "mm"),
    ];

    /// <summary>The sliders of any frame's weapon: the same eight, in its own range.</summary>
    public static IReadOnlyList<BenchSlider> SlidersOf(WeaponRange range)
    {
        ArgumentNullException.ThrowIfNull(range);
        var (least, most) = (range.Least.Numbers(), range.Most.Numbers());
        return [.. Sliders.Select((slider, place) => slider with { Min = least[place], Max = most[place] })];
    }

    /// <summary>Whether a weapon of this frame has what the slider is about: the stock's length is none of a weapon without a stock.</summary>
    public static bool IsFor(BenchSlider slider, WeaponFrame frame)
    {
        ArgumentNullException.ThrowIfNull(slider);
        ArgumentNullException.ThrowIfNull(frame);
        return slider.Key != StockKey || frame.Slots.Contains(CarbineSlot.Stock);
    }

    /// <summary>The part that is as it is whatever a slider says, so that there is nothing to move: a feed of one length, or a sight with a line of its own. Null where the slider is heard.</summary>
    public static CarbinePart? FixedBy(BenchSlider slider, CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(slider);
        ArgumentNullException.ThrowIfNull(parts);
        return slider.Key switch
        {
            MagazineKey when parts.Feeding.KeepsItsLength => parts[CarbineSlot.Feed],
            SightKey when parts[CarbineSlot.Sight].LowLine is not null => parts[CarbineSlot.Sight],
            _ => null,
        };
    }

    /// <summary>Whether the sliders are about the same with one weapon's parts as with another's.</summary>
    public static bool IsTheSame(CarbineParts one, CarbineParts other) => Sliders.All(slider => FixedBy(slider, one) == FixedBy(slider, other));

    /// <summary>
    /// The recipe with one number set to what it is to be on a weapon of this range: <see cref="WeaponRange.As"/> gives the asked number back.
    /// </summary>
    /// <param name="r">The recipe.</param>
    /// <param name="range">The weapon's range.</param>
    /// <param name="place">Which of <see cref="Sliders"/>.</param>
    /// <param name="own">The weapon's own number.</param>
    /// <exception cref="ArgumentOutOfRangeException">The weapon has no such number.</exception>
    public static CarbineRecipe With(CarbineRecipe r, WeaponRange range, int place, int own)
    {
        ArgumentNullException.ThrowIfNull(range);
        return With(r, Sliders[place].Key, range.AsOnTheCarbine(place, own) ?? throw new ArgumentOutOfRangeException(nameof(own), own, $"There is no {Sliders[place].Label} of {own}."));
    }

    /// <summary>The four go-on forms with the trial letters the owner answered with, c1 first.</summary>
    public static IReadOnlyList<(string Label, CarbineStyle Style)> Styles { get; } =
    [
        ("F (c1)", Named("c1")),
        ("G (c2)", Named("c2")),
        ("I (c4)", Named("c4")),
        ("J (c5)", Named("c5")),
    ];

    /// <summary>The index in <see cref="Styles"/> of the chosen form, where the picker starts.</summary>
    public static int StartStyleIndex { get; } = IndexOfChosen();

    /// <summary>The recipe with every slider at the midpoint of its range and seed 0.</summary>
    public static CarbineRecipe Middle() => new(360, 210, 260, 65, 240, 175, 180, 50, 0);

    /// <summary>The value of one slider in the recipe's units; an unknown key is an <see cref="ArgumentException"/>.</summary>
    public static int ValueOf(CarbineRecipe r, string key)
    {
        ArgumentNullException.ThrowIfNull(r);
        return key switch
        {
            "barrel" => r.BarrelMm,
            "barrel-diameter" => r.BarrelDiameterTenthMm,
            "receiver" => r.ReceiverMm,
            "receiver-height" => r.ReceiverHeightMm,
            "stock" => r.StockMm,
            "grip-angle" => r.GripAngleTenthDeg,
            "magazine" => r.MagazineMm,
            "sight-height" => r.SightHeightMm,
            _ => throw UnknownKey(key),
        };
    }

    /// <summary>
    /// The recipe with one slider set to a value in the recipe's units. An unknown key is an
    /// <see cref="ArgumentException"/> naming it; a value outside the range is refused by <see cref="CarbineRecipe"/>.
    /// </summary>
    public static CarbineRecipe With(CarbineRecipe r, string key, int value)
    {
        ArgumentNullException.ThrowIfNull(r);
        return key switch
        {
            "barrel" => Make(r, value, r.BarrelDiameterTenthMm, r.ReceiverMm, r.ReceiverHeightMm, r.StockMm, r.GripAngleTenthDeg, r.MagazineMm, r.SightHeightMm),
            "barrel-diameter" => Make(r, r.BarrelMm, value, r.ReceiverMm, r.ReceiverHeightMm, r.StockMm, r.GripAngleTenthDeg, r.MagazineMm, r.SightHeightMm),
            "receiver" => Make(r, r.BarrelMm, r.BarrelDiameterTenthMm, value, r.ReceiverHeightMm, r.StockMm, r.GripAngleTenthDeg, r.MagazineMm, r.SightHeightMm),
            "receiver-height" => Make(r, r.BarrelMm, r.BarrelDiameterTenthMm, r.ReceiverMm, value, r.StockMm, r.GripAngleTenthDeg, r.MagazineMm, r.SightHeightMm),
            "stock" => Make(r, r.BarrelMm, r.BarrelDiameterTenthMm, r.ReceiverMm, r.ReceiverHeightMm, value, r.GripAngleTenthDeg, r.MagazineMm, r.SightHeightMm),
            "grip-angle" => Make(r, r.BarrelMm, r.BarrelDiameterTenthMm, r.ReceiverMm, r.ReceiverHeightMm, r.StockMm, value, r.MagazineMm, r.SightHeightMm),
            "magazine" => Make(r, r.BarrelMm, r.BarrelDiameterTenthMm, r.ReceiverMm, r.ReceiverHeightMm, r.StockMm, r.GripAngleTenthDeg, value, r.SightHeightMm),
            "sight-height" => Make(r, r.BarrelMm, r.BarrelDiameterTenthMm, r.ReceiverMm, r.ReceiverHeightMm, r.StockMm, r.GripAngleTenthDeg, r.MagazineMm, value),
            _ => throw UnknownKey(key),
        };
    }

    /// <summary>
    /// Recipes with every number drawn uniformly, limits included, from its range with a seeded SplitMix64 generator;
    /// the same seed gives the same list, and each recipe's seed field is its index.
    /// </summary>
    public static IReadOnlyList<CarbineRecipe> Random(int seed, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var rng = new SplitMix64((ulong)seed);
        var list = new List<CarbineRecipe>(count);
        for (var i = 0; i < count; i++)
        {
            var v = new int[Sliders.Count];
            for (var k = 0; k < v.Length; k++)
            {
                v[k] = rng.NextInclusive(Sliders[k].Min, Sliders[k].Max);
            }

            list.Add(new CarbineRecipe(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], i));
        }

        return list;
    }

    /// <summary>
    /// A small deterministic generator (SplitMix64) so a seed always gives the same carbines; it is for repeatable
    /// bench lists, not for anything security-relevant.
    /// </summary>
    private sealed class SplitMix64(ulong seed)
    {
        private ulong _state = seed;

        private ulong Next()
        {
            _state += 0x9E3779B97F4A7C15UL;
            var z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        // The modulo bias is below 1e-16 for the ranges used here (at most 161 values), so it is accepted.
        public int NextInclusive(int min, int max) => (int)(Next() % (ulong)(max - min + 1)) + min;
    }

    /// <summary>
    /// Reads the recipe list's text, LF or CRLF (a trailing <c>\r</c> is stripped from each line): the header and
    /// empty lines are skipped, every other line is read with <see cref="CarbineRecipeLine.Parse"/>, whose errors
    /// pass through.
    /// </summary>
    public static IReadOnlyList<(string Name, CarbineRecipe Recipe)> ReadRecipes(string tsvText)
    {
        ArgumentNullException.ThrowIfNull(tsvText);
        var list = new List<(string Name, CarbineRecipe Recipe)>();
        foreach (var raw in tsvText.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line) || CarbineRecipeLine.IsHeader(line))
            {
                continue;
            }

            list.Add(CarbineRecipeLine.Parse(line));
        }

        return list;
    }

    /// <summary>
    /// The centre of a grid cell, row-major with row 0 at the top (positive y), centred on the origin. The grid
    /// holds <paramref name="count"/> cells (a hundred unless said otherwise) in rows of <paramref name="columns"/>.
    /// </summary>
    public static (float X, float Y) GridCentre(int index, int columns, float spacingX, float spacingY, int count = RandomCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        var rows = (count + columns - 1) / columns;
        return (
            (index % columns - ((columns - 1) / 2f)) * spacingX,
            -((index / columns) - ((rows - 1) / 2f)) * spacingY);
    }

    private static CarbineStyle Named(string name) =>
        CarbineStyle.Named(name) ?? throw new InvalidOperationException($"No carbine style named {name}.");

    private static ArgumentException UnknownKey(string key) =>
        new($"Unknown bench slider '{key}'.", nameof(key));

    private static CarbineRecipe Make(CarbineRecipe r, int a, int b, int c, int d, int e, int f, int g, int h) =>
        new(a, b, c, d, e, f, g, h, r.Seed);

    private static int IndexOfChosen()
    {
        for (var i = 0; i < Styles.Count; i++)
        {
            if (Styles[i].Style == CarbineStyle.Chosen)
            {
                return i;
            }
        }

        throw new InvalidOperationException("the chosen form is not among the bench's forms");
    }
}
