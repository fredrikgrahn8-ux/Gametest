using Gametest.Logic.Things;

namespace Gametest.Rules.Gui;

/// <summary>A filled slot of the backpack: things of one kind, or ore.</summary>
/// <param name="Index">Which slot, counted from 0; <see cref="Backpack.Slots"/> or more in a backpack that holds too much.</param>
/// <param name="Kind">What lies in it; null for ore.</param>
/// <param name="Ids">The things in it by their ids, in the order they are carried; none for ore.</param>
/// <param name="Ore">The ore in it; 0 for things.</param>
public sealed record BagSlot(int Index, ThingKind? Kind, IReadOnlyList<int> Ids, int Ore);

/// <summary>
/// Where each thing lies in the player's own backpack. How many slots are taken is the law's (<see cref="Backpack"/>), and this
/// takes just as many; which ones is the player's, and nobody else is told: it is neither sent nor saved, and is kept while the
/// match runs, so one who logs out and comes back finds the backpack packed anew. A thing keeps its slot for as long as it is in
/// the backpack. A new one goes on a begun pile of its kind, else in the first free slot. A pile grows and shrinks at the last of
/// its slots, wherever that one has been put; but ore that goes from a slot that is named empties that one (<see cref="OreGoesFrom"/>). Not thread-safe.
/// </summary>
public sealed class BagSlots
{
    // The things that lie one in a slot, by id.
    private readonly Dictionary<int, int> alone = [];

    // The slots of each kind that lies several in one, in the order they were begun: all but the last are full.
    private readonly Dictionary<ThingKind, List<int>> piles = [];

    // The slots of the ore, in the order they were begun, and how much lies in each: any of them can be begun.
    private readonly List<(int Slot, int Ore)> ore = [];

    private IEnumerable<int> Taken => [.. alone.Values, .. piles.Values.SelectMany(p => p), .. ore.Select(o => o.Slot)];

    /// <summary>What lies where now.</summary>
    /// <param name="inBag">The things in the backpack, in the order they are carried; none that is in hand or worn.</param>
    /// <param name="ore">The ore in it, 0 or more.</param>
    /// <returns>The filled slots in their order; more than <see cref="Backpack.Slots"/> of them when there is more than the law lets in.</returns>
    public IReadOnlyList<BagSlot> Look(IReadOnlyList<ThingCarried> inBag, int ore)
    {
        ArgumentNullException.ThrowIfNull(inBag);
        ArgumentOutOfRangeException.ThrowIfNegative(ore);
        var kinds = inBag.GroupBy(t => CellThings.KindOf(t.Recipe)).ToDictionary(k => k.Key, k => k.Select(t => t.Id).ToList());
        var inPiles = kinds.Where(k => Backpack.InOneSlot(k.Key) > 1).ToDictionary();
        var oneByOne = kinds.Where(k => Backpack.InOneSlot(k.Key) == 1).SelectMany(k => k.Value.Select(id => (Id: id, Kind: k.Key))).ToDictionary(t => t.Id, t => t.Kind);

        // First what is gone, so that what comes finds its room; then those that lay past the last slot; then what is new.
        foreach (var id in alone.Keys.Where(id => !oneByOne.ContainsKey(id)).ToList())
        {
            alone.Remove(id);
        }

        foreach (var (kind, slots) in piles)
        {
            Cut(slots, Begun(inPiles.GetValueOrDefault(kind)?.Count ?? 0, Backpack.InOneSlot(kind)));
        }

        FitOre(ore);
        ComeHome();
        foreach (var thing in inBag)
        {
            var kind = CellThings.KindOf(thing.Recipe);
            if (oneByOne.ContainsKey(thing.Id))
            {
                alone.TryAdd(thing.Id, FirstFree());
            }
            else
            {
                Grow(piles.TryGetValue(kind, out var slots) ? slots : piles[kind] = [], Begun(inPiles[kind].Count, Backpack.InOneSlot(kind)));
            }
        }

        for (var comes = ore - this.ore.Sum(o => o.Ore); comes > 0; comes -= Backpack.OreInOneSlot)
        {
            this.ore.Add((FirstFree(), Math.Min(comes, Backpack.OreInOneSlot)));
        }

        return
        [
            .. alone.Select(a => new BagSlot(a.Value, oneByOne[a.Key], [a.Key], 0))
                .Concat(inPiles.SelectMany(k => k.Value.Chunk(Backpack.InOneSlot(k.Key)).Select((ids, i) => new BagSlot(piles[k.Key][i], k.Key, ids, 0))))
                .Concat(this.ore.Select(o => new BagSlot(o.Slot, null, [], o.Ore)))
                .OrderBy(s => s.Index),
        ];
    }

