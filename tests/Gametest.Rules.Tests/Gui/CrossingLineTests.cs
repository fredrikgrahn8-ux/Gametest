using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What the window has sent over to the other side, and has not had the answer to. While there is any, Take all is away and no reason is said.
public class CrossingLineTests
{
    private const int Tool = 7, Cassette = 9, Torch = 21, Pack = 31;

    private readonly CrossingLine line = new();

    // The server tells of the ore first, as it is booked, and the bag behind it; the torch comes with a later one.
    [Fact]
    public void TakeAllIsOnItsWayUntilAllOfItIsAnswered()
    {
        Assert.False(line.IsBusy(0));
        line.Sent([Out(ore: 25), Out(Torch), Out(Pack)], BagDropTests.AtTheSilo, 1_000);
        Assert.True(line.IsBusy(1_000));
        Assert.Equal([GearThings.CuttingTorch, CellThings.Pack], line.ComesOver(1_000));

        line.Take(new Emptied((byte)EmptiedWhat.Took, 25));
        Assert.True(line.IsBusy(1_100));
        line.Take(Bag(85, Tool, Cassette));
        Assert.True(line.IsBusy(1_100));
        line.Take(Bag(85, Tool, Cassette, Torch));
        Assert.Equal([CellThings.Pack], line.ComesOver(1_200));
        line.Take(Bag(85, Tool, Cassette, Torch, Pack));
        Assert.False(line.IsBusy(1_200));
        Assert.Empty(line.ComesOver(1_200));
    }

    // A bag that is told of for another reason answers nothing.
    [Fact]
    public void OreOutIsAnsweredByWhatCameOfIt()
    {
        line.Sent([Out()], BagDropTests.AtTheSilo, 0);
        line.Take(Bag(60, Tool, Cassette));
        Assert.True(line.IsBusy(100));
        line.Take(new Emptied((byte)EmptiedWhat.Took, 25));
        line.Take(Bag(85, Tool, Cassette));
        Assert.False(line.IsBusy(200));
    }

    [Fact]
    public void WhatIsPutInIsAnsweredWhenItHasLeftTheBag()
    {
        line.Sent([In(Tool), In(ore: 60)], BagDropTests.AtTheSilo, 0);
        Assert.Empty(line.ComesOver(0));
        line.Take(Bag(60, Tool, Cassette));
        Assert.True(line.IsBusy(100));
        line.Take(Bag(60, Cassette));
        Assert.True(line.IsBusy(100));
        line.Take(Bag(0, Cassette));
        Assert.False(line.IsBusy(100));
    }

    // A no does not say what it was of, so nothing is waited for; the server guards the rest. That ore did not go says nothing of the things.
    [Fact]
    public void ANoEndsIt()
    {
        line.Sent([Out(ore: 25), Out(Torch)], BagDropTests.AtTheSilo, 0);
        line.Take(Bag(60) with { Refusal = (byte)ThingRefusal.NotFree });
        Assert.False(line.IsBusy(100));

        line.Sent([Out(ore: 25), Out(Torch)], BagDropTests.AtTheSilo, 0);
        line.Take(new Emptied((byte)EmptiedWhat.SomebodyWasFirst));
        Assert.True(line.IsBusy(100));
        line.Take(Bag(60, Torch));
        Assert.False(line.IsBusy(100));
    }

    // Its server fell, or the player went to another: nothing is waited for for ever.
    [Fact]
    public void SilenceEndsIt()
    {
        line.Sent([Out(Torch)], BagDropTests.AtTheSilo, 1_000);
        Assert.True(line.IsBusy(1_000 + CrossingLine.SilentMs - 1));
        Assert.False(line.IsBusy(1_000 + CrossingLine.SilentMs));
        Assert.Empty(line.ComesOver(1_000 + CrossingLine.SilentMs));
        Assert.Equal(3_000, CrossingLine.SilentMs);

        // What never was answered is not waited for again with the next that is sent.
        line.Sent([Out(Pack)], BagDropTests.AtTheSilo, 9_000);
        Assert.Equal([CellThings.Pack], line.ComesOver(9_000));
    }

    private static BesidePress In(int thing = 0, int ore = 0) => new((byte)BesideDo.In, (byte)BesideKind.Silo, 0, thing, ore);

    private static BesidePress Out(int thing = 0, int ore = 0) => new((byte)BesideDo.Out, (byte)BesideKind.Silo, 0, thing, ore);

    private static BackpackNow Bag(int ore, params int[] things) => new([.. things.Select(id => new ThingSeen(id, 0, 0, CrateRecipeWire.Of(GearThings.TestTool)))], 0, Ore: ore);
}
