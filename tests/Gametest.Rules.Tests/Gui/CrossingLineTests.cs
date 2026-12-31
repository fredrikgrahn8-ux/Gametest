using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What the window sends over to the other side, one press after the other, and what it has not had the answer to. While there is any, Take all is away
// and no reason is said.
public class CrossingLineTests
{
    private const int Tool = 7, Cassette = 9, Torch = 8, Lying = 21, Pack = 31;

    private readonly CrossingLine line = new();

    // The server tells of the ore first, as it is booked, and the bag behind it; the torch comes with a later one.
    [Fact]
    public void TakeAllIsOnItsWayUntilAllOfItIsAnswered()
    {
        Assert.False(line.IsBusy);
        Assert.Equal([Out(ore: 25), Out(Lying), Out(Pack)], line.Presses([Out(ore: 25), Out(Lying), Out(Pack)], BagDropTests.AtTheSilo, 1_000));
        Assert.True(line.IsBusy);
        Assert.Equal([GearThings.CuttingTorch, CellThings.Pack], line.ComesOver);

        line.Take(new Emptied((byte)EmptiedWhat.Took, 25));
        Assert.True(line.IsBusy);
        line.Take(Bag(85, Tool, Cassette));
        Assert.True(line.IsBusy);
        line.Take(Bag(85, Tool, Cassette, Lying));
        Assert.Equal([CellThings.Pack], line.ComesOver);
        line.Take(Bag(85, Tool, Cassette, Lying, Pack));
        Assert.False(line.IsBusy);
        Assert.Empty(line.ComesOver);
    }

    // A bag that is told of for another reason answers nothing.
    [Fact]
    public void OreOutIsAnsweredByWhatCameOfIt()
    {
        line.Presses([Out()], BagDropTests.AtTheSilo, 0);
        line.Take(Bag(60, Tool, Cassette));
        Assert.True(line.IsBusy);
        line.Take(new Emptied((byte)EmptiedWhat.Took, 25));
        line.Take(Bag(85, Tool, Cassette));
        Assert.False(line.IsBusy);
    }

    [Fact]
    public void WhatIsPutInIsAnsweredWhenItHasLeftTheBag()
    {
        Assert.Equal([In(ore: 60), In(Tool)], line.Presses([In(ore: 60), In(Tool)], BagDropTests.AtTheSilo, 0));
        Assert.Empty(line.ComesOver);
        line.Take(Bag(60, Tool, Cassette));
        Assert.True(line.IsBusy);
        line.Take(Bag(60, Cassette));
        Assert.True(line.IsBusy);
        line.Take(Bag(0, Cassette));
        Assert.False(line.IsBusy);
    }

    // A no does not say what it was of, so nothing is waited for; the server guards the rest. That ore did not go says nothing of the things.
    [Fact]
    public void ANoEndsIt()
    {
        line.Presses([Out(ore: 25), Out(Lying)], BagDropTests.AtTheSilo, 0);
        line.Take(Bag(60) with { Refusal = (byte)ThingRefusal.NotFree });
        Assert.False(line.IsBusy);

        line.Presses([Out(ore: 25), Out(Lying)], BagDropTests.AtTheSilo, 0);
        line.Take(new Emptied((byte)EmptiedWhat.SomebodyWasFirst));
        Assert.True(line.IsBusy);
        line.Take(Bag(60, Lying));
        Assert.False(line.IsBusy);
    }

    // Its server fell, or the player went to another: nothing is waited for for ever.
    [Fact]
    public void SilenceEndsIt()
    {
        line.Presses([Out(Lying)], BagDropTests.AtTheSilo, 1_000);
        line.Look(BagDropTests.AtTheSilo, 1_000 + CrossingLine.SilentMs - 1);
        Assert.True(line.IsBusy);
        line.Look(BagDropTests.AtTheSilo, 1_000 + CrossingLine.SilentMs);
        Assert.False(line.IsBusy);
        Assert.Empty(line.ComesOver);
        Assert.Equal(3_000, CrossingLine.SilentMs);

        // What never was answered is not waited for again with the next that is sent.
        line.Presses([Out(Lying)], BagDropTests.AtTheSilo, 5_000);
        line.Presses([Out(Pack)], BagDropTests.AtTheSilo, 9_000);
        Assert.Equal([CellThings.Pack], line.ComesOver);
    }

