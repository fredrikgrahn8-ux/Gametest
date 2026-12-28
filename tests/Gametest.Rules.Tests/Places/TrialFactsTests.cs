using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Places;

public class TrialFactsTests
{
    private static readonly TrialNow WholeNow = new((byte)TrialState.Whole, 0);
    private static readonly TrialNow Waits = new((byte)TrialState.Waits, 40);

    [Fact]
    public void NothingIsKnownBeforeItIsTold()
    {
        var facts = new TrialFacts();
        facts.Take(new PutBack(1, default), 0);
        Assert.Equal((false, TrialState.Whole, 0, TrialHit.Unknown, (byte)0), (facts.IsTold, facts.State, facts.SecondsLeft(0), facts.What, facts.By));
        Assert.False(facts.TakesNewPlace(0));

        facts.Take(Down(1), 0);
        Assert.Equal((true, TrialState.Down, TrialHit.AimedShot, (byte)1), (facts.IsTold, facts.State, facts.What, facts.By));
    }

    // One who lies there and is taken over by another cell server is told there that it lies there, and no more.
    [Fact]
    public void AServerThatDoesNotKnowWhoShotDoesNotTakeItBack()
    {
        var facts = Told((Down(1), 0), (Down(0) with { What = 0, TurnsLeft = 30 }, 3_000));
        Assert.Equal((TrialHit.AimedShot, (byte)1, 3), (facts.What, facts.By, facts.SecondsLeft(3_000)));

        facts.Take(Waits, 6_000);
        Assert.Equal((TrialHit.Unknown, (byte)0), (facts.What, facts.By));
        facts.Take(WholeNow, 10_000);
        Assert.Equal((TrialHit.Unknown, (byte)0), (facts.What, facts.By));

        // Nor is it said of the next fall, by somebody unseen, also when that comes before all were whole.
        Assert.Equal((TrialHit.AimedShot, (byte)0), (Told((Down(1), 0), (Waits, 6_000), (Down(0), 7_000)).What, Told((Down(1), 0), (Waits, 6_000), (Down(0), 7_000)).By));
    }

    [Fact]
    public void TheSecondsRunOnBetweenMessages()
    {
        var facts = Told((Down(1), 0));
        Assert.Equal((6, 5, 5, 1), (facts.SecondsLeft(0), facts.SecondsLeft(1_000), facts.SecondsLeft(1_001), facts.SecondsLeft(5_999)));
        Assert.Equal((0, 0), (facts.SecondsLeft(6_000), facts.SecondsLeft(60_000)));
        Assert.Equal(6, facts.SecondsLeft(999));

        facts.Take(Waits, 6_000);
        Assert.Equal((4, 0), (facts.SecondsLeft(6_000), facts.SecondsLeft(10_000)));
    }

    [Fact]
    public void WholeIsNewsOnlyAfterAFall()
    {
        var facts = Told((WholeNow, 100));
        Assert.Null(facts.WholeAtMs);

        // Its own fall, or another's: to that one too.
        Assert.Equal(10_000, Told((Down(1), 0), (Waits, 6_000), (WholeNow, 10_000)).WholeAtMs);
        facts.Take(Waits with { TurnsLeft = 100 }, 1_000);
        Assert.Null(facts.WholeAtMs);
        facts.Take(WholeNow, 11_000);
        Assert.Equal(11_000, facts.WholeAtMs);

        // Said again by the next server it is no news, and with the next fall it is over.
        facts.Take(WholeNow, 12_000);
        Assert.Equal(11_000, facts.WholeAtMs);
        facts.Take(Down(1), 13_000);
        Assert.Null(facts.WholeAtMs);
    }

    [Fact]
    public void ANewPlaceIsWaitedForTwoSeconds()
    {
        var facts = Told((Down(1), -6_000));
        Assert.False(facts.TakesNewPlace(-1));
        facts.Take(Waits, 0);
        Assert.True(facts.TakesNewPlace(1_999));
        Assert.False(facts.TakesNewPlace(1_999));

        // With nobody asking it is over, and one who only waited has no new place.
        Assert.True(Told((Down(1), -6_000), (Waits, 0)).TakesNewPlace(2_000));
        Assert.False(Told((Down(1), -6_000), (Waits, 0)).TakesNewPlace(2_001));
        Assert.False(Told((Waits, 0), (WholeNow, 100)).TakesNewPlace(100));

        // All may be whole in the turn it stands up in; and what is said again meanwhile does not take it away.
        Assert.True(Told((Down(1), -6_000), (WholeNow, 0)).TakesNewPlace(100));
        Assert.True(Told((Down(1), -6_000), (Waits, 0), (Waits, 100)).TakesNewPlace(200));

        // It lies there again: what comes then is a step taken back.
        Assert.False(Told((Down(1), -6_000), (Waits, 0), (Down(0), 100)).TakesNewPlace(200));
    }

    // How the body is comes with the positions, which may be lost or late; how it stands with the fall is not lost. So the older word
    // is not gone by, whichever of the two comes first. One who falls lies there from the first of them on.
    [Fact]
    public void ItLiesUntilItIsToldThatItIsUpAndNoLonger()
    {
        var facts = Told((WholeNow, 0));
        Assert.Equal((false, true), (facts.Lies(false), facts.Lies(true)));
        facts.Take(Down(1), 100);
        Assert.Equal((true, true), (facts.Lies(false), facts.Lies(true)));

        // The body first: it lies on until it is told, and its place with that.
        Assert.True(facts.Lies(false));
        facts.Take(Waits, 6_000);
        Assert.False(facts.Lies(false));

        // Again, and the body last.
        facts.Take(Down(1), 7_000);
        Assert.True(facts.Lies(true));
        facts.Take(Waits, 13_000);
        Assert.Equal((false, false, false), (facts.Lies(true), facts.Lies(true), facts.Lies(false)));

        // From then on it is a new fall.
        Assert.True(facts.Lies(true));
    }

    [Fact]
    public void WhereNothingIsToldTheBodyIsGoneBy()
    {
        var facts = new TrialFacts();
        Assert.Equal((true, false, true), (facts.Lies(true), facts.Lies(false), facts.Lies(true)));
    }

    private static TrialNow Down(byte by) => new((byte)TrialState.Down, 60, (byte)TrialHit.AimedShot, by);

    private static TrialFacts Told(params (TrialNow Message, long AtMs)[] told)
    {
        var facts = new TrialFacts();
        foreach (var (message, at) in told)
        {
            facts.Take(message, at);
        }

        return facts;
    }
}
