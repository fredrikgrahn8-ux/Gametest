using Gametest.Logic.Outposts;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What the client keeps of a logout: Esc, the hold of E, and what the server said.
public class LeavingFactsTests
{
    private const uint Now = 1_000;
    private const long HoldMs = (long)(LogOut.HoldSeconds * 1_000);
    private static readonly LeavingNow Outside = new(LogOut.Seconds, 0, 0);

    private static LeavingFacts Told(LeavingNow told)
    {
        var facts = new LeavingFacts();
        facts.Take(told);
        return facts;
    }

    private static LeavingFacts WithTheCard()
    {
        var facts = Told(Outside);
        facts.Escape();
        return facts;
    }

    [Fact]
    public void EscShowsItAndEscTakesItAway()
    {
        var facts = Told(Outside);
        Assert.Null(facts.State(Now));
        facts.Escape();
        Assert.True(facts.IsUp);
        Assert.Equal(new GuiLeaving(LogOut.Seconds, null, 0, 0), facts.State(Now));
        facts.Escape();
        Assert.Equal((null, false), (facts.State(Now), facts.IsUp));

        // A click and a step take it away too, and it says what it takes where one stands now.
        facts.Escape();
        facts.Close();
        Assert.Null(facts.State(Now));
        facts.Escape();
        facts.Take(Outside with { SecondsHere = 0 });
        Assert.Equal(new GuiLeaving(0, null, 0, 0), facts.State(Now));
        Assert.Equal(LeavingDoes.Nothing, facts.Key(false, 0));
    }

    [Fact]
    public void ASecondOfEAsksOnce()
    {
        var facts = WithTheCard();
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, 5_000));
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, 5_000 + (HoldMs / 2)));
        Assert.Equal(0.5, facts.State(Now)!.Held, 6);
        Assert.Equal(LeavingDoes.Ask, facts.Key(true, 5_000 + HoldMs));

        // The key is held on until the server answers, and the card does not go back to its beginning meanwhile.
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, 5_100 + HoldMs));
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, 5_100 + (HoldMs * 2)));
        Assert.Equal(1, facts.State(Now)!.Held, 6);
        facts.Take(Outside with { LeavesAt = Now + 295 });
        Assert.Equal(new GuiLeaving(LogOut.Seconds, 30, 0, 0), facts.State(Now));
        Assert.Equal(new GuiLeaving(LogOut.Seconds, 1, 0, 0), facts.State(Now + 294));
        Assert.Equal(new GuiLeaving(LogOut.Seconds, 0, 0, 0), facts.State(Now + 300));
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, 60_000));
    }

    [Fact]
    public void AShorterHoldAsksNothing()
    {
        var facts = WithTheCard();
        facts.Key(true, 0);
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, HoldMs - 1));
        Assert.Equal(LeavingDoes.Nothing, facts.Key(false, HoldMs));
        Assert.Equal(0, facts.State(Now)!.Held);

        // Two short ones make no long one.
        facts.Key(true, HoldMs + 10);
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, (2 * HoldMs) + 9));
        Assert.Equal(LeavingDoes.Ask, facts.Key(true, (2 * HoldMs) + 10));
    }

    // Down for work, or for a door, when Esc is pressed.
    [Fact]
    public void AHoldFromBeforeTheCardLogsNothingOut()
    {
        var facts = Told(Outside);
        facts.Key(true, 0);
        facts.Escape();
        for (var ms = 0; ms <= 10 * HoldMs; ms += 100)
        {
            Assert.Equal(LeavingDoes.Nothing, facts.Key(true, ms));
            Assert.Equal(0, facts.State(Now)!.Held);
        }

        facts.Key(false, 20_000);
        facts.Key(true, 20_100);
        Assert.Equal(LeavingDoes.Ask, facts.Key(true, 20_100 + HoldMs));
    }

    [Fact]
    public void EscWhileItCountsMeansStay()
    {
        var facts = Told(Outside with { LeavesAt = Now + 200 });
        Assert.Equal(20, facts.State(Now)!.SecondsLeft);
        facts.Escape();
        Assert.Equal(LeavingDoes.Stay, facts.Key(false, 0));
        Assert.Equal(LeavingDoes.Nothing, facts.Key(false, 10));

        // The server says when it is so, and then nothing is left of it on the screen.
        Assert.NotNull(facts.State(Now));
        facts.Take(Outside);
        Assert.Null(facts.State(Now));
    }

    // Esc comes between the ask and its answer: the clock that begins then is broken off too.
    [Fact]
    public void EscJustAfterTheAskMeansStayToo()
    {
        var facts = WithTheCard();
        facts.Key(true, 0);
        Assert.Equal(LeavingDoes.Ask, facts.Key(true, HoldMs));
        facts.Escape();
        Assert.Equal(LeavingDoes.Stay, facts.Key(true, HoldMs + 10));
        Assert.Null(facts.State(Now));
    }

    // The cell server that it was sent to fell: the card is there again, for a new hold.
    [Fact]
    public void AnAskThatNobodyAnswersCanBeMadeAgain()
    {
        var facts = WithTheCard();
        facts.Key(true, 0);
        facts.Key(true, HoldMs);
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, HoldMs + LeavingFacts.AnswerMs));
        Assert.Equal(0, facts.State(Now)!.Held);
        facts.Key(false, 10_000);
        facts.Key(true, 10_100);
        Assert.Equal(LeavingDoes.Ask, facts.Key(true, 10_100 + HoldMs));
    }

    [Fact]
    public void ItIsNotShownToOneWhoIsDown()
    {
        var facts = Told(Outside with { SecondsHere = -1 });
        facts.Escape();
        Assert.Equal((null, false), (facts.State(Now), facts.IsUp));

        // Who falls with it up has it taken away, and it is not there again when they wake.
        facts = WithTheCard();
        facts.Key(true, 0);
        facts.Take(Outside with { SecondsHere = -1 });
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, HoldMs));
        facts.Take(Outside);
        Assert.Null(facts.State(Now));
    }

    [Fact]
    public void WithoutTheRuleEscShowsNothing()
    {
        var facts = new LeavingFacts();
        facts.Escape();
        Assert.Equal((null, false), (facts.State(Now), facts.IsUp));
        facts.Key(false, 0);
        facts.Key(true, 10);
        Assert.Equal(LeavingDoes.Nothing, facts.Key(true, 10_000));
    }

    // One who came back works and shoots after a while, whether the card is up or not.
    [Fact]
    public void HowLongOneWhoCameBackMustWaitIsCounted()
    {
        var facts = Told(Outside with { ReadyAt = Now + 115 });
        Assert.Equal(new GuiLeaving(GuiLeaving.NoCard, null, 0, 12), facts.State(Now));
        facts.Escape();
        Assert.Equal(new GuiLeaving(LogOut.Seconds, null, 0, 2), facts.State(Now + 100));
        facts.Escape();
        Assert.Null(facts.State(Now + 115));
        Assert.Null(facts.State(Now + 5_000));
    }
}