    [Fact]
    public void QuickPressesGoOneAfterTheOther()
    {
        var line = new CrossingLine();
        Assert.Equal([In(ore: 250)], line.Presses([In(ore: 250)], Sees(750, 250), 0, from: 0));
        Assert.Empty(line.Presses([In(ore: 250)], Sees(750, 250), 100, from: 1));
        Assert.Empty(line.Presses([In(ore: 250)], Sees(750, 250), 200, from: 2));
        Assert.Empty(line.Look(Sees(750, 250), 300));

        line.Take(Bag(500));
        Assert.Equal([In(ore: 250)], line.Look(Sees(500, 500), 400));
        Assert.Empty(line.Look(Sees(500, 500), 500));
        line.Take(Bag(250));
        Assert.Equal([In(ore: 250)], line.Look(Sees(250, 750), 600));
        line.Take(Bag(0));
        Assert.Empty(line.Look(Sees(0, 1_000), 700));
        Assert.False(line.IsBusy);
    }

    // E twice on the ore: the second would move nothing, and nothing is said of it.
    [Fact]
    public void WhatWouldMoveNothingIsNotSent()
    {
        var line = new CrossingLine();
        Assert.Equal([Out()], line.Presses([Out()], Sees(0, 1_000), 0));
        Assert.Empty(line.Presses([Out()], Sees(0, 1_000), 100));
        line.Take(new Emptied((byte)EmptiedWhat.Took, 750, OreLeft: 250, Stays: (byte)EmptiedStays.Room));
        Assert.True(line.IsBusy);
        line.Take(Bag(750));
        Assert.Empty(line.Look(Sees(750, 250), 200));
        Assert.False(line.IsBusy);
    }

    // The torch is dragged over, and the ore is taken at once. A thing never waits, and not twice for one thing.
    [Fact]
    public void OreWaitsForTheThingBeforeIt()
    {
        var line = new CrossingLine();
        Assert.Equal([In(Torch)], line.Presses([In(Torch)], Sees(475, 25, Tool, Torch), 0));
        Assert.Empty(line.Presses([In(Torch)], Sees(475, 25, Tool, Torch), 50));
        Assert.Empty(line.Presses([Out()], Sees(475, 25, Tool, Torch), 100));
        Assert.Equal([In(Tool)], line.Presses([In(Tool)], Sees(475, 25, Tool, Torch), 150));
        line.Take(Bag(475, Tool));
        Assert.Empty(line.Look(Sees(475, 25), 200));
        line.Take(Bag(475));
        Assert.Equal([Out()], line.Look(Sees(475, 25), 300));

        // Take all is ore and then things, and goes as it is.
        Assert.Equal([Out(ore: 475), Out(Torch)], new CrossingLine().Presses([Out(ore: 475), Out(Torch)], Sees(0, 1_000, Tool), 0));
    }

    // 560 ore: 250, 250 and a last square of 60. Twice on the last puts back 60 and no more.
    [Fact]
    public void WhatLiesInASquareGoesOverOnce()
    {
        var line = new CrossingLine();
        Assert.Equal([In(ore: 60)], line.Presses([In(ore: 60)], Sees(560, 440), 0, from: 2));
        Assert.Empty(line.Presses([In(ore: 60)], Sees(560, 440), 100, from: 2));
        line.Take(Bag(500));
        Assert.Empty(line.Look(Sees(500, 500), 200));
        Assert.False(line.IsBusy);
    }