    /// <summary>
    /// Ore has gone from one slot, which the player pointed out: it is that one that has less, or is empty, and the others stay as they are. This is told
    /// before the next <see cref="Look"/>; ore that goes without it comes off the last.
    /// </summary>
    /// <param name="slot">The slot; nothing is done when no ore lies there.</param>
    /// <param name="left">All the ore in the bag now. What has gone beyond what lay in the slot comes off the last.</param>
    public void OreGoesFrom(int slot, int left)
    {
        var at = ore.FindIndex(o => o.Slot == slot);
        var gone = ore.Sum(o => o.Ore) - left;
        if (at >= 0 && gone > 0)
        {
            Holds(at, Math.Max(0, ore[at].Ore - gone));
        }
    }

    /// <summary>Puts what lies in one slot in another; when something lies there the two change places.</summary>
    /// <param name="from">The slot it lies in.</param>
    /// <param name="to">The slot it goes to.</param>
    /// <returns>Whether anything moved: nothing does from an empty slot, to the same one, or to one that the backpack has not.</returns>
    public bool Move(int from, int to)
    {
        if (from == to || to is < 0 or >= Backpack.Slots || !Taken.Contains(from))
        {
            return false;
        }

        Each(slot => slot == from ? to : slot == to ? from : slot);
        return true;
    }

    // What lay past the last slot takes the free ones, the first of it first.
    private void ComeHome()
    {
        foreach (var past in Taken.Where(s => s >= Backpack.Slots).Order().ToList())
        {
            var free = FirstFree();
            if (free < past)
            {
                Each(slot => slot == past ? free : slot);
            }
        }
    }

    private void Each(Func<int, int> to)
    {
        foreach (var id in alone.Keys.ToList())
        {
            alone[id] = to(alone[id]);
        }

        for (var i = 0; i < ore.Count; i++)
        {
            ore[i] = (to(ore[i].Slot), ore[i].Ore);
        }

        foreach (var slots in piles.Values)
        {
            for (var i = 0; i < slots.Count; i++)
            {
                slots[i] = to(slots[i]);
            }
        }
    }

    // Ore that has gone comes off the last, and what has come fills up those that are begun. If they are then more than the law counts for so much
    // ore, which they can be when more than one is begun, those with the least are emptied into the others.
    private void FitOre(int all)
    {
        var comes = all - ore.Sum(o => o.Ore);
        while (comes < 0)
        {
            var goes = Math.Min(-comes, ore[^1].Ore);
            comes += goes;
            Holds(ore.Count - 1, ore[^1].Ore - goes);
        }

        FillUp(comes);
        while (ore.Count > Begun(all, Backpack.OreInOneSlot))
        {
            var least = ore.MinBy(o => o.Ore);
            ore.Remove(least);
            FillUp(least.Ore);
        }
    }

    private void FillUp(int comes)
    {
        for (var i = 0; i < ore.Count && comes > 0; i++)
        {
            var takes = Math.Min(comes, Backpack.OreInOneSlot - ore[i].Ore);
            comes -= takes;
            ore[i] = (ore[i].Slot, ore[i].Ore + takes);
        }
    }

    private void Holds(int at, int amount)
    {
        if (amount > 0)
        {
            ore[at] = (ore[at].Slot, amount);
        }
        else
        {
            ore.RemoveAt(at);
        }
    }

    private void Grow(List<int> slots, int count)
    {
        while (slots.Count < count)
        {
            slots.Add(FirstFree());
        }
    }

    private int FirstFree()
    {
        var taken = Taken.ToHashSet();
        return Enumerable.Range(0, taken.Count + 1).First(s => !taken.Contains(s));
    }

    private static void Cut(List<int> slots, int count) => slots.RemoveRange(Math.Min(count, slots.Count), Math.Max(0, slots.Count - count));

    private static int Begun(int count, int inOneSlot) => (count + inOneSlot - 1) / inOneSlot;
}
