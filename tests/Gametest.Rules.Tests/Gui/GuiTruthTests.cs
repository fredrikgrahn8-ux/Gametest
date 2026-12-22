using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The screen says what the rules do, and offers nothing that they refuse.
public class GuiTruthTests
{
    private static readonly Carried Torch = new(GearThings.CuttingTorch, GearPlace.None);
    private static readonly Carried Tool = new(GearThings.TestTool, GearPlace.None);
    private static readonly Carried Suit = new(GearThings.TestSuit, GearPlace.None);
    private static readonly Carried Cassette = new(CellThings.Cassette, GearPlace.None);
    private static readonly Carried ToolInHand = Tool with { Place = GearPlace.Tool };
    private static readonly Carried TorchInHand = Torch with { Place = GearPlace.Tool };
    private static readonly SiloHere Lock = new(1, WorkWay.Fast, Silo.Ore);
    private static readonly Countdown LockCounts = new(DisturbanceKind.LockCountdown, 8);

    // I1: the limits hold for what lies in the pack, and so does the figure.
    [Fact]
    public void TheBagsLoadIsWhatLiesInIt()
    {
        var bag = Shown(new() { BagOpen = true, Carried = [Suit with { Place = GearPlace.ChestPlate }, ToolInHand, Cassette, Torch] })[0];
        Assert.Equal(["14.7 of 30 kg, 39 of 65 l"], bag.Facts);
        Assert.Equal(["empty"], Shown(new() { BagOpen = true, Carried = [ToolInHand] })[0].Facts);
    }

    // I2: a thing the rules would refuse.
    [Fact]
    public void AThingThatDoesNotFitSaysSoWithoutAKey()
    {
        var tooBig = Assert.Single(Shown(new() { Thing = CellThings.Cassette, Carried = [Suit, Torch] }));
        Assert.Equal((string.Empty, "The cassette does not fit"), (tooBig.Key, tooBig.Title));
        Assert.Equal(["19 l too big"], tooBig.Facts);
        var tooHeavy = Assert.Single(Shown(new() { Thing = CrateRecipe.Heavy, Carried = [Torch] }));
        Assert.Equal(["0.9 kg too heavy"], tooHeavy.Facts);
        Assert.Equal("E", Shown(new() { Thing = CellThings.Cassette, Carried = [Suit with { Place = GearPlace.ChestPlate }, Torch] })[0].Key);
    }

    [Fact]
    public void AThingThatDoesNotFitDoesNotStandInTheSilosWayOrAComrades()
    {
        var state = new GuiState { Thing = CellThings.Cassette, Carried = [Suit, Torch], Silo = new(0, WorkWay.Quiet, Silo.Ore) };
        Assert.Equal("Break the casing", Shown(state)[0].Title);
        Assert.Equal("Give the test suit to Player 2", Shown(state with { Silo = null, Comrade = new(2, ThingKind.Suit) })[0].Title);
    }

    [Fact]
    public void WhileSomethingMovesTheBagDoesNotOfferToMoveMore()
    {
        var bag = Shown(new() { BagOpen = true, Carried = [Torch with { Chosen = true }, Tool], Coming = new(ThingKind.Tool, 3) });
        Assert.Equal((string.Empty, "hands are busy"), (bag[1].Key, bag[1].Facts[0]));
        Assert.Equal((string.Empty, "done in 3 s"), (bag[2].Key, bag[2].Facts[0]));
        var putDown = Shown(new() { BagOpen = true, Carried = [Cassette with { Chosen = true }, Tool], Coming = new(ThingKind.Tool, 3) });
        Assert.Equal(("E", "put down"), (putDown[1].Key, putDown[1].Facts[^1]));
    }

    [Fact]
    public void ASecondSuitIsNotOffered()
    {
        var bag = Shown(new() { BagOpen = true, Carried = [Suit with { Place = GearPlace.ChestPlate }, Suit with { Chosen = true }] });
        Assert.Equal((string.Empty, "you wear one already"), (bag[1].Key, bag[1].Facts[0]));
    }

    // The tool that leaves the hand needs its room in the pack.
    [Fact]
    public void ASwapThatHasNoRoomIsNotOffered()
    {
        Carried[] full = [TorchInHand, Tool with { Chosen = true }, Suit, new(CellThings.Pack, GearPlace.None)];
        var bag = Shown(new() { BagOpen = true, Carried = full });
        Assert.Equal((string.Empty, "cannot swap tools"), (bag[1].Key, bag[1].Facts[0]));
        var silo = Shown(new() { Silo = Lock, Carried = full })[0];
        Assert.Equal(("E", "Bypass the lock"), (silo.Key, silo.Title));
        Assert.Contains("cannot swap tools", silo.Facts);
        var countdown = Shown(new() { Countdown = LockCounts, Carried = full })[0];
        Assert.Equal((string.Empty, "Take out the breaching tool"), (countdown.Key, countdown.Title));
        Assert.Equal(["8 s", "cannot swap tools"], countdown.Facts);
        Assert.EndsWith("Roll the wheel to quiet, and it stops.", countdown.Why, StringComparison.Ordinal);
    }

