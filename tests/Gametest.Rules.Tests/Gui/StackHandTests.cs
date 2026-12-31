using System.Globalization;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// How many of a stack are asked for, and what hangs at the pointer until it is laid down. Nothing is sent of either.
public class StackHandTests
{
    private const int Pile = Spots.BoxFirst - 1;

    private static StackHand Asked(int there = 1_000, int most = 750)
    {
        var hand = new StackHand();
        hand.Opens(Spots.BoxFirst, there, most);
        return hand;
    }

    [Theory]
    [InlineData(1_000, 750, 500)]
    [InlineData(1_000, 300, 300)]
    [InlineData(25, 25, 13)]
    [InlineData(2, 2, 1)]
    public void ItBeginsAtHalfOrAtWhatFits(int there, int most, int count) => Assert.Equal(count, Asked(there, most).Asks!.Count);

    // '<' takes the last one away. The first digit replaces what stood there.
    [Theory]
    [InlineData("25", "25", true)]
    [InlineData("a2-5 ,", "25", true)]
    [InlineData("025", "25", true)]
    [InlineData("751", "750", true)]
    [InlineData("99999999999", "750", true)]
    [InlineData("25<", "2", true)]
    [InlineData("0", "0", false)]
    [InlineData("<", "", false)]
    [InlineData("2<<<", "", false)]
    public void WhatIsTypedIsANumberThatFits(string keys, string shows, bool goes)
    {
        var hand = Asked();
        foreach (var key in keys)
        {
            if (key == '<')
            {
                hand.Erases();
            }
            else
            {
                hand.Types(key);
            }
        }

        Assert.Equal((shows, goes), (hand.Asks!.Typed, hand.Asks.IsNumber));
        Assert.Equal(goes, hand.Accepts());
        Assert.Equal(goes, hand.Hangs is not null);
        Assert.Equal(goes, hand.Asks is null);
    }

    [Theory]
    [InlineData(-1f, 1)]
    [InlineData(0f, 1)]
    [InlineData(1f, 750)]
    [InlineData(2f, 750)]
    public void TheSliderGoesFromOneToWhatFits(float share, int count)
    {
        var hand = Asked();
        hand.Slides(share);
        Assert.Equal(count.ToString(CultureInfo.InvariantCulture), hand.Asks!.Typed);
    }

    [Fact]
    public void ItIsLaidOnTheOtherSideAndNowhereElse()
    {
        var hand = Asked();
        hand.Types('2');
        hand.Types('5');
        hand.Accepts();

        // Beside the squares, on the heading and on a button it hangs on.
        Assert.Null(hand.Lays(null));
        Assert.Null(hand.Lays(Spots.TakeAll));
        Assert.Equal((Spots.BoxFirst, 25), hand.Hangs);

        // A filled square and an empty one are the same: the bag puts it where it goes.
        Assert.Equal((Spots.BoxFirst, 25), hand.Lays(7));
        Assert.Null(hand.Hangs);
        Assert.Null(hand.Lays(7));

        hand.Opens(Spots.BoxFirst, 1_000, 750);
        hand.Accepts();
        Assert.Null(hand.Lays(Spots.BoxFirst - 4));
        Assert.Null(hand.Hangs);
    }

    // 60 ore in the bag, 1000 in the silo, and the breaching tool: 564 have room. Somebody else takes until 200 are left, and then all.
    [Fact]
    public void WhatHangsIsNeverMoreThanLiesThere()
    {
        var sees = BagDropTests.AtTheSilo with { Carried = [new(7, GearThings.TestTool, GearPlace.None)], Beside = BagDropTests.Told(1_000) };
        ClientSees With(int ore) => sees with { Beside = BagDropTests.Told(ore) };
        var (asks, hangs) = (Asked(1_000, 564), Asked(1_000, 564));
        hangs.Accepts();
        foreach (var hand in new[] { asks, hangs })
        {
            hand.Look(sees);
        }

        Assert.Equal((500, 500), (asks.Asks!.Count, hangs.Hangs!.Value.Count));
        foreach (var hand in new[] { asks, hangs })
        {
            hand.Look(With(200));
        }

        Assert.Equal((200, 200, 200), (asks.Asks!.Count, asks.Asks.Most, hangs.Hangs!.Value.Count));

        // More again does not make it more: 200 is what was seen last.
        hangs.Look(sees);
        Assert.Equal(200, hangs.Hangs!.Value.Count);
        foreach (var hand in new[] { asks, hangs })
        {
            hand.Look(With(0));
            Assert.Equal((null, null), (hand.Asks, hand.Hangs));
        }
    }

    // What the slider says stands there as the first number did: a digit replaces it, and Backspace takes all of it.
    [Fact]
    public void ADigitReplacesWhatTheSliderSaid()
    {
        var hand = Asked();
        hand.Types('9');
        hand.Slides(1f);
        hand.Types('4');
        Assert.Equal("4", hand.Asks!.Typed);
        hand.Slides(0.5f);
        hand.Erases();
        Assert.Equal(string.Empty, hand.Asks!.Typed);
    }

    // Nothing is asked and nothing hangs: no key, no slider and no button does anything.
    [Fact]
    public void WithNothingAskedNothingHappens()
    {
        var hand = new StackHand();
        hand.Types('5');
        hand.Erases();
        hand.Slides(1f);
        hand.Look(BagDropTests.AtTheSilo);
        Assert.False(hand.Accepts());
        Assert.Null(hand.Lays(0));
        Assert.Equal((null, null), (hand.Asks, hand.Hangs));
    }

