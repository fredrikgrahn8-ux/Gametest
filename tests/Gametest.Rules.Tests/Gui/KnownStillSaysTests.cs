using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// Review of 24 December 2026: a price, a cost, a danger and a way out are never counted away.
public class KnownStillSaysTests
{
    private static string Known(GuiState state, GuiKind kind)
    {
        var item = Assert.Single(GuiNow.Of(state, GuiNow.LearnedOf(state), false), i => i.Kind == kind);
        Assert.Null(item.Why);
        Assert.InRange(item.Words, 1, GuiNow.CardWordsKnownAtMost);
        return string.Join(" / ", (string[])[item.Title, .. item.Facts]);
    }

    [Fact]
    public void TheOrdersPriceIsSaidAlsoWhenTheSiloIsEmptied()
    {
        var free = new GuiState { Town = new(OutpostPlace.Board) { Order = OrderIs.Free, Now = new(Buyer.HighestPriceWh, 200_000, 0, new(OrderNow.NoOne, 250, 250), 0) } };
        Assert.Equal("Take the order / 350 ore for 28.0 cells / the silo is emptied", Known(free, GuiKind.Card));
        Assert.Equal("Take the order / 350 ore wanted / for 28.0 cells", Known(free with { Town = free.Town! with { Now = free.Town.Now! with { SiloOre = 450 } } }, GuiKind.Card));
    }

    [Fact]
    public void ThatAStepStartsOverIsACost() => Assert.Equal(
        "It does not go by itself / a new press starts it over",
        Known(new() { Word = new(WordKind.NotByItself, (int)SafelyReason.PressAgain, Silo.Steps[0]) }, GuiKind.Word));

    [Fact]
    public void ThatOneMoreHitTakesOneDownIsADanger() =>
        Assert.Equal("Suit 0 % / you are hurt / one more hit downs you", Known(new() { Suit = new(0, BodyState.Damaged) }, GuiKind.Self));

    // Where one practises, what hit and when one stands up are told in every fall, however many there have been.
    [Theory]
    [InlineData(1, "You are down / an aimed shot from Player 1 / 6 s")]
    [InlineData(0, "You are down / an aimed shot / you stand up in 6 s")]
    public void WhatHitAndTheSecondsAreTheState(byte by, string says) =>
        Assert.Equal(says, Known(new() { Word = new(WordKind.Down), Trial = new(6, TrialHit.AimedShot, by), Suit = new(0, BodyState.Downed) }, GuiKind.Word));

    [Theory]
    [InlineData(WordKind.Fault, "The game cannot go on / F3 says why")]
    [InlineData(WordKind.Trouble, "Something went wrong / F3 says what")]
    public void WhereTheReasonStandsIsTheWayOn(WordKind kind, string says) => Assert.Equal(says, Known(new() { Word = new(kind) }, GuiKind.Word));

    // Whatever is chosen in the bag, what E does and what the bag weighs without it are never counted away, nor crowded out.
    [Fact]
    public void WhatTheBagWeighsWithoutTheChosenIsAlwaysSaid()
    {
        foreach (var recipe in new[] { CrateRecipe.First, CellThings.Pack, CellThings.Cassette, GearThings.TestTool, GearThings.CuttingTorch, GearThings.TestSuit })
        {
            var state = new GuiState { BagOpen = true, Carried = [new(recipe, GearPlace.None, 500), new(GearThings.CuttingTorch, GearPlace.None)], ChosenSlot = 0 };
            var line = GuiNow.Of(state, GuiNow.LearnedOf(state), false)[^1];
            var goesOn = GearPlaces.PlacesFor(CellThings.KindOf(recipe)).Count > 0;
            Assert.Equal((goesOn ? "E" : string.Empty, "without this 6.0 kg"), (line.Key, line.Facts[^1]));
            Assert.InRange(line.Words, 1, GuiNow.CardWordsKnownAtMost);
        }
    }

    // At the lock's repair one is told who does which step, though the ore on the back has a way home.
    [Fact]
    public void TheStepsStandBesideTheRepairThatOneWorksAt()
    {
        var state = new GuiState
        {
            Ore = 450, Goal = new(GoalIs.Deliver, GuiSide.Behind, 790), Silo = new(1, WorkWay.Safe, 0) { Job = JobKind.Repair, Lock = new(0, 100), Party = new(0b001, 0, true), Working = true, SecondsDone = 9 },
        };
        Assert.Contains(GuiNow.Of(state, Learned.Nothing, false), i => i.Kind == GuiKind.Steps);
        Assert.DoesNotContain(GuiNow.Of(state with { Silo = state.Silo with { Working = false, SecondsDone = 0 } }, Learned.Nothing, false), i => i.Kind == GuiKind.Steps);
    }
}
