using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// Where a thing lies in the bag: the client's own, by the law that the server counts by.
public class BagSlotsTests
{
    private readonly BagSlots slots = new();

    private static ThingCarried Tool(int id) => new(id, GearThings.TestTool, GearPlace.None);

    private static ThingCarried Torch(int id) => new(id, GearThings.CuttingTorch, GearPlace.None);

    private static ThingCarried Suit(int id) => new(id, GearThings.TestSuit, GearPlace.None);

    private static ThingCarried Pack(int id) => new(id, CellThings.Pack, GearPlace.None);

    private static ThingCarried[] Packs(int count) => [.. Enumerable.Range(1, count).Select(Pack)];

    private static ThingCarried[] Tools(int count) => [.. Enumerable.Range(1, count).Select(Tool)];

    private static IEnumerable<int> Indexes(IReadOnlyList<BagSlot> shown) => shown.Select(s => s.Index);

    [Fact]
    public void AThingStaysWhereItWasPutWhenOthersGo()
    {
        _ = slots.Look([Tool(1), Torch(2), Suit(3)], 0);
        Assert.True(slots.Move(1, 15));
        Assert.Equal([0, 2, 15], Indexes(slots.Look([Tool(1), Torch(2), Suit(3)], 0)));
        Assert.Equal([2, 15], Indexes(slots.Look([Torch(2), Suit(3)], 0)));

        // A new one goes in the first free slot.
        var shown = slots.Look([Torch(2), Suit(3), Tool(9)], 0);
        Assert.Equal([0, 2, 15], Indexes(shown));
        Assert.Equal([9, 3, 2], shown.Select(s => Assert.Single(s.Ids)));
        Assert.Equal([ThingKind.Tool, ThingKind.Suit, ThingKind.Torch], shown.Select(s => s.Kind));
    }

    [Fact]
    public void FivePacksLieInOneSlotAndASixthInTheNext()
    {
        Assert.Equal([5, 1], slots.Look(Packs(6), 0).Select(s => s.Ids.Count));

        // One of the five goes, and the sixth fills up after it.
        var left = Assert.Single(slots.Look([.. Packs(6).Where(p => p.Id != 2)], 0));
        Assert.Equal((0, ThingKind.Pack), (left.Index, left.Kind));
        Assert.Equal([1, 3, 4, 5, 6], left.Ids);
    }

    [Fact]
    public void ANewPackGoesOnTheBegunPileWhereverItLies()
    {
        _ = slots.Look([Pack(1), Tool(2)], 0);
        Assert.True(slots.Move(0, 7));
        Assert.Equal([1, 7], Indexes(slots.Look([Pack(1), Tool(2), Pack(3)], 0)));
        Assert.Equal([1, 3], slots.Look([Pack(1), Tool(2), Pack(3)], 0)[1].Ids);
    }

