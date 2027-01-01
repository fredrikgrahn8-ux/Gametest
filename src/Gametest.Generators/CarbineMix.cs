using System.Globalization;
using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>What a carbine is made of beside its measures: a part in each slot, and a finish.</summary>
/// <param name="Parts">The parts.</param>
/// <param name="Finish">The finish.</param>
public sealed record CarbineMix(CarbineParts Parts, CarbineFinish Finish)
{
    /// <summary>What the parts hang on: the carbine's, unless another is named.</summary>
    public WeaponFrame Frame { get; init; } = CarbineTarget.Frame;

    /// <summary>What a mix is called that is not one of the examples.</summary>
    public const string OwnName = "own mix";

    /// <summary>The example that it is, or null when it is a mix of one's own.</summary>
    public CarbineExample? Example =>
        CarbineLibrary.KnownExamples.FirstOrDefault(e => e.Frame == Frame && e.Finish == Finish && e.Parts.All.SequenceEqual(Parts.All));

    /// <summary>What the example is made of.</summary>
    public static CarbineMix Of(CarbineExample example)
    {
        ArgumentNullException.ThrowIfNull(example);
        return new(example.Parts, example.Finish) { Frame = example.Frame };
    }

    /// <summary>What a weapon is shown as at first: its first example, or, before it has any, the parts that its frame has at first.</summary>
    public static CarbineMix FirstOf(WeaponFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        return CarbineLibrary.ExamplesOf(frame) is [var first, ..] ? Of(first) : new(CarbineParts.FirstOf(frame), CarbineLibrary.Finishes[0]) { Frame = frame };
    }

    /// <summary>Why it cannot be in these measures, in words such as a player reads, or null when it can: see <see cref="CarbineFit"/>.</summary>
    public string? WhyNot(CarbineRecipe recipe) => new CarbineFit(Frame, Frame.Range.As(recipe)).WhyNot(Parts);

    /// <summary>Why a figure that holds with both hands cannot have it, in words, or null when it can.</summary>
    public string? WhyNotInBothHands => Frame.Handling.IsOneHanded ? $"the figure holds with both hands, and the {Frame.Name} is held in one" : null;

    /// <summary>A mix of any parts that are offered and that can be together on a frame in these measures, and any finish.</summary>
    /// <param name="pick">Draws one of so many, from 0.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="recipe">The measures.</param>
    public static CarbineMix Random(Func<int, int> pick, WeaponFrame frame, CarbineRecipe recipe) => Random(pick, frame, recipe, slot => CarbineLibrary.In(frame, slot));

    /// <summary>The same of other parts than the library's.</summary>
    internal static CarbineMix Random(Func<int, int> pick, WeaponFrame frame, CarbineRecipe recipe, Func<CarbineSlot, IReadOnlyList<CarbinePart>> offered)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ArgumentNullException.ThrowIfNull(frame);
        var fit = new CarbineFit(frame, frame.Range.As(recipe));
        T One<T>(IReadOnlyList<T> of) => of[pick(of.Count)];
        // Slot by slot, of those that go with what has been drawn; the feed and the grip that a slot has at first go with everything.
        var parts = frame.Slots.Aggregate(
            CarbineParts.FirstOf(frame), (drawn, slot) => drawn.With(One([.. offered(slot).Where(p => fit.WhyNot(drawn.With(p)) is null)])));
        return new(parts, One(CarbineLibrary.Finishes)) { Frame = frame };
    }
}

/// <summary>
/// One short line of text that says how to make what the bench shows again, to write down or to paste in a comment: a name, the
/// frame's key when it is not the carbine's, the parts' and the finish's keys, how used it is, which copy when that is not the first, and those of the bench's sliders that do not stand in the
/// middle, in the shown weapon's own millimetres. Such as <c>heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, feed-box, grip-plain, finish-dark-grey, 0.35, barrel 440</c>. For
/// the whole family it is <c>family: </c> and the examples' names, and then the same.
/// </summary>
/// <param name="Mix">What the carbine is made of; for the family the standard.</param>
/// <param name="Recipe">Its measures.</param>
/// <param name="Condition">How used it is, or null if nothing is said of it.</param>
/// <param name="Copy">Which copy, or null if nothing is said of it: the first.</param>
/// <param name="IsFamily">Whether all the library's examples are meant, side by side.</param>
public sealed record CarbineLine(CarbineMix Mix, CarbineRecipe Recipe, float? Condition, int? Copy, bool IsFamily = false)
{
    private const string FamilyName = "family";
    private const string CopyWord = "copy";

