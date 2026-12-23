using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What the few keys do.
public class GuiKeysTests
{
    [Fact]
    public void ATapDoesWhatTheCardSaysOnce()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.PickUp, e.Look(true, GuiDo.PickUp));
        Assert.Equal(GuiDo.None, e.Look(true, GuiDo.PickUp));
        Assert.Equal(GuiDo.None, e.Look(false, GuiDo.PickUp));
        Assert.Equal(GuiDo.PickUp, e.Look(true, GuiDo.PickUp));
        Assert.False(e.Works);
    }

    [Fact]
    public void WorkIsHeldAndGoesOnThroughEverythingUntilTheKeyIsLetGo()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.None, e.Look(true, GuiDo.Work));
        Assert.True(e.Works);
        e.Look(true, GuiDo.TakeOut);
        Assert.True(e.Works);
        e.Look(true, GuiDo.None);
        Assert.True(e.Works);
        e.Look(false, GuiDo.Work);
        Assert.False(e.Works);
    }

    // The tool that the work needs, and then the work, in one hold.
    [Fact]
    public void HeldOverTheToolItWorksWhenTheToolIsThere()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.TakeOut, e.Look(true, GuiDo.TakeOut));
        e.Look(true, GuiDo.None);
        Assert.False(e.Works);
        e.Look(true, GuiDo.Work);
        Assert.True(e.Works);
    }

    // A thing picked up beside the silo does not begin a step, which could undo a comrade's.
    [Fact]
    public void HeldOverAnythingElseItNeverWorks()
    {
        foreach (var does in new[] { GuiDo.PickUp, GuiDo.Give, GuiDo.PutOn, GuiDo.PutDown, GuiDo.None })
        {
            var e = new EKey();
            e.Look(true, does);
            e.Look(true, GuiDo.Work);
            Assert.False(e.Works);
        }
    }

    // C1: the hold ends at a step that the comrade has or has begun, and stays ended when it is let go again.
    [Theory]
    [InlineData(GuiDo.Wait)]
    [InlineData(GuiDo.TakeOver)]
    public void AHoldEndsAtTheComradesStep(GuiDo theirs)
    {
        var e = new EKey();
        e.Look(true, GuiDo.Work);
        e.Look(true, theirs);
        Assert.False(e.Works);
        e.Look(true, GuiDo.Work);
        Assert.False(e.Works);

        // Nor does the hold that took the tool out begin with theirs.
        e.Look(false, GuiDo.TakeOut);
        e.Look(true, GuiDo.TakeOut);
        e.Look(true, theirs);
        Assert.False(e.Works);
    }

    [Fact]
    public void ANewPressTakesTheStepOverAndHoldsItOnce()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.None, e.Look(true, GuiDo.TakeOver));
        Assert.True(e.Works);

        // Until the server has said whose it is, the screen still says that the comrade has begun it.
        e.Look(true, GuiDo.TakeOver);
        Assert.True(e.Works);
        e.Look(true, GuiDo.Work);
        Assert.True(e.Works);

        // The next step is another: that the comrade has begun it too is not what this press was made for.
        e.Look(true, GuiDo.TakeOver);
        Assert.False(e.Works);
    }

    [Fact]
    public void APressWhileTheComradeWorksDoesNothingEvenWhenTheyLetGo()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.None, e.Look(true, GuiDo.Wait));
        e.Look(true, GuiDo.TakeOver);
        e.Look(true, GuiDo.Work);
        Assert.False(e.Works);
    }

    // I1: with two seconds left and the work let go, the hold that takes the tool out would start the countdown again.
    [Fact]
    public void HeldOverTheToolWhileSomethingCountsItNeverWorks()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.TakeOut, e.Look(true, GuiDo.TakeOut, counts: true));
        e.Look(true, GuiDo.Work, counts: true);
        Assert.False(e.Works);
        e.Look(true, GuiDo.Work);
        Assert.False(e.Works);
        e.Look(false, GuiDo.Work, counts: true);
        e.Look(true, GuiDo.Work, counts: true);
        Assert.True(e.Works);
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("2", true)]
    [InlineData("3", false)]
    public void WhereTheScreenSaysSoOneTakesTheToolOut(string key, bool takesOut)
    {
        foreach (var tool in new[] { false, true })
        {
            NumbersPressed Pressed(bool oldScreen) => NumbersPressed.Of(key == "1", key == "2", key == "3", oldScreen, tool, Shows(marked: true, counts: true), takesOut: true);
            Assert.Equal(takesOut, Pressed(oldScreen: false).TakesOut);
            Assert.False(Pressed(oldScreen: false).Fires);
            Assert.False(Pressed(oldScreen: true).TakesOut);
        }
    }

    // With the bag open while something counts, E is the one that the screen names it for.
    [Fact]
    public void EDoesWhatTheScreenNamesItFor()
    {
        static GuiDo Does(GuiState state) => GuiNow.EDoes(GuiNow.Of(state, Learned.Nothing, false));
        Carried torch = new(GearThings.CuttingTorch, GearPlace.None, 0, true);
        Carried tool = new(GearThings.TestTool, GearPlace.Tool);
        var counts = new GuiState { Silo = new(1, WorkWay.Fast, Silo.Ore) { SecondsDone = 16 }, Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = [tool, torch] };
        Assert.Equal(GuiDo.Work, Does(counts));
        Assert.Equal(GuiDo.PutOn, Does(counts with { BagOpen = true }));
        Assert.Equal(GuiDo.TakeOut, Does(counts with { Carried = [tool with { Place = GearPlace.None }] }));
        Assert.Equal(GuiDo.None, Does(counts with { Coming = new(ThingKind.Tool, 3), Carried = [], Countdown = null, Silo = null }));
        Assert.Equal(GuiDo.PickUp, Does(new() { Thing = CellThings.Pack }));
        Assert.Equal(GuiDo.Give, Does(new() { Comrade = new(2, ThingKind.Pack) }));
        Assert.Equal(GuiDo.PutDown, Does(new() { BagOpen = true, Carried = [new(CellThings.Pack, GearPlace.None, 0, true)] }));
        Assert.Equal(GuiDo.None, Does(new() { Silo = new(1, WorkWay.Fast, Silo.Ore) { Pause = JobPause.OutOfReach } }));
        Assert.Equal(GuiDo.None, Does(new() { Silo = new(4, WorkWay.Fast, 0) }));
        Assert.Equal(GuiDo.None, Does(new()));
    }

    [Theory]
    [InlineData("1", false, false, 1, false)]
    [InlineData("1", false, true, 1, false)]
    [InlineData("1", true, false, 0, true)]
    [InlineData("1", true, true, 1, false)]
    [InlineData("2", false, false, 2, false)]
    [InlineData("2", false, true, 1, false)]
    [InlineData("3", false, true, 2, false)]
    [InlineData("3", false, false, 2, false)]
    public void WithTheQuietScreenTheNumbersAreWhatItShows(string key, bool marked, bool counts, int slot, bool fires) =>
        Assert.Equal(new NumbersPressed(slot, fires), Press(key, oldScreen: false, tool: true, marked, counts));

    [Theory]
    [InlineData("1", 0, true)]
    [InlineData("2", 1, false)]
    [InlineData("3", 2, false)]
    public void WithTheOldScreenTheyAreAsBefore(string key, int slot, bool fires)
    {
        foreach (var (marked, counts) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            Assert.Equal(new NumbersPressed(slot, fires), Press(key, oldScreen: true, tool: true, marked, counts));
        }

        Assert.Equal(new NumbersPressed(0, fires), Press(key, oldScreen: true, tool: false, marked: true, counts: true));
    }

    [Fact]
    public void WithEmptyHandsOnlyOneDoesAnything()
    {
        Assert.Equal(new NumbersPressed(0, true), Press("1", false, false, true, false));

        // While something counts the screen shows no shot, so 1 fires none.
        Assert.Equal(default, Press("1", false, false, true, true));
        Assert.Equal(default, Press("2", false, false, true, true));
        Assert.Equal(default, Press("", false, true, true, true));
    }

    [Fact]
    public void AWordStandsForItsTimeAndAHeavierOneIsNotPushedAside()
    {
        var said = new WordNow();
        Assert.Null(said.Now(0));
        said.Say(new(WordKind.Refused, 1), 0);
        Assert.Equal(WordKind.Refused, said.Now(2_999)!.Kind);
        Assert.Null(said.Now(3_000));
        said.Say(new(WordKind.Hit, 40), 10_000);
        said.Say(new(WordKind.Refused, 1), 10_100);
        Assert.Equal(WordKind.Hit, said.Now(10_200)!.Kind);
        said.Say(new(WordKind.Hit, 20), 10_300);
        Assert.Equal(20, said.Now(12_200)!.Number);
    }

    [Fact]
    public void WhatLastsStandsUntilItIsTakenBackAndTheWorstComesFirst()
    {
        var said = new WordNow();
        said.Say(new(WordKind.Connecting), 0);
        said.Say(new(WordKind.Silent, 3), 0);
        said.Say(new(WordKind.Hit, 40), 0);
        Assert.Equal(new Word(WordKind.Silent, 3), said.Now(100_000));
        said.Say(new(WordKind.Silent, 4), 0);
        Assert.Equal(4, said.Now(0)!.Number);
        said.TakeBack(WordKind.Silent);
        said.TakeBack(WordKind.Connecting);
        Assert.Equal(WordKind.Hit, said.Now(0)!.Kind);
    }

    private static NumbersPressed Press(string key, bool oldScreen, bool tool, bool marked, bool counts) =>
        NumbersPressed.Of(key == "1", key == "2", key == "3", oldScreen, tool, Shows(marked, counts), takesOut: false);

    private static GuiState Shows(bool marked, bool counts) => new()
    {
        Target = marked ? new(2, 50) : null,
        Countdown = counts ? new(DisturbanceKind.LockCountdown, 8) : null,
    };
}