    // The way belongs to the one who works the step.
    [Fact]
    public void OnlyTheOneWhoWorksIsToldToRollTheWheel()
    {
        var state = new GuiState { Countdown = LockCounts, Silo = Lock with { Pause = JobPause.OtherHand } };
        Assert.Equal("The lock counts down to an alarm. Warn the one who works.", Shown(state)[0].Why);
        Assert.EndsWith("Roll the wheel to quiet, and it stops.", Shown(state with { Silo = Lock with { Working = true } })[0].Why, StringComparison.Ordinal);
    }

    // I3: only a swap pauses the work and its countdown.
    [Fact]
    public void OnlyASwapMakesTheCountdownAndTheWorkWait()
    {
        var swap = new GuiState { Countdown = LockCounts, Carried = [TorchInHand, Tool], Coming = new(ThingKind.Tool, 3) { Swaps = true } };
        Assert.Equal("The lock counts down to an alarm, but waits while you swap. Then press 1.", Shown(swap)[0].Why);
        Assert.Equal(["8 s", "done in 3 s"], Shown(swap)[0].Facts);
        var single = new GuiState { Countdown = LockCounts, Carried = [Tool], Coming = new(ThingKind.Tool, 3) };
        Assert.Equal("The lock counts down to an alarm, and does not wait. Then press 1.", Shown(single)[0].Why);
        Assert.Equal("Work waits until then.", Shown(swap with { Countdown = null })[0].Why);
        Assert.Equal("You can go on meanwhile.", Shown(single with { Countdown = null })[0].Why);
        Assert.Equal("Bypass the lock", Shown(single with { Countdown = null, Silo = Lock with { Working = true } })[0].Title);
        Assert.Equal("Taking out the breaching tool", Shown(swap with { Countdown = null, Silo = Lock })[0].Title);
    }

    [Theory]
    [InlineData(ThingKind.Suit, GearPlace.ChestPlate, "Putting on the test suit")]
    [InlineData(ThingKind.Suit, GearPlace.None, "Putting away the test suit")]
    [InlineData(ThingKind.Torch, GearPlace.Tool, "Taking out the cutting torch")]
    public void EveryMoveHasItsWords(ThingKind kind, GearPlace to, string title)
    {
        var card = Assert.Single(Shown(new() { Coming = new(kind, 7) { To = to } }));
        Assert.Equal((string.Empty, title), (card.Key, card.Title));
        Assert.Equal(["7 s"], card.Facts);
    }

    // I4: the rules bring a disturbance once in a step.
    [Theory]
    [InlineData(DisturbancePhase.Answered)]
    [InlineData(DisturbancePhase.WentOff)]
    public void WhatHasBeenAnsweredOrHasGoneOffIsNotThreatenedAgain(DisturbancePhase phase)
    {
        var ahead = Shown(new() { Silo = Lock })[0];
        Assert.Contains("An alarm can start.", ahead.Why, StringComparison.Ordinal);
        Assert.Contains("no breaching tool", ahead.Facts);
        var settled = Shown(new() { Silo = Lock with { Phase = phase } })[0];
        Assert.DoesNotContain("alarm", settled.Why, StringComparison.Ordinal);
        Assert.DoesNotContain("no breaching tool", settled.Facts);
        Assert.Equal("Bypass the lock", Shown(new() { Silo = Lock with { Phase = phase }, Carried = [Tool] })[0].Title);
        Assert.DoesNotContain("jam", Shown(new() { Silo = Lock with { StepsDone = 0, Phase = phase } })[0].Why, StringComparison.Ordinal);
    }

    // I5: true both while the other works and after.
    [Fact]
    public void AStepSomeoneElseHasBegunDoesNotSayThatTheyLeft()
    {
        var card = Shown(new() { Silo = Lock with { BegunByOther = true, SecondsDone = 9 } })[0];
        Assert.StartsWith("Someone else has begun it. If you take over, it restarts.", card.Why, StringComparison.Ordinal);
        Assert.Equal("restarts", card.Facts[0]);
    }

    // I6: a player notices by distance and pace alone; hills count for buoys.
    [Fact]
    public void TheAdviceAgainstAPlayerIsWhatWorksAgainstAPlayer()
    {
        Assert.Equal(
            "Move away. Beyond 10 m you go unnoticed if you stand still.",
            Shown(new() { Notice = new(NoticedBy.Player, 2, Channels.Light, GuiSide.Left) })[0].Why);
        Assert.Equal(
            "Stand still. They notice walking 25 m away and running 80 m away.",
            Shown(new() { Notice = new(NoticedBy.Player, 2, Channels.Sound, GuiSide.Left), Silo = Lock with { Working = true } })[1].Why);
        Assert.Equal(Perception.NotNoticed, Signature.Perceive(Movement.Still, Signature.CloseRangeCm + 1));
        Assert.Equal(
            "Put a hill between you and the buoy.",
            Shown(new() { Notice = new(NoticedBy.Buoy, 2, Channels.Heat, GuiSide.Left) })[0].Why);
        Assert.Equal(
            "Slow down, or put a hill between you and the buoy.",
            Shown(new() { Notice = new(NoticedBy.Buoy, 2, Channels.Sound, GuiSide.Left) })[0].Why);
    }

