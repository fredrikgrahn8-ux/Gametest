using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.People;

// The body whose player asks to log out or whose window closes: how long it stands, what ends that, what it still does and is
// told, and that whoever comes back in time has the same body. Player 1 is the one who leaves, player 2 a comrade beside.
public class CellLeavingTests
{
    private const uint Stands = LogOut.Seconds * 10;
    private const uint HelpTurns = DistressSignal.HelpSeconds * 10;

    private static readonly Condition Down = new(0, BodyState.Downed);
    private static readonly State AtCounter = OutpostWorld.AtCounter;

    // How player 1 begins to leave: by the card, or by the closed window.
    private static void Leaves(LeavingScene scene, bool byWindow)
    {
        if (byWindow)
        {
            Assert.True(scene.Close(1));
        }
        else
        {
            scene.Cell.AskLogOut(1, true);
        }
    }

    // The player goes over to another cell server as it does on the wire, and is changed on the way as the test says.
    private static void Over(Cell from, Cell to, Func<HandOver, HandOver>? change = null)
    {
        var handOver = from.Release(1)!;
        to.Adopt(Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(change is null ? handOver : change(handOver))));
    }

    [Fact]
    public void OneWhoAsksIsGoneAfterThirtySeconds()
    {
        var scene = LeavingScene.Two();
        scene.Run(5);
        scene.Cell.AskLogOut(1, true);

        scene.GoesAt(scene.Turn + Stands);

        Assert.False(scene.Cell.IsAway(1));
        Assert.Equal([1, 2], scene.Cell.Members.Select(m => m.PlayerId));
    }

    // The ask sent again, as by a client that has heard nothing, does not begin the thirty seconds anew.
    [Fact]
    public void AskingAgainKeepsTheClock()
    {
        var scene = LeavingScene.Two();
        scene.Cell.AskLogOut(1, true);
        var goes = scene.Turn + Stands;
        scene.Run(100);
        scene.Cell.AskLogOut(1, true);

        scene.GoesAt(goes);
    }

    [Fact]
    public void AStepAndOneStays()
    {
        var scene = LeavingScene.Two();
        scene.Cell.AskLogOut(1, true);
        scene[1].At = LeavingScene.AtSilo with { XCm = LeavingScene.AtSilo.XCm - LogOut.StillCm };
        scene.RunTurn();
        Assert.True(scene.Sees(2, 1).Leaves);

        scene[1].At = LeavingScene.AtSilo with { XCm = LeavingScene.AtSilo.XCm - LogOut.StillCm - 1 };
        scene.RunTurn();

        Assert.False(scene.Sees(2, 1).Leaves);
        Assert.Equal(0u, scene.Cell.LeavingToTell().Single(t => t.PlayerId == 1).Now.LeavesAt);
        scene.Run(Stands + 1);
        Assert.Empty(scene.Cell.Leaving(scene.Turn));
    }

    [Fact]
    public void TurningTheHeadIsNoStep()
    {
        var scene = LeavingScene.Two();
        scene.Cell.AskLogOut(1, true);
        var goes = scene.Turn + Stands;
        scene[1].At = LeavingScene.AtSilo with { HeadingCentiDegrees = 17_000 };
        scene.RunTurn();
        Assert.Equal(2, scene.Cell.Mark(1, scene.Cell.Turn));
        scene.RunTurn();
        Assert.True(scene.Cell.ClearMark(1));

        scene.GoesAt(goes);
    }

    // Whatever one does with the hands, also what the server says no to: a press means that one stays.
    [Theory]
    [InlineData("shot")]
    [InlineData("shot at nobody")]
    [InlineData("shot in town")]
    [InlineData("work")]
    [InlineData("pick up")]
    [InlineData("pick up nothing")]
    [InlineData("put down")]
    [InlineData("give")]
    [InlineData("wear")]
    [InlineData("ability")]
    [InlineData("all safely")]
    [InlineData("sell")]
    [InlineData("take the order")]
    [InlineData("deliver")]
    [InlineData("locker")]
    [InlineData("bank")]
    [InlineData("empty a backpack")]
    [InlineData("fetch the ore")]
    [InlineData("call for help")]
    public void AShotAndWorkAndAPickUpMeanThatOneStays(string what)
    {
        var scene = LeavingScene.Two(distress: true);
        scene.Take(1, LeavingScene.Torch);
        scene.Cell.Mark(1, scene.Cell.Turn);
        scene.Cell.AskLogOut(1, true);
        scene.RunTurn();
        Assert.True(scene.Sees(2, 1).Leaves);

        var (cell, turn) = (scene.Cell, scene.Turn);
        switch (what)
        {
            case "shot":
                Assert.NotNull(cell.Fire(1));
                break;
            case "shot at nobody":
                cell.ClearMark(1);
                Assert.Null(cell.Fire(1));
                break;
            case "shot in town":
                Assert.True(cell.TellsBarred(1, cell.Turn));
                break;
            case "work":
                scene[1].Works = true;
                break;
            case "pick up":
                Assert.NotNull(cell.TryPickUp(1, LeavingScene.Pack, turn).Booking);
                break;
            case "pick up nothing":
                Assert.Equal(ThingRefusal.OutOfReach, cell.TryPickUp(1, 999, turn).Refusal);
                break;
            case "put down":
                Assert.NotNull(cell.TryPutDown(1, 0, turn).Booking);
                break;
            case "give":
                Assert.NotNull(cell.TryGive(1, 0, 2, turn).Booking);
                break;
            case "wear":
                Assert.Equal(ThingRefusal.None, cell.TryPlace(1, LeavingScene.Torch, (byte)GearPlace.Tool, turn));
                break;
            case "ability":
                Assert.NotNull(cell.TryUseAbility(1, LeavingScene.Torch, 1));
                break;
            case "all safely":
                Assert.True(cell.AskSafely(1, true));
                break;
            case "sell":
                cell.TrySell(1, LeavingScene.By, turn);
                break;
            case "take the order":
                cell.TryTakeOrder(1, LeavingScene.By, turn);
                break;
            case "deliver":
                cell.TryDeliver(1, LeavingScene.By, turn);
                break;
            case "locker":
                cell.TryMoveLocker(1, 0, false, turn);
                break;
            case "bank":
                cell.TryBank(1, (byte)BankAsk.Deposit, turn);
                break;
            case "empty a backpack":
                cell.TryEmpty(1, Backpacks.IdOf(2, 1), LeavingScene.By, turn);
                break;
            case "fetch the ore":
                cell.TryFetchOre(1, LeavingScene.By, turn);
                break;
            default:
                Assert.False(cell.CallForHelp(1));
                break;
        }

        scene.RunTurn();

        Assert.False(scene.Sees(2, 1).Leaves);
        scene[1].Works = false;
        scene.Run(Stands + 1);
        Assert.Empty(cell.Leaving(scene.Turn));
    }

    // The comrade's presses are the comrade's.
    [Fact]
    public void WhatAnotherDoesEndsNobodysLogOut()
    {
        var scene = LeavingScene.Two();
        scene.Cell.AskLogOut(1, true);
        var goes = scene.Turn + Stands;
        scene.Take(2, LeavingScene.Crate);
        scene[2].Works = true;

        scene.GoesAt(goes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InTownItIsAtOnce(bool byWindow)
    {
        var scene = new LeavingScene();
        scene.Come(1, AtCounter);
        scene.Run(5);
        Assert.Equal(new LeavingNow(0, 0, 0), Assert.Single(scene.Cell.LeavingToTell()).Now);

        Leaves(scene, byWindow);

        Assert.Equal([1], scene.Cell.Leaving(scene.Turn));
    }

    // Whose clock counts when it comes to town, such as one who wakes there, has nothing more to wait for.
    [Fact]
    public void OneMovedIntoTownWhileItCountsGoesAtOnce()
    {
        var scene = LeavingScene.Two();
        scene.Close(1);
        scene.Run(20);
        Over(scene.Cell, scene.Cell, h => h with { State = AtCounter });

        scene.GoesAt(scene.Turn + 1);
    }

    [Fact]
    public void WithoutTheRuleAClosedWindowIsGoneInTheSameTurn()
    {
        var scene = LeavingScene.Two(logOut: false);
        scene.Run(5);
        Assert.NotNull(scene.Cell.TryPickUp(1, LeavingScene.Pack, scene.Turn).Booking);
        scene.Cell.AskLogOut(1, true);
        scene.Run(Stands + 1);
        Assert.Empty(scene.Cell.Leaving(scene.Turn));
        Assert.Empty(scene.Cell.LeavingToTell());
        Assert.False(scene.Sees(2, 1).Leaves);

        Assert.True(scene.Close(1));

        Assert.Equal([1], scene.Cell.Leaving(scene.Turn));
        Assert.False(scene.Cell.WindowLeft(9));
        Assert.False(scene.Cell.WindowBack(9));
    }

    // It runs and works as the line breaks: from then on it stands there with its hands at rest, and is seen to be leaving.
    [Fact]
    public void AClosedWindowsBodyStandsAndIsSeen()
    {
        var scene = LeavingScene.Two();
        scene[1].Works = true;
        scene.Run(20);
        Assert.Equal((1, true, false), Doing(scene));

        Assert.True(scene.Close(1));
        Assert.True(scene.Close(1));
        scene.RunTurn();

        Assert.True(scene.Cell.IsAway(1));
        Assert.False(scene.Cell.IsAway(2));
        Assert.Equal((0, false, true), Doing(scene));
        Assert.Equal(UpdateResult.Ignored, scene.Cell.Update(1, new PlayerState(9_000, LeavingScene.Beside)));
        Assert.Equal(LeavingScene.AtSilo, scene.Place(1));
        scene.GoesAt(scene.Turn - 1 + Stands);
        Assert.True(scene.Sees(2, 1).Leaves);

        static (int, bool, bool) Doing(LeavingScene scene) => scene.Sees(2, 1) is var other ? (other.WorkStep, other.WorkGoes, other.Leaves) : default;
    }

    [Fact]
    public void ABodyThatRanStandsStill()
    {
        var scene = new LeavingScene();
        scene.Come(1, LeavingScene.AtSilo with { XCm = LeavingScene.AtSilo.XCm - 5_000 });
        for (var step = 0; step < 5; step++)
        {
            scene[1].At = scene[1].At with { XCm = scene[1].At.XCm + 40 };
            scene.RunTurn();
        }

        Assert.NotEqual(Movement.Still, scene.Cell.MovementOf(1));
        scene.Close(1);
        scene.Run(10);

        Assert.Equal(Movement.Still, scene.Cell.MovementOf(1));
        Assert.Equal((byte)Pace.Still, scene.Seen.Single().Message.You!.Signature!.Value.Pace);
    }

    // Through the silo nobody sees that another is leaving, also not who has marked them and is told where they are.
    [Fact]
    public void WhoIsNotSeenIsNotSeenToLeave()
    {
        var scene = new LeavingScene();
        scene.Come(1, LeavingScene.AtSilo);
        scene.Come(2, LeavingScene.Beside);
        Assert.Equal(1, scene.Cell.Mark(2, scene.Cell.Turn));
        scene.Close(1);
        scene.RunTurn();
        Assert.True(scene.Sees(2, 1).Leaves);

        scene[2].At = LeavingScene.AtSilo with { XCm = Silo.XCm + 200 };
        scene.RunTurn();

        Assert.False(scene.Sees(2, 1).Leaves);
        Assert.True(scene.Cell.Copies[0].Leaves);
    }

    [Fact]
    public void ALogOutThatCountsKeepsItsClockWhenTheWindowCloses()
    {
        var scene = LeavingScene.Two();
        scene.Cell.AskLogOut(1, true);
        var goes = scene.Turn + Stands;
        scene.Run(100);
        scene.Close(1);

        // It is the window's no more: nothing that is asked for the body now ends it, or starts it over.
        scene.Cell.AskLogOut(1, false);
        scene.Cell.AskLogOut(1, true);
        scene.Cell.TryPickUp(1, 999, scene.Turn);

        scene.GoesAt(goes);
    }

    [Fact]
    public void BackWhileItStandsIsTheSameBody()
    {
        var scene = LeavingScene.Two(distress: true);
        scene.Take(1, LeavingScene.Torch);
        scene.Take(1, LeavingScene.Pack);
        scene.Cell.TryPlace(1, LeavingScene.Torch, (byte)GearPlace.Tool, scene.Turn);
        scene[1].Works = true;
        scene.Run(60);
        TellAll(scene.Cell);
        var before = scene.Cell.SaveOf(1)!;
        var step = scene.Cell.JobOf(1)!.TurnsIntoStep;
        Assert.InRange(step, 1, 60);
        var goes = scene.Turn + Stands;
        scene.Close(1);
        scene.Run(Stands - 1);

        Assert.True(scene.Cell.WindowBack(1));
        scene.Open(1);

        Assert.Equal(before with { LastTurn = null, Press = 0, PressSpent = false }, scene.Cell.SaveOf(1));
        var told = Assert.Single(scene.Cell.TakeUpBackpacks());
        Assert.Equal(1, told.PlayerId);
        Assert.Equal([LeavingScene.Torch, LeavingScene.Pack], told.Message.Carried.Select(t => t.Id));
        Assert.Equal(before.Places, told.Message.Places);
        Assert.Equal([0, 30], told.Message.ChargesWh!);
        Assert.Empty(scene.Cell.TakeUpBackpacks());
        Assert.Empty(scene.Cell.HoldingsToTell());
        Assert.Equal([1], scene.Cell.DistressToTell().Select(t => t.PlayerId));
        Assert.Equal([1], scene.Cell.BackpacksToTell().Select(t => t.PlayerId));
        Assert.Equal([(1, new LeavingNow(30, 0, 0))], scene.Cell.LeavingToTell());
        scene.RunTurn();
        Assert.Equal([1], scene.Jobs.Select(j => j.PlayerId));
        Assert.Equal((step, true), (scene.Jobs[0].Message.TurnsIntoStep, scene.Jobs[0].Message.Pause == (byte)JobPause.None));
        Assert.Equal(1u, scene.Cell.SaveOf(1)!.LastTurn);
        Assert.False(scene.Cell.IsAway(1) || scene.Cell.IsJustBack(1) || scene.Sees(2, 1).Leaves);
        Assert.Equal(30, scene.Cell.ChargeOf(LeavingScene.Pack));
        Assert.Equal(goes, scene.Turn);
        Assert.Empty(scene.Cell.Leaving(goes));
        scene[1].Works = true;
        scene[1].Press = 1;
        scene.Run(5);
        Assert.InRange(scene.Cell.JobOf(1)!.TurnsIntoStep, step + 4, step + 5);
        Assert.Empty(scene.Cell.Leaving(scene.Turn));
    }

    // In town it has the outpost and its locker told anew too.
    [Fact]
    public void BackInTownIsToldOfTheOutpostAnew()
    {
        var world = new OutpostWorld();
        var cell = world.Cell();
        world.Join(cell, 1, 0);
        Assert.Single(cell.OutpostToTell());
        Assert.Single(cell.LockersToTell());
        Assert.True(cell.TellsBarred(1, cell.Turn));
        Assert.Empty(cell.OutpostToTell());
        Assert.Empty(cell.LockersToTell());
        Assert.False(cell.TellsBarred(1, cell.Turn));

        cell.WindowLeft(1);
        cell.WindowBack(1);

        Assert.Single(cell.OutpostToTell());
        Assert.Single(cell.LockersToTell());
        Assert.True(cell.TellsBarred(1, cell.Turn));
    }

    // Outside it whose the order is, as one who joins there.
    [Fact]
    public void BackOutsideTownIsToldOfTheOrderAnew()
    {
        var world = new OutpostWorld();
        var cell = world.Cell();
        world.Join(cell, 1, 0, LeavingScene.AtSilo);
        Assert.Single(cell.OrderToTell());
        Assert.Empty(cell.OrderToTell());

        cell.WindowLeft(1);
        cell.WindowBack(1);

        Assert.Single(cell.OrderToTell());
    }

    // The newer of two windows pushes the older out: the body has a window all along, and the newer one is told all.
    [Fact]
    public void ANewWindowOnABodyThatHasOneIsToldAllAndEndsALogOut()
    {
        var scene = LeavingScene.Two();
        scene.Cell.AskLogOut(1, true);
        scene.Run(50);
        scene.Cell.LeavingToTell();

        Assert.True(scene.Cell.WindowBack(1));
        scene.Open(1);

        Assert.Equal([(1, new LeavingNow(30, 0, 0))], scene.Cell.LeavingToTell());
        scene.Run(Stands);
        Assert.Empty(scene.Cell.Leaving(scene.Turn));
        Assert.Equal(Stands, scene.Cell.SaveOf(1)!.LastTurn);
    }

    // What the older one held it holds no more, before the newer one has said anything.
    [Fact]
    public void ANewWindowBeginsWithItsHandsAtRest()
    {
        var scene = LeavingScene.Two();
        scene[1].Works = true;
        scene.Run(5);
        Assert.True(scene.Cell.JobOf(1)!.Working);

        scene.Cell.WindowBack(1);
        scene.Cell.Work(scene.Turn + 1);

        Assert.False(scene.Cell.JobOf(1)!.Working);
    }

    [Fact]
    public void TheStepStaysHalfDoneAndAComradeTakesItOverByANewPress()
    {
        var scene = LeavingScene.Two();
        scene[1].Works = true;
        scene.Run(5);
        scene[2].Works = true;
        scene[2].Press = 1;
        scene.Run(100);
        var step = scene.Cell.JobOf(1)!.TurnsIntoStep;
        Assert.Equal(JobPause.OtherHand, (JobPause)scene.Cell.JobOf(2)!.Pause);

        scene.Close(1);
        scene.Run(20);

        // The key that was down beside the one who worked takes nothing over, and the half step lies as it was left.
        Assert.Equal(JobPause.PressAgain, (JobPause)scene.Cell.JobOf(2)!.Pause);
        Assert.Equal((step, false), (scene.Cell.JobOf(1)!.TurnsIntoStep, scene.Cell.JobOf(1)!.Working));
        scene[2].Press = 2;
        scene.RunTurn();

        Assert.Equal([new HandChange(1, 2, 1, step)], scene.Hands);
        Assert.True(scene.Cell.JobOf(2)!.Working);
    }

    [Fact]
    public void ASafeRunOfTheirsEnds()
    {
        var scene = new LeavingScene();
        scene.Come(1, LeavingScene.AtSilo);
        scene[1].Way = WorkWay.Safe;
        scene.Cell.AskSafely(1, true);
        scene.Run(20);
        Assert.Equal(1, scene.Cell.SafelyHand);
        var step = scene.Cell.JobOf(1)!.TurnsIntoStep;

        scene.Close(1);
        scene.RunTurn();

        Assert.Equal([new SafelyChange(1, SafelyChangeKind.Stopped, 1, SafelyReason.Pressed)], scene.Cell.SafelyChanged);
        Assert.Equal(0, scene.Cell.SafelyHand);
        Assert.Equal(step, scene.Cell.JobOf(1)!.TurnsIntoStep);
    }

    // The ore one holds is carried, and one's own.
    [Fact]
    public void TheOreOneTookIsCarriedWhileTheBodyStands()
    {
        var scene = LeavingScene.Two();
        scene.Run(5);
        Fetches(scene, answered: true);
        scene.Close(1);
        scene.Run(50);

        Assert.Equal(300, scene.Cell.OreOf(1));
        Assert.Equal(300, scene.Cell.SaveOf(1)!.Ore);
    }

    [Fact]
    public void AThingOnItsWayOntoTheBodyIsStillInTheBackpack()
    {
        var scene = LeavingScene.Two();
        scene.Take(1, LeavingScene.Torch);
        Assert.Equal(ThingRefusal.None, scene.Cell.TryPlace(1, LeavingScene.Torch, (byte)GearPlace.Tool, scene.Turn));
        scene.Run(20);

        scene.Close(1);
        scene.Run(40);

        Assert.Equal(GearPlace.None, scene.Cell.PlaceOf(1, LeavingScene.Torch));
        Assert.Equal([LeavingScene.Torch], scene.Cell.CarriedBy(1));
        Assert.Equal(0, scene.Cell.BackpackOf(1)!.MovingThingId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItsLampBurnsOnAndDraws(bool lit)
    {
        var scene = LeavingScene.Two();
        scene.Take(1, LeavingScene.Pack);
        scene[1].Lamp = lit;
        scene.Run(5);

        scene.Close(1);
        scene.Run(100);

        Assert.Equal(lit ? LeavingScene.Pack : 0, scene.Cell.LampOf(1));
        Assert.Equal(lit ? 30 - (10 * Lamp.WhPerSecond) : 30, scene.Cell.ChargeOf(LeavingScene.Pack));

        // Its new window begins with it as it stands, and does not put it out with its first word.
        Assert.Equal(lit, scene.Cell.WelcomeOf(1, "abc")!.Lamp);

        // Whoever is back is told of it anew, and it does not blink before the new window has spoken.
        Assert.Empty(scene.Cell.DrawLamps(scene.Turn));
        scene.Cell.WindowBack(1);
        Assert.Equal(lit ? [LeavingScene.Pack] : [], scene.Cell.DrawLamps(scene.Turn).Select(l => l.Message.LampThingId));
    }

    // What a window that is back is told of the world is what the first one was told, and the lamp is not taken for the car.
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void AWindowThatIsBackIsToldOfTheCarAsWellAsOfTheLamp(bool car, bool lit)
    {
        var cell = new Cell { Silo = true, Outpost = true, Car = car, LogOut = true };
        cell.Tick(100);
        Assert.Equal((car, false), CarAndLamp(cell.Join(1, LeavingScene.AtSilo, "abc")));
        cell.Update(1, PlayerState.Of(1, LeavingScene.AtSilo, lit, false, 0));
        cell.Tick(101);
        cell.WindowLeft(1);

        Assert.True(cell.WindowBack(1));

        Assert.Equal((car, lit), CarAndLamp(cell.WelcomeOf(1, "abc")!));

        static (bool Car, bool Lamp) CarAndLamp(Welcome welcome) => (welcome.Car, welcome.Lamp);
    }

    // As before in a world where one cannot log out: a newer window begins with the lamp out.
    [Fact]
    public void WithoutTheRuleANewWindowsLampIsOut()
    {
        var scene = LeavingScene.Two(logOut: false);
        scene[1].Lamp = true;
        scene.RunTurn();
        Assert.False(scene.Cell.WelcomeOf(1, "abc")!.Lamp);
    }

    [Fact]
    public void ItsLockIsDropped()
    {
        var scene = LeavingScene.Two();
        scene.Cell.Mark(1, scene.Cell.Turn);
        scene.Run(5);
        Assert.Equal(2, scene.Cell.Copies[0].LockTarget);

        scene.Close(1);

        Assert.Equal((0, 0), (scene.Cell.Copies[0].LockTarget, scene.Cell.Copies[0].LockQuality));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItWaitsForTheLedgersAnswer(bool byWindow)
    {
        var scene = LeavingScene.Two();
        scene.Run(5);
        var key = Fetches(scene, answered: false);
        Leaves(scene, byWindow);
        var goes = scene.Turn + Stands;
        scene.RunTo(goes);
        Assert.Empty(scene.Cell.Leaving(goes));
        scene.Run(10);
        Assert.Empty(scene.Cell.Leaving(scene.Turn));

        Assert.True(scene.Cell.SettleFetch(key, BookOutcome.Booked, scene.Turn));

        Assert.Equal(300, scene.Cell.OreOf(1));
        Assert.Equal([1], scene.Cell.Leaving(scene.Turn));
    }

    [Fact]
    public void AnAnswerThatNeverComesIsNotWaitedForLongerThanFourSeconds()
    {
        var scene = LeavingScene.Two();
        scene.Run(5);
        Fetches(scene, answered: false);
        scene.Close(1);
        var goes = scene.Turn + Stands;

        scene.GoesAt(goes + Cell.ThingsWaitTurns);
    }

    // The silo stands open with 300 ore in it, and player 1 takes them: the booking of it is on its way or answered. Returns its key.
    private static string Fetches(LeavingScene scene, bool answered)
    {
        Assert.Equal(SiloTake.Taken, scene.Cell.TryTakeSiloSave(new SavedSilo([0, 1, 2, 3], 300, 70, 100, 0, false, 0, [], [], [])));
        Assert.Empty(scene.Cell.OreLosses(scene.Turn));
        var booking = scene.Cell.TryFetchOre(1, LeavingScene.By, scene.Turn).Booking!;
        Assert.Equal(300, booking.Amount);
        if (answered)
        {
            Assert.True(scene.Cell.SettleFetch(booking.Key, BookOutcome.Booked, scene.Turn));
        }

        return booking.Key;
    }

    // To close the window counts as the call for help. The clock waits while one lies there; one wakes in town, and goes.
    [Fact]
    public void DownAndClosedWakesInTownAndGoes()
    {
        var scene = LeavingScene.Two(distress: true);
        Over(scene.Cell, scene.Cell, h => h with { Suit = 0, Body = (byte)BodyState.Downed });
        scene.Run(5);
        scene.Cell.LeavingToTell();
        scene.Close(1);
        var called = scene.Turn;
        Assert.Equal(called, scene.Cell.LastSeenOf(1)!.CalledAt);
        while (scene.Place(1) == LeavingScene.AtSilo)
        {
            scene.RunTurn();
            Assert.Empty(scene.Cell.Leaving(scene.Turn));
            Assert.InRange(scene.Turn, called, called + HelpTurns);
        }

        Assert.Equal(called + HelpTurns, scene.Turn);
        Assert.Equal(DistressSignal.WakesAt(1), (scene.Place(1).XCm, scene.Place(1).ZCm));
        scene.GoesAt(scene.Turn + 1);
    }

    [Fact]
    public void OneWhoFallsWithALogOutCountingLiesThereAndDoesNotCall()
    {
        var scene = LeavingScene.Two(distress: true);
        scene.Cell.AskLogOut(1, true);
        scene.Run(10);
        scene.Cell.LeavingToTell();
        Over(scene.Cell, scene.Cell, h => h with { Suit = 0, Body = (byte)BodyState.Downed });

        scene.Run(Stands + 1);

        Assert.Empty(scene.Cell.Leaving(scene.Turn));
        Assert.Equal(new LeavingNow(-1, 0, 0), scene.Cell.LeavingToTell().Single(t => t.PlayerId == 1).Now);
        Assert.Equal(DistressState.Down, (DistressState)scene.Cell.DistressToTell().Single(t => t.PlayerId == 1).Message.State);
        scene.Cell.AskLogOut(1, true);
        Assert.False(scene.Cell.Copies[0].Leaves);
    }

    // Where there is no signal either: one who is down and still sits at the window has not left.
    [Fact]
    public void OneWhoFallsWithoutTheSignalHasNoLogOutLeftCounting()
    {
        var scene = LeavingScene.Two();
        scene.Cell.AskLogOut(1, true);
        Over(scene.Cell, scene.Cell, h => h with { Suit = 0, Body = (byte)BodyState.Downed });

        scene.Run(Stands + 1);

        Assert.Empty(scene.Cell.Leaving(scene.Turn));
        Assert.Equal(0u, scene.Cell.SaveOf(1)!.LeavesAt);
    }

    // Shot down while nobody sits at the window: called for at once. Who is helped up in time stands, for thirty seconds anew.
    [Fact]
    public void HelpedUpWhileAwayStandsThirtySecondsMore()
    {
        var scene = new LeavingScene(distress: true);
        scene.Come(1, LeavingScene.AtSilo, condition: new Condition(0, BodyState.Damaged));
        scene.Come(2, LeavingScene.Beside);
        scene.Close(1);
        scene.Cell.Mark(2, scene.Cell.Turn);
        while (scene.Cell.LastSeenOf(1)!.Body != (byte)BodyState.Downed)
        {
            Assert.True(scene.Turn < 100 + Stands, "nobody fell");
            scene.RunTurn();
            scene.Cell.Fire(2);
        }

        scene.RunTurn();
        Assert.Equal(DistressState.Called, (DistressState)scene.Cell.DistressToTell().Single(t => t.PlayerId == 1).Message.State);
        scene.Run(100);
        Assert.Empty(scene.Cell.Leaving(scene.Turn));
        Over(scene.Cell, scene.Cell, h => h with { Suit = 30, Body = (byte)BodyState.Healthy, DownedAt = 0, CalledAt = 0 });
        scene.RunTurn();

        scene.GoesAt(scene.Turn + Stands);
        Assert.Equal(LeavingScene.AtSilo, scene.Place(1));
    }

    // Hit in the very turn in which it was to go: it lies there, and has not got away.
    [Fact]
    public void OneShotDownInTheTurnItGoesDoesNotGo()
    {
        var scene = new LeavingScene(distress: true);
        scene.Come(1, LeavingScene.AtSilo, condition: new Condition(0, BodyState.Damaged));
        scene.Come(2, LeavingScene.Beside);
        scene.Cell.Mark(2, scene.Cell.Turn);
        scene.Close(1);
        scene.GoesAt(scene.Turn + Stands);

        Assert.Equal(BodyState.Downed, scene.Cell.Fire(2)!.Condition!.Value.Body);

        Assert.Empty(scene.Cell.Leaving(scene.Turn));
    }

    [Fact]
    public void DownWithoutTheSignalGoesAfterThirtySeconds()
    {
        var scene = new LeavingScene();
        scene.Come(1, LeavingScene.AtSilo, condition: Down);
        scene.Run(5);
        scene.Cell.AskLogOut(1, true);
        Assert.Equal(new LeavingNow(-1, 0, 0), Assert.Single(scene.Cell.LeavingToTell()).Now);

        scene.Close(1);
        scene.GoesAt(scene.Turn + Stands);

        Assert.Equal((LeavingScene.AtSilo, (byte)BodyState.Downed), (scene.Cell.LastSeenOf(1)!.Place, scene.Cell.LastSeenOf(1)!.Body));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheClockGoesWithTheBodyOverTheBorder(bool byWindow)
    {
        var (from, to) = (LeavingScene.Two(), new LeavingScene());
        Leaves(from, byWindow);
        var goes = from.Turn + Stands;
        from.Run(100);
        to.RunTo(from.Turn);

        Over(from.Cell, to.Cell);
        from.RunTurn();

        // It is seen to leave all the way over, also while it is on neither server.
        Assert.True(from.Sees(2, 1).Leaves);
        Assert.Equal(byWindow, to.Cell.IsAway(1));
        Assert.True(to.Cell.WindowLeft(1));
        Assert.Equal(goes, to.Cell.SaveOf(1)!.LeavesAt);
        to.GoesAt(goes);
    }

    [Fact]
    public void AStepOnTheOtherSideOfTheBorderEndsAChosenLogOutToo()
    {
        var (from, to) = (LeavingScene.Two(), new LeavingScene());
        from.Cell.AskLogOut(1, true);
        Over(from.Cell, to.Cell);
        to.Open(1);
        Assert.NotEqual(0u, Assert.Single(to.Cell.LeavingToTell()).Now.LeavesAt);
        to[1].At = LeavingScene.AtSilo with { ZCm = LeavingScene.AtSilo.ZCm + 60 };

        to.RunTurn();

        Assert.Equal(0u, Assert.Single(to.Cell.LeavingToTell()).Now.LeavesAt);
    }

    // The cell server fell. The next one has the save, is told that nobody sits at the window, and waits for no client.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TakenUpFromTheSaveWithoutAWindow(bool savedAway)
    {
        var fallen = LeavingScene.Two();
        fallen.Take(1, LeavingScene.Torch);
        fallen.Run(10);
        if (savedAway)
        {
            fallen.Close(1);
            fallen.Run(100);
        }

        var saved = new SavedPlayer(fallen.Cell.SaveOf(1)!, 0, 0, 0, fallen.Turn);
        var next = new LeavingScene(turn: fallen.Turn + 20);
        next.Cell.AwaitSave(next.Turn + Cell.SaveWaitTurns);
        next.Cell.Expect(1);
        Assert.False(next.Cell.WindowLeft(1));
        next.Run(3);
        Assert.Empty(next.Cell.Members);
        Assert.False(next.Cell.IsAway(1));
        next.Cell.TakeSave([saved]);
        Assert.Equal(UpdateResult.Ignored, next.Cell.Update(1, new PlayerState(5_000, LeavingScene.AtSilo)));

        next.RunTurn();

        Assert.True(next.Cell.IsAway(1));
        Assert.Equal((LeavingScene.AtSilo, 24u), (next.Place(1), next.Cell.SavedAgeOf(1)!.Value));
        Assert.Equal([LeavingScene.Torch], next.Cell.CarriedBy(1));
        next.GoesAt(savedAway ? saved.Player.LeavesAt : next.Turn + Stands);
    }

    // Its shadow at the neighbour is newer than any save: it stands where that last showed it.
    [Fact]
    public void TakenUpFromTheShadowWithoutAWindow()
    {
        var fallen = LeavingScene.Two();
        fallen.Take(1, LeavingScene.Torch);
        var saved = new SavedPlayer(fallen.Cell.SaveOf(1)!, 0, 0, 0, fallen.Turn);
        fallen[1].At = LeavingScene.AtSilo with { ZCm = LeavingScene.AtSilo.ZCm - 40 };
        fallen.Run(5);
        var next = new LeavingScene(turn: fallen.Turn);
        next.Cell.SetShadows(2, [.. fallen.Cell.Copies], next.Turn);
        next.Cell.DropShadowsOf(2);
        next.Cell.AwaitSave(next.Turn + Cell.SaveWaitTurns);
        next.Cell.Expect(1);
        next.Cell.WindowLeft(1);

        // The save comes later than a bridge otherwise lasts.
        next.Run(Cell.BridgeLifetimeTurns + 2);
        Assert.Empty(next.Cell.Members);
        next.Cell.TakeSave([saved]);
        next.RunTurn();

        Assert.Equal(fallen[1].At, next.Place(1));
        Assert.Equal([LeavingScene.Torch], next.Cell.CarriedBy(1));
        next.GoesAt(next.Turn + Stands);
    }

    // No save ever came: what the shadow showed is taken up when the wait is over.
    [Fact]
    public void ABodyThatOnlyTheShadowKnowsIsTakenUpWhenNoSaveComes()
    {
        var fallen = LeavingScene.Two();
        fallen.RunTurn();
        var next = new LeavingScene(turn: fallen.Turn);
        next.Cell.SetShadows(2, [.. fallen.Cell.Copies], next.Turn);
        next.Cell.DropShadowsOf(2);
        next.Cell.AwaitSave(next.Turn + Cell.SaveWaitTurns);
        next.Cell.Expect(1);
        next.Cell.WindowLeft(1);

        next.Run(Cell.SaveWaitTurns);
        Assert.Empty(next.Cell.Members);
        next.RunTurn();

        Assert.True(next.Cell.IsAway(1));
        next.GoesAt(next.Turn + Stands);
    }

    // The save is from when nobody sat at the window; now somebody does, and is taken up by its first state as ever.
    [Fact]
    public void OneSavedAwayWhoSitsThereIsTakenUpAsOneWhoIsHere()
    {
        var fallen = LeavingScene.Two();
        fallen.Run(50);
        fallen.Close(1);
        fallen.Run(50);
        var next = new LeavingScene(turn: fallen.Turn + 5);
        next.Cell.TakeSave([new SavedPlayer(fallen.Cell.SaveOf(1)!, 0, 0, 0, fallen.Turn)]);
        next.Cell.Expect(1);

        Assert.Equal(UpdateResult.TakenUp, next.Cell.Update(1, new PlayerState(1, LeavingScene.AtSilo)));

        next.Run(Stands + 1);
        Assert.False(next.Cell.IsAway(1));
        Assert.Empty(next.Cell.Leaving(next.Turn));
    }

    // A logout that was asked for counts on over the fall of a server, from where it was asked: a step before the take-up ends it.
    [Theory]
    [InlineData(LogOut.StillCm, false)]
    [InlineData(LogOut.StillCm, true)]
    [InlineData(LogOut.StillCm + 1, false)]
    public void AChosenLogOutGoesOnWithItsClientOnTheNextServer(int movedCm, bool works)
    {
        var fallen = LeavingScene.Two();
        fallen.Run(20);
        fallen.Cell.AskLogOut(1, true);
        var goes = fallen.Turn + Stands;
        fallen.Run(5);
        var next = new LeavingScene(turn: fallen.Turn + 5);
        next.Cell.TakeSave([new SavedPlayer(fallen.Cell.SaveOf(1)!, 0, 0, 0, fallen.Turn)]);
        next.Cell.Expect(1);

        var state = PlayerState.Of(30, LeavingScene.AtSilo with { ZCm = LeavingScene.AtSilo.ZCm + movedCm }, false, works, 0);
        Assert.Equal(UpdateResult.TakenUp, next.Cell.Update(1, state));

        Assert.Equal(movedCm <= LogOut.StillCm && !works ? goes : 0u, next.Cell.SaveOf(1)!.LeavesAt);
    }

    // A lift by two hands: when one window closes the comrade waits for a second hand, and what is lifted stays as it was until
    // another takes hold.
    [Fact]
    public void ALiftByTwoWaitsForAnotherHandWhenOneWindowCloses()
    {
        var scene = LeavingScene.Two();
        Assert.Equal(SiloTake.Taken, scene.Cell.TryTakeSiloSave(new SavedSilo([0, 1, 2], Silo.Ore, 70, 100, 0, false, 0, [], [], [])));
        (scene[1].Works, scene[2].Works) = (true, true);
        scene.Run(20);
        var lifted = scene.Cell.JobOf(2)!;
        Assert.Equal((true, (byte)JobPause.None), (lifted.Working, lifted.Pause));
        Assert.InRange(lifted.TurnsIntoStep, 10, 20);

        scene.Close(1);
        scene.Run(30);

        var waits = scene.Cell.JobOf(2)!;
        Assert.Equal((false, (byte)JobPause.SecondHand, lifted.TurnsIntoStep), (waits.Working, waits.Pause, waits.TurnsIntoStep));
        Assert.Equal(lifted.StepsDone, waits.StepsDone);

        scene.Come(3, LeavingScene.Beside with { ZCm = Silo.ZCm - 100 });
        scene[3].Works = true;
        scene.Run(10);

        var goesOn = scene.Cell.JobOf(2)!;
        Assert.Equal((true, (byte)JobPause.None), (goesOn.Working, goesOn.Pause));
        Assert.InRange(goesOn.TurnsIntoStep, lifted.TurnsIntoStep + 8, lifted.TurnsIntoStep + 10);
    }

    // The lamp stays as it was on the way to another server too, whether its window is gone when it goes over or closes there
    // before it has said anything.
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ItsLampStaysAsItWasOverTheBorder(bool lit, bool closesFirst)
    {
        var (from, to) = (LeavingScene.Two(), new LeavingScene());
        from.Take(1, LeavingScene.Pack);
        from[1].Lamp = lit;
        from.RunTurn();
        if (closesFirst)
        {
            from.Close(1);
        }

        from.Run(10);
        to.RunTo(from.Turn);
        Over(from.Cell, to.Cell);
        if (!closesFirst)
        {
            to.Cell.WindowLeft(1);
        }

        to.Run(10);

        Assert.Equal(lit ? LeavingScene.Pack : 0, to.Cell.LampOf(1));
        Assert.Equal(lit, to.Cell.SaveOf(1)!.Lamp);
    }

    // And over the fall of a server, but one who sits at a window says itself how the lamp is.
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void ItsLampStaysAsItWasInTheSave(bool lit, bool away)
    {
        var fallen = LeavingScene.Two();
        fallen.Take(1, LeavingScene.Pack);
        fallen[1].Lamp = lit;
        fallen.Run(5);
        var next = new LeavingScene(turn: fallen.Turn + 5);
        next.Cell.TakeSave([new SavedPlayer(fallen.Cell.SaveOf(1)!, 0, 0, 0, fallen.Turn)]);
        next.Cell.Expect(1);
        if (away)
        {
            next.Cell.WindowLeft(1);
        }
        else
        {
            Assert.Equal(UpdateResult.TakenUp, next.Cell.Update(1, new PlayerState(30, LeavingScene.AtSilo)));
        }

        next.Run(3);

        Assert.Equal(away, next.Cell.IsAway(1));
        Assert.Equal(lit && away ? LeavingScene.Pack : 0, next.Cell.LampOf(1));
    }

    // The logout was chosen when it was saved, and then the window closed too: the clock is no longer one that the player breaks
    // off, whatever it had sent before.
    [Fact]
    public void AChosenLogOutInTheSaveCountsOnForABodyWithoutAWindow()
    {
        var fallen = LeavingScene.Two();
        fallen.Cell.AskLogOut(1, true);
        var goes = fallen.Turn + Stands;
        fallen.Run(5);
        var next = new LeavingScene(turn: fallen.Turn + 5);
        next.Cell.TakeSave([new SavedPlayer(fallen.Cell.SaveOf(1)!, 0, 0, 0, fallen.Turn)]);
        next.Cell.Expect(1);
        next.Cell.WindowLeft(1);
        next.RunTurn();
        Assert.True(next.Cell.IsAway(1));

        next.Cell.TryPickUp(1, 999, next.Turn);

        Assert.Equal(goes, next.Cell.SaveOf(1)!.LeavesAt);
        next.GoesAt(goes);
    }

    // The neighbour has it: it is not taken up here from a save, or there would be two of it. When the neighbour falls it is.
    [Fact]
    public void OneWhoIsShownAtANeighbourIsNotTakenUpHere()
    {
        var neighbour = LeavingScene.Two();
        neighbour.Run(5);
        neighbour.Close(1);
        var saved = new SavedPlayer(neighbour.Cell.SaveOf(1)!, 0, 0, 0, neighbour.Turn);
        var scene = new LeavingScene(turn: neighbour.Turn);
        scene.Cell.SetShadows(2, [.. neighbour.Cell.Copies], scene.Turn);
        scene.Cell.Expect(1);
        scene.Cell.WindowLeft(1);
        scene.Cell.TakeSave([saved]);

        for (var i = 0; i < 20; i++)
        {
            neighbour.RunTurn();
            scene.Cell.SetShadows(2, [.. neighbour.Cell.Copies], neighbour.Turn);
            scene.RunTurn();
            Assert.Empty(scene.Cell.Members);
        }

        scene.Cell.DropShadowsOf(2);
        scene.RunTurn();

        Assert.True(scene.Cell.IsAway(1));
        Assert.Equal(saved.Player.LeavesAt, scene.Cell.SaveOf(1)!.LeavesAt);
    }

    // The one taken up without a client is named once for the host, which has its row to ask for and a kept hand-over to forget.
    [Fact]
    public void WhoeverTheCellTakesUpByItselfIsNamedOnce()
    {
        var (scene, _) = TakenUpAlone();

        Assert.Equal([1], scene.Cell.TakenUpAlone());
        Assert.Empty(scene.Cell.TakenUpAlone());
    }

    // No shadow and no save knows it: it would be waited for for ever, and its player with it.
    [Fact]
    public void ABodyThatNothingIsKnownOfIsGivenUpAfterFiveSeconds()
    {
        var scene = new LeavingScene();
        scene.Cell.Expect(1);
        Assert.True(scene.Cell.Expects(1));
        scene.Run(100);
        Assert.Empty(scene.Cell.GivenUp());
        scene.Cell.WindowLeft(1);
        scene.Run(30);
        scene.Cell.WindowLeft(1);

        scene.Run(Cell.GiveUpTurns - 31);
        Assert.Empty(scene.Cell.GivenUp());
        scene.RunTurn();
        Assert.Equal([1], scene.Cell.GivenUp());

        scene.Cell.Leave(1);
        scene.RunTurn();
        Assert.Empty(scene.Cell.GivenUp());
        Assert.False(scene.Cell.Expects(1));
    }

    // A neighbour shows it, so it is somewhere: it is waited for from when that ends.
    [Fact]
    public void ABodyThatANeighbourShowsIsNotGivenUp()
    {
        var neighbour = LeavingScene.Two();
        neighbour.RunTurn();
        var scene = new LeavingScene(turn: neighbour.Turn);
        scene.Cell.Expect(1);
        scene.Cell.WindowLeft(1);
        for (var i = 0; i < Cell.GiveUpTurns + 5; i++)
        {
            neighbour.RunTurn();
            scene.Cell.SetShadows(2, [.. neighbour.Cell.Copies], neighbour.Turn);
            scene.RunTurn();
            Assert.Empty(scene.Cell.GivenUp());
        }
    }

    // It is known to be on another server after all: the one here that the cell took up by itself was a second body.
    [Fact]
    public void ABodyTakenUpAloneIsDroppedWhenItIsElsewhere()
    {
        var (scene, _) = TakenUpAlone();
        scene.Cell.Join(2, LeavingScene.AtSilo, "abc");

        Assert.Equal([2], scene.Cell.Elsewhere(1).Select(l => l.PlayerId));
        Assert.Equal([2], scene.Cell.Members.Select(m => m.PlayerId));

        // One that is only expected is expected no more.
        scene.Cell.Expect(3);
        scene.Cell.Elsewhere(3);
        Assert.False(scene.Cell.Expects(3));
    }

    // It has been away and is back by a hand-over since: the word is old, and the body is its only one.
    [Fact]
    public void ABodyThatWasHandedOverIsNotDroppedAsElsewhere()
    {
        var (scene, _) = TakenUpAlone();
        scene.Cell.Adopt(scene.Cell.Release(1)!);

        Assert.Empty(scene.Cell.Elsewhere(1));
        Assert.True(scene.Cell.IsAway(1));
        scene.Cell.Join(2, LeavingScene.AtSilo, "abc");
        scene.Cell.Elsewhere(2);
        Assert.Equal([1, 2], scene.Cell.Members.Select(m => m.PlayerId));
    }

    // A window that is back on a body is welcomed to it as it stands, not to where it once came in.
    [Fact]
    public void ABodyThatStandsHasAWelcome()
    {
        var scene = LeavingScene.Two();
        scene.Run(5);
        scene.Close(1);
        scene.Run(5);
        var saved = scene.Cell.SaveOf(1)!;

        var welcome = scene.Cell.WelcomeOf(1, "abc")!;

        Assert.Equal((1, scene.Turn, saved.State, saved.Helmet, "abc"), (welcome.PlayerId, welcome.Turn, welcome.Place, welcome.Helmet, welcome.ServerCommit));
        Assert.Null(scene.Cell.WelcomeOf(5, "abc"));
        Assert.Equal(scene.Cell.Join(5, saved.State, "abc") with { PlayerId = 1, Helmet = saved.Helmet }, welcome);
    }

    // What F14 will ask for, five minutes, needs nothing more than another number.
    [Fact]
    public void FiveMinutesGoTheSameWay()
    {
        const uint FiveMinutes = LogOut.UnderThreatSeconds * 10;
        var scene = LeavingScene.Two();
        var goes = scene.Turn + FiveMinutes;
        Over(scene.Cell, scene.Cell, h => h with { LeavesAt = goes });

        var told = scene.Cell.LeavingToTell().Single(t => t.PlayerId == 1).Now;
        Assert.Equal(LogOut.UnderThreatSeconds, (int)(told.LeavesAt - scene.Turn) / 10);
        scene.Run(Stands + 10);
        Assert.True(scene.Sees(2, 1).Leaves);
        Assert.Empty(scene.Cell.LeavingToTell());
        scene.Close(1);

        scene.GoesAt(goes);
    }

    [Fact]
    public void CallingToStayWhenNothingCountsDoesNothing()
    {
        var scene = LeavingScene.Two();
        Assert.Equal(2, scene.Cell.LeavingToTell().Count);
        scene.Cell.AskLogOut(1, false);
        scene.Cell.AskLogOut(9, true);
        Assert.Empty(scene.Cell.LeavingToTell());

        scene.Cell.AskLogOut(1, true);
        Assert.Equal([(1, new LeavingNow(30, scene.Turn + Stands, 0))], scene.Cell.LeavingToTell());
        scene.Cell.AskLogOut(1, false);
        Assert.Equal([(1, new LeavingNow(30, 0, 0))], scene.Cell.LeavingToTell());
        scene.Run(Stands + 1);

        Assert.Empty(scene.Cell.Leaving(scene.Turn));
    }

    // Nobody sits there to be told.
    [Fact]
    public void ABodyWithoutAWindowIsToldNothingOfLeaving()
    {
        var scene = LeavingScene.Two();
        scene.Close(1);

        Assert.Equal([2], scene.Cell.LeavingToTell().Select(t => t.PlayerId));
    }

    // Player 1, whom this cell took up from the save of a server that fell, with nobody at the window.
    private static (LeavingScene Scene, SavedPlayer Saved) TakenUpAlone()
    {
        var fallen = LeavingScene.Two();
        fallen.Close(1);
        fallen.Run(5);
        var saved = new SavedPlayer(fallen.Cell.SaveOf(1)!, 0, 0, 0, fallen.Turn);
        var scene = new LeavingScene(turn: fallen.Turn);
        scene.Cell.TakeSave([saved]);
        scene.Cell.Expect(1);
        scene.Cell.WindowLeft(1);
        scene.RunTurn();
        Assert.True(scene.Cell.IsAway(1));
        return (scene, saved);
    }

    // Takes what there is to tell, so that only what comes after is left.
    private static void TellAll(Cell cell)
    {
        cell.HoldingsToTell();
        cell.DistressToTell();
        cell.BackpacksToTell();
        cell.LeavingToTell();
    }
}
