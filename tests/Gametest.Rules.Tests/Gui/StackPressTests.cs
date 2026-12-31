using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// What a click does on a stack by what is held with it, in BagDropTests' window: the tool in 0, a pile of packs in 2, 60 ore in 3; in the silo 25 ore, a torch and a pile.
public class StackPressTests
{
    [Theory]
    [InlineData(Spots.BoxFirst, StackKeys.Shift, StackDo.Crosses)]
    [InlineData(0, StackKeys.Shift, StackDo.Crosses)]
    [InlineData(3, StackKeys.Shift, StackDo.Crosses)]
    [InlineData(9, StackKeys.Shift, StackDo.Nothing)]
    [InlineData(Spots.BoxFirst, StackKeys.None, StackDo.Nothing)]
    [InlineData(Spots.BoxFirst, StackKeys.Ctrl, StackDo.Splits)]
    [InlineData(3, StackKeys.Ctrl, StackDo.Splits)]
    [InlineData(2, StackKeys.Ctrl, StackDo.Splits)]
    [InlineData(Spots.BoxFirst - 2, StackKeys.Ctrl, StackDo.Splits)]
    [InlineData(0, StackKeys.Ctrl, StackDo.Nothing)]
    [InlineData(Spots.BoxFirst - 1, StackKeys.Ctrl, StackDo.Nothing)]
    [InlineData(9, StackKeys.Ctrl, StackDo.Nothing)]
    [InlineData(Spots.BoxLast, StackKeys.Ctrl, StackDo.Nothing)]
    [InlineData(Spots.Throw, StackKeys.Ctrl, StackDo.Nothing)]
    [InlineData(Spots.TakeAll, StackKeys.Ctrl, StackDo.Nothing)]
    [InlineData(Spots.Throw, StackKeys.Shift, StackDo.Nothing)]
    [InlineData(Spots.Confirm, StackKeys.Shift, StackDo.Nothing)]
    [InlineData(Spots.TakeAll, StackKeys.Shift, StackDo.Nothing)]
    public void WhatAClickDoes(int spot, StackKeys with, StackDo does) => Assert.Equal(does, StackPress.Of(BagDropTests.AtTheSilo, spot, with));

    // With no room, and with nothing open beside the bag, Shift does nothing.
    [Fact]
    public void ShiftMovesNothingThatADragWouldNot()
    {
        var open = BagDropTests.AtTheSilo;
        Assert.Equal(StackDo.Nothing, StackPress.Of(open with { Ore = 600 }, Spots.BoxFirst, StackKeys.Shift));
        Assert.Equal(StackDo.Nothing, StackPress.Of(open with { Beside = null }, 0, StackKeys.Shift));
        Assert.Equal(StackDo.Nothing, StackPress.Of(open with { MovingId = 7, MovingTo = GearPlace.Tool, MovingTurnsLeft = 20 }, 0, StackKeys.Shift));
    }

    // One that goes over is no part to choose: Ctrl wants two that may, of ore and of a pile, both ways. What is on its way to the hand is not split.
    [Fact]
    public void CtrlSplitsOnlyWhereTwoMayGo()
    {
        var open = BagDropTests.AtTheSilo;
        List<Packed> bag = [.. open.Carried.Select(c => Packed.Of(c.Recipe))];
        var full = open.Ore + Backpack.RoomForOre(bag, open.Ore);
        StackDo Ore(int inBag) => StackPress.Of(open with { Ore = inBag }, Spots.BoxFirst, StackKeys.Ctrl);
        Assert.Equal((StackDo.Splits, StackDo.Nothing, StackDo.Nothing), (Ore(full - 2), Ore(full - 1), Ore(full)));
        Assert.Equal(StackDo.Crosses, StackPress.Of(open with { Ore = full - 1 }, Spots.BoxFirst, StackKeys.Shift));

        // The least ore with which two packs are too heavy and one is not.
        var pack = Packed.Of(CellThings.Pack);
        var one = Enumerable.Range(0, full).First(ore => Backpack.WeightG([.. bag, pack, pack], ore) > Backpack.MaxWeightG);
        StackDo Packs(int inBag, StackKeys with) => StackPress.Of(open with { Ore = inBag }, Spots.BoxFirst - 2, with);
        Assert.Equal((StackDo.Splits, StackDo.Nothing, StackDo.Crosses), (Packs(one - 1, StackKeys.Ctrl), Packs(one, StackKeys.Ctrl), Packs(one, StackKeys.Shift)));

        StackDo OfBag(int inSilo) => StackPress.Of(open with { Beside = BagDropTests.Told(inSilo) }, 3, StackKeys.Ctrl);
        Assert.Equal((StackDo.Splits, StackDo.Nothing), (OfBag(Silo.Ore - 2), OfBag(Silo.Ore - 1)));
        Assert.Equal(StackDo.Nothing, StackPress.Of(open with { Beside = null }, 3, StackKeys.Ctrl));
        Assert.Equal(StackDo.Nothing, StackPress.Of(open with { MovingId = 11, MovingTo = GearPlace.Tool, MovingTurnsLeft = 20 }, 2, StackKeys.Ctrl));
    }

    [Theory]
    [InlineData(false, false, StackKeys.None)]
    [InlineData(true, false, StackKeys.Shift)]
    [InlineData(false, true, StackKeys.Ctrl)]
    [InlineData(true, true, StackKeys.None)]
    public void BothHeldIsAPlainClick(bool shift, bool ctrl, StackKeys with) => Assert.Equal(with, StackPress.With(shift, ctrl));
}
