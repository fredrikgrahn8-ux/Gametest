using Gametest.Rules.Gui;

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
        Assert.Equal(new NumbersPressed(0, true), Press("1", false, false, false, true));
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
        NumbersPressed.Of(key == "1", key == "2", key == "3", oldScreen, tool, marked, counts);
}