    // While it is asked nothing can be laid down, and what hangs is let go when a new stack is asked about: there is never both.
    [Fact]
    public void ItIsAskedOrItHangsAndNeverBoth()
    {
        var hand = Asked();
        Assert.Null(hand.Lays(7));
        Assert.NotNull(hand.Asks);
        Assert.True(hand.Accepts());
        Assert.False(hand.Accepts());
        Assert.Equal((Spots.BoxFirst, 500), hand.Hangs);
        hand.Types('5');
        hand.Slides(0f);
        Assert.Equal((Spots.BoxFirst, 500), hand.Hangs);
        hand.Opens(3, 60, 60);
        Assert.Null(hand.Hangs);
        Assert.Equal(new StackAsk(3, 60, "30"), hand.Asks);
        hand.LetGo();
        Assert.Equal((null, null), (hand.Asks, hand.Hangs));
    }

    // Out of the bag it is laid in the box, on a filled square or an empty one, and the line that throws away is no place for it.
    [Fact]
    public void OutOfTheBagItIsLaidInTheBox()
    {
        var hand = new StackHand();
        hand.Opens(3, 60, 60);
        hand.Accepts();
        Assert.Null(hand.Lays(Spots.Throw));
        Assert.Null(hand.Lays(Spots.Confirm));
        Assert.Equal((3, 30), hand.Hangs);
        Assert.Equal((3, 30), hand.Lays(Spots.BoxLast));
        hand.Opens(3, 60, 60);
        hand.Accepts();
        Assert.Null(hand.Lays(3));
        Assert.Null(hand.Hangs);
    }

    // The most follows what lies there and what fits, up again too; what is asked for only goes down, and nothing typed stays nothing.
    [Fact]
    public void TheMostFollowsAndTheNumberOnlyGoesDown()
    {
        var sees = BagDropTests.AtTheSilo with { Carried = [], Ore = 0, Beside = BagDropTests.Told(1_000) };
        var hand = Asked();
        hand.Look(sees with { Beside = BagDropTests.Told(200) });
        hand.Look(sees);
        Assert.Equal(new StackAsk(Spots.BoxFirst, 750, "200"), hand.Asks);

        // A comrade gave me something heavy: my own bag has less room.
        hand.Look(sees with { Ore = 650 });
        Assert.Equal(new StackAsk(Spots.BoxFirst, 100, "100"), hand.Asks);
        hand.Erases();
        hand.Look(sees);
        Assert.Equal(new StackAsk(Spots.BoxFirst, 750, string.Empty), hand.Asks);
        hand.Types('0');
        hand.Look(sees with { Ore = 650 });
        Assert.Equal(new StackAsk(Spots.BoxFirst, 100, "0"), hand.Asks);
    }

    // The box or the bag shuts, I fall, the server is silent, or something else has come to lie there: nothing hangs on and nothing is asked. From both sides.
    [Fact]
    public void WhatIsShutOrAnotherThingLetsGoOfBoth()
    {
        ClientSees Packs(params int[] ids) => BagDropTests.AtTheSilo with { Beside = BagDropTests.Told(0, [.. ids.Select(id => (id, CellThings.Pack, 500))]) };
        var ofPile = Packs(31, 32, 33);
        var ofOre = BagDropTests.AtTheSilo;
        (int Spot, ClientSees Before, ClientSees After)[] ways =
        [
            .. new[] { (Pile, ofPile), (Spots.BoxFirst, ofOre), (3, ofOre), (2, ofOre) }.SelectMany(w => new[]
            {
                (w.Item1, w.Item2, w.Item2 with { Beside = null }),
                (w.Item1, w.Item2, w.Item2 with { BagOpen = false }),
                (w.Item1, w.Item2, w.Item2 with { NowMs = w.Item2.BesideAtMs + GuiMatch.BesideSilentMs }),
            }),
            (Pile, ofPile, BagDropTests.AtTheSilo with { Beside = BagDropTests.Told(0, (41, GearThings.CuttingTorch, 0)) }),
            (Pile, ofPile, Packs(51, 52, 53)),
            (3, ofOre, ofOre with { Ore = 0 }),
            (3, ofOre, ofOre with { Slots = [new(3, ThingKind.Pack, [11, 12], 0), new(4, null, [], 60)] }),
        ];
        Assert.All(ways, way =>
        {
            var (asks, hangs) = (new StackHand(), new StackHand());
            foreach (var hand in new[] { asks, hangs })
            {
                hand.Opens(way.Spot, 3, 2);
            }

            Assert.True(hangs.Accepts());
            foreach (var hand in new[] { asks, hangs })
            {
                hand.Look(way.Before);
                Assert.True(hand.Asks is not null || hand.Hangs is not null);
                hand.Look(way.After);
                Assert.Equal((null, null), (hand.Asks, hand.Hangs));
            }
        });
    }

    // Three packs hang of a pile of five, and a comrade takes some: what is left of the pile is what can be laid down.
    [Fact]
    public void OfAPileThoseThatAreLeftAreCounted()
    {
        ClientSees Packs(params int[] ids) => BagDropTests.AtTheSilo with { Beside = BagDropTests.Told(0, [.. ids.Select(id => (id, CellThings.Pack, 500))]) };
        var hand = new StackHand();
        hand.Opens(Pile, 5, 5);
        Assert.Equal(3, hand.Asks!.Count);
        hand.Accepts();
        hand.Look(Packs(31, 32, 33, 34, 35));
        hand.Look(Packs(32, 33, 34, 35));
        Assert.Equal((Pile, 3), hand.Hangs);
        hand.Look(Packs(34, 35));
        Assert.Equal((Pile, 2), hand.Hangs);
        Assert.Equal((Pile, 2), hand.Lays(0));
    }
}