    // The first square and then the last: both go, and never more than the bag has when the turn comes.
    [Theory]
    [InlineData(310, 60)]
    [InlineData(40, 40)]
    public void HowMuchAWaitingPressMovesIsSettledWhenItIsSent(int has, int goes)
    {
        var line = new CrossingLine();
        _ = line.Presses([In(ore: 250)], Sees(560, 440), 0, from: 0);
        Assert.Empty(line.Presses([In(ore: 60)], Sees(560, 440), 100, from: 2));
        line.Take(Bag(has));
        Assert.Equal([In(ore: goes)], line.Look(Sees(has, 690), 200));
    }

    // Two things go and a comrade was first at one. The refusal does not say which, so nothing is waited for.
    [Fact]
    public void ARefusalEndsAllThatIsOnItsWay()
    {
        var line = new CrossingLine();
        _ = line.Presses([Out(Torch), Out(Tool)], Sees(0, 1_000), 0);
        line.Take(Bag(0) with { Refusal = (byte)ThingRefusal.NotFree });
        Assert.False(line.IsBusy);
        Assert.Equal([Out()], line.Presses([Out()], Sees(0, 1_000), 100));
    }

    [Theory]
    [InlineData("shut")]
    [InlineData("walked off")]
    [InlineData("no")]
    [InlineData("refused")]
    [InlineData("silent")]
    public void WhatWaitsIsForgotten(string how)
    {
        var line = new CrossingLine();
        _ = line.Presses([In(ore: 250)], Sees(750, 250), 0, from: 0);
        _ = line.Presses([In(ore: 250)], Sees(750, 250), 100, from: 1);
        switch (how)
        {
            case "shut":
                line.LetGo();
                line.Take(Bag(500));
                break;
            case "walked off":
                // The box shuts and the bag stays; the box is back before the answer.
                Assert.Empty(line.Look(Sees(750, 250) with { Beside = null }, 150));
                line.Take(Bag(500));
                break;
            case "no":
                line.Take(new Emptied((byte)EmptiedWhat.SomebodyWasFirst));
                line.Take(Bag(750));
                break;
            case "refused":
                line.Take(Bag(750) with { Refusal = (byte)ThingRefusal.OutOfReach });
                line.Take(Bag(500));
                break;
        }

        // The silence is counted from the press that was sent at 0, not from the click at 100.
        Assert.Empty(line.Look(Sees(500, 500), how == "silent" ? CrossingLine.SilentMs : 200));
        Assert.False(line.IsBusy);
        Assert.Equal([In(ore: 250)], line.Presses([In(ore: 250)], Sees(500, 500), 5_000, from: 0));
    }

    // Pressed twice on the silo's ore only one goes, so no "one at a time" comes back that would end the waiting for it: neither the button nor a
    // reason is back before the first has landed.
    [Fact]
    public void ASecondPressOnTheOreDoesNotEndTheWaitingForTheFirst()
    {
        var sees = Sees(0, 1_000);
        Assert.Equal([Out()], line.Presses(GuiMatch.ToCross(sees, Spots.BoxFirst), sees, 0, Spots.BoxFirst));
        Assert.Empty(line.Presses(GuiMatch.ToCross(sees, Spots.BoxFirst), sees, 100, Spots.BoxFirst));
        ShowsNothing(sees);

        // The bag comes twice, before what came of it and behind.
        line.Take(Bag(750));
        ShowsNothing(Sees(750, 250));
        line.Take(new Emptied((byte)EmptiedWhat.Took, 750, OreLeft: 250, Stays: (byte)EmptiedStays.Room));
        ShowsNothing(Sees(750, 250));
        line.Take(Bag(750));
        Assert.Empty(line.Look(Sees(750, 250), 200));
        Assert.Equal((false, RestStays.TooHeavy), Heading(Sees(750, 250)));

        void ShowsNothing(ClientSees now) => Assert.Equal((false, RestStays.None), Heading(now));
        (bool, RestStays) Heading(ClientSees now) => GuiMatch.StateOf(now with { IsCrossing = line.IsBusy }).Beside is { } beside ? (beside.TakesAll, beside.Stays) : default;
    }