    /// <summary>The line. <see cref="Read"/> gives the same back.</summary>
    public string Write()
    {
        // A family's lengths are the carbine's, since they are asked of all its weapons; else they are the shown weapon's own.
        var range = IsFamily ? WeaponRange.Carbine : Mix.Frame.Range;
        var (own, usual) = (range.As(Recipe).Numbers(), range.Usual.Numbers());
        IEnumerable<string> made = IsFamily ? CarbineLibrary.Examples.Select(e => e.Name) : [.. Mix.Frame == CarbineTarget.Frame ? [] : new[] { Mix.Frame.Key }, .. Mix.Parts.Keys, Mix.Finish.Key];
        var words = made
            .Append(Condition is { } used ? string.Create(CultureInfo.InvariantCulture, $"{used:F2}") : "")
            .Append(Copy is null or 1 ? "" : string.Create(CultureInfo.InvariantCulture, $"{CopyWord} {Copy}"))
            .Concat(CarbineBench.Sliders.Select((slider, i) => own[i] == usual[i] ? "" : Length(slider, own[i])));
        return $"{(IsFamily ? FamilyName : Mix.Example?.Name ?? CarbineMix.OwnName)}: {string.Join(", ", words.Where(w => w.Length > 0))}";
        static string Length(BenchSlider slider, int value) => string.Create(CultureInfo.InvariantCulture, $"{slider.Key} {value / (decimal)slider.Scale:0.#}");
    }

    /// <summary>
    /// Reads a line. After the name the words may come in any order, and a finish may be told by its name too, as lines once were
    /// written. An example's name is that example, and what follows changes it. Without an example the parts that are not
    /// told are what the frame has at first, but at least one must be told, or the frame, and all of them after a name that is not known, but for the feed and the grip: older
    /// lines have neither.
    /// </summary>
    /// <exception cref="FormatException">It does not say which carbine it is, something in it cannot be understood, or its parts cannot be together.</exception>
    public static CarbineLine Read(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var (name, words) = Split(line.Trim(' ', '\t', '\r', '\n', '`', '"', '\''));
        var read = new Words(line);
        if (name == FamilyName)
        {
            foreach (var word in words.Where(word => CarbineLibrary.Examples.All(e => e.Name != word)))
            {
                read.TakeUse(word);
            }

            return new(CarbineMix.Of(CarbineLibrary.Examples[0]), read.RecipeFor(WeaponRange.Carbine), read.Condition, read.Copy, IsFamily: true);
        }

        foreach (var word in words)
        {
            read.Take(word);
        }

        var mix = MixOf(line, name, read);
        // A length of what is not there is no length, whatever number it is.
        if (read.Tells(CarbineBench.StockKey) && !mix.Parts.Has(CarbineSlot.Stock))
        {
            throw new FormatException($"'{line}' cannot be made: {mix.Parts.HasNo(CarbineSlot.Stock)}");
        }

        var recipe = read.RecipeFor(mix.Frame.Range);
        return mix.WhyNot(recipe) is { } why
            ? throw new FormatException($"'{line}' cannot be made: {why}")
            : new(mix, recipe, read.Condition, read.Copy);
    }

