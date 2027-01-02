using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// The trade with the silo's ore: two bots on the test's server from the order to the pay, and each way it can end.
public class SiloTradeTests
{
    private static readonly int[] Both = [1, 2];

    // The first evening of the week, played once and only read by the tests that ask of it.
    private static readonly Lazy<Evening> First = new(() => new Evening(Habits.Week[0]).Play());

    // How each ending comes about, by what the window is told, the leg it comes on, and what its detail says.
    private static readonly Dictionary<EndReason, (Leg On, string Says, Func<TellingWindow> Told)> Endings = new()
    {
        [EndReason.Paid] = (Leg.Sell, "0 delivered, 100 sold", () => new(Part.Helper) { Order = new(OrderNow.Filled, 600, 600) }),
        [EndReason.NotLetIn] = (Leg.Town, "30 s", () => new(Part.Taker, isWelcomed: false)),
        [EndReason.Lost] = (Leg.Town, "connection", () => new(Part.Taker) { After = (TimeSpan.FromSeconds(3), t => t.Bot.Lose()) }),
        [EndReason.NoWay] = (Leg.Town, "no nearer to", () => new(Part.Taker, new State(Silo.XCm, Silo.ZCm, 0))),
        [EndReason.NoTool] = (Leg.Work, "Tool did not come in the hand in 30 s", () => new(Part.Taker) { PutsInHand = false }),
        [EndReason.OrderIsAnothers] = (Leg.Town, "player 7", () => new(Part.Taker) { Order = new(7, 0, 0) }),
        [EndReason.SiloIsEmpty] = (Leg.Town, "no ore", () => new(Part.Taker) { SiloOre = 0 }),
        [EndReason.NoSecondHand] = (Leg.Work, "120 s at the lift", () => new(Part.Taker) { Job = new(3, 0, false, (byte)JobPause.SecondHand, Step: 3, DoneSteps: 7) }),
        [EndReason.WorkStopped] = (Leg.Work, "1 of 4 steps", () => new(Part.Taker) { Job = new(1, 0, false, (byte)JobPause.OtherHand, Step: 1, DoneSteps: 1) }),
        [EndReason.Down] = (Leg.Out, "went down", () => new(Part.Taker) { After = (TimeSpan.FromSeconds(40), t => t.FallsDown()) }),
        [EndReason.NobodyBuys] = (Leg.Sell, "BuyerIsOut", () => new(Part.Helper) { Order = new(OrderNow.Filled, 600, 600), Sale = new((byte)ToldWhat.BuyerIsOut) }),
        [EndReason.OutOfTime] = (Leg.Town, "the evening is 20 minutes", () => new(Part.Taker) { After = (TimeSpan.FromSeconds(3), t => t.Wait(TimeSpan.FromMinutes(20))) }),
    };

    public static TheoryData<int> EachHabitOfTheWeek => [1, 2, 3, 4, 5, 6, 7];

    public static TheoryData<EndReason> EachReason => [.. Enum.GetValues<EndReason>()];

