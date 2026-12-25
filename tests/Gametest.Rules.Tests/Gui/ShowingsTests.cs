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

    // Whole evenings, 24 December 2026: the words at the dots came back ten minutes after Alt had been held, since a showing was counted
    // and not that the player had done it.
    [Fact]
    public void AltHeldForAMomentHasTaughtWhatTheDotsSay()
    {
        var player = new Watching();
        player.Look(2_000);
        Assert.True(player.DotsSay);
        player.Look(3_000, alt: true);

        // At once, and not only when they would have gone by themselves.
        player.Look(300);
        Assert.False(player.DotsSay);
        Assert.True(player.HasDots);
        player.Look(600_000);
        Assert.False(player.DotsSay);

        // Brushing past the key teaches nothing.
        player = new Watching();
        player.Look(1_000);
        player.Look(200, alt: true);
        player.Look(200);
        Assert.True(player.DotsSay);
    }

    // And they stood the whole way, since nothing took their place.
    [Fact]
    public void TheWordsAtTheDotsGoByThemselvesAndComeBackOnce()
    {
        var player = new Watching();
        player.Look(Showings.DotsSayMs - 100);
        Assert.True(player.DotsSay);
        player.Look(300);
        Assert.False(player.DotsSay);
        Assert.True(player.HasDots);
        player.Look(600_000);
        Assert.False(player.DotsSay);

        // Where the dots come again, once; and then no more.
        player.Look(5_000, dots: false);
        player.Look(1_000);
        Assert.True(player.DotsSay);
        player.Look(Showings.DotsSayMs);
        Assert.False(player.DotsSay);
        player.Look(5_000, dots: false);
        player.Look(1_000);
        Assert.False(player.DotsSay);
    }

    [Fact]
    public void AltBringsBackWhatIsLearned()
    {
        var state = new GuiState { Silo = new(1, WorkWay.Fast, Silo.Ore) };
        var learned = GuiNow.LearnedOf(state);
        var screen = ScreenShown.For(learned);
        screen.Look(state, false, Start);
        Assert.All(screen.Items, i => Assert.Null(i.Why));
        screen.Look(state, true, Start + 100);
        Assert.Equal(GuiNow.Of(state, learned, true).Select(i => (i.Title, i.Why)), screen.Items.Select(i => (i.Title, i.Why)));
        Assert.Contains(screen.Items, i => i.Why is not null);
    }

    // The match's screen as the client runs it, a tenth of a second at a time.
    private sealed class Watching
    {
        private const int EveryMs = 100;
        private long now = Start;
        private readonly ScreenShown screen = ScreenShown.For(Learned.Nothing);

        public bool HasDots => screen.Items.Any(i => i.Kind == GuiKind.Dots);

        public bool DotsSay => screen.Items.Any(i => i.Kind == GuiKind.Dots && i.Why is not null);

        public void Look(long forMs, bool alt = false, bool dots = true)
        {
            for (var until = now + forMs; now < until; now += EveryMs)
            {
                screen.Look(new() { InHand = dots ? GuiWords.Carbine(0, 0) : [] }, alt, now);
            }
        }
    }

    private static IReadOnlyList<GuiItem> Of(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);
}
