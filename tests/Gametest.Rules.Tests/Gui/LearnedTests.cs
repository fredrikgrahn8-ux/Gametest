using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// What a player has been shown, and how often.
public class LearnedTests
{
    private static readonly GuiState AtACrate = new() { Thing = Gametest.Logic.Things.CellThings.Pack };

    [Fact]
    public void NothingIsLearnedAtFirst() => Assert.Equal(0, Learned.Nothing.Times("silo step 1"));

    [Fact]
    public void EachKindIsCountedByItself()
    {
        var learned = Learned.Nothing.With("a").With("a").With("b");
        Assert.Equal((2, 1, 0), (learned.Times("a"), learned.Times("b"), learned.Times("c")));
        Assert.Equal(0, Learned.Nothing.Times("a"));
    }

    [Fact]
    public void TheTextHasOneLineForEachKindAndReadsBack()
    {
        var text = Learned.Nothing.With("silo step 2").With("bag").With("bag").ToText();
        Assert.Equal("2 bag\n1 silo step 2\n", text);
        Assert.Equal(text, Learned.Read(text).ToText());
        Assert.Equal(2, Learned.Read(text.Replace("\n", "\r\n", StringComparison.Ordinal)).Times("bag"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\0\u0001￿")]
    [InlineData("2 bag\nrubbish\n")]
    [InlineData("-1 bag\n")]
    [InlineData("0 bag\n")]
    [InlineData("99999999999999999999 bag\n")]
    [InlineData("2 bag\n3 bag\n")]
    [InlineData("2 \n")]
    [InlineData("{ \"bag\": 2 }")]
    public void ABrokenOrStrangeTextReadsAsNothingLearned(string? text)
    {
        var learned = Learned.Read(text);
        Assert.Equal(0, learned.Times("bag"));
        Assert.Equal(string.Empty, learned.ToText());
        Assert.Equal(1, learned.With("bag").Times("bag"));
    }

    [Fact]
    public void TheCountStopsAndNeverTurnsNegative()
    {
        var learned = Learned.Read($"{Learned.MostTimes} bag\n").With("bag");
        Assert.Equal(Learned.MostTimes, learned.Times("bag"));
        Assert.Equal(Learned.MostTimes, Learned.Read(learned.ToText()).Times("bag"));
    }

    [Fact]
    public void AKindThatWouldBreakTheTextIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Learned.Nothing.With(" "));
        Assert.Throws<ArgumentException>(() => Learned.Nothing.With("a\nb"));
    }

    [Fact]
    public void AShowingIsCountedWhenTheThingHasGoneAwayAndNotEachTurn()
    {
        var learned = Learned.Nothing;
        var shown = GuiNow.Of(AtACrate, learned, false);
        var kind = shown[0].Learns;
        for (var turn = 0; turn < 50; turn++)
        {
            var next = GuiNow.Of(AtACrate, learned, false);
            learned = learned.After(shown, next);
            shown = next;
        }

        Assert.Equal(0, learned.Times(kind));
        learned = learned.After(shown, GuiNow.Of(new GuiState(), learned, false));
        Assert.Equal(1, learned.Times(kind));
        learned = learned.After([], []);
        Assert.Equal(1, learned.Times(kind));
    }

    [Fact]
    public void RestingMarksTeachNothing()
    {
        var resting = GuiNow.Of(new GuiState { InHand = GuiWords.Carbine(0, 0) }, Learned.Nothing, false);
        Assert.Equal(string.Empty, Learned.Nothing.After(resting, []).ToText());
    }
}