    // I7: the four cases of the review, each after three times of something else about the same thing.
    [Fact]
    public void ASentenceNeverReadIsShownHoweverWellTheThingIsKnown()
    {
        var quiet = new GuiState { Silo = Lock with { Way = WorkWay.Quiet } };
        var held = new GuiState { Countdown = LockCounts, Carried = [ToolInHand] };
        var walking = new GuiState { Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left) };
        (GuiState Known, GuiState Fresh)[] pairs =
        [
            (quiet, new() { Silo = Lock }),
            (quiet, new() { Silo = Lock with { BegunByOther = true } }),
            (held, new() { Countdown = LockCounts }),
            (walking, walking with { Silo = Lock with { Working = true } }),
        ];
        foreach (var (known, fresh) in pairs)
        {
            var learned = Known(known);
            Assert.All(GuiNow.Of(known, learned, false), i => Assert.Null(i.Why));
            Assert.Contains(GuiNow.Of(fresh, learned, false), i => i.Why is not null);
        }
    }

    // Other numbers in the same sentence are nothing new to read.
    [Fact]
    public void TheSameSentenceWithAnotherNumberIsKnown()
    {
        var learned = Known(new() { Target = new(2, 72) });
        Assert.Null(GuiNow.Of(new() { Target = new(3, 10) }, learned, false)[0].Why);
        Assert.Equal(learned.ToText(), Learned.Read(learned.ToText()).ToText());
    }

    // I8: an open bag does not hide that one is noticed.
    [Fact]
    public void TheOpenBagLetsTheNoticeThrough()
    {
        var state = new GuiState { BagOpen = true, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left), Target = new(2, 50) };
        Assert.Equal([GuiKind.Bag, GuiKind.Notice], Shown(state).Select(i => i.Kind).Distinct());
        Assert.Equal(
            [GuiKind.Countdown, GuiKind.Bag, GuiKind.Notice],
            Shown(state with { Countdown = LockCounts }).Select(i => i.Kind).Distinct());
    }

    // What the client guards for today.
    [Fact]
    public void WhatHasNoWordsIsNotShownAndNumbersStayInRange()
    {
        Assert.Empty(Shown(new() { Countdown = new(DisturbanceKind.None, 5) }));
        Assert.Empty(Shown(new() { Countdown = new((DisturbanceKind)77, 5) }));
        Assert.Equal("0 s", Shown(new() { Countdown = LockCounts with { SecondsLeft = -5 } })[0].Facts[0]);
        Assert.Equal("100 %", Shown(new() { Target = new(2, 1234) })[0].Title);
        Assert.Equal("0 %", Shown(new() { Target = new(2, -3) })[0].Title);
        Assert.Empty(Shown(new() { Silo = new(Silo.Steps.Count, WorkWay.Fast, -1) })[0].Facts);
    }

    [Fact]
    public void WorkOutOfReachOrWithBusyHandsOffersNoKey()
    {
        var far = Shown(new() { Silo = Lock with { Pause = JobPause.OutOfReach } })[0];
        var busy = Shown(new() { Silo = Lock with { Pause = JobPause.HandsBusy } })[0];
        Assert.Equal((string.Empty, "step closer"), (far.Key, far.Facts[0]));
        Assert.Equal((string.Empty, "hands are busy"), (busy.Key, busy.Facts[0]));
    }

    [Fact]
    public void TheDotsSayThatAltShowsMore() =>
        Assert.True(Shown(new() { InHand = GuiWords.Carbine(0, 0) })[0].HasMore);

    // What the wheel does is said as it is in every step.
    [Fact]
    public void SlowerIsQuieterInEveryStep()
    {
        foreach (var step in Silo.Steps)
        {
            Assert.True(step.Quiet.Seconds > step.Safe.Seconds && step.Safe.Seconds > step.Fast.Seconds);
            Assert.True(step.Quiet.Sound < step.Safe.Sound && step.Safe.Sound < step.Fast.Sound);
            Assert.True(step.Quiet.Vibration < step.Safe.Vibration && step.Safe.Vibration < step.Fast.Vibration);
        }
    }

    private static IReadOnlyList<GuiItem> Shown(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);

    private static Learned Known(GuiState state) => Enumerable.Range(0, Learned.FirstTimes).Aggregate(
        Learned.Nothing,
        (learned, _) => GuiNow.Of(state, learned, true).Where(i => i.Learns.Length > 0).Aggregate(learned, (l, i) => l.With(i.Learns)));
}
