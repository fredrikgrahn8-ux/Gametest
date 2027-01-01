using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>Which carbines the tests ask the rules of: recipes, choices of parts, and samples of both together.</summary>
internal static class CarbineMixes
{
    /// <summary>Every number of the recipe at one end of its range or the other, in every combination: 256 recipes.</summary>
    public static readonly CarbineRecipe[] Ends = [.. Enumerable.Range(0, 256).Select(bits =>
    {
        int End(int bit, int low, int high) => (bits >> bit & 1) == 0 ? low : high;
        return new CarbineRecipe(
            End(0, 280, 440), End(1, 160, 260), End(2, 220, 300), End(3, 50, 80),
            End(4, 200, 280), End(5, 100, 250), End(6, 120, 240), End(7, 30, 70), seed: 1);
    })];

    /// <summary>The twenty recipes of the owner's list.</summary>
    public static readonly CarbineRecipe[] Listed = [.. Enumerable.Range(0, CarbineFormTests.Roadmap.Length).Select(CarbineFormTests.Recipe)];

    /// <summary>Recipes from inside the ranges, by a seed: neither the owner's list nor the ends.</summary>
    public static readonly CarbineRecipe[] Inner = MakeInner(32);

    /// <summary>Every recipe that a part has to stand: the ends, those of the owner's list and those from inside.</summary>
    public static readonly CarbineRecipe[] Every = [.. Ends, .. Listed, .. Inner];

    /// <summary>
    /// The recipes for what costs too much to ask for every one. A sight is shaped by its height most of all, and is asked at
    /// every height there is, and for a telescope, which is as long as the receiver lets it be, at the lengths inside the ranges too. The others are asked inside the ranges, where nobody has looked, and at sixteen of the ends: every
    /// combination of what shapes a handguard, and of the stock's length with the receiver's height.
    /// </summary>
    public static CarbineRecipe[] ShapesOf(CarbineSlot slot) => slot == CarbineSlot.Sight
        ? [.. Enumerable.Range(30, 41).Select(height => new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, height, seed: 1)), .. Inner]
        : [.. Inner, .. Enumerable.Range(0, 16).Select(bits => Ends[bits | (int.PopCount(bits & 11) & 1) << 4])];

    /// <summary>The library's parts for a slot, the retired too, and last those that only the tests know of.</summary>
    public static CarbinePart[] In(CarbineSlot slot) =>
        [.. CarbineLibrary.All.Concat(CarbinePlainParts.All).Concat(CarbinePlainFeeds.Feeds).Concat(CarbinePlainFeeds.Grips).Distinct().Where(p => p.Slot == slot)];

    /// <summary>The same for a frame: where it says which parts have been tried on it, those and no others.</summary>
    public static CarbinePart[] In(WeaponFrame frame, CarbineSlot slot) => frame.Takes is null ? In(slot) : [.. CarbineLibrary.In(frame, slot)];

    /// <summary>Every choice there is on a frame. It is for one that takes few parts.</summary>
    public static IEnumerable<CarbineParts> EveryOn(WeaponFrame frame) => frame.Slots.Aggregate(
        (IEnumerable<CarbineParts>)[CarbineParts.FirstOf(frame)], (all, slot) => all.SelectMany(parts => In(frame, slot).Select(parts.With)));

    /// <summary>The standard with a part; and a grip that is one piece with the stock on a stock that it can run on into.</summary>
    public static CarbineParts With(CarbinePart part) => (part.Shares.Contains(CarbineSlot.Stock) && part.Slot == CarbineSlot.Grip ? CarbineParts.Stored("stock-wooden") : CarbineLibrary.Standard).With(part);

    /// <summary>
    /// Each part of a slot in the standard, where it can be there; where it cannot, with what it goes with best: the lowest sight and a stock that a grip can run on into.
    /// </summary>
    public static IEnumerable<CarbineParts> Each(CarbineFit fit) =>
        Enum.GetValues<CarbineSlot>().SelectMany(In).SelectMany(part => new[] { CarbineLibrary.Standard, CarbineParts.Stored("stock-wooden") }.Select(with => with.With(part)).Where(p => fit.WhyNot(p) is null).Take(1));

    /// <summary>
    /// Choices of parts in which every two parts of different slots come together at least once: about as many as the square
    /// of the longest list, and not one for each choice there is.
    /// </summary>
    /// <remarks>
    /// With a prime p of places in every list, the choices are the points (a, b) of a square of p by p: the first slot takes
    /// place b, and slot k after it place a + (k - 1) b, round and round. Two slots' places then tell a and b, so that each pair of places comes
    /// just once. A list that is shorter than p starts again from its first.
    /// </remarks>
    public static IEnumerable<CarbineParts> EveryPair()
    {
        var lists = Enum.GetValues<CarbineSlot>().Select(In).ToArray();
        var p = Math.Max(lists.Max(list => list.Length), lists.Length - 1);
        while (Enumerable.Range(2, Math.Max(p - 2, 0)).Any(n => n * n <= p && p % n == 0))
        {
            p++;
        }

        return Enumerable.Range(0, p * p).Select(point =>
        {
            var (a, b) = (point / p, point % p);
            return CarbineParts.Of(lists.Select((list, k) => list[(k == 0 ? b : (a + (k - 1) * b) % p) % list.Length]));
        });
    }

    /// <summary>
    /// The same for a frame in one size, of those that can be: from a choice that cannot be, every two of its parts that can be by themselves are put into the standard.
    /// </summary>
    public static IEnumerable<CarbineParts> EveryPairThatFits(CarbineFit fit) => EveryPair().SelectMany(parts => fit.WhyNot(parts) is null
        ? [parts]
        : parts.All.SelectMany((one, i) => parts.All.Skip(i + 1).Select(other => CarbineLibrary.Standard.With(one).With(other))).Where(two => fit.WhyNot(two) is null)).DistinctBy(p => string.Join(' ', p.Keys));

    /// <summary>
    /// So many choices of parts, taken by a seed. Each slot goes through its parts in turn, from a new order each time round,
    /// so that every part comes as often as any other of its slot.
    /// </summary>
    public static CarbineParts[] Sample(int count, uint seed)
    {
        var next = Numbers(seed);
        var turns = Enum.GetValues<CarbineSlot>().Select(slot =>
        {
            var parts = In(slot);
            var turn = new List<CarbinePart>();
            while (turn.Count < count)
            {
                turn.AddRange(parts.Select(p => (Part: p, Place: next(0, 1 << 20))).OrderBy(p => p.Place).Select(p => p.Part));
            }

            return turn;
        }).ToArray();
        return [.. Enumerable.Range(0, count).Select(i => CarbineParts.Of(turns.Select(t => t[i])))];
    }

    private static CarbineRecipe[] MakeInner(int count)
    {
        var next = Numbers(20261222);
        return [.. Enumerable.Range(0, count).Select(i => new CarbineRecipe(
            next(280, 440), next(160, 260), next(220, 300), next(50, 80), next(200, 280), next(100, 250), next(120, 240), next(30, 70), i))];
    }

    /// <summary>Whole numbers between two others, by a seed. The step is Knuth's, so that they are the same everywhere.</summary>
    private static Func<int, int, int> Numbers(uint state) => (low, high) =>
    {
        state = state * 1664525 + 1013904223;
        return low + (int)((ulong)(state >> 8) * (ulong)(high - low + 1) >> 24);
    };
}
