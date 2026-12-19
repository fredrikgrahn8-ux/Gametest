using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PerceptionShownTests
{
    private static WorldState World(params (int Player, Perception NoticesYou)[] others) =>
        new(1, [.. others.Select(o => new Other(o.Player, new State(0, 0, 0), (byte)o.NoticesYou))]);

    private static Perception ShownAfter(PerceptionShown shown, long atMs, params (int Player, Perception NoticesYou)[] others) =>
        shown.Take(World(others), atMs)[others[0].Player];

    [Fact]
    public void TheFirstSightingShowsAtOnce()
    {
        var shown = new PerceptionShown();

        Assert.Equal(Perception.Heard, ShownAfter(shown, 0, (7, Perception.Heard)));
        Assert.Equal(Perception.Heard, shown.Of(7));
    }

    [Fact]
    public void AOneTurnBlipAtAHandOverNeverShows()
    {
        var shown = new PerceptionShown();

        Perception[] seen =
        [
            ShownAfter(shown, 0, (7, Perception.Heard)),
            ShownAfter(shown, 67, (7, Perception.NotNoticed)),
            ShownAfter(shown, 133, (7, Perception.Heard)),
            ShownAfter(shown, 200, (7, Perception.Heard)),
        ];

        Assert.All(seen, p => Assert.Equal(Perception.Heard, p));
    }

    [Fact]
    public void ARealChangeShowsAtItsSecondWorldState()
    {
        var shown = new PerceptionShown();
        ShownAfter(shown, 0, (7, Perception.Heard));

        Assert.Equal(Perception.Heard, ShownAfter(shown, 67, (7, Perception.NotNoticed)));
        Assert.Equal(Perception.NotNoticed, ShownAfter(shown, 133, (7, Perception.NotNoticed)));
    }

    [Fact]
    public void TwoDifferentNewValuesInARowDoNotShow()
    {
        var shown = new PerceptionShown();
        ShownAfter(shown, 0, (7, Perception.Seen));

        Assert.Equal(Perception.Seen, ShownAfter(shown, 67, (7, Perception.Heard)));
        Assert.Equal(Perception.Seen, ShownAfter(shown, 133, (7, Perception.NotNoticed)));
        Assert.Equal(Perception.NotNoticed, ShownAfter(shown, 200, (7, Perception.NotNoticed)));
    }

    [Fact]
    public void EachPlayerIsHeldOnItsOwn()
    {
        var shown = new PerceptionShown();
        shown.Take(World((7, Perception.Heard), (8, Perception.Seen)), 0);

        var next = shown.Take(World((7, Perception.NotNoticed), (8, Perception.Seen)), 67);

        Assert.Equal(Perception.Heard, next[7]);
        Assert.Equal(Perception.Seen, next[8]);
    }

    [Fact]
    public void APlayerAbsentForASecondIsDroppedAndShowsAtOnceWhenBack()
    {
        var shown = new PerceptionShown();
        ShownAfter(shown, 0, (7, Perception.Heard));
        shown.Take(World((8, Perception.Seen)), 999);
        Assert.Equal(Perception.Heard, shown.Of(7));

        shown.Take(World((8, Perception.Seen)), 1000);

        Assert.Null(shown.Of(7));
        Assert.Equal(Perception.NotNoticed, ShownAfter(shown, 1067, (7, Perception.NotNoticed)));
    }

    [Fact]
    public void AFarOtherSentOnceASecondAndKeptMeanwhileStaysSteadied()
    {
        var shown = new PerceptionShown();
        ShownAfter(shown, 0, (7, Perception.Heard));
        for (long atMs = 100; atMs < 1000; atMs += 100)
        {
            shown.Take(World((8, Perception.Seen)), atMs);
            shown.Keep([7, 8], atMs);
        }

        shown.Take(World((8, Perception.Seen)), 1000);
        Assert.Equal(Perception.Heard, shown.Of(7));

        // A one-sample blip a second later is held back, as for an other sent every turn.
        Assert.Equal(Perception.Heard, ShownAfter(shown, 1010, (7, Perception.NotNoticed)));
    }

    [Fact]
    public void KeepIgnoresAnUnknownPlayer()
    {
        var shown = new PerceptionShown();
        shown.Keep([9], 0);

        Assert.Null(shown.Of(9));
        Assert.Throws<ArgumentNullException>(() => shown.Keep(null!, 0));
    }

    [Fact]
    public void NullIsRefused() =>
        Assert.Throws<ArgumentNullException>(() => new PerceptionShown().Take(null!, 0));
}