    [Fact]
    public void OreFillsTheBegunPileAndComesOffTheLast()
    {
        var full = slots.Look([], 475);
        Assert.Equal([50, 50, 50, 50, 50, 50, 50, 50, 50, 25], full.Select(s => s.Ore));
        Assert.All(full, s => Assert.True(s is { Kind: null, Ids.Count: 0 }));

        // The begun one lies elsewhere now, and it is still the one that is filled and emptied.
        Assert.True(slots.Move(9, 12));
        Assert.Equal((12, 40), slots.Look([], 490) is [.., var last] ? (last.Index, last.Ore) : default);
        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7, 8], Indexes(slots.Look([], 450)));
        Assert.Equal((9, 1), slots.Look([], 451) is [.., var again] ? (again.Index, again.Ore) : default);
    }

    [Fact]
    public void TwoChangePlaces()
    {
        _ = slots.Look([Tool(1), Pack(2)], 60);
        Assert.True(slots.Move(0, 2));
        Assert.True(slots.Move(1, 3));
        var shown = slots.Look([Tool(1), Pack(2)], 60);
        Assert.Equal([(0, (ThingKind?)null, 50), (1, null, 10), (2, ThingKind.Tool, 0), (3, ThingKind.Pack, 0)], shown.Select(s => (s.Index, s.Kind, s.Ore)));
    }

    [Fact]
    public void NothingMovesFromAnEmptySlotNorPastTheLast()
    {
        _ = slots.Look([Tool(1)], 0);
        Assert.False(slots.Move(1, 0));
        Assert.False(slots.Move(0, 16));
        Assert.False(slots.Move(0, -1));
        Assert.False(slots.Move(0, 0));
        Assert.Equal([0], Indexes(slots.Look([Tool(1)], 0)));
        Assert.True(slots.Move(0, 15));
        Assert.False(slots.Move(0, 1));
    }

    // A bag that was filled before the law was this one keeps all, and shows all.
    [Fact]
    public void MoreThanSixteenAreAllShown()
    {
        Assert.Equal(Enumerable.Range(0, 18), Indexes(slots.Look(Tools(16), 60)));

        // They come home when there is room, the first of them first.
        var shown = slots.Look([.. Tools(16).Where(t => t.Id != 5)], 60);
        Assert.Equal(Enumerable.Range(0, 17), Indexes(shown));
        Assert.Equal((50, 10), (shown[4].Ore, shown[16].Ore));

        // One that lies past the last can be put among the others, and the other then waits in its place.
        Assert.True(slots.Move(16, 0));
        Assert.Equal((10, 1), slots.Look([.. Tools(16).Where(t => t.Id != 5)], 60) is [var first, .., var last] ? (first.Ore, last.Ids[0]) : default);
    }

    [Fact]
    public void ItIsForgottenWithTheBag()
    {
        _ = slots.Look([Tool(1), Torch(2)], 0);
        Assert.True(slots.Move(1, 9));
        _ = slots.Look([Tool(1)], 0);
        Assert.Equal([0, 1], Indexes(slots.Look([Tool(1), Torch(2)], 0)));
    }

    // Whatever comes and goes and is moved: the picture counts as the law does, all is shown once, and nothing moves by itself
    // but what lay past the last slot.
    [Fact]
    public void ItNeverUsesMoreSlotsThanTheLaw()
    {
        var random = new Random(1);
        CrateRecipe[] recipes = [GearThings.TestTool, GearThings.CuttingTorch, GearThings.TestSuit, CellThings.Pack, CellThings.Pack, CellThings.Pack, CellThings.Cassette, CrateRecipe.First];
        List<ThingCarried> inBag = [];
        var (ore, nextId, moved, past) = (0, 1, 0, 0);
        for (var step = 0; step < 2_000; step++)
        {
            var before = Lies(slots.Look(inBag, ore));
            switch (random.Next(5))
            {
                case 0 when inBag.Count < 24:
                    inBag.Add(new(nextId++, recipes[random.Next(recipes.Length)], GearPlace.None));
                    break;
                case 1 when inBag.Count > 0:
                    inBag.RemoveAt(random.Next(inBag.Count));
                    break;
                case 2:
                    ore += random.Next(120);
                    break;
                case 3:
                    ore = Math.Max(0, ore - random.Next(160));
                    break;
                default:
                    var (from, to) = (random.Next(20), random.Next(20));
                    if (slots.Move(from, to))
                    {
                        moved++;
                        before = before.ToDictionary(b => b.Key, b => b.Value == from ? to : b.Value == to ? from : b.Value);
                    }

                    break;
            }

            var shown = slots.Look(inBag, ore);
            Packed[] packed = [.. inBag.Select(t => Packed.Of(t.Recipe))];
            Assert.Equal(Backpack.SlotsUsed(packed, ore), shown.Count);
            Assert.Equal(inBag.Select(t => t.Id).Order(), shown.SelectMany(s => s.Ids).Order());
            Assert.Equal(ore, shown.Sum(s => s.Ore));
            Assert.Equal(Indexes(shown).Distinct().Order(), Indexes(shown));
            Assert.All(shown, s => Assert.True(s.Index < Backpack.Slots || shown.Count > Backpack.Slots, $"step {step}: {s.Index} is past the last, and there is room"));
            Assert.All(shown, s => Assert.All(s.Ids, id => Assert.Equal(s.Kind, CellThings.KindOf(inBag.Single(t => t.Id == id).Recipe))));
            Assert.All(shown.Where(s => s.Kind is { } kind && s.Ids.Count > Backpack.InOneSlot(kind)), _ => Assert.Fail($"step {step}: a pile is too high"));
            foreach (var (id, at) in Lies(shown).Where(l => before.TryGetValue(l.Key, out var was) && was < Backpack.Slots))
            {
                Assert.Equal(before[id], at);
            }

            past = Math.Max(past, shown.Count);
        }

        // The walk went where it was meant to.
        Assert.True(moved > 100 && past > Backpack.Slots, $"{moved} moves, at most {past} slots");

        // Of the single things alone: which of a kind lies in which pile is nobody's matter.
        static Dictionary<int, int> Lies(IReadOnlyList<BagSlot> shown) =>
            shown.Where(s => s.Kind is { } kind && Backpack.InOneSlot(kind) == 1).ToDictionary(s => s.Ids[0], s => s.Index);
    }
}
