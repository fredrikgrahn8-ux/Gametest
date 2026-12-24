using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellTests
{
    private static readonly State West = new(-250, 0, 9000);
    private static readonly State East = new(250, 0, -9000);

    private static Cell TwoPlayers()
    {
        var cell = new Cell();
        cell.Join(1, West, "abc");
        cell.Join(2, East, "abc");
        return cell;
    }

    // The others as the tests before the signature saw them: how each notices the receiver, and what it has in its hands, are tested on their own.
    private static Other[] WithoutNotice(Other[] others) => [.. others.Select(o => o with { NoticesYou = 0, Hands = 0 })];

    [Fact]
    public void AJoinerIsWelcomedAtTheGivenPlace()
    {
        var cell = new Cell();
        cell.Tick(40);
        var first = cell.Join(1, West, "abc");

        Assert.Equal(new Welcome(1, 40, West, "abc"), first);
        Assert.Equal([(1, West)], cell.Members);
    }

    [Fact]
    public void AWelcomeAndEveryWorldStateCarryTheDayTheCellServerSet()
    {
        var clock = new WorldClock(OriginUnixMs: 1_000, StartAtMs: DayClock.SunriseMs, Fixed: false);
        var cell = new Cell();
        cell.SetDay(clock, 1_000 + DayClock.SunriseMs);
        var welcome = cell.Join(1, West, "abc");
        cell.Join(2, East, "abc");

        cell.SetDay(clock, 1_000 + DayClock.SunriseMs + 100);
        var tick = cell.Tick(1);

        Assert.Equal(DayClock.SunriseMs, welcome.DayMs);
        Assert.False(welcome.DayFixed);
        Assert.Equal(2, tick.Count);
        Assert.All(tick, t => Assert.Equal(DayClock.SunriseMs + 100, t.Message.DayMs));
    }

    [Fact]
    public void APinnedDayIsTheSameInTheWelcomeAndEveryTick()
    {
        var clock = new WorldClock(OriginUnixMs: 0, StartAtMs: DayClock.NoonMs, Fixed: true);
        var cell = new Cell();
        cell.SetDay(clock, 5_000);
        var welcome = cell.Join(1, West, "abc");
        cell.SetDay(clock, 9_000_000);

        Assert.Equal(DayClock.NoonMs, welcome.DayMs);
        Assert.True(welcome.DayFixed);
        Assert.Equal(DayClock.NoonMs, Assert.Single(cell.Tick(1)).Message.DayMs);
    }

    // A clock that waits stands still in the window too, until it is let go.
    [Fact]
    public void ADayThatWaitsIsToldAsStandingUntilItIsLetGo()
    {
        var clock = new WorldClock(OriginUnixMs: 0, StartAtMs: DayClock.NoonMs, Fixed: false, Waits: true);
        var cell = new Cell();
        cell.SetDay(clock, 5_000);
        var waiting = cell.Join(1, West, "abc");
        cell.SetDay(clock.LetGo(9_000), 9_000);
        var going = cell.Join(2, East, "abc");

        Assert.Equal((DayClock.NoonMs, true), (waiting.DayMs, waiting.DayFixed));
        Assert.Equal((DayClock.NoonMs, false), (going.DayMs, going.DayFixed));
    }

    [Fact]
    public void ACellWhoseDayWasNeverSetSaysMidnightAndRunning()
    {
        var cell = new Cell();
        var welcome = cell.Join(1, West, "abc");

        Assert.Equal(0u, welcome.DayMs);
        Assert.False(welcome.DayFixed);
        Assert.Equal(0u, Assert.Single(cell.Tick(1)).Message.DayMs);
    }

    [Fact]
    public void EachSeesTheOtherAndNotItself()
    {
        var cell = TwoPlayers();
        var tick = cell.Tick(1);

        Assert.Equal(2, tick.Count);
        var one = tick.Single(t => t.PlayerId == 1).Message;
        var two = tick.Single(t => t.PlayerId == 2).Message;
        Assert.Equal([new Other(2, East)], WithoutNotice(one.Others));
        Assert.Equal([new Other(1, West)], WithoutNotice(two.Others));
    }

    [Fact]
    public void AMoveIsSeenAtTheNextTick()
    {
        var cell = TwoPlayers();
        var moved = new State(300, 40, 1200);
        cell.Update(2, new PlayerState(5, moved));

        var one = cell.Tick(1).Single(t => t.PlayerId == 1).Message;
        Assert.Equal([new Other(2, moved)], WithoutNotice(one.Others));
    }

    [Fact]
    public void AnOlderStateDoesNotOverwriteANewer()
    {
        var cell = TwoPlayers();
        var newer = new State(300, 40, 1200);
        cell.Update(2, new PlayerState(7, newer));
        cell.Update(2, new PlayerState(6, new State(0, 0, 0)));

        var one = cell.Tick(1).Single(t => t.PlayerId == 1).Message;
        Assert.Equal([new Other(2, newer)], WithoutNotice(one.Others));
    }

    [Fact]
    public void AnEqualTurnReplacesTheState()
    {
        var cell = TwoPlayers();
        cell.Update(2, new PlayerState(7, new State(1, 1, 1)));
        var replacement = new State(2, 2, 2);
        cell.Update(2, new PlayerState(7, replacement));

        var one = cell.Tick(1).Single(t => t.PlayerId == 1).Message;
        Assert.Equal([new Other(2, replacement)], WithoutNotice(one.Others));
    }

    [Fact]
    public void ALeaverIsAnnouncedAndNoLongerSent()
    {
        var cell = TwoPlayers();
        var left = cell.Leave(2);

        Assert.Equal([(1, new PlayerLeft(2))], left);
        var tick = cell.Tick(1);
        Assert.Equal([1], tick.Select(t => t.PlayerId));
        Assert.Empty(tick[0].Message.Others);
    }

    [Fact]
    public void LeavingWhenUnknownAnnouncesNothing()
    {
        var cell = TwoPlayers();
        Assert.Empty(cell.Leave(99));
    }

    [Fact]
    public void AThirdJoinerIsSeenByBoth()
    {
        var cell = TwoPlayers();
        cell.Join(3, new State(350, 0, -9000), "abc");

        var tick = cell.Tick(1);
        Assert.Equal(3, tick.Count);
        Assert.Equal(2, tick.Single(t => t.PlayerId == 3).Message.Others.Length);
    }

    [Fact]
    public void JoiningTwiceWithTheSameIdIsRefused()
    {
        var cell = TwoPlayers();
        Assert.Throws<InvalidOperationException>(() => cell.Join(1, West, "abc"));
    }

    [Fact]
    public void UpdatesFromStrangersAreIgnored()
    {
        var cell = TwoPlayers();
        cell.Update(42, new PlayerState(1, new State(9, 9, 9)));

        var tick = cell.Tick(1);
        Assert.Equal([1, 2], tick.Select(t => t.PlayerId));
        Assert.All(tick, t => Assert.DoesNotContain(t.Message.Others, o => o.PlayerId == 42));
    }

    [Fact]
    public void TheTurnIsTheHostsTurn()
    {
        var cell = TwoPlayers();
        var empty = new Cell().Tick(5);

        var tick = cell.Tick(123_456);

        Assert.Equal(123_456u, cell.Turn);
        Assert.All(tick, t => Assert.Equal(123_456u, t.Message.Turn));
        Assert.Empty(empty);
    }

    [Fact]
    public void ReleaseSendsNoLeave()
    {
        var cell = TwoPlayers();
        var moved = new State(10, 20, 30);
        cell.Update(2, new PlayerState(8, moved));

        var handOver = cell.Release(2);

        Assert.Equal(new HandOver(2, moved, 8), handOver);
        Assert.Equal([(1, West)], cell.Members);
        var tick = cell.Tick(1);
        Assert.Equal([1], tick.Select(t => t.PlayerId));
        Assert.Equal([new Other(2, moved)], WithoutNotice(tick[0].Message.Others));
        Assert.Empty(cell.Leave(2));
    }

    [Fact]
    public void TheBridgeEndsWhenTheNeighbourShadowsThePlayer()
    {
        var cell = TwoPlayers();
        cell.Tick(10);
        cell.Release(2);
        var there = new Other(2, new State(70, 0, 0));

        cell.SetShadows(3, [new Other(9, East)], 10);
        Assert.Equal([new Other(2, East), new Other(9, East)], WithoutNotice(cell.Tick(11).Single().Message.Others));

        cell.SetShadows(2, [there], 11);
        Assert.Equal([there, new Other(9, East)], WithoutNotice(cell.Tick(12).Single().Message.Others));
    }

    [Fact]
    public void ABridgeFollowsForwardedStates()
    {
        var cell = TwoPlayers();
        cell.Update(2, new PlayerState(8, East));
        cell.Tick(10);
        cell.Release(2);
        var on = new State(300, 0, -9000);

        cell.UpdateBridge(2, new PlayerState(9, on));
        Assert.Equal([new Other(2, on)], WithoutNotice(cell.Tick(11).Single().Message.Others));

        cell.UpdateBridge(2, new PlayerState(7, new State(1, 1, 1)));
        cell.UpdateBridge(1, new PlayerState(12, new State(2, 2, 2)));
        cell.UpdateBridge(99, new PlayerState(12, new State(3, 3, 3)));
        var tick = cell.Tick(12).Single();
        Assert.Equal([new Other(2, on)], WithoutNotice(tick.Message.Others));
        Assert.Equal([(1, West)], cell.Members);
    }

    [Fact]
    public void AMovedBridgeOutlivesAShadowOfTheHandOverState()
    {
        var cell = TwoPlayers();
        cell.Update(2, new PlayerState(8, East));
        cell.Tick(10);
        cell.Release(2);
        var on = new State(300, 0, -9000);
        var further = new State(400, 0, -9000);

        cell.UpdateBridge(2, new PlayerState(9, on));
        cell.SetShadows(2, [new Other(2, East)], 11);
        Assert.Equal([new Other(2, on)], WithoutNotice(cell.Tick(11).Single().Message.Others));

        cell.SetShadows(2, [new Other(2, further)], 12);
        Assert.Equal([new Other(2, further)], WithoutNotice(cell.Tick(12).Single().Message.Others));
    }

    [Fact]
    public void TheBridgeEndsAfterFiveTurns()
    {
        var cell = TwoPlayers();
        cell.Tick(10);
        cell.Release(2);

        Assert.Equal(5u, Cell.BridgeLifetimeTurns);
        Assert.Equal([new Other(2, East)], WithoutNotice(cell.Tick(15).Single().Message.Others));
        Assert.Empty(cell.Tick(16).Single().Message.Others);
    }

    [Fact]
    public void AKeptBridgeOutlivesFiveTurns()
    {
        var cell = TwoPlayers();
        cell.Tick(10);
        cell.Release(2);

        cell.KeepBridge(2, 14);
        cell.KeepBridge(99, 14);
        Assert.Equal([new Other(2, East)], WithoutNotice(cell.Tick(19).Single().Message.Others));
        Assert.Empty(cell.Tick(20).Single().Message.Others);
    }

    [Fact]
    public void AHeldHandOverIsSentWithTheBridgesLatestState()
    {
        var cell = TwoPlayers();
        cell.Update(2, new PlayerState(8, East));
        cell.Tick(10);
        var held = cell.Release(2)!;
        var on = new State(300, 0, -9000);
        var further = new State(400, 0, -9000);
        cell.UpdateBridge(2, new PlayerState(9, on));

        var sent = cell.Latest(held);
        Assert.Equal(new HandOver(2, on, 9), sent);

        // The state sent is now the handed-over one: a shadow of it keeps a bridge that has moved on.
        cell.UpdateBridge(2, new PlayerState(10, further));
        cell.SetShadows(3, [new Other(2, on)], 11);
        Assert.Equal([new Other(2, further)], WithoutNotice(cell.Tick(11).Single().Message.Others));
    }

    [Fact]
    public void ALatestHandOverWithoutABridgeIsUnchanged()
    {
        var held = new HandOver(7, East, 3);
        Assert.Same(held, new Cell().Latest(held));
    }

    [Fact]
    public void AnAdoptedPlayerIsNotAlsoABridge()
    {
        var cell = TwoPlayers();
        cell.Tick(10);

        cell.Adopt(cell.Release(2)!);

        Assert.Equal([new Other(2, East)], WithoutNotice(cell.Tick(11).Single(t => t.PlayerId == 1).Message.Others));
        cell.Release(2);
        Assert.Empty(cell.Tick(17).Single().Message.Others);
    }

    [Fact]
    public void ReleasingAnUnknownPlayerGivesNothing() => Assert.Null(TwoPlayers().Release(99));

    [Fact]
    public void AdoptKeepsTheWholeState()
    {
        var from = TwoPlayers();
        var moved = new State(10, 20, 30);
        from.Update(2, new PlayerState(8, moved));
        var to = new Cell();
        to.Join(5, new State(0, 0, 0), "abc");

        to.Adopt(from.Release(2)!);
        to.Update(2, new PlayerState(7, new State(99, 99, 99)));

        Assert.Contains((2, moved), to.Members);
        var five = to.Tick(1).Single(t => t.PlayerId == 5).Message;
        Assert.Equal([new Other(2, moved)], WithoutNotice(five.Others));
    }

    [Fact]
    public void AdoptingAMemberTwiceIsRefused()
    {
        var cell = TwoPlayers();
        Assert.Throws<InvalidOperationException>(() => cell.Adopt(new HandOver(1, West, null)));
    }

    [Fact]
    public void AStateForAReleasedPlayerIsIgnored()
    {
        var cell = TwoPlayers();
        cell.Release(2);

        cell.Update(2, new PlayerState(100, new State(9, 9, 9)));

        Assert.Equal([(1, West)], cell.Members);
        Assert.Equal([new Other(2, East)], WithoutNotice(cell.Tick(1).Single().Message.Others));
    }

    [Fact]
    public void ShadowsAppearInTheWorldState()
    {
        var cell = TwoPlayers();
        var shadow = new Other(7, new State(500, 0, 0));

        cell.SetShadows(2, [shadow], 10);
        var tick = cell.Tick(11);

        Assert.Equal([new Other(2, East), shadow], WithoutNotice(tick.Single(t => t.PlayerId == 1).Message.Others));
        Assert.Equal([new Other(1, West), shadow], WithoutNotice(tick.Single(t => t.PlayerId == 2).Message.Others));
    }

    [Fact]
    public void NewShadowsFromAServerReplaceItsOldOnes()
    {
        var cell = new Cell();
        cell.Join(1, West, "abc");
        cell.SetShadows(2, [new Other(7, East), new Other(8, East)], 10);
        cell.SetShadows(3, [new Other(9, East)], 10);

        cell.SetShadows(2, [new Other(8, West)], 11);

        Assert.Equal([new Other(8, West), new Other(9, East)], WithoutNotice(cell.Tick(12).Single().Message.Others));
    }

    [Fact]
    public void ASilentNeighboursShadowsAreHeldUntilItsReplacement()
    {
        var cell = new Cell();
        cell.Join(1, West, "abc");
        var shadow = new Other(7, East);
        cell.SetShadows(2, [shadow], 10);

        // Held through the registry's wait for the silent server and one report interval more.
        var replacementTurns = (uint)((Registry.ReplaceAfter + TimeSpan.FromSeconds(1)).TotalMilliseconds / TurnClock.TurnMilliseconds);
        Assert.True(Cell.ShadowLifetimeTurns > replacementTurns);
        Assert.Equal([shadow], WithoutNotice(cell.Tick(10 + replacementTurns).Single().Message.Others));
        Assert.Equal([shadow], WithoutNotice(cell.Tick(10 + Cell.ShadowLifetimeTurns).Single().Message.Others));
        Assert.Empty(cell.Tick(11 + Cell.ShadowLifetimeTurns).Single().Message.Others);
    }

    [Fact]
    public void DroppedShadowsStayBrieflyAsBridges()
    {
        var cell = new Cell();
        cell.Join(1, West, "abc");
        cell.SetShadows(2, [new Other(7, East)], 10);
        cell.SetShadows(3, [new Other(9, West)], 10);
        cell.Tick(40);

        cell.DropShadowsOf(2);

        Assert.Equal([new Other(7, East), new Other(9, West)], WithoutNotice(cell.Tick(40 + Cell.BridgeLifetimeTurns).Single().Message.Others));
        Assert.Equal([new Other(9, West)], WithoutNotice(cell.Tick(41 + Cell.BridgeLifetimeTurns).Single().Message.Others));
    }

    [Fact]
    public void AFallenServersPlayerTakenUpHereIsListedOnce()
    {
        var cell = new Cell();
        cell.Join(1, West, "abc");
        cell.SetShadows(2, [new Other(7, East)], 10);
        cell.Tick(40);
        var on = new State(300, 0, 0);

        cell.Expect(7);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(41, on)));
        Assert.Equal([new Other(7, on)], WithoutNotice(cell.Tick(41).Single(t => t.PlayerId == 1).Message.Others));

        cell.DropShadowsOf(2);
        Assert.Equal([new Other(7, on)], WithoutNotice(cell.Tick(42).Single(t => t.PlayerId == 1).Message.Others));
        Assert.Equal([new Other(7, on)], WithoutNotice(cell.Tick(42 + Cell.ShadowLifetimeTurns).Single(t => t.PlayerId == 1).Message.Others));
    }

    [Fact]
    public void DroppingTheShadowsOfAServerWithoutShadowsChangesNothing()
    {
        var cell = TwoPlayers();
        cell.DropShadowsOf(2);
        Assert.Equal([new Other(2, East)], WithoutNotice(cell.Tick(1).Single(t => t.PlayerId == 1).Message.Others));
    }

    [Fact]
    public void AnOwnMemberHidesItsOwnShadow()
    {
        var cell = TwoPlayers();

        cell.SetShadows(2, [new Other(2, new State(9, 9, 9))], 10);

        var one = cell.Tick(11).Single(t => t.PlayerId == 1).Message;
        Assert.Equal([new Other(2, East)], WithoutNotice(one.Others));
    }
    [Fact]
    public void AnExpectedPlayerIsTakenUpFromItsState()
    {
        var cell = TwoPlayers();
        var state = new State(400, 0, 100);
        cell.Expect(4);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(4, new PlayerState(9, state)));
        Assert.Equal(UpdateResult.Ignored, cell.Update(4, new PlayerState(8, new State(0, 0, 0))));

        var tick = cell.Tick(10);
        Assert.Equal([1, 2, 4], tick.Select(t => t.PlayerId));
        Assert.Equal([new Other(2, East), new Other(4, state)], WithoutNotice(tick.Single(t => t.PlayerId == 1).Message.Others));
        Assert.Contains((4, state), cell.Members);
    }

    [Fact]
    public void AnUnexpectedUnknownPlayerIsStillIgnored()
    {
        var cell = TwoPlayers();
        cell.Expect(4);

        Assert.Equal(UpdateResult.Ignored, cell.Update(5, new PlayerState(9, East)));
        Assert.Equal(UpdateResult.Updated, cell.Update(1, new PlayerState(9, East)));
        Assert.Equal([1, 2], cell.Tick(10).Select(t => t.PlayerId));
    }

    [Fact]
    public void TakeUpSendsNoWelcome()
    {
        var cell = TwoPlayers();
        cell.Expect(4);
        cell.Update(4, new PlayerState(9, East));

        // Only world states come out of a tick, and the taken-up player's next update is an ordinary one.
        var tick = cell.Tick(10);
        Assert.All(tick, t => Assert.IsType<WorldState>(t.Message));
        Assert.Equal(UpdateResult.Updated, cell.Update(4, new PlayerState(10, West)));
        Assert.Equal(UpdateResult.Ignored, cell.Update(4, new PlayerState(9, East)));
        Assert.Equal(3, cell.Members.Count);
    }

    [Fact]
    public void LeaveForgetsAnExpectedPlayer()
    {
        var cell = TwoPlayers();
        cell.Expect(4);

        Assert.Empty(cell.Leave(4));
        Assert.Equal(UpdateResult.Ignored, cell.Update(4, new PlayerState(9, East)));
        Assert.Equal([1, 2], cell.Tick(10).Select(t => t.PlayerId));
    }
}
