using Gametest.Rules.Camera;
using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// The mouse button in the open bag: down on one square and up on another is a move, and down and up on one button of a question its answer.
public class BagHandTests
{
    private const long AskedAtMs = 10_000;

    private readonly BagHand hand = new();

    [Fact]
    public void DownOnOneAndUpOnAnotherIsAMove()
    {
        hand.Down(2, 0);
        Assert.Equal((2, 7), hand.Up(7));

        // The button is up: letting go once more moves nothing.
        Assert.Null(hand.Up(8));
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(2, null)]
    [InlineData(null, 7)]
    [InlineData(null, null)]
    public void AClickAndWhatIsOutsideMoveNothing(int? down, int? up)
    {
        hand.Down(down, 0);
        Assert.Null(hand.Up(up));
    }

    // The pointer has stood still since the squares came under it: it is on nothing, and what is chosen is not what the hand is on.
    [Fact]
    public void APressBeforeItHasMovedLiftsNothing()
    {
        hand.Down(null, 0);
        Assert.Null(hand.Held);
        Assert.Equal(7, hand.Chooses(7));
        Assert.Null(hand.Up(Spots.Throw));
    }

    // The square it came from is marked for just so long.
    [Fact]
    public void ItSaysWhatItHoldsUntilTheButtonIsUp()
    {
        Assert.Null(hand.Held);
        hand.Down(2, 0);
        Assert.Equal(2, hand.Held);
        hand.Up(7);
        Assert.Null(hand.Held);
        hand.Down(3, 0);
        hand.LetGo();
        Assert.Null(hand.Held);
    }

    // What is held stays the chosen one, whatever the pointer goes over; else it is the one under the pointer.
    [Fact]
    public void WhatIsHeldIsChosenAndNotWhatThePointerGoesOver()
    {
        Assert.Equal(7, hand.Chooses(7));
        Assert.Null(hand.Chooses(null));
        hand.Down(2, 0);
        Assert.Equal(2, hand.Chooses(7));
        Assert.Equal(2, hand.Chooses(null));
        hand.Up(7);
        Assert.Equal(7, hand.Chooses(7));
    }

    // The window lost the keys, or the bag closed, with the button down.
    [Fact]
    public void AfterItWasLetGoNothingMoves()
    {
        hand.Down(2, 0);
        hand.LetGo();
        Assert.Null(hand.Up(7));
    }

    [Fact]
    public void ConfirmWantsThePressAndTheReleaseOnIt()
    {
        foreach (var (down, up, answer) in new (int?, int?, BoxAnswer?)[]
        {
            (Spots.Confirm, Spots.Confirm, BoxAnswer.Confirm), (Spots.Decline, Spots.Decline, BoxAnswer.Decline),
            (Spots.Confirm, Spots.Decline, null), (Spots.Decline, Spots.Confirm, null),
            (Spots.Confirm, null, null), (null, Spots.Confirm, null), (1, Spots.Confirm, null), (Spots.Throw, Spots.Confirm, null),
        })
        {
            Asks();
            Assert.Equal(answer, Answer(down, up, 1_000));

            // The button is up: it is said once.
            Assert.Null(hand.Clicked(up));
        }
    }

    // A hand that lets go of the thing and presses in the hurry has not read what is asked.
    [Theory]
    [InlineData(499, false)]
    [InlineData(500, true)]
    public void AnAnswerIsNotHeardAtOnce(long afterMs, bool isHeard)
    {
        Assert.Equal(500, EKey.AfterChoiceMs);
        Asks();
        Assert.Equal(isHeard ? BoxAnswer.Confirm : null, Answer(Spots.Confirm, Spots.Confirm, afterMs));
        Asks();
        Assert.Equal(isHeard ? BoxAnswer.Decline : null, Answer(Spots.Decline, Spots.Decline, afterMs));
        Assert.Equal(1, hand.Asked);
    }