    [Fact]
    public void TwoBotsPlayTheEveningFromOrderToPay()
    {
        var evening = First.Value;

        Assert.Equal((EndReason.Paid, EndReason.Paid), evening.Reasons);
        Assert.True(evening.Taker.Ended!.CameHome && evening.Helper.Ended!.CameHome);
        Assert.InRange(evening.Minutes, 8, 12);
        AssertPaidAsTheFirstEvening(evening);
        Assert.Equal((500, 500, 0), (evening.Taker.OreLifted, evening.Taker.OreDelivered, evening.Taker.OreSold));
        Assert.Equal((500, 100, 377), (evening.Helper.OreLifted, evening.Helper.OreDelivered, evening.Helper.OreSold));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheLampIsLitOnTheWayHomeAndNotOnTheWayOut(int player)
    {
        var states = First.Value.World.Sent(player).OfType<PlayerState>().ToList();
        var lastWorked = states.FindLastIndex(s => s.Working);
        var leaves = states.FindIndex(lastWorked, s => s.State != states[lastWorked].State);
        var atBoard = states.FindIndex(leaves, s => Outpost.InReach(OutpostPlace.Board, s.State.XCm, s.State.ZCm));

        // It stands at the open silo until it has its half, the one that is refused a second longer, with the lamp out, and lights it as it goes.
        Assert.InRange(leaves - lastWorked, 2, 30);
        Assert.DoesNotContain(states.Take(leaves - 1), s => s.Lamp);
        Assert.DoesNotContain(states.Skip(leaves).Take(atBoard - leaves), s => !s.Lamp);
    }

    [Theory]
    [MemberData(nameof(EachHabitOfTheWeek))]
    public void EveryHabitComesHome(int evening)
    {
        var habit = Habits.Week[evening - 1];
        var played = evening == 1 ? First.Value : new Evening(habit).Play();

        Assert.Equal((EndReason.Paid, EndReason.Paid), played.Reasons);
        Assert.Equal(habit.Way == WorkWay.Safe ? 1000 : 900, played.Taker.OreLifted + played.Helper.OreLifted);
        if (habit.Way == WorkWay.Safe)
        {
            AssertPaidAsTheFirstEvening(played);
        }
        else
        {
            AssertPaidWithTheFastWaysLoss(played);
        }
    }

    [Fact]
    public void AQuietEveningComesHomePaidToo()
    {
        var evening = new Evening(Habits.Quiet).Play();

        Assert.Equal((EndReason.Paid, EndReason.Paid), evening.Reasons);
        AssertPaidAsTheFirstEvening(evening);
        Assert.InRange(evening.Minutes, 12, 18);
    }

    // The quiet way may take so long that twice its time does not fit in the evening.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AQuietEveningThatStallsAtTheSiloSaysSoAndIsHomeBeforeTheEveningIsOver(bool alone)
    {
        var window = new TellingWindow(Part.Taker, habit: Habits.Quiet, alone: alone) { Job = new(1, 0, false, (byte)JobPause.OtherHand, Step: 1, DoneSteps: 1) };

        window.RunUntilEnded();

        Assert.Equal((EndReason.WorkStopped, Leg.Work), (window.Trade.Ended!.Reason, window.Trade.Ended.Leg));
        Assert.Contains("1 of 4 steps", window.Trade.Ended.Detail, StringComparison.Ordinal);
        Assert.InRange(window.Seconds, Silo.TotalSeconds(WorkWay.Quiet), 1_200);
        Assert.True(Outpost.InReach(OutpostPlace.Board, window.At.XCm, window.At.ZCm));
    }

    [Fact]
    public void OutOfTimeSaysHowFarItCame()
    {
        var window = new TellingWindow(Part.Taker) { After = (TimeSpan.FromSeconds(40), t => t.Wait(TimeSpan.FromMinutes(20))) };

        window.RunUntilEnded();

        Assert.Equal((EndReason.OutOfTime, Leg.Out), (window.Trade.Ended!.Reason, window.Trade.Ended.Leg));
        Assert.Equal("the evening is 20 minutes; 0 of 4 steps were done, and the last answer was OrderIsYours", window.Trade.Ended.Detail);
    }

    public static TheoryData<string, string, EndReason, Leg> EachRefusal => new()
    {
        { nameof(TakeOrder), nameof(ToldWhat.LedgerSaidNo), EndReason.OutOfTime, Leg.Town },
        { nameof(MoveLocker), nameof(ThingRefusal.EnoughAlong), EndReason.NoTool, Leg.Town },
        { nameof(PlaceThing), nameof(ThingRefusal.Busy), EndReason.NoTool, Leg.Work },
        { nameof(UseAbility), nameof(ThingRefusal.NotInHand), EndReason.WorkStopped, Leg.Work },
        { nameof(DeliverOre), nameof(ToldWhat.LedgerSaidNo), EndReason.OutOfTime, Leg.Sell },
        { nameof(SellOre), nameof(ToldWhat.OneAtATime), EndReason.OutOfTime, Leg.Sell },
    };

    // The refusal comes half a second after the press.
    [Theory]
    [MemberData(nameof(EachRefusal))]
    public void AfterEveryRefusalItWaitsASecondAndTheEndingNamesIt(string press, string refusal, EndReason reason, Leg on)
    {
        var window = new TellingWindow(press == nameof(SellOre) ? Part.Helper : Part.Taker) { Refused = (press, refusal) };
        window.Order = press == nameof(SellOre) ? new(OrderNow.Filled, 600, 600) : window.Order;
        window.Job = press == nameof(UseAbility)
            ? new(1, 0, true, 0, Step: 1, DoneSteps: 1, Disturbance: (byte)DisturbanceKind.LockCountdown, DisturbancePhase: (byte)DisturbancePhase.Counting)
            : window.Job;

        window.RunUntilEnded();

        var apart = window.PressedAt.Zip(window.PressedAt.Skip(1), (one, next) => (next - one).TotalSeconds).ToList();
        Assert.InRange(apart.Min(), 1.5, 1.7);
        Assert.InRange(apart.Max(), 1.5, 1.7);
        Assert.Equal((reason, on), (window.Trade.Ended!.Reason, window.Trade.Ended.Leg));
        Assert.Contains(refusal, window.Trade.Ended.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWeekIsTheSevenEveningsOfTheTable() => Assert.Equal(
        [
            new(WorkWay.Safe, Pace.Run, Pace.Walk), new(WorkWay.Fast, Pace.Walk, Pace.Walk), new(WorkWay.Safe, Pace.Run, Pace.Run),
            new(WorkWay.Fast, Pace.Run, Pace.Run), new(WorkWay.Fast, Pace.Run, Pace.Walk), new(WorkWay.Fast, Pace.Walk, Pace.Walk),
            new(WorkWay.Fast, Pace.Run, Pace.Run),
        ],
        Habits.Week);

    [Fact]
    public void ADisturbanceIsAnsweredByTheOneWithTheTool()
    {
        var evening = new Evening(Habits.Week[3]).Play();

        var (tool, torch) = (Assert.Single(evening.World.Sent(1).OfType<UseAbility>()), Assert.Single(evening.World.Sent(2).OfType<UseAbility>()));
        Assert.Equal((GearThings.TestTool, (byte)1), (Locker.RecipeOf(tool.ThingId), tool.Slot));
        Assert.Equal((GearThings.CuttingTorch, (byte)1), (Locker.RecipeOf(torch.ThingId), torch.Slot));
        Assert.Equal(0, evening.World.DoneOver);
    }

    [Theory]
    [InlineData(WorkWay.Safe)]
    [InlineData(WorkWay.Fast)]
    public void AloneItAnswersBothDisturbances(WorkWay way)
    {
        var trade = new SiloTrade(Part.Taker, new Habit(way, Pace.Run, Pace.Run), alone: true);
        var world = new TradeWorld(trade);

        world.RunUntil(() => trade.Leg == Leg.Home, TimeSpan.FromMinutes(12));

        Assert.Equal(
            [GearThings.CuttingTorch, GearThings.TestTool],
            world.Sent(1).OfType<UseAbility>().Select(u => Locker.RecipeOf(u.ThingId)));
        Assert.Equal(0, world.DoneOver);
        Assert.Equal((byte?)7, world.Window(1).Job!.DoneSteps);
        Assert.Equal(0, world.Window(1).PutBacks);
    }

    [Fact]
    public void TheOneAtTheLiftGivesUpAndSaysWhy()
    {
        var trade = new SiloTrade(Part.Taker, Habits.Week[0], alone: true);
        var world = new TradeWorld(trade);
        world.RunUntil(() => world.Window(1).Job?.Pause == (byte)JobPause.SecondHand, TimeSpan.FromMinutes(10));
        var atTheLift = world.Now;
        world.RunUntil(() => trade.Leg == Leg.Home, TimeSpan.FromMinutes(5));
        Assert.InRange((world.Now - atTheLift).TotalSeconds, 120, 125);
        Assert.Null(trade.Ended);

        world.RunUntil(() => trade.Ended is not null, TimeSpan.FromMinutes(5));

        Assert.Equal((EndReason.NoSecondHand, Leg.Work), (trade.Ended!.Reason, trade.Ended.Leg));
        Assert.Contains("120 s", trade.Ended.Detail, StringComparison.Ordinal);
        Assert.False(trade.Ended.CameHome);
        Assert.Equal((0, 0), (trade.OreLifted, world.Window(1).Bag!.Ore));
        Assert.Equal(Silo.Ore, world.Book.BalanceOf($"thing:{Silo.ThingId}", "ore"));
        AssertAt(OutpostPlace.Board, world.Sent(1));
        Assert.Equal(0, world.Window(1).PutBacks);
    }

    [Fact]
    public void ALateAnswerIsAskedForAgainAndPaidOnce()
    {
        var evening = new Evening(Habits.Week[0]);
        evening.World.LateLedger(TimeSpan.FromSeconds(1.5));

        evening.Play();

        Assert.Contains(evening.World.Window(2).Told, t => t.What.What == (byte)ToldWhat.OneAtATime);
        Assert.Equal((EndReason.Paid, EndReason.Paid), evening.Reasons);
        AssertPaidAsTheFirstEvening(evening);
    }

    [Fact]
    public void OneThatLeavesInTheMiddleIsNotWaitedForForEver()
    {
        var evening = new Evening(Habits.Week[3]);
        evening.World.RunUntil(() => evening.World.Window(2).Job is { DoneSteps: 7, Working: true }, TimeSpan.FromMinutes(10));
        evening.World.Silent(2);

        evening.World.RunUntil(() => evening.Taker.Ended is not null, TimeSpan.FromMinutes(5));

        Assert.Contains(evening.Taker.Ended!.Reason, new[] { EndReason.NoSecondHand, EndReason.WorkStopped });
        Assert.Equal((EndReason.Lost, Leg.Work), (evening.Helper.Ended!.Reason, evening.Helper.Ended.Leg));
        AssertAt(OutpostPlace.Board, evening.World.Sent(1));
        evening.AssertHolds();
    }

    // A real bot's steps come late, some not at all and some two at a time.
    [Fact]
    public void WithStepsLeftOutAndDoubledTheEveningIsTheSameAndNoOneIsPutBack()
    {
        var evening = new Evening(Habits.Week[0]);
        evening.World.Uneven(seed: 26);

        evening.Play();

        Assert.Equal((EndReason.Paid, EndReason.Paid), evening.Reasons);
        AssertPaidAsTheFirstEvening(evening);
    }

    [Theory]
    [MemberData(nameof(EachReason))]
    public void EachEndingHasItsReason(EndReason reason)
    {
        var (on, says, told) = Endings[reason];
        var window = told();

        window.RunUntilEnded();

        Assert.Equal((reason, on), (window.Trade.Ended!.Reason, window.Trade.Ended.Leg));
        Assert.Contains(says, window.Trade.Ended.Detail, StringComparison.Ordinal);
        Assert.Equal(reason == EndReason.Paid, window.Trade.Ended.CameHome);
    }

    [Fact]
    public void TheHelperLetsTheTakerDeliverFirstAndThenFillsItsOrder()
    {
        var window = new TellingWindow(Part.Helper) { Order = new(7, 0, 0) };
        window.RunUntil(() => window.Trade.Leg == Leg.Sell);
        for (var ore = 100; ore <= 500; ore += 100)
        {
            window.Order = new(7, ore, ore);
            window.RunFor(TimeSpan.FromSeconds(2.5));
        }

        Assert.Null(window.Delivered);
        window.RunFor(TimeSpan.FromSeconds(1));
        Assert.Equal(new DeliverOre(7), window.Delivered);

        window.RunUntilEnded();
        Assert.Equal((EndReason.Paid, 100, 100), (window.Trade.Ended!.Reason, window.Trade.OreDelivered, window.Trade.OreSold));
    }

    // The two come to the open silo at once, and the ledger is slow: one is told to wait, asks again until it is let, and each has its
    // half once.
    [Fact]
    public void WhoIsRefusedAtTheOpenSiloAsksAgainAndEachHasOneHalf()
    {
        var evening = new Evening(Habits.Week[0]);
        evening.World.RunUntil(() => evening.World.Window(1).Job is { DoneSteps: 7 }, TimeSpan.FromMinutes(10));
        evening.World.LateLedger(TimeSpan.FromSeconds(1.5));

        evening.Play();

        int[] asked = [.. Both.Select(p => evening.World.Sent(p).OfType<BesidePress>().Count(b => b is { Do: (byte)BesideDo.Out, Ore: 500 })).Order()];
        Assert.Equal(1, asked[0]);
        Assert.InRange(asked[1], 2, 4);
        Assert.Equal((500, 500), (evening.Taker.OreLifted, evening.Helper.OreLifted));
        Assert.Equal((EndReason.Paid, EndReason.Paid), evening.Reasons);
        AssertPaidAsTheFirstEvening(evening);
    }

    // It has ore from before: that is no half of this silo's, so it asks for one, and only what came is counted.
    [Fact]
    public void OreFromBeforeIsNotWhatItLifted()
    {
        var told = new TellingWindow(Part.Helper) { Job = new(3, 0, true, 0, Ore: 1_000, Step: 3, DoneSteps: 7) { Carried = 23 } };
        told.RunUntil(() => told.Trade.Leg == Leg.Out);
        told.HearOfOre(23);
        told.RunUntil(() => told.Trade.Leg == Leg.Work);
        told.RunFor(TimeSpan.FromSeconds(5));

        told.Job = new(4, 0, false, 0, Ore: 1_000, Step: 4, DoneSteps: 15) { Carried = 23 };
        told.RunFor(TimeSpan.FromSeconds(3));
        Assert.Equal((Leg.Work, 0), (told.Trade.Leg, told.Trade.OreLifted));
        Assert.Contains(told.Asked, p => p is { Do: (byte)BesideDo.Out, Ore: 500 });

        told.Job = told.Job with { Ore = 500, Carried = 523 };
        told.RunFor(TimeSpan.FromSeconds(1));
        Assert.Equal((Leg.Home, 500), (told.Trade.Leg, told.Trade.OreLifted));
    }

    // Its Job is told from the first turn at the silo: first the lift, then all done. Of an odd amount the half has the odd ore.
    [Theory]
    [InlineData(1000, 500)]
    [InlineData(900, 450)]
    [InlineData(901, 451)]
    public void WhatStandsOpenIsTakenByHalves(int there, int asks)
    {
        var told = new TellingWindow(Part.Helper) { Job = new(3, 0, true, 0, Ore: there, Step: 3, DoneSteps: 7) { Carried = 0 } };
        told.RunUntil(() => told.Trade.Leg == Leg.Work);
        told.RunFor(TimeSpan.FromSeconds(5));
        Assert.Empty(told.Asked);

        // The other was first: half of what was there at the lift is asked for all the same.
        told.Job = new(4, 0, false, 0, Ore: there - asks, Step: 4, DoneSteps: 15) { Carried = 0 };
        told.RunFor(TimeSpan.FromSeconds(3));
        Assert.Equal((byte)BesideDo.Open, told.Asked[0].Do);
        Assert.All(told.Asked.Skip(1), p => Assert.Equal(new BesidePress((byte)BesideDo.Out, (byte)BesideKind.Silo, 0, 0, asks), p));
        Assert.InRange(told.Asked.Count, 3, 5);
        Assert.Equal(Leg.Work, told.Trade.Leg);

        told.Job = told.Job with { Ore = 0, Carried = asks };
        told.RunFor(TimeSpan.FromSeconds(1));
        Assert.Equal((Leg.Home, asks), (told.Trade.Leg, told.Trade.OreLifted));
    }

    // None was told of at the lift (-1 is not said, 0 is none): half of what lies there now, and never 0, which means all.
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void WhereNoneWasToldOfAtTheLiftItAsksForHalfOfWhatLiesThere(int atTheLift)
    {
        var told = new TellingWindow(Part.Helper) { Job = new(3, 0, true, 0, Ore: atTheLift, Step: 3, DoneSteps: 7) { Carried = 0 } };
        told.RunUntil(() => told.Trade.Leg == Leg.Work);

        told.Job = new(4, 0, false, 0, Ore: 1_000, Step: 4, DoneSteps: 15) { Carried = 0 };
        told.RunFor(TimeSpan.FromSeconds(3));
        Assert.InRange(told.Asked.Count, 3, 5);
        Assert.All(told.Asked.Skip(1), p => Assert.Equal(((byte)BesideDo.Out, 500), (p.Do, p.Ore)));
    }

    // It is counted from the open silo, whatever it waited for before that. The last window is never told what lies there.
    [Theory]
    [InlineData(1_000, 1_000)]
    [InlineData(-1, -1)]
    public void AnOpenSiloThatGivesNothingIsLeftAfterHalfAMinute(int atTheLift, int there)
    {
        var told = new TellingWindow(Part.Helper) { Job = new(3, 0, false, (byte)JobPause.SecondHand, Ore: atTheLift, Step: 3, DoneSteps: 7) { Carried = 0 } };
        told.RunUntil(() => told.Trade.Leg == Leg.Work);
        told.RunFor(TimeSpan.FromSeconds(60));
        told.Job = new(4, 0, false, 0, Ore: there, Step: 4, DoneSteps: 15) { Carried = 0 };
        var opened = told.Seconds;

        told.RunUntil(() => told.Trade.Leg == Leg.Home);

        Assert.InRange(told.Seconds - opened, 30, 31);
        Assert.DoesNotContain(told.Asked, p => p.Do == (byte)BesideDo.Out && p.Ore < 1);
        Assert.Null(told.Trade.Ended);
        told.RunUntilEnded();
        Assert.Equal((EndReason.WorkStopped, Leg.Work, 0), (told.Trade.Ended!.Reason, told.Trade.Ended.Leg, told.Trade.OreLifted));
        Assert.StartsWith("the silo stood open, and nothing of it came here in 30 s", told.Trade.Ended.Detail, StringComparison.Ordinal);
        Assert.Equal(there > 0, told.Trade.Ended.Detail.EndsWith("; the last press was refused: OneAtATime", StringComparison.Ordinal));
    }

    // The answer comes late, or the bag a while after it: a press that is on its way is not sent again, or it would take two halves.
    [Theory]
    [InlineData(3, 0)]
    [InlineData(0.5, 2.5)]
    public void AHalfThatComesLateIsAskedForOnce(double answerAfter, double bagAfter)
    {
        var told = AtTheLift();
        told.OreAnswers.Enqueue((answerAfter, EmptiedWhat.Took, bagAfter));
        Opens(told);

        told.RunFor(TimeSpan.FromSeconds(8));

        Assert.Equal([500], told.Asked.Where(p => p.Do == (byte)BesideDo.Out).Select(p => p.Ore));
        Assert.Equal((Leg.Home, 500, 500), (told.Trade.Leg, told.Trade.OreLifted, told.Ore));
    }

    [Fact]
    public void AfterARefusalItAsksASecondLaterAndTakesOneHalf()
    {
        var told = AtTheLift();
        told.OreAnswers.Enqueue((0.3, EmptiedWhat.OneAtATime, 0));
        told.OreAnswers.Enqueue((2, EmptiedWhat.Took, 0));
        Opens(told);

        told.RunFor(TimeSpan.FromSeconds(8));

        Assert.Equal([500, 500], told.Asked.Where(p => p.Do == (byte)BesideDo.Out).Select(p => p.Ore));
        Assert.InRange((told.OreAskedAt[1] - told.OreAskedAt[0]).TotalSeconds, 1.3, 1.5);
        Assert.Equal((Leg.Home, 500, 500), (told.Trade.Leg, told.Trade.OreLifted, told.Ore));
    }

    // A refusal of ore from before the press, or the answer to the open that comes after it, says nothing of the press.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnAnswerToSomethingElseDoesNotMakeItAskAgain(bool isFromBefore)
    {
        var told = AtTheLift();
        if (isFromBefore)
        {
            told.Hear(new Emptied((byte)EmptiedWhat.OneAtATime));
            told.RunFor(TimeSpan.FromSeconds(2));
        }

        told.OreAnswers.Enqueue((0, null, 0));
        Opens(told);
        told.RunUntil(() => told.OreAskedAt.Count == 1);
        if (!isFromBefore)
        {
            told.HearRefusal(ThingRefusal.OutOfReach);
        }

        told.RunUntil(() => told.Trade.Leg == Leg.Home);

        Assert.Single(told.OreAskedAt);
        told.RunUntilEnded();
        Assert.StartsWith("the silo stood open, and nothing of it came here in 30 s", told.Trade.Ended!.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptySiloIsLeftAtOnce()
    {
        var told = new TellingWindow(Part.Helper) { Job = new(3, 0, true, 0, Ore: 1_000, Step: 3, DoneSteps: 7) { Carried = 0 } };
        told.RunUntil(() => told.Trade.Leg == Leg.Work);
        told.RunFor(TimeSpan.FromSeconds(5));

        told.Job = new(4, 0, false, 0, Ore: 0, Step: 4, DoneSteps: 15) { Carried = 0 };
        told.RunFor(TimeSpan.FromSeconds(0.3));

        Assert.Equal((Leg.Home, 0), (told.Trade.Leg, told.Asked.Count));
        told.RunUntilEnded();
        Assert.Equal((EndReason.WorkStopped, "the silo was emptied, and nothing of it came here"), (told.Trade.Ended!.Reason, told.Trade.Ended.Detail));
    }

    [Theory]
    [InlineData(EmptiedWhat.Took, false)]
    [InlineData(EmptiedWhat.NotHere, true)]
    [InlineData(EmptiedWhat.OneAtATime, true)]
    [InlineData(EmptiedWhat.NoRoom, true)]
    [InlineData(EmptiedWhat.SomebodyWasFirst, true)]
    public void WhatCameOfOreIsAnAnswer(EmptiedWhat what, bool refuses)
    {
        var at = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var window = new BotWindow();

        window.Take(new Emptied((byte)what), at);

        Assert.Equal(new Answer(what.ToString(), refuses, at), window.Answer);
    }

    [Fact]
    public void AnOrderThatIsNotHungUpIsNotWaitedForAllEvening()
    {
        var window = new TellingWindow(Part.Taker) { Order = null };

        window.RunUntilEnded();

        Assert.Equal((EndReason.OutOfTime, Leg.Town), (window.Trade.Ended!.Reason, window.Trade.Ended.Leg));
        Assert.InRange(window.Seconds, 60, 120);
    }

    [Fact]
    public void WhatWentWrongFirstIsStillToldWhenItDoesNotComeHome()
    {
        var window = new TellingWindow(Part.Taker) { Job = new(3, 0, false, (byte)JobPause.SecondHand, Step: 3, DoneSteps: 7) };
        window.RunUntil(() => window.Trade.Leg == Leg.Home);

        window.Bot.Lose();

        Assert.Equal((EndReason.Lost, Leg.Home), (window.Trade.Ended!.Reason, window.Trade.Ended.Leg));
        Assert.Contains("NoSecondHand", window.Trade.Ended.Detail, StringComparison.Ordinal);
    }

    // The press is on its way when the connection goes: what came of it nobody at this end knows.
    [Theory]
    [InlineData(nameof(TakeOrder), 3)]
    [InlineData(nameof(MoveLocker), 1)]
    public void ALossNamesThePressThatWasNotAnswered(string press, double pressedAgo)
    {
        var window = new TellingWindow(Part.Taker) { Unanswered = press };
        window.RunUntil(() => window.PressedAt.Count == (int)Math.Ceiling(pressedAgo));

        window.Bot.Lose();

        Assert.Equal($"the connection was lost; its {press} was not answered", window.Trade.Ended!.Detail);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(60)]
    public void ALossWithEveryPressAnsweredNamesNone(double seconds)
    {
        var window = new TellingWindow(Part.Taker);
        window.RunFor(TimeSpan.FromSeconds(seconds));

        window.Bot.Lose();

        Assert.Equal("the connection was lost", window.Trade.Ended!.Detail);
    }

    // The answer came, and the connection went before the trade was asked again.
    [Theory]
    [InlineData(nameof(DeliverOre), 100, 0)]
    [InlineData(nameof(SellOre), 0, 100)]
    public void WhatWasToldInTheTurnOfALossIsCounted(string press, int delivered, int sold)
    {
        var window = new TellingWindow(press == nameof(SellOre) ? Part.Helper : Part.Taker);
        window.Order = press == nameof(SellOre) ? new(OrderNow.Filled, 600, 600) : window.Order;
        window.RunUntil(() => window.Answered == press);

        window.Bot.Lose();

        Assert.Equal((EndReason.Lost, Leg.Sell), (window.Trade.Ended!.Reason, window.Trade.Ended.Leg));
        Assert.Equal((delivered, sold), (window.Trade.OreDelivered, window.Trade.OreSold));
    }

    [Fact]
    public void OnceEndedItStaysEndedAndStands()
    {
        var window = new TellingWindow(Part.Taker) { SiloOre = 0 };
        window.RunUntilEnded();
        var (ended, at) = (window.Trade.Ended, window.At);

        window.Bot.Lose();
        window.Wait(TimeSpan.FromMinutes(21));
        window.Turn();

        Assert.Same(ended, window.Trade.Ended);
        Assert.Equal(at, window.At);
    }

    [Fact]
    public void ItSendsNothingAClientCouldNotSend()
    {
        Type[] client = [typeof(PlayerState), typeof(TakeOrder), typeof(DeliverOre), typeof(SellOre), typeof(MoveLocker), typeof(PlaceThing), typeof(UseAbility), typeof(BesidePress)];

        var sent = First.Value.World.Sent(1).Concat(First.Value.World.Sent(2)).Select(m => m.GetType()).ToHashSet();

        Assert.Subset(client.ToHashSet(), sent);

        // At the box only the two presses that the wire lets through: it is opened, and then ore is asked for, half of what lay there.
        BesidePress[] atTheBox = [new((byte)BesideDo.Open, (byte)BesideKind.Silo), new((byte)BesideDo.Out, (byte)BesideKind.Silo, Ore: 500)];
        Assert.All(Both, p => Assert.Equal(atTheBox, First.Value.World.Sent(p).OfType<BesidePress>().Distinct()));
    }

    private static TellingWindow AtTheLift()
    {
        var told = new TellingWindow(Part.Helper) { Job = new(3, 0, true, 0, Ore: 1_000, Step: 3, DoneSteps: 7) { Carried = 0 } };
        told.RunUntil(() => told.Trade.Leg == Leg.Work);
        told.RunFor(TimeSpan.FromSeconds(5));
        return told;
    }

    private static void Opens(TellingWindow told) => told.Job = new(4, 0, false, 0, Ore: 1_000, Step: 4, DoneSteps: 15) { Carried = 0 };

    private static void AssertPaidAsTheFirstEvening(Evening evening)
    {
        var book = evening.World.Book;
        Assert.Equal((48_000L, 19_965L), (book.BalanceOf("player:1"), book.BalanceOf("player:2")));
        Assert.Equal((35L, 0L), (book.BalanceOf("actor:buyer"), book.BalanceOf("order:1")));
        Assert.Equal((600L, 377L, 23L), (book.BalanceOf("actor:foundry", "ore"), book.BalanceOf("actor:buyer", "ore"), book.BalanceOf("player:2", "ore")));
        evening.AssertHolds();
    }

    // The two lift 450 each: the order takes 600 of them, and the buyer the 300 left, for 16_500 Wh.
    private static void AssertPaidWithTheFastWaysLoss(Evening evening)
    {
        var book = evening.World.Book;
        Assert.Equal((48_000L, 16_500L), (book.BalanceOf("player:1"), book.BalanceOf("player:2")));
        Assert.Equal((3_500L, 0L), (book.BalanceOf("actor:buyer"), book.BalanceOf("order:1")));
        Assert.Equal((600L, 300L), (book.BalanceOf("actor:foundry", "ore"), book.BalanceOf("actor:buyer", "ore")));
        Assert.Equal((0L, 0L), (book.BalanceOf("player:1", "ore"), book.BalanceOf("player:2", "ore")));
        evening.AssertHolds();
    }

    private static void AssertAt(OutpostPlace place, IReadOnlyList<IMessage> sent)
    {
        var last = sent.OfType<PlayerState>().Last().State;
        Assert.True(Outpost.InReach(place, last.XCm, last.ZCm), $"it ended at {last}");
    }

    // Two bots with a habit on the test's server.
    private sealed class Evening
    {
        private readonly WorkWay way;
        private readonly DateTimeOffset began;

        public Evening(Habit habit)
        {
            way = habit.Way;
            (Taker, Helper) = (new(Part.Taker, habit), new(Part.Helper, habit));
            World = new(Taker, Helper);
            began = World.Now;
        }

        public SiloTrade Taker { get; }

        public SiloTrade Helper { get; }

        public TradeWorld World { get; }

        public double Minutes => (World.Now - began).TotalMinutes;

        public (EndReason?, EndReason?) Reasons => (Taker.Ended?.Reason, Helper.Ended?.Reason);

        public Evening Play()
        {
            World.RunUntil(() => Taker.Ended is not null && Helper.Ended is not null, TimeSpan.FromMinutes(21));
            return this;
        }

        // Nothing came from nowhere, and no one was put back.
        public void AssertHolds()
        {
            World.AssertHolds(Silo.OreLost(way));
            Assert.Equal((0, 0), (World.Window(1).PutBacks, World.Window(2).PutBacks));
        }
    }

    // A window that is told what the test says, with no server behind it: what a trade asks for in town it gets at once, and at
    // the silo and the counter it is told what is set.
    private sealed class TellingWindow
    {
        private static readonly DateTimeOffset T = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

        private readonly BotWindow window = new();
        private readonly List<ThingSeen> bag = [];
        private readonly byte[] places = new byte[2];
        private readonly Queue<(DateTimeOffset At, IMessage Message)> late = [];
        private DateTimeOffset now = T;
        private uint turn = 100;
        private JobNow job = new(4, 0, false, 0, Step: 4, DoneSteps: 15, Carried: 500);
        private bool isJobSetAnew;
        private int given;

        public TellingWindow(Part part, State? at = null, bool isWelcomed = true, Habit? habit = null, bool alone = false)
        {
            Trade = new(part, habit ?? Habits.Week[0], alone);
            Bot = new(window, Trade);
            if (isWelcomed)
            {
                window.Take(new Welcome(1, turn, at ?? OutpostWorld.At(OutpostPlace.Board), "abc"), now);
                window.Take(new LockerNow([.. Locker.StockOf(1).Select(t => new ThingSeen(t.Id, 0, 0, CrateRecipeWire.Of(t.Recipe)))]), now);
            }
        }

        public SiloTrade Trade { get; }

        public TradeBot Bot { get; }

        public OrderNow? Order { get; set; } = new(OrderNow.NoOne, 0, 0);

        public long SiloOre { get; init; } = Silo.Ore;

        public bool PutsInHand { get; init; } = true;

        // What it is told when it works at the silo, and once at the silo each time it is set anew: nobody works at an open one.
        // Unless it is set, that all is done, with half of the ore on it.
        public JobNow Job
        {
            get => job;
            set => (isJobSetAnew, job) = (isJobSetAnew || value != job, value);
        }

        // What it asked of the silo's box, and when it asked for ore.
        public List<BesidePress> Asked { get; } = [];

        public List<DateTimeOffset> OreAskedAt { get; } = [];

        // What comes of each press for ore, in order: after how many seconds, what (null is nothing, ever), and how long after a Took
        // the bag has it. With none left it hears at once that it must wait.
        public Queue<(double After, EmptiedWhat? What, double BagAfter)> OreAnswers { get; } = [];

        // The ore in its bag, as it was last told.
        public int Ore => window.Bag?.Ore ?? 0;

        // Its answer at the counter, which takes all that is left.
        public Told Sale { get; init; } = new((byte)ToldWhat.Sold, 100, 6_000);

        // The press that is always refused, by the message's name, and with what; and when it was pressed.
        public (string Press, string With)? Refused { get; init; }

        // The press that nothing ever comes of, by the message's name.
        public string? Unanswered { get; init; }

        // The last press that was answered at once, by the message's name; its state is none.
        public string? Answered { get; private set; }

        public List<DateTimeOffset> PressedAt { get; } = [];

        // What happens so long after it began, once.
        public (TimeSpan At, Action<TellingWindow> Does)? After { get; set; }

        public State At { get; private set; }

        // The last it asked to deliver; the order is filled by it.
        public DeliverOre? Delivered { get; private set; }

        public double Seconds => (now - T).TotalSeconds;

        public void Wait(TimeSpan time) => now += time;

        public void Hear(IMessage message) => window.Take(message, now);

        public void HearRefusal(ThingRefusal refusal) => TellBag(refusal: refusal);

        public void HearOfOre(int ore) => TellBag(ore);

        public void FallsDown() => window.Take(new Positions(1, [], new You(0, (byte)BodyState.Downed, 0)), now);

        public void RunUntilEnded() => RunUntil(() => Trade.Ended is not null);

        public void RunUntil(Func<bool> so)
        {
            for (; !so(); Turn())
            {
                Assert.True(Seconds < 1_300, "it did not come to that in an evening");
            }
        }

        public void RunFor(TimeSpan time)
        {
            for (var end = now + time; now < end;)
            {
                Turn();
            }
        }

        public void Turn()
        {
            now += TimeSpan.FromMilliseconds(100);
            if (window.Welcome is not null)
            {
                window.Take(new OutpostNow(60, 20_000, 0, Order, SiloOre), now);
            }

            while (late.TryPeek(out var next) && next.At <= now)
            {
                window.Take(late.Dequeue().Message, now);
            }

            foreach (var message in Bot.Step(now))
            {
                if (Refused is { } refused && message.GetType().Name == refused.Press)
                {
                    PressedAt.Add(now);
                    late.Enqueue((now + TimeSpan.FromSeconds(0.5), Refusal(refused.With)));
                }
                else if (message.GetType().Name == Unanswered)
                {
                    PressedAt.Add(now);
                }
                else
                {
                    Answer(message);
                }
            }

            if (isJobSetAnew && Trade.Leg == Leg.Work)
            {
                TellJob();
            }

            if (After is { } then && Seconds >= then.At.TotalSeconds)
            {
                After = null;
                then.Does(this);
            }
        }

        private void Answer(IMessage message)
        {
            Answered = message is PlayerState ? Answered : message.GetType().Name;
            switch (message)
            {
                case TakeOrder:
                    Order = Order! with { Taker = 1 };
                    window.Take(new Told((byte)ToldWhat.OrderIsYours), now);
                    break;
                case MoveLocker { Out: true } move:
                    bag.Add(new(move.ThingId, 0, 0, CrateRecipeWire.Of(Locker.RecipeOf(move.ThingId)!)));
                    TellBag();
                    break;
                case PlaceThing place when PutsInHand:
                    places[bag.FindIndex(t => t.Id == place.ThingId)] = place.Place;
                    TellBag();
                    break;
                case PlaceThing:
                    TellBag(refusal: ThingRefusal.Busy);
                    break;
                case DeliverOre deliver:
                    Delivered = deliver;
                    Order = new(OrderNow.Filled, 600, 600);
                    window.Take(new Told((byte)ToldWhat.DeliveredFor, 100, 8_000, Player: deliver.Taker), now);
                    TellBag(ore: 400);
                    break;
                case SellOre:
                    window.Take(Sale, now);
                    TellBag();
                    break;
                case PlayerState state:
                    At = state.State;
                    if (state.Working)
                    {
                        TellJob();
                    }

                    break;
                case BesidePress beside:
                    Asked.Add(beside);
                    if (beside.Do == (byte)BesideDo.Out)
                    {
                        OreAskedAt.Add(now);
                        AnswerOre(beside.Ore);
                    }

                    break;
                default:
                    Assert.Fail($"it is not told here what comes of {message}");
                    break;
            }
        }

        // Each press that is let through gives what it asked for, as the server would.
        private void AnswerOre(int asked)
        {
            if (!OreAnswers.TryDequeue(out var answer))
            {
                window.Take(new Emptied((byte)EmptiedWhat.OneAtATime), now);
                return;
            }

            if (answer.What is not { } what)
            {
                return;
            }

            var at = now + TimeSpan.FromSeconds(answer.After);
            late.Enqueue((at, new Emptied((byte)what, what == EmptiedWhat.Took ? asked : 0)));
            if (what == EmptiedWhat.Took)
            {
                given += asked;
                at += TimeSpan.FromSeconds(answer.BagAfter);
                late.Enqueue((at, Job with { Ore = 1_000 - given, Carried = given }));
                late.Enqueue((at, Bag(given, ThingRefusal.None)));
            }
        }

        private void TellJob()
        {
            isJobSetAnew = false;
            window.Take(Job, now);
            TellBag(Job.Carried ?? 0);
        }

        private IMessage Refusal(string with) => Enum.TryParse<ToldWhat>(with, out var what) ? new Told((byte)what) : Bag(0, Enum.Parse<ThingRefusal>(with));

        private void TellBag(int ore = 0, ThingRefusal refusal = ThingRefusal.None) => window.Take(Bag(ore, refusal), now);

        private BackpackNow Bag(int ore, ThingRefusal refusal) => new([.. bag], (byte)refusal, Places: [.. places.Take(bag.Count)], Ore: ore);
    }
}