    /// <summary>The name that a line begins with, or nothing, and the words after it.</summary>
    private static (string Name, List<string> Words) Split(string text)
    {
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var words = text[(colon + 1)..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        if (colon >= 0)
        {
            return (text[..colon].Trim(), words);
        }

        // An example's name, or the family's, needs no colon.
        return words is [var first, ..] && (first == FamilyName || Named(first) is not null) ? (first, words[1..]) : ("", words);
    }

    /// <summary>What a line's words come to: the example that it names, changed by what it tells, or the frame's own first parts.</summary>
    private static CarbineMix MixOf(string line, string name, Words read)
    {
        var example = Named(name);
        var frame = read.Frame ?? example?.Frame ?? CarbineTarget.Frame;
        // A line from before there was a choice of feed and grip has neither, and tells all there was to tell.
        var tellsAll = frame.Slots.All(slot => slot is CarbineSlot.Feed or CarbineSlot.Grip || read.Parts.Any(p => p.Slot == slot));
        if (example is null && name.Length > 0 && !tellsAll)
        {
            throw new FormatException($"'{name}' is no example, and '{line}' does not tell all its parts");
        }

        if (example is null && read.Parts.Count == 0 && read.Frame is null)
        {
            throw new FormatException($"'{line}' names no example and no part");
        }

        // The example's own parts, but for those that are told; without one, the default ones. The examples have got feeds and grips since, but an older line that told all there was still means what it did. There is none of what
        // has no stock: it came later.
        var isOlder = tellsAll && frame.Slots.Contains(CarbineSlot.Stock) && !read.Parts.Any(p => p.Slot is CarbineSlot.Feed or CarbineSlot.Grip);
        var first = isOlder || example is null ? CarbineParts.FirstOf(frame) : example.Parts;
        if (read.Parts.FirstOrDefault(p => !first.Has(p.Slot)) is { } nowhere)
        {
            throw new FormatException($"'{line}' cannot be made: {first.HasNo(nowhere.Slot)}");
        }

        return new CarbineMix(read.Parts.Aggregate(first, (all, part) => all.With(part)), read.Finish ?? example?.Finish ?? CarbineLibrary.Finishes[0])
        {
            Frame = frame,
        };
    }

    private static CarbineExample? Named(string name) => CarbineLibrary.KnownExamples.FirstOrDefault(e => e.Name == name);

    /// <summary>What the words of a line have told so far, each thing once.</summary>
    private sealed class Words(string line)
    {
        private readonly Dictionary<string, string> lengths = [];

        public List<CarbinePart> Parts { get; } = [];

        public CarbineFinish? Finish { get; private set; }

        public WeaponFrame? Frame { get; private set; }

        public float? Condition { get; private set; }

        public int? Copy { get; private set; }

        /// <summary>A part, a frame, a finish, or what <see cref="TakeUse"/> takes.</summary>
        public void Take(string word)
        {
            if (CarbineLibrary.KnownParts.FirstOrDefault(p => p.Key == word) is { } part)
            {
                Once(Parts.All(p => p.Slot != part.Slot), word);
                Parts.Add(part);
            }
            else if (CarbineLibrary.KnownFrames.FirstOrDefault(f => f.Key == word) is { } frame)
            {
                Once(Frame is null, word);
                Frame = frame;
            }
            else if (CarbineLibrary.AllFinishes.FirstOrDefault(f => f.Key == word || f.Name == word) is { } known)
            {
                Once(Finish is null, word);
                Finish = known;
            }
            else
            {
                TakeUse(word);
            }
        }

        /// <summary>How used it is, which copy, or a length.</summary>
        public void TakeUse(string word)
        {
            var (first, rest) = word.Split(' ', 2, StringSplitOptions.TrimEntries) is [var a, var b] ? (a, b) : (word, "");
            if (rest.Length > 0 && first == CopyWord && ushort.TryParse(rest, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                Once(Copy is null, word);
                Copy = number;
            }
            else if (rest.Length > 0 && CarbineBench.Sliders.FirstOrDefault(s => s.Key == first) is { } slider)
            {
                Once(lengths.TryAdd(slider.Key, rest), word);
            }
            else if (rest.Length == 0 && decimal.TryParse(word, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var used) && used is >= 0 and <= 1)
            {
                if (Condition is not null)
                {
                    throw new FormatException($"'{line}' has two numbers for how used it is; is it a decimal comma? It is written with a point, such as 0.65");
                }

                Condition = (float)used;
            }
            else
            {
                throw new FormatException($"'{word}' in '{line}' is no frame, part, finish, copy, length or condition from 0 to 1. A decimal has a point, such as 0.65");
            }
        }

        /// <summary>Whether a length is told.</summary>
        public bool Tells(string slider) => lengths.ContainsKey(slider);

        /// <summary>The recipe that asks these lengths of a frame of this range; what is not told is as usual. It is known only when the whole line is read which frame it is.</summary>
        public CarbineRecipe RecipeFor(WeaponRange range)
        {
            var recipe = CarbineBench.Middle();
            foreach (var (place, slider) in CarbineBench.Sliders.Index().Where(s => lengths.ContainsKey(s.Item.Key)))
            {
                recipe = CarbineBench.With(recipe, slider.Key, Value(range, place, slider, lengths[slider.Key]));
            }

            return recipe;
        }

        private int Value(WeaponRange range, int place, BenchSlider slider, string text) =>
            decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            && value * slider.Scale is var asked && asked == decimal.Truncate(asked) && Math.Abs(asked) < int.MaxValue && range.AsOnTheCarbine(place, (int)asked) is { } known
                ? known
                : throw new FormatException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{slider.Label} in '{line}' is from {range.Least.Numbers()[place] / (decimal)slider.Scale:0.#} to {range.Most.Numbers()[place] / (decimal)slider.Scale:0.#} {slider.Unit}, not {text}"));

        private void Once(bool isFirst, string word)
        {
            if (!isFirst)
            {
                throw new FormatException($"'{word}' in '{line}' tells again what was told before it");
            }
        }
    }
}
