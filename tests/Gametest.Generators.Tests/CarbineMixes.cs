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

    /// <summary>The library's parts for a slot, and last the one that only the tests know of.</summary>
    public static CarbinePart[] In(CarbineSlot slot) =>
        [.. CarbineLibrary.In(slot), CarbinePlainParts.All.Single(p => p.Slot == slot)];

    /// <summary>Every choice there is of those parts, however many they are.</summary>
    public static IEnumerable<CarbineParts> All() => Enum.GetValues<CarbineSlot>()
        .Aggregate(
            (IEnumerable<CarbinePart[]>)[[]],
            (chosen, slot) => chosen.SelectMany(_ => In(slot), (before, part) => (CarbinePart[])[.. before, part]))
        .Select(parts => CarbineParts.Of(parts));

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
