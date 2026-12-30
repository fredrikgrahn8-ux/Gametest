using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

// The numbers are of a window of 960 x 1040: a drag held the pointer at its middle, (480, 520), and gives it back at (931, 624).
public class PointerPutBackTests
{
    private static PointerPutBack PutBack()
    {
        var back = new PointerPutBack();
        back.To(931, 624);
        return back;
    }

    // Left up and right down between two pictures: the pointer's own way back came as a move of the new drag, and the view turned ninety degrees.
    [Fact]
    public void TheWayBackIsNoMoveOfTheHand() => Assert.Equal((0f, 0f), PutBack().Moved(931, 624, 451, 104));

    [Fact]
    public void WhatTheHandMovedOnTheWayIsKept() => Assert.Equal((3f, -2f), PutBack().Moved(934, 622, 454, 102));

    [Fact]
    public void AMoveFromBeforeItIsAsItWas()
    {
        var back = PutBack();
        Assert.Equal((7f, 1f), back.Moved(487, 521, 7, 1));
        Assert.Equal((0f, 0f), back.Moved(931, 624, 444, 103));
    }

    // The drag was held close by where it began.
    [Fact]
    public void AMoveFromBeforeAShortWayBackIsAsItWas()
    {
        var back = new PointerPutBack();
        back.To(500, 520);
        Assert.Equal((7f, 1f), back.Moved(487, 521, 7, 1));
        Assert.Equal((0f, 0f), back.Moved(500, 520, 13, -1));
    }

    [Fact]
    public void AfterItAMoveIsTheHands()
    {
        var back = PutBack();
        back.Moved(931, 624, 451, 104);
        Assert.Equal((-400f, 0f), back.Moved(531, 624, -400, 0));
        Assert.Equal((400f, 0f), back.Moved(931, 624, 400, 0));
    }

    // The press that came before the way back was seen is told at the middle of the window, where the bag may be.
    [Fact]
    public void APressBeforeItIsSeenIsWhereThePointerIsPut()
    {
        var back = PutBack();
        Assert.Equal((931f, 624f), back.Place(480, 520));
        back.Moved(931, 624, 451, 104);
        Assert.Equal((480f, 520f), back.Place(480, 520));
    }

    // Where nothing puts it back, nothing is waited for.
    [Fact]
    public void ItIsNotWaitedForLong()
    {
        var back = PutBack();
        for (var i = 1; i < PointerPutBack.Pictures; i++)
        {
            back.Picture();
        }

        Assert.Equal((931f, 624f), back.Place(480, 520));
        back.Picture();
        Assert.Equal((480f, 520f), back.Place(480, 520));
        Assert.Equal((451f, 104f), back.Moved(931, 624, 451, 104));
    }

    [Fact]
    public void WithoutItAllIsAsTold()
    {
        var back = new PointerPutBack();
        back.Picture();
        Assert.Equal((0f, 0f), back.Place(0, 0));
        Assert.Equal((30f, 0f), back.Moved(0, 0, 30, 0));
    }
}