    // The silo's ore lies in one square, which holds a part twice; and of the last 40 the second part is what is left of them.
    [Theory]
    [InlineData(1_000, 25)]
    [InlineData(40, 15)]
    public void TwoPartsOutOfTheSiloAreTwo(int inside, int second)
    {
        Assert.Equal([Out(ore: 25)], line.Presses([Out(ore: 25)], Sees(0, inside), 0));
        Assert.Empty(line.Presses([Out(ore: 25)], Sees(0, inside), 100));
        Took(25);
        Assert.Equal([Out(ore: second)], line.Look(Sees(25, inside - 25), 200));
    }

    [Fact]
    public void AtMostThreeWait()
    {
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(i == 0 ? 1 : 0, line.Presses([Out(ore: 25)], Sees(0, 1_000), i * 50).Count);
        }

        for (var i = 1; i < 5; i++)
        {
            Took(25 * i);
            Assert.Equal(i < 4 ? 1 : 0, line.Look(Sees(25 * i, 1_000 - (25 * i)), 300 + i).Count);
        }

        Assert.False(line.IsBusy);
        Assert.Equal(3, CrossingLine.MostWaiting);
    }

    // The bag is told of for another reason while ore goes in, with the same ore and things: that answers nothing, and what waits goes on waiting.
    [Fact]
    public void ABagWithTheSameInItAnswersNothing()
    {
        line.Presses([In(Torch)], Sees(500, 250, Torch), 0);
        line.Presses([In(ore: 250)], Sees(500, 250, Torch), 50, from: 1);
        line.Take(Bag(500, Torch));
        Assert.Empty(line.Look(Sees(500, 250, Torch), 100));
        line.Take(Bag(500));
        Assert.Equal([In(ore: 250)], line.Look(Sees(500, 250), 200));
        line.Take(Bag(500));
        Assert.Empty(line.Look(Sees(500, 250), 300));
        Assert.True(line.IsBusy);
    }

    // All that was clicked on goes, and not what somebody put there after the click: 0 would ask for that too.
    [Theory]
    [InlineData(25, 0)]
    [InlineData(20, 0)]
    [InlineData(275, 25)]
    public void AllIsWhatLayThereAtTheClick(int then, int asks)
    {
        line.Presses([In(Torch)], Sees(100, 25, Torch), 0);
        Assert.Empty(line.Presses([Out()], Sees(100, 25, Torch), 100));
        line.Take(Bag(100));
        Assert.Equal([Out(ore: asks)], line.Look(Sees(100, then), 200));
    }

    // 560 ore: the first square and the last are clicked, and the first goes. The last 60 then lie in the second square, and are the same 60: a click
    // there is no other 60 out of the next. What lay in the second lies in the first, where nothing has been clicked.
    [Fact]
    public void WhatIsClickedOnIsFollowedWhenTheSquaresCloseUp()
    {
        Clicks(0, 250, Sees(560, 440), 0);
        Clicks(2, 60, Sees(560, 440), 100);
        line.Take(Bag(310));
        Assert.Equal([In(ore: 60)], line.Look(Sees(310, 690), 200));
        Assert.Empty(line.Presses([In(ore: 60)], Sees(310, 690), 250, from: 1));
        Clicks(0, 250, Sees(310, 690), 300);
        line.Take(Bag(250));
        Assert.Equal([In(ore: 250)], line.Look(Sees(250, 750), 400));
        line.Take(Bag(0));
        Assert.Empty(line.Look(Sees(0, 1_000), 500));
    }

    // The first two of the same are clicked, and the first goes: what is seen in the second then is the 60, which nobody has clicked on.
    [Fact]
    public void WhatSlidesIntoAClickedSquareCanBeClicked()
    {
        Clicks(0, 250, Sees(560, 440), 0);
        Clicks(1, 250, Sees(560, 440), 100);
        line.Take(Bag(310));
        Assert.Equal([In(ore: 250)], line.Look(Sees(310, 690), 200));
        Clicks(1, 60, Sees(310, 690), 250);
        line.Take(Bag(60));
        Assert.Equal([In(ore: 60)], line.Look(Sees(60, 940), 300));

        // Three full ones: the last goes, and what lay in it lies where the first did.
        var full = new CrossingLine();
        full.Presses([In(ore: 250)], Sees(750, 250), 0, from: 0);
        full.Presses([In(ore: 250)], Sees(750, 250), 50, from: 2);
        full.Take(Bag(500));
        Assert.Equal([In(ore: 250)], full.Look(Sees(500, 500), 100));
        Assert.Empty(full.Presses([In(ore: 250)], Sees(500, 500), 150, from: 0));
        full.Presses([In(ore: 250)], Sees(500, 500), 200, from: 1);
        full.Take(Bag(250));
        Assert.Equal([In(ore: 250)], full.Look(Sees(250, 750), 250));
    }

    // Three seconds from the first: that a second thing was sent later keeps nobody waiting for the first.
    [Fact]
    public void TheSilenceIsEachPressesOwn()
    {
        line.Presses([In(Torch)], Sees(100, 25, Tool, Torch), 0);
        line.Presses([Out()], Sees(100, 25, Tool, Torch), 100);
        line.Presses([In(Tool)], Sees(100, 25, Tool, Torch), 2_000);
        Assert.Empty(line.Look(Sees(100, 25, Tool, Torch), CrossingLine.SilentMs));
        Assert.True(line.IsBusy);
        line.Take(Bag(100, Torch));
        Assert.False(line.IsBusy);
        Assert.Empty(line.Look(Sees(100, 25, Torch), CrossingLine.SilentMs + 100));
    }

    // A bag at its brim has room for the ore once the torch is out of it, and a drag of the ore just behind the torch counts on that. Else it is as it is seen.
    [Fact]
    public void OreCountsOnTheRoomOfWhatIsOnItsWayOut()
    {
        var sees = Sees(475, 25, Tool, Torch);
        sees = sees with { Slots = new BagSlots().Look(sees.Carried, sees.Ore) };
        Assert.Equal(StackDo.Nothing, StackPress.Of(line.AsItLands(sees, Spots.BoxFirst), Spots.BoxFirst, StackKeys.Shift));
        line.Presses(GuiMatch.ToCross(sees, 1), sees, 0, from: 1);
        Assert.Equal(StackDo.Crosses, StackPress.Of(line.AsItLands(sees, Spots.BoxFirst), Spots.BoxFirst, StackKeys.Shift));
        Assert.Equal(DropDoes.Crosses, BagDrop.Of(line.AsItLands(sees, Spots.BoxFirst), Spots.BoxFirst, 9).Does);
        Assert.Same(sees, line.AsItLands(sees, 0));
        Assert.Same(sees, line.AsItLands(sees, Spots.BoxFirst - 1));
    }

    private void Clicks(int from, int ore, ClientSees sees, long nowMs)
    {
        Assert.Equal([In(ore: ore)], GuiMatch.ToCross(sees, from));
        line.Presses(GuiMatch.ToCross(sees, from), sees, nowMs, from);
    }

    private void Took(int has)
    {
        line.Take(new Emptied((byte)EmptiedWhat.Took, 25));
        line.Take(Bag(has));
    }

    private static ClientSees Sees(int ore, int inside, params int[] things) => BagDropTests.AtTheSilo with
    {
        Ore = ore,
        Carried = [.. things.Select(id => new ThingCarried(id, id == Tool ? GearThings.TestTool : GearThings.CuttingTorch, GearPlace.None))],
        Beside = BagDropTests.Told(inside),
    };

    private static BesidePress In(int thing = 0, int ore = 0) => new((byte)BesideDo.In, (byte)BesideKind.Silo, 0, thing, ore);

    private static BesidePress Out(int thing = 0, int ore = 0) => new((byte)BesideDo.Out, (byte)BesideKind.Silo, 0, thing, ore);

    private static BackpackNow Bag(int ore, params int[] things) => new([.. things.Select(id => new ThingSeen(id, 0, 0, CrateRecipeWire.Of(GearThings.TestTool)))], 0, Ore: ore);
}