    // It is the press that counts: how long the button is held then makes no answer of it.
    [Fact]
    public void APressBeforeTheHalfSecondIsNoAnswerHoweverLateItIsLetGo()
    {
        Asks();
        hand.Down(Spots.Confirm, AskedAtMs + 450);
        hand.Look(BagDropTests.AtTheSilo with { NowMs = AskedAtMs + 5_000 });
        Assert.Null(hand.Clicked(Spots.Confirm));
        Assert.Equal(1, hand.Asked);
    }

    // A square under the pointer is moved, and is never what a button is; and with a question up nothing behind it is lifted.
    [Fact]
    public void ASquareIsNoButton()
    {
        foreach (var square in new int?[] { 0, 15, Spots.BoxFirst, Spots.BoxLast, Spots.Throw, null })
        {
            hand.Down(square, 60_000);
            Assert.Null(hand.Clicked(square));
            Assert.Equal(square, hand.Held);
            hand.LetGo();
            Assert.Null(Spots.AnswerOf(square));

            Asks();
            hand.Down(square, AskedAtMs + 1_000);
            Assert.Null(hand.Held);
            Assert.Null(hand.Clicked(square));
            Assert.Null(hand.Up(7));
            Assert.Equal(1, hand.Asked);
            hand.LetGo();
        }

        Assert.Equal((-301, -302), (Spots.Confirm, Spots.Decline));
    }

    // What the buttons are for is another. A press from before it was for the first, and just after it nobody has read the second.
    [Fact]
    public void AfterAChangeTheButtonWaitsAnew()
    {
        hand.Down(Spots.Confirm, 0);
        Assert.Equal(Spots.Confirm, hand.Clicked(Spots.Confirm));

        hand.Down(Spots.Confirm, 1_000);
        hand.Changed(1_100);
        Assert.Null(hand.Clicked(Spots.Confirm));
        hand.Down(Spots.Confirm, 1_599);
        Assert.Null(hand.Clicked(Spots.Confirm));
        hand.Down(Spots.Confirm, 1_600);
        Assert.Equal(Spots.Confirm, hand.Clicked(Spots.Confirm));
    }

    // The click that brings one to this window can lie on a button: it is the window's focus and nothing else, and the next one counts.
    [Fact]
    public void ThePressThatGaveTheFocusAnswersNothing()
    {
        var mouse = new MouseHand();
        BoxAnswer? Press(long nowMs)
        {
            if (mouse.Down(MouseSide.Left, onWindow: true, nowMs) == MouseDoes.OnWindow)
            {
                hand.Down(Spots.Confirm, nowMs);
            }

            var answer = mouse.Does == MouseDoes.OnWindow ? Spots.AnswerOf(hand.Clicked(Spots.Confirm)) : null;
            mouse.Up(MouseSide.Left, nowMs + 80);
            return answer;
        }

        Asks();
        mouse.Focused(AskedAtMs + 2_000);
        Assert.Null(Press(AskedAtMs + 2_010));
        Assert.Equal(1, hand.Asked);
        Assert.Equal(BoxAnswer.Confirm, Press(AskedAtMs + 2_010 + MouseHand.FocusMs));
    }

    // The thing went, or is another, with the button down on Confirm: no answer, and no question.
    [Fact]
    public void WhatChangedIsAskedNoMore()
    {
        Asks();
        hand.Down(Spots.Confirm, AskedAtMs + 1_000);
        hand.Look(BagDropTests.AtTheSilo with { Carried = [BagDropTests.AtTheSilo.Carried[0]] });
        Assert.Null(hand.Asked);
        Assert.Null(hand.Clicked(Spots.Confirm));
    }

    // The cassette in square 1.
    private void Asks() => hand.Asks(1, BagDropTests.AtTheSilo, AskedAtMs);

    private BoxAnswer? Answer(int? down, int? up, long afterMs)
    {
        hand.Down(down, AskedAtMs + afterMs);
        return Spots.AnswerOf(hand.Clicked(up));
    }
}
