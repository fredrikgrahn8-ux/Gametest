using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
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

    // 750 ore, and a click on each square: whenever the answers come between the clicks, each finds its own square as it was, and all of it goes back.
    [Theory]
    [InlineData("0a1a2a")]
    [InlineData("012aaa")]
    [InlineData("01a2aa")]
    [InlineData("0a12aa")]
    [InlineData("2a0a1a")]
    [InlineData("1a20aa")]
    [InlineData("0p1p2papapa")]
    public void ThreeClicksOnThreeSquaresPutAllThreeBack(string course)
    {
        var bag = new AtTheBag(750, 250);
        bag.Does(course);
        Assert.Equal((0, 1_000), (bag.Ore, bag.Inside));
        Assert.Equal([In(ore: 250), In(ore: 250), In(ore: 250)], bag.Sent);
    }

    // With 560 each click moves what it was on: 250, then the other 250, then the 60.
    [Theory]
    [InlineData("0a1a2a", "250 250 60")]
    [InlineData("0a2a1a", "250 60 250")]
    [InlineData("02aa1a", "250 60 250")]
    [InlineData("201aaa", "60 250 250")]
    public void EachClickMovesWhatItWasOn(string course, string goes)
    {
        var bag = new AtTheBag(560, 440);
        bag.Does(course);
        Assert.Equal(goes, string.Join(' ', bag.Sent.Select(p => p.Ore)));
        Assert.Equal(0, bag.Ore);
    }

    // Twice on one square is that square once, with the answer between the clicks and without: it is empty then, and the others stand where they stood.
    [Theory]
    [InlineData("00a", 750, 0, 250)]
    [InlineData("0a0a", 750, 0, 250)]
    [InlineData("1a1a1a", 750, 1, 250)]
    [InlineData("000aaa", 560, 0, 250)]
    [InlineData("22a", 560, 2, 60)]
    [InlineData("2a2a", 560, 2, 60)]
    [InlineData("0a2a2a0a", 310, 0, 250)]
    public void TwiceOnOneSquareIsThatSquareOnce(string course, int ore, int square, int goes)
    {
        var bag = new AtTheBag(ore, 1_000 - ore);
        var before = bag.Squares;
        bag.Does(course);
        Assert.Equal([In(ore: goes)], bag.Sent);
        Assert.Equal(before.Where(s => s.Key != square), bag.Squares);
    }

    // Others are at it meanwhile. A comrade puts ore in or takes some out; and the player's own ore grows or shrinks in another way, which is a free square's
    // or the last one's: what was clicked on still goes from where it lay.
    [Fact]
    public void WhatHappensBetweenTheClicksMovesNoOtherSquare()
    {
        var comrade = new AtTheBag(560, 140);
        comrade.Click(0);
        comrade.Inside += 250;
        comrade.Does("a1a");
        Assert.Equal([In(ore: 250), In(ore: 250)], comrade.Sent);
        Assert.Equal([new(2, 60)], comrade.Squares);
        comrade.Inside -= 500;
        comrade.Does("2a");
        Assert.Equal((0, In(ore: 60)), (comrade.Ore, comrade.Sent[^1]));

        // 310 are delivered: the last 60, and then all of the square before it.
        var delivers = new AtTheBag(560, 440);
        delivers.Has(250);
        Assert.Equal([new(0, 250)], delivers.Squares);
        delivers = new AtTheBag(750, 250);
        delivers.Does("0a");
        delivers.Has(400);
        Assert.Equal([new(1, 250), new(2, 150)], delivers.Squares);
        delivers.Does("2a1a");
        Assert.Equal([In(ore: 250), In(ore: 150), In(ore: 250)], delivers.Sent);

        // And 200 come: the begun square first, and then the first free one.
        var gets = new AtTheBag(560, 440);
        gets.Does("0a");
        gets.Has(510);
        Assert.Equal([new(0, 10), new(1, 250), new(2, 250)], gets.Squares);
    }

    // The silo had room for 100 of the 250: the rest lies where it was clicked. Three squares with 460 are one more than the law has, and so the least of
    // them, the last 60, comes over to what was left.
    [Fact]
    public void WhatTheSiloHadNoRoomForStaysWhereItWasClicked()
    {
        var bag = new AtTheBag(250, 900);
        bag.Does("0a");
        Assert.Equal([new(0, 150)], bag.Squares);

        bag = new AtTheBag(560, 900);
        bag.Does("0a");
        Assert.Equal([new(0, 210), new(1, 250)], bag.Squares);
    }

    // The 60 wait and are dragged to another square, or change places with those that are on their way: a click there is no second of them.
    [Fact]
    public void WhatIsMovedInTheBagIsFollowed()
    {
        var bag = new AtTheBag(560, 440);
        bag.Does("02");
        bag.Moves(2, 9);
        bag.Click(9);
        bag.Moves(0, 1);
        bag.Click(1);
        bag.Does("aa");
        Assert.Equal([In(ore: 250), In(ore: 60)], bag.Sent);
        Assert.Equal([new(0, 250)], bag.Squares);
    }

    // The bag with tool and torch has room for 475. The torch goes back, and the ore is clicked on again before any answer: what there was no room for the
    // first time is asked for the second time.
    [Fact]
    public void WhatThereWasNoRoomForCanBeClickedAgain()
    {
        var sees = Sees(0, 1_000, Tool, Torch);
        Assert.Equal([Out()], line.Presses([Out()], sees, 0));
        Assert.Equal([In(Torch)], line.Presses([In(Torch)], sees, 50));
        Assert.Empty(line.Presses([Out()], sees, 100));
        line.Take(new Emptied((byte)EmptiedWhat.Took, 475, OreLeft: 525));
        line.Take(Bag(475, Tool, Torch));
        line.Take(Bag(475, Tool));
        Assert.Equal([Out()], line.Look(Sees(475, 525, Tool), 200));
    }

    // The square that the question named is the one that empties when Confirm has been clicked, whatever is clicked on around it: a t throws the square
    // after it away. The first of the two that is answered is never taken for the other. What is on its way out of a square already, or waits to be, still looks
    // as if it lay there, and Confirm throws nothing in its place.
    [Theory]
    [InlineData("t0a", 560, "1:250 2:60", 0)]
    [InlineData("t1a", 560, "0:250 2:60", 0)]
    [InlineData("t2a", 560, "0:250 1:250", 0)]
    [InlineData("t20aa", 560, "1:250", 250)]
    [InlineData("t02aa", 560, "1:250", 60)]
    [InlineData("t2a0a", 560, "1:250", 250)]
    [InlineData("0t2aa", 560, "1:250", 250)]
    [InlineData("2t0aa", 560, "1:250", 60)]
    [InlineData("0at2a", 560, "1:250", 250)]
    [InlineData("t00aa", 560, "1:250 2:60", 0)]
    [InlineData("t0p2p1papapa", 750, "", 500)]
    [InlineData("0t0a", 560, "1:250 2:60", 250)]
    [InlineData("t0t0a", 560, "1:250 2:60", 0)]
    [InlineData("10t0aa", 560, "2:60", 500)]
    [InlineData("0at0t1a", 560, "2:60", 250)]
    public void TheSquareThatIsThrownAwayIsTheOneThatEmpties(string course, int ore, string left, int back)
    {
        var bag = new AtTheBag(ore, 1_000 - ore);
        bag.Does(course);
        Assert.Equal(left, string.Join(' ', bag.Squares.Select(s => $"{s.Key}:{s.Value}")));
        Assert.Equal(back, bag.Sent.Sum(p => p.Ore));
        Assert.False(bag.IsBusy);
    }

    // What has been told of is waited for as ore that goes over is: a click just after Confirm goes when its answer has come, and the square that is
    // thrown away has no more to give. Things are thrown away by their ids, and ore off a square that is empty is nothing.
    [Fact]
    public void AClickJustAfterConfirmWaitsItsTurn()
    {
        var sees = Sees(560, 440);
        line.Throws(GuiMatch.ToThrow(sees, 2), sees, 0, 2);
        Assert.True(line.IsBusy);
        Assert.Empty(line.Presses([In(ore: 60)], sees, 50, from: 2));
        Assert.Empty(line.Presses([In(ore: 250)], sees, 100, from: 0));
        Assert.Equal(2, line.Take(Bag(500)));
        Assert.Equal([In(ore: 250)], line.Look(Sees(500, 440), 150));
        Assert.Equal(0, line.Take(Bag(250)));
        Assert.False(line.IsBusy);

        Assert.Equal([new(Torch)], line.Throws([new(Torch)], sees, 200, 3));
        line.Throws([], sees, 200, 4);
        Assert.False(line.IsBusy);
    }

    // A pile of two on its way into the silo when Confirm is clicked is not thrown away: only the pack that is still the player's.
    [Fact]
    public void AThingOnItsWayOverIsNotThrownAway()
    {
        line.Presses([In(Tool), Out(Lying)], Sees(0, 0, Tool, Torch), 0);
        Assert.Equal([new(Torch)], line.Throws([new(Tool), new(Torch)], Sees(0, 0, Tool, Torch), 50, 0));
    }

    // Two of one's own go along, and a third lies in the silo. The first is put in, and at once the third is pressed: the server counts the first no
    // more, and so the line does not say that only two go along. When the first is refused it counts again.
    [Fact]
    public void WhatIsPutInMakesRoomForAnotherOfOnesOwn()
    {
        const int Me = 1;
        var mine = Locker.StockOf(Me);
        var third = mine[2];
        var two = Sees(0, 0) with { PlayerId = Me, Carried = [.. mine.Take(2).Select(t => new ThingCarried(t.Id, t.Recipe, GearPlace.None))], Beside = BagDropTests.Told(0, (third.Id, third.Recipe, 0)) };
        ClientSees Now() => two with { IsCrossing = line.IsBusy, ComesOver = line.ComesOver, GoesOut = line.GoesOut };
        StackDo Third() => StackPress.Of(line.AsItLands(Now(), Spots.BoxFirst - 1), Spots.BoxFirst - 1, StackKeys.Shift);

        Assert.Equal(StackDo.Nothing, Third());
        line.Presses([In(mine[0].Id)], Now(), 0);
        Assert.Equal(StackDo.Crosses, Third());
        line.Take(Bag(0) with { Refusal = (byte)ThingRefusal.NoSlotBeside });
        Assert.Equal(StackDo.Nothing, Third());

        // What comes out makes none.
        line.Presses([Out(Lying)], Now(), 100);
        Assert.Equal(StackDo.Nothing, Third());
    }

    // The ledger is slow, and ore is on its way when Confirm is clicked: the server says "Wait a moment" to the throw at once. That is no answer to the
    // ore, which still goes from the square that was clicked. When it is the ore that is refused, the throw goes from the one that was asked about.
    [Fact]
    public void AThrowTakesNoPlaceOfOreThatIsOnItsWay()
    {
        var sees = Sees(560, 440);
        line.Presses([In(ore: 250)], sees, 0, from: 0);
        line.Throws(GuiMatch.ToThrow(sees, 2), sees, 50, 2);
        line.Take(new Emptied((byte)EmptiedWhat.OneAtATime));
        Assert.True(line.IsBusy);
        Assert.Equal(0, line.Take(Bag(310)));
        Assert.False(line.IsBusy);

        line.Presses([In(ore: 250)], sees, 100, from: 0);
        line.Throws(GuiMatch.ToThrow(sees, 2), sees, 150, 2);
        line.Take(new Emptied((byte)EmptiedWhat.SomebodyWasFirst));
        Assert.Equal(2, line.Take(Bag(500)));
        Assert.False(line.IsBusy);

        // A throw that is refused alone names nothing.
        line.Throws(GuiMatch.ToThrow(sees, 2), sees, 200, 2);
        line.Take(new Emptied((byte)EmptiedWhat.OneAtATime));
        Assert.False(line.IsBusy);
        Assert.Null(line.Take(Bag(310)));
    }

    // A tool and then 560 ore, Shift on the first square of ore and at once on the tool, which the silo has no square for. That the thing stays is no answer to the ore: nothing is
    // waited for, but when the ore has gone it is out of the square that was clicked, which has no more to give meanwhile. After the silence it names none.
    [Theory]
    [InlineData(200, true)]
    [InlineData(CrossingLine.SilentMs, false)]
    public void AThingThatIsRefusedDoesNotMoveTheOresSquare(long answeredAtMs, bool isNamed)
    {
        var sees = Sees(560, 440, Tool);
        Assert.Equal([In(ore: 250)], line.Presses([In(ore: 250)], sees, 0, from: 1));
        line.Presses([In(Tool)], sees, 50, from: 0);
        Assert.Null(line.Take(Bag(560, Tool) with { Refusal = (byte)ThingRefusal.NoSlotBeside }));
        Assert.False(line.IsBusy);
        Assert.Empty(line.Presses([In(ore: 250)], sees, 100, from: 1));
        Assert.Empty(line.Look(sees, answeredAtMs));
        Assert.Equal(isNamed ? 1 : null, line.Take(Bag(310, Tool)));
        Assert.Null(line.Take(Bag(250, Tool)));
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

    // Most of a square has gone over and is not answered: what is asked of it then, and what the window offers, is the rest, and there is room for that less.
    [Fact]
    public void WhatIsOnItsWayIsNotOfferedTwice()
    {
        // 1000 lie there and 750 have room. 300 on their way, and 100 that wait: 600 are left of it, and the room for 350.
        var sees = Sees(0, 1_000);
        line.Presses(GuiMatch.ToCross(sees, Spots.BoxFirst, 300), sees, 0, Spots.BoxFirst);
        Assert.Equal(450, Most(sees, Spots.BoxFirst));
        line.Presses(GuiMatch.ToCross(sees, Spots.BoxFirst, 100), sees, 0, Spots.BoxFirst);
        Assert.Equal((350, 600), (Most(sees, Spots.BoxFirst), GuiMatch.LiesAt(line.AsItLands(sees, Spots.BoxFirst), Spots.BoxFirst)!.Ore));

        // The server tells of the silo before it tells of the bag: the 300 are not taken from what lies there again.
        Assert.Equal((350, 600), (Most(Sees(0, 700), Spots.BoxFirst), GuiMatch.LiesAt(line.AsItLands(Sees(0, 700), Spots.BoxFirst), Spots.BoxFirst)!.Ore));
        line.Take(new Emptied((byte)EmptiedWhat.Took, 300, OreLeft: 700));
        line.Take(Bag(300));
        Assert.Equal(350, Most(Sees(300, 700), Spots.BoxFirst));
    }

    // The same of a square of the bag, and the silo's room: the other squares are as they were, and one that has gone whole is empty.
    [Fact]
    public void OfASquareOfTheBagTheRestIsLeft()
    {
        var sees = Squares(Sees(560, 700));
        line.Presses(GuiMatch.ToCross(sees, 1, 100), sees, 0, from: 1);
        Assert.Equal((150, 200, 60), (Most(sees, 1), Most(sees, 0), Most(sees, 2)));
        line.Presses(GuiMatch.ToCross(line.AsItLands(sees, 1), 1), sees, 10, from: 1);
        Assert.Equal((0, 50, 50), (Most(sees, 1), Most(sees, 0), Most(sees, 2)));
        Assert.Null(GuiMatch.LiesAt(line.AsItLands(sees, 1), 1));
        Assert.Equal(StackDo.Nothing, StackPress.Of(line.AsItLands(sees, 1), 1, StackKeys.Shift));

        // With nothing else in the bag there is nothing left in it, and it is not packed anew.
        line.LetGo();
        var alone = Squares(Sees(60, 0));
        var other = new CrossingLine();
        other.Presses(GuiMatch.ToCross(alone, 0), alone, 0, from: 0);
        Assert.Empty(GuiMatch.StateOf(other.AsItLands(alone, 0)).Slots);

        // Thrown away it makes the silo no fuller, and it is not there to be split.
        other = new CrossingLine();
        other.Throws(GuiMatch.ToThrow(sees, 0), sees, 0, 0);
        Assert.Equal((0, 250), (other.AsItLands(sees, 0) is var gone && GuiMatch.LiesAt(gone, 0) is null ? 0 : 1, GuiNow.MostOver(GuiMatch.StateOf(other.AsItLands(sees, 1)), GuiNow.LiesAt(GuiMatch.StateOf(sees), 1)!)));
    }

    // Two of a pile of five are on their way when two more are laid down: they are the next two, and not the same two again. Both ways.
    [Fact]
    public void ASecondPartOfAPileIsOfOthersInIt()
    {
        const int Pile = Spots.BoxFirst - 1;
        int[] five = [31, 32, 33, 34, 35];
        var inSilo = Sees(0, 0) with { Beside = BagDropTests.Told(0, [.. five.Select(id => (id, CellThings.Pack, 500))]) };
        Assert.Equal([Out(31), Out(32)], Lays(inSilo, Pile, 2));
        Assert.Equal(3, Most(inSilo with { ComesOver = line.ComesOver }, Pile));
        Assert.Equal([Out(33), Out(34)], Lays(inSilo, Pile, 2));
        Assert.Equal([Out(35)], Lays(inSilo, Pile, 2));
        Assert.Equal(StackDo.Nothing, StackPress.Of(line.AsItLands(inSilo, Pile), Pile, StackKeys.Shift));
        Assert.Empty(Lays(inSilo, Pile, 2));

        var inBag = Squares(Sees(0, 0) with { Carried = [.. five.Select(id => new ThingCarried(id + 10, CellThings.Pack, GearPlace.None, 500))] });
        Assert.Equal([In(41), In(42)], Lays(inBag, 0, 2));
        Assert.Equal(3, Most(inBag, 0));
        Assert.Equal([In(43), In(44), In(45)], Lays(inBag, 0, 3));
        Assert.Equal(0, Most(inBag, 0));

        IReadOnlyList<BesidePress> Lays(ClientSees sees, int spot, int count) => line.Presses(GuiMatch.ToCross(line.AsItLands(sees, spot), spot, count), sees, 0, spot);
    }

    // A square whose ore is on its way over is still moved within the bag, and asked about, as it is seen: only what goes over asks what is left.
    [Fact]
    public void WithinTheBagASquareIsAsItIsSeen()
    {
        var sees = Squares(Sees(560, 0));
        line.Presses(GuiMatch.ToCross(sees, 1), sees, 0, from: 1);
        Assert.Same(sees, line.AsItLands(sees, 1, 9));
        Assert.Same(sees, line.AsItLands(sees, 1, Spots.Throw));
        Assert.Equal(DropDoes.MovesInBag, BagDrop.Of(line.AsItLands(sees, 1, 9), 1, 9).Does);
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(line.AsItLands(sees, 1, Spots.BoxFirst), 1, Spots.BoxFirst).Does);
        Assert.Equal(DropDoes.Crosses, BagDrop.Of(line.AsItLands(sees, 0, Spots.BoxFirst), 0, Spots.BoxFirst).Does);
    }

    private int Most(ClientSees sees, int spot)
    {
        var state = GuiMatch.StateOf(line.AsItLands(sees, spot));
        return GuiNow.LiesAt(state, spot) is { } lies ? GuiNow.MostOver(state, lies) : 0;
    }

    private static ClientSees Squares(ClientSees sees) => sees with { Slots = new BagSlots().Look(sees.Carried, sees.Ore) };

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

    // A bag of ore at the open silo as the match has it: the squares, the line and the picture, and the server's answers when they are asked for.
    private sealed class AtTheBag
    {
        private readonly BagSlots slots = new();
        private readonly CrossingLine line = new();

        // What the server has not answered: how much ore, and whether it goes to the silo.
        private readonly Queue<(int Ore, bool IsIn)> unanswered = [];
        private bool throws;
        private long nowMs;

        public AtTheBag(int ore, int inside)
        {
            (Ore, Inside) = (ore, inside);
            _ = Squares;
        }

        public int Ore { get; private set; }

        public int Inside { get; set; }

        public List<BesidePress> Sent { get; } = [];

        public bool IsBusy => line.IsBusy;

        public Dictionary<int, int> Squares => slots.Look([], Ore).ToDictionary(s => s.Index, s => s.Ore);

        private ClientSees Now => Sees(Ore, Inside) with { Slots = slots.Look([], Ore) };

        // A number is Shift and a click on that square, and after a t it is thrown away; p is a picture, and a the next answer with its picture.
        public void Does(string course)
        {
            foreach (var step in course)
            {
                switch (step)
                {
                    case 'p':
                        Picture();
                        break;
                    case 'a':
                        Answer();
                        break;
                    case 't':
                        throws = true;
                        break;
                    case var square when throws:
                        Throws(square - '0');
                        throws = false;
                        break;
                    default:
                        Click(step - '0');
                        break;
                }
            }
        }

        public void Click(int square)
        {
            nowMs += 50;
            if (StackPress.Of(line.AsItLands(Now, square), square, StackKeys.Shift) == StackDo.Crosses)
            {
                Sends(line.Presses(GuiMatch.ToCross(Now, square), Now, nowMs, square));
            }
        }

        // Confirm, when the question is of that square.
        private void Throws(int square)
        {
            nowMs += 50;
            var away = GuiMatch.ToThrow(Now, square);
            line.Throws(away, Now, nowMs, square).ToList().ForEach(a => unanswered.Enqueue((a.Ore, false)));
        }

        private void Sends(IReadOnlyList<BesidePress> presses)
        {
            Sent.AddRange(presses);
            presses.ToList().ForEach(p => unanswered.Enqueue((p.Ore, true)));
        }

        public void Moves(int from, int to)
        {
            Assert.True(slots.Move(from, to));
            line.Moves(from, to);
        }

        // The bag holds another number, by something else than this.
        public void Has(int ore)
        {
            Ore = ore;
            Hears();
        }

        private void Answer()
        {
            if (unanswered.TryDequeue(out var next))
            {
                var goes = Math.Min(Math.Min(next.Ore, Ore), next.IsIn ? Silo.Ore - Inside : int.MaxValue);
                (Ore, Inside) = (Ore - goes, Inside + (next.IsIn ? goes : 0));
                Hears();
            }

            Picture();
        }

        private void Hears()
        {
            if (line.Take(Bag(Ore)) is { } from)
            {
                slots.OreGoesFrom(from, Ore);
            }
        }

        private void Picture()
        {
            nowMs += 50;
            Sends(line.Look(Now, nowMs));
        }
    }
}
