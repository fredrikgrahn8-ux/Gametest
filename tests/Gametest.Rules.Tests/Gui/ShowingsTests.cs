using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// When something shown counts as shown.
public class ShowingsTests
{
    private const long Start = 1_000_000;

    private static readonly IReadOnlyList<GuiItem> ACrate = Of(new() { Thing = CellThings.Pack });
    private static readonly IReadOnlyList<GuiItem> ANotice = Of(new() { Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left) });
    private static readonly string Crate = ACrate[0].Learns;
    private static readonly string Notice = ANotice[0].Learns;

    [Fact]
    public void AShowingIsCountedOnceWhenTheThingHasGoneAwayAndNotEachTurn()
    {
        var (showings, learned) = (Showings.None, Learned.Nothing);
        for (var ms = 0; ms <= 5000; ms += 100)
        {
            (showings, learned) = showings.Next(ACrate, Start + ms, learned);
        }

        Assert.Equal(0, learned.Times(Crate));
        (showings, learned) = showings.Next([], Start + 5100, learned);
        Assert.Equal(1, learned.Times(Crate));
        (_, learned) = showings.Next([], Start + 5200, learned);
        Assert.Equal(1, learned.Times(Crate));
    }

    [Theory]
    [InlineData(1499, 0)]
    [InlineData(1500, 1)]
    public void AShowingCountsFromOneAndAHalfSeconds(int ms, int times)
    {
        var (showings, learned) = Showings.None.Next(ACrate, Start, Learned.Nothing);
        (_, learned) = showings.Next([], Start + ms, learned);
        Assert.Equal(times, learned.Times(Crate));
    }

    [Fact]
    public void ANoticeThatFlickersTeachesNothing()
    {
        var (showings, learned) = (Showings.None, Learned.Nothing);
        for (var turn = 0; turn < 100; turn++)
        {
            (showings, learned) = showings.Next(turn % 2 == 0 ? ANotice : [], Start + (turn * 1000), learned);
        }

        Assert.Equal(0, learned.Times(Notice));
    }

    [Fact]
    public void EachThingHasItsOwnTime()
    {
        var (showings, learned) = Showings.None.Next(ACrate, Start, Learned.Nothing);
        (showings, learned) = showings.Next([.. ACrate, .. ANotice], Start + 1000, learned);
        (_, learned) = showings.Next([], Start + 2000, learned);
        Assert.Equal((1, 0), (learned.Times(Crate), learned.Times(Notice)));
    }

    [Fact]
    public void AClockThatGoesBackCountsNothing()
    {
        var (showings, learned) = Showings.None.Next(ACrate, Start, Learned.Nothing);
        (_, learned) = showings.Next([], 0, learned);
        Assert.Equal(0, learned.Times(Crate));
    }

    [Fact]
    public void RestingMarksTeachWhatAltDoesAndNothingWhenTheyDoNotSayIt()
    {
        var rests = new GuiState { InHand = GuiWords.Carbine(0, 0) };
        var (showings, learned) = Showings.None.Next(Of(rests), Start, Learned.Nothing);
        (_, learned) = showings.Next([], Start + 5000, learned);
        Assert.Equal("1 The dots are what you can do: hold [Alt]\n", learned.ToText());

        var counts = rests with { Countdown = new(DisturbanceKind.LockCountdown, 8) };
        (showings, learned) = Showings.None.Next(Of(counts).Where(i => i.Kind == GuiKind.Dots).ToList(), Start, Learned.Nothing);
        (_, learned) = showings.Next([], Start + 5000, learned);
        Assert.Equal(string.Empty, learned.ToText());
    }

    private static IReadOnlyList<GuiItem> Of(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);
}
