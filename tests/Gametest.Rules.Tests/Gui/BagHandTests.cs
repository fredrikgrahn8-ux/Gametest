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
        hand.Down(2, 0, true);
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
        hand.Down(down, 0, true);
        Assert.Null(hand.Up(up));
    }

    // The pointer has stood still since the squares came under it: it is on nothing, and what is chosen is not what the hand is on.
    [Fact]
    public void APressBeforeItHasMovedLiftsNothing()
    {
        hand.Down(null, 0, true);
        Assert.Null(hand.Held);
        Assert.Equal(7, hand.Chooses(7));
        Assert.Null(hand.Up(Spots.Throw));
    }

    // The square it came from is marked for just so long.
    [Fact]
    public void ItSaysWhatItHoldsUntilTheButtonIsUp()
    {
        Assert.Null(hand.Held);
        hand.Down(2, 0, true);
        Assert.Equal(2, hand.Held);
        hand.Up(7);
        Assert.Null(hand.Held);
        hand.Down(3, 0, true);
        hand.LetGo();
        Assert.Null(hand.Held);
    }

    // What is held stays the chosen one, whatever the pointer goes over; else it is the one under the pointer.
    [Fact]
    public void WhatIsHeldIsChosenAndNotWhatThePointerGoesOver()
    {
        Assert.Equal(7, hand.Chooses(7));
        Assert.Null(hand.Chooses(null));
        hand.Down(2, 0, true);
        Assert.Equal(2, hand.Chooses(7));
        Assert.Equal(2, hand.Chooses(null));
        hand.Up(7);
        Assert.Equal(7, hand.Chooses(7));
    }

    // Shift may be let go before the button: what was held when it went down counts.
    [Fact]
    public void WhatIsHeldAtThePressCounts()
    {
        hand.Down(2, 0, true, StackKeys.Shift);
        Assert.Equal((2, StackKeys.Shift), hand.ClickedSquare(2));

        // Let go on another it is a drag, whatever was held.
        hand.Down(2, 0, true, StackKeys.Shift);
        Assert.Null(hand.ClickedSquare(7));
        Assert.Equal((2, 7), hand.Up(7));

        hand.Down(2, 0, true, StackKeys.Shift);
        hand.LetGo();
        Assert.Null(hand.ClickedSquare(2));

        // Every release is an Up, also after a click that did something: nothing is held with the button up.
        hand.Down(2, 0, true, StackKeys.Shift);
        Assert.NotNull(hand.ClickedSquare(2));
        Assert.Null(hand.Up(2));
        Assert.Null(hand.Held);
        Assert.Null(hand.ClickedSquare(2));

        // The next press has its own keys.
        hand.Down(2, 0, true);
        Assert.Equal((2, StackKeys.None), hand.ClickedSquare(2));
    }

    // What lay there is gone, or something is asked: it is no click on a square.
    [Fact]
    public void AClickOnWhatIsGoneOrBehindAQuestionIsNone()
    {
        hand.Down(1, 0, true, StackKeys.Shift);
        hand.Look(BagDropTests.AtTheSilo);
        Assert.Equal((1, StackKeys.Shift), hand.ClickedSquare(1));
        hand.Look(BagDropTests.AtTheSilo with { Carried = [BagDropTests.AtTheSilo.Carried[0]], Ore = 0 });
        Assert.Null(hand.ClickedSquare(1));

        Asks();
        hand.Down(2, AskedAtMs + 1_000, true, StackKeys.Shift);
        Assert.Null(hand.ClickedSquare(2));
        hand.Down(Spots.Confirm, AskedAtMs + 1_000, true, StackKeys.Shift);
        Assert.Null(hand.ClickedSquare(Spots.Confirm));
    }

    // Take all is a button as the two of a question are: down and up on it, where the pointer has been seen. No yes and no no.
    [Fact]
    public void TakeAllIsAButtonAndAnswersNothing()
    {
        Press(Spots.TakeAll, 60_000);
        Assert.Null(hand.Held);
        Assert.Null(hand.ClickedSquare(Spots.TakeAll));
        Assert.Equal(Spots.TakeAll, hand.Clicked(Spots.TakeAll));
        Press(Spots.TakeAll, 60_000);
        Assert.Null(hand.Clicked(Spots.BoxFirst));
        Assert.Null(Spots.AnswerOf(Spots.TakeAll));
        Assert.Equal((-303, true), (Spots.TakeAll, Spots.IsButton(Spots.TakeAll)));
    }

    // The window lost the keys, or the bag closed, with the button down.
    [Fact]
    public void AfterItWasLetGoNothingMoves()
    {
        hand.Down(2, 0, true);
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
        Press(Spots.Confirm, AskedAtMs + 450);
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
            hand.Down(square, 60_000, true);
            Assert.Null(hand.Clicked(square));
            Assert.Equal(square, hand.Held);
            hand.LetGo();
            Assert.Null(Spots.AnswerOf(square));

            Asks();
            hand.Down(square, AskedAtMs + 1_000, true);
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
        Press(Spots.Confirm, 0);
        Assert.Equal(Spots.Confirm, hand.Clicked(Spots.Confirm));

        Press(Spots.Confirm, 1_000);
        hand.Changed(1_100);
        Assert.Null(hand.Clicked(Spots.Confirm));
        Press(Spots.Confirm, 1_599);
        Assert.Null(hand.Clicked(Spots.Confirm));
        Press(Spots.Confirm, 1_600);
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
                hand.Down(Spots.Confirm, nowMs, true);
            }

            var answer = mouse.Does == MouseDoes.OnWindow ? Spots.AnswerOf(hand.Clicked(Spots.Confirm)) : null;
            mouse.Up(MouseSide.Left, nowMs + 80);
            return answer;
        }

        Asks();
        hand.Shows(Spots.Confirm);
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
        Press(Spots.Confirm, AskedAtMs + 1_000);
        hand.Look(BagDropTests.AtTheSilo with { Carried = [BagDropTests.AtTheSilo.Carried[0]] });
        Assert.Null(hand.Asked);
        Assert.Null(hand.Clicked(Spots.Confirm));
    }

    // The picture stood still while the hand went to Confirm and pressed, or the hidden pointer was nudged and pressed within one picture: all of it
    // is read at once, long after the half second, and nobody saw the pointer there. The next press, after a picture, counts.
    [Theory]
    [InlineData(null)]
    [InlineData(Spots.Throw)]
    [InlineData(Spots.Decline)]
    [InlineData(1)]
    public void APressCountsOnlyWhereAPictureHasShownThePointer(int? shown)
    {
        Asks();
        hand.Shows(shown);
        hand.Down(Spots.Confirm, AskedAtMs + 5_000, true);
        Assert.Null(hand.Clicked(Spots.Confirm));
        Assert.Equal(1, hand.Asked);

        hand.Shows(Spots.Confirm);
        hand.Down(Spots.Confirm, AskedAtMs + 5_100, true);
        Assert.Equal(BoxAnswer.Confirm, Spots.AnswerOf(hand.Clicked(Spots.Confirm)));
    }

    // It was seen on the button of an earlier question, or before what the button is for was another: that is another button.
    [Fact]
    public void WhatWasShownBeforeAChangeDoesNotCount()
    {
        hand.Shows(Spots.Confirm);
        Asks();
        hand.Down(Spots.Confirm, AskedAtMs + 5_000, true);
        Assert.Null(hand.Clicked(Spots.Confirm));
        hand.Shows(Spots.Confirm);
        hand.Changed(AskedAtMs + 6_000);
        hand.Down(Spots.Confirm, AskedAtMs + 9_000, true);
        Assert.Null(hand.Clicked(Spots.Confirm));
    }

    // A square is lifted at once, as before: nothing is lost by it.
    [Fact]
    public void ASquareNeedsNoPicture()
    {
        hand.Down(2, 0, true);
        Assert.Equal((2, 7), hand.Up(7));
    }

    // Each of these would take the thing out of its square, or another part of it, and the question with it. It stands until it is answered.
    [Fact]
    public void TheKeysThatWouldTakeTheQuestionAwayWait()
    {
        Assert.Equal(["give", "hand", "lamp", "wear", "work"], BagHand.WaitForTheAnswer.Order(StringComparer.Ordinal));
        foreach (var action in BagHand.WaitForTheAnswer)
        {
            Assert.True(hand.Hears(action));
            Asks();
            Assert.False(hand.Hears(action), action);
            hand.LetGo();
            Assert.True(hand.Hears(action));
        }

        // B, Esc and F1 say no, and the old screen is another screen. The rest touches nothing in the bag.
        Asks();
        foreach (var action in new[] { "bag", "release_mouse", "hand_over", "old_screen", "mark", "channels", "stroll", "way", "safely", "come_along", "fire", "ability_1", "ability_2" })
        {
            Assert.True(hand.Hears(action), action);
        }
    }

    // The cassette in square 1.
    private void Asks() => hand.Asks(1, BagDropTests.AtTheSilo, AskedAtMs);

    // The pointer has been seen where it is pressed, as it is for everybody who aims.
    private void Press(int? at, long nowMs)
    {
        hand.Shows(at);
        hand.Down(at, nowMs, true);
    }

    private BoxAnswer? Answer(int? down, int? up, long afterMs)
    {
        Press(down, AskedAtMs + afterMs);
        return Spots.AnswerOf(hand.Clicked(up));
    }

    // What is held is not taken by the button that takes all: nothing comes of letting it go there, and so the button does not look as if it did.
    [Fact]
    public void WhatIsHeldPointsAtNoTakeAll()
    {
        var hand = new BagHand();
        Assert.Equal(Spots.TakeAll, hand.PointsAt(Spots.TakeAll));
        hand.Down(3, 1_000, true);
        Assert.Null(hand.PointsAt(Spots.TakeAll));
        Assert.Equal((Spots.Throw, 4, null), (hand.PointsAt(Spots.Throw), hand.PointsAt(4), hand.PointsAt(null)));
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(BagDropTests.AtTheSilo, 0, Spots.TakeAll).Does);
        hand.Up(Spots.TakeAll);
        Assert.Equal(Spots.TakeAll, hand.PointsAt(Spots.TakeAll));
    }
}
