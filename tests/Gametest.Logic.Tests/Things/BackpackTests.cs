using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class BackpackTests
{
    private static readonly Packed Small = Packed.Of(new CrateRecipe(100, 100, 100, 6, 300, 1));
    private static readonly Packed Pack = Packed.Of(CellThings.Pack);

    private static Packed[] Many(Packed thing, int count) => [.. Enumerable.Repeat(thing, count)];

    private static Packed Crate(int weightG) => new(ThingKind.Crate, weightG);

    [Fact]
    public void TheLimitsAreThirtyKilogramsAndSixteenSlots()
    {
        Assert.Equal(30_000, Backpack.MaxWeightG);
        Assert.Equal(16, Backpack.Slots);
        Assert.Equal(250, Backpack.OreInOneSlot);
    }

    [Fact]
    public void OnlyPacksLieSeveralInASlot() =>
        Assert.All(Enum.GetValues<ThingKind>(), kind => Assert.Equal(kind == ThingKind.Pack ? 5 : 1, Backpack.InOneSlot(kind)));

    [Fact]
    public void AThingIsPackedByItsKindAndItsWeight()
    {
        Assert.Equal(new Packed(ThingKind.Crate, 96), Small);
        Assert.Equal(new Packed(ThingKind.Pack, 1_000), Pack);
        Assert.Throws<ArgumentNullException>(() => Packed.Of(null!));
    }

    [Fact]
    public void SixteenThingsFitAndASeventeenthHasNoSlot()
    {
        Assert.Equal(BackpackFit.Fits, Backpack.Fits(Many(Small, 15), Small));
        Assert.Equal(BackpackFit.NoSlot, Backpack.Fits(Many(Small, 16), Small));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(30, 6)]
    public void FivePacksAreOneSlotWhateverTheirCharge(int packs, int slots) =>
        Assert.Equal(slots, Backpack.SlotsUsed(Many(Pack, packs), 0));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(250, 1)]
    [InlineData(251, 2)]
    [InlineData(750, 3)]
    public void TwoHundredAndFiftyOreAreOneSlot(int ore, int slots) => Assert.Equal(slots, Backpack.SlotsUsed([], ore));

    // A bag that was within the law with fifty to a slot is so now, and has room for at least as much.
    [Fact]
    public void ABagThatWasFilledByTheOldFigureIsWithinTheLaw()
    {
        foreach (var crates in Enumerable.Range(0, 17))
        {
            var bag = Many(Small, crates);
            foreach (var ore in Enumerable.Range(0, ((16 - crates) * 50) + 1).Where(o => Backpack.WeightG(bag, o) <= Backpack.MaxWeightG))
            {
                var (byWeight, bySlots) = ((Backpack.MaxWeightG - Backpack.WeightG(bag, ore)) / 40, ((16 - crates) * 50) - ore);
                Assert.InRange(Backpack.SlotsUsed(bag, ore), 0, 16);
                Assert.True(Backpack.RoomForOre(bag, ore) >= Math.Min(byWeight, bySlots));
            }
        }
    }

    [Fact]
    public void EachKindIsRoundedUpByItself() =>
        Assert.Equal(3 + 2 + 1 + 2, Backpack.SlotsUsed([Pack, .. Many(Small, 3), .. Many(Pack, 5), Packed.Of(GearThings.TestSuit)], 260));

    [Fact]
    public void AFullBagTakesOneMoreInAPileThatIsBegun()
    {
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([.. Many(Small, 15), Pack], Pack));
        Assert.Equal(230, Backpack.RoomForOre(Many(Small, 15), 20));
        Assert.Equal(BackpackFit.Fits, Backpack.WhyNoMoreOre(Many(Small, 15), 249));
        Assert.Equal(BackpackFit.NoSlot, Backpack.WhyNoMoreOre(Many(Small, 15), 250));
    }

    [Fact]
    public void WhatIsTooHeavyAndHasNoSlotIsTooHeavy()
    {
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits(Many(Small, 16), new Packed(ThingKind.Tool, 30_000)));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.WhyNoMoreOre([Crate(29_000), .. Many(Small, 15)], 0));
    }

    [Fact]
    public void AnEmptyBagHolds750Ore()
    {
        Assert.Equal(750, Backpack.RoomForOre([], 0));
        Assert.Equal((0, BackpackFit.TooHeavy), (Backpack.RoomForOre([], 750), Backpack.WhyNoMoreOre([], 750)));
        Assert.Equal(BackpackFit.Fits, Backpack.WhyNoMoreOre([], 749));
    }

    // One ore more fits exactly when there is room for some, whatever lies in the bag.
    [Fact]
    public void TheRoomAndTheReasonAgree()
    {
        foreach (var crates in Enumerable.Range(0, 19))
        {
            foreach (var ore in new[] { 0, 1, 49, 50, 51, 249, 250, 251, 500, 710, 750, 751, 800 })
            {
                Packed[] bag = [Pack, .. Many(Small, crates)];
                Assert.Equal(Backpack.RoomForOre(bag, ore) > 0, Backpack.WhyNoMoreOre(bag, ore) == BackpackFit.Fits);
            }
        }
    }

    [Fact]
    public void AnOverfullBagTakesNoMore()
    {
        Assert.Equal(0, Backpack.RoomForOre(Many(Small, 18), 0));
        Assert.Equal(0, Backpack.RoomForOre([new Packed(ThingKind.Tool, 11_000)], 500));
        Assert.Equal(BackpackFit.NoSlot, Backpack.Fits([.. Many(Small, 17), Pack], Pack));
    }

    [Fact]
    public void TheMostOreThatCanBeCarriedIsTooHeavy() =>
        Assert.Equal((0, BackpackFit.TooHeavy), (Backpack.RoomForOre([], Ore.MostCarried), Backpack.WhyNoMoreOre([], Ore.MostCarried)));

    [Fact]
    public void LessThanNoOreIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Backpack.SlotsUsed([], -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Backpack.RoomForOre([], -1));
    }

    [Fact]
    public void TheEnumValuesAreFixed()
    {
        Assert.Equal(0, (int)BackpackFit.Fits);
        Assert.Equal(1, (int)BackpackFit.TooHeavy);
        Assert.Equal(2, (int)BackpackFit.NoSlot);
    }

    [Fact]
    public void ExactlyTheWeightLimitFitsAndOneGramMoreIsTooHeavy()
    {
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([Crate(10_000)], Crate(20_000)));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits([Crate(10_000)], Crate(20_001)));
    }

    [Fact]
    public void ThingsAndOreAlreadyCarriedAllCount()
    {
        var carried = new[] { Crate(10_000), Crate(10_000), Crate(5_000) };
        Assert.Equal(BackpackFit.Fits, Backpack.Fits(carried, Crate(1_000), 100));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits(carried, Crate(1_001), 100));
    }

    [Fact]
    public void NothingIsRefused()
    {
        Assert.Throws<ArgumentNullException>("packed", () => Backpack.Fits(null!, Small));
        Assert.Throws<ArgumentNullException>("packed", () => Backpack.SlotsUsed(null!, 0));
        Assert.Throws<ArgumentNullException>("packed", () => Backpack.RoomForOre(null!, 0));
        Assert.Throws<ArgumentNullException>("packed", () => Backpack.WhyNoMoreOre(null!, 0));
    }

    [Fact]
    public void TheHeavyCrateFitsAnEmptyBackpack() =>
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([], Packed.Of(CrateRecipe.Heavy)));

    [Fact]
    public void NothingHeavyFitsBesideTheHeavyCrate() =>
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits([Packed.Of(CrateRecipe.Heavy)], Packed.Of(CrateRecipe.First)));

    [Fact]
    public void FiveFirstCratesFitAndASixthIsTooHeavy()
    {
        var first = Packed.Of(CrateRecipe.First);
        Assert.Equal(BackpackFit.Fits, Backpack.Fits(Many(first, 4), first));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits(Many(first, 5), first));
    }

    [Fact]
    public void TheWeightOfNothingIsZero() => Assert.Equal(0, Backpack.WeightG([]));

    [Fact]
    public void TheWeightIsTheSumOfTheWeights()
    {
        var first = CrateMeasures.Of(CrateRecipe.First);
        Assert.Equal(11_606, Backpack.WeightG([first, first]));
    }

    [Fact]
    public void TheThingsAndTheOreWeighTogether() => Assert.Equal(1_000 + 96 + 400, Backpack.WeightG([Pack, Small], 10));

    [Fact]
    public void AWeightOfANullListOrEntryThrows()
    {
        Assert.Throws<ArgumentNullException>("packed", () => Backpack.WeightG(null!, 0));
        Assert.Throws<ArgumentNullException>(() => Backpack.WeightG(null!));
        var e = Assert.Throws<ArgumentException>(() => Backpack.WeightG([CrateMeasures.Of(CrateRecipe.First), null!]));
        Assert.Equal("carried", e.ParamName);
    }

    [Fact]
    public void ASecondCassetteFitsAndAThirdIsTooHeavy()
    {
        var cassette = Packed.Of(CellThings.Cassette);
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([cassette], cassette));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits([cassette, cassette], cassette));
    }

    [Fact]
    public void ThirtyPacksFitAndOneMoreIsTooHeavy()
    {
        Assert.Equal(BackpackFit.Fits, Backpack.Fits(Many(Pack, 29), Pack));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits(Many(Pack, 30), Pack));
    }
}
