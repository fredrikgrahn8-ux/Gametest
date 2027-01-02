using Gametest.Logic.Things;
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
    [InlineData(Spots.BoxFirst, StackKeys.Ctrl, StackDo.Nothing)]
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

    [Theory]
    [InlineData(false, false, StackKeys.None)]
    [InlineData(true, false, StackKeys.Shift)]
    [InlineData(false, true, StackKeys.Ctrl)]
    [InlineData(true, true, StackKeys.None)]
    public void BothHeldIsAPlainClick(bool shift, bool ctrl, StackKeys with) => Assert.Equal(with, StackPress.With(shift, ctrl));
}
