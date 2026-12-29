using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellShotTests
{
    private static readonly State Origin = new(0, 0, 0);

    private static Other Entry(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver, int other) =>
        tick.Single(t => t.PlayerId == receiver).Message.Others.Single(o => o.PlayerId == other);

    private static You YouOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver) =>
        tick.Single(t => t.PlayerId == receiver).Message.You! with { Sensors = null, Signature = null };

    // Ticks turns from..to and returns the last tick.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> TickThrough(Cell cell, uint from, uint to)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> last = [];
        for (var turn = from; turn <= to; turn++)
        {
            last = cell.Tick(turn);
        }

        return last;
    }

    // Player 1 at the origin, player 2 the given distance east, both still; player 1 has marked player 2.
    private static Cell Marked(int distanceCm)
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(distanceCm, 0, 0), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        return cell;
    }

    // Player 1 holds a full lock on player 2, 20 m away, after turn 200.
    private static Cell FullLock()
    {
        var cell = Marked(2000);
        Assert.Equal(100, Entry(TickThrough(cell, 1, 200), 1, 2).YourLock);
        return cell;
    }

    [Fact]
    public void AShotAtAFullLockTakesTheSuitToSixty()
    {
        var cell = FullLock();

        Assert.NotNull(cell.Fire(1));

        var tick = cell.Tick(201);
        Assert.Equal(new You(60, 0, 40), YouOf(tick, 2));
        Assert.Equal(new You(100, 0, 0), YouOf(tick, 1));
        Assert.Equal((60, 0), (Entry(tick, 1, 2).Suit, Entry(tick, 1, 2).Body));
        Assert.Equal(100, Entry(tick, 2, 1).Suit);
    }

    [Fact]
    public void AShotAtAFortyPercentLockAtSixtyMetresTakesTheSuitToEightyFour()
    {
        var cell = Marked(6000);
        Assert.Equal(40, Entry(TickThrough(cell, 1, 80), 1, 2).YourLock);

        var shot = cell.Fire(1);

        Assert.Equal(new Shot(1, 2, 16, new Condition(84, BodyState.Healthy)), shot);
        Assert.Equal(new You(84, 0, 16), YouOf(cell.Tick(81), 2));
    }

    [Fact]
    public void ThreeFullShotsUseUpTheSuitAndTwoMoreDamageAndDownTheBody()
    {
        var cell = FullLock();
        var seen = new List<You>();
        var turn = 200u;
        for (var shot = 0; shot < 5; shot++)
        {
            Assert.NotNull(cell.Fire(1));
            seen.Add(YouOf(cell.Tick(++turn), 2));
            TickThrough(cell, turn + 1, turn + 29);
            turn += 29;
        }

        Assert.Equal(
            [new You(60, 0, 40), new You(20, 0, 40), new You(0, 0, 40), new You(0, 1, 40), new You(0, 2, 40)],
            seen);
    }

    [Fact]
    public void TheHitFlashesOnlyInTheTurnOfTheHit()
    {
        var cell = FullLock();
        cell.Fire(1);
        cell.Tick(201);

        Assert.Equal(new You(60, 0, 0), YouOf(cell.Tick(202), 2));
    }

    [Fact]
    public void TheTargetsLockOnTheShooterDropsByThirtyPercentAndTheMarkStays()
    {
        var cell = FullLock();
        Assert.Equal(1, cell.Mark(2, cell.Turn));
        Assert.Equal(100, Entry(TickThrough(cell, 201, 400), 2, 1).YourLock);

        cell.Fire(1);

        var copy = cell.Copies.Single(c => c.PlayerId == 2);
        Assert.Equal((1, 700), (copy.LockTarget, copy.LockQuality));
        Assert.True(Entry(cell.Tick(401), 2, 1).Marked);
    }

    [Fact]
    public void ALockCutByAHitIsNotSteppedInTheTickOfTheHitSoItReadsSeventyThenClimbs()
    {
        var cell = FullLock();
        Assert.Equal(1, cell.Mark(2, cell.Turn));
        Assert.Equal(100, Entry(TickThrough(cell, 201, 400), 2, 1).YourLock);

        cell.Fire(1);

        Assert.Equal(70, Entry(cell.Tick(401), 2, 1).YourLock);
        Assert.Equal(700, cell.Copies.Single(c => c.PlayerId == 2).LockQuality);
        Assert.Equal(72, Entry(cell.Tick(402), 2, 1).YourLock);
        Assert.Equal(725, cell.Copies.Single(c => c.PlayerId == 2).LockQuality);
    }

    [Fact]
    public void AShotLeavesTheShootersOwnLockAlone()
    {
        var cell = FullLock();

        cell.Fire(1);

        Assert.Equal(1000, cell.Copies.Single(c => c.PlayerId == 1).LockQuality);
    }

    [Fact]
    public void ALockOnSomeoneElseIsNotLostByAHit()
    {
        var cell = FullLock();
        cell.Join(3, new State(2000, 100, 0), "abc");
        Assert.Equal(3, cell.Mark(2, cell.Turn));
        TickThrough(cell, 201, 400);

        cell.Fire(1);

        Assert.Equal(1000, cell.Copies.Single(c => c.PlayerId == 2).LockQuality);
    }

    [Fact]
    public void ASecondShotWithinThirtyTurnsDoesNothing()
    {
        var cell = FullLock();
        Assert.NotNull(cell.Fire(1));

        // A second shot in the same turn.
        Assert.Null(cell.Fire(1));
        Assert.Equal(60, YouOf(cell.Tick(201), 2).Suit);

        // 29 turns after the shot's turn: still cooling down.
        TickThrough(cell, 202, 229);
        Assert.Null(cell.Fire(1));
        Assert.Equal(60, YouOf(cell.Tick(230), 2).Suit);

        // 30 turns after it: the next shot lands.
        Assert.NotNull(cell.Fire(1));
        Assert.Equal(20, YouOf(cell.Tick(231), 2).Suit);
    }

    [Fact]
    public void AShotThatFailsDoesNotStartTheCooldown()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(2000, 0, 0), "abc");
        cell.Tick(1);

        // No mark, and a player that is not in the cell.
        Assert.Null(cell.Fire(1));
        Assert.Null(cell.Fire(9));

        // Out of range: the target stepped beyond 100 m since the last tick.
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 2, 200);
        cell.Update(2, new PlayerState(1, new State(10001, 0, 0)));
        Assert.Null(cell.Fire(1));

        // Back in range: the shot can go at once.
        cell.Update(2, new PlayerState(2, new State(2000, 0, 0)));
        Assert.NotNull(cell.Fire(1));
    }

    [Fact]
    public void AShotAtATargetThatHasLeftDoesNothing()
    {
        var cell = FullLock();
        cell.Leave(2);

        Assert.Null(cell.Fire(1));
    }

    [Fact]
    public void AShotAtExactlyAHundredMetresLands()
    {
        // Player 2 runs the last 80 cm to exactly 100 m, so player 1 perceives it at the decision of turn 10.
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(9920, 0, 0), "abc");
        cell.Update(2, new PlayerState(1, new State(9920, 0, 0)));
        cell.Update(2, new PlayerState(2, new State(10000, 0, 0)));
        cell.Tick(0);
        cell.Update(2, new PlayerState(3, new State(10000, 0, 0)));
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        TickThrough(cell, 1, 80);

        Assert.Equal(new Shot(1, 2, 16, new Condition(84, BodyState.Healthy)), cell.Fire(1));
    }

    [Fact]
    public void AShotUnderTwoAndAHalfPercentIsFiredButDoesNothing()
    {
        var cell = Marked(2000);
        TickThrough(cell, 1, 4);

        Assert.Equal(new Shot(1, 2, 0, new Condition(100, BodyState.Healthy)), cell.Fire(1));
        Assert.Equal(new You(100, 0, 0), YouOf(cell.Tick(5), 2));
        Assert.Null(cell.Fire(1));
    }

    [Fact]
    public void TheShooterIsNoticedAndLockedAsRunningForFiftyTurns()
    {
        // Shooter 1 at the origin, still; target 2 60 m east; player 3 60 m north locks the shooter. The two are equally
        // near the shooter, and the lower id is marked.
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(6000, 0, 0), "abc");
        cell.Join(3, new State(0, 6000, 0), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        Assert.Equal(1, cell.Mark(3, cell.Turn));
        var before = TickThrough(cell, 1, 80);
        Assert.Equal(Perception.NotNoticed, (Perception)Entry(before, 1, 2).NoticesYou);
        Assert.Equal(40, Entry(before, 3, 1).YourLock);

        Assert.NotNull(cell.Fire(1));

        // Turns 81 to 130 are the 50 turns of the shot: heard 60 m away, and locked at the running rate up to full.
        var shown = new List<IReadOnlyList<(int PlayerId, WorldState Message)>>();
        for (uint turn = 81; turn <= 131; turn++)
        {
            shown.Add(cell.Tick(turn));
        }

        Assert.All(shown[..50], t => Assert.Equal(Perception.Heard, (Perception)Entry(t, 1, 2).NoticesYou));
        Assert.Equal(42, Entry(shown[0], 3, 1).YourLock);
        Assert.Equal(100, Entry(shown[49], 3, 1).YourLock);

        // Turn 131: still again, and the lock sinks at the still rate.
        Assert.Equal(Perception.NotNoticed, (Perception)Entry(shown[50], 1, 2).NoticesYou);
        Assert.Equal(99, Entry(shown[50], 3, 1).YourLock);
    }

    [Fact]
    public void ADownedPlayerStandsStillCannotShootOrMarkAndLosesItsLock()
    {
        var cell = FullLock();
        Assert.Equal(1, cell.Mark(2, cell.Turn));
        var turn = 200u;
        for (var shot = 0; shot < 5; shot++)
        {
            cell.Fire(1);
            TickThrough(cell, turn + 1, turn + 30);
            turn += 30;
        }

        Assert.Equal(2, YouOf(cell.Tick(++turn), 2).Body);
        Assert.Equal((0, 0), (cell.Copies.Single(c => c.PlayerId == 2).LockTarget, cell.Copies.Single(c => c.PlayerId == 2).LockQuality));

        // Its states are ignored: it stays where it fell, and stands still.
        Assert.Equal(UpdateResult.Ignored, cell.Update(2, new PlayerState(100, new State(2500, 0, 0))));
        Assert.Equal(UpdateResult.Ignored, cell.Update(2, new PlayerState(101, new State(2580, 0, 0))));
        Assert.Equal(new State(2000, 0, 0), cell.Copies.Single(c => c.PlayerId == 2).State);
        Assert.Equal(Movement.Still, cell.MovementOf(2));

        // It cannot shoot or mark.
        Assert.Null(cell.Mark(2, cell.Turn));
        Assert.Null(cell.Fire(2));

        // A shot at it changes nothing and does not flash.
        cell.Fire(1);
        Assert.Equal(new You(0, 2, 0), YouOf(cell.Tick(++turn), 2));
    }

    [Fact]
    public void AMovingPlayerThatIsDownedStandsStill()
    {
        var cell = FullLock();
        cell.Update(2, new PlayerState(1, new State(2000, 0, 0)));
        cell.Update(2, new PlayerState(2, new State(2080, 0, 0)));
        Assert.Equal(Movement.Running, cell.MovementOf(2));
        var turn = 200u;
        for (var shot = 0; shot < 5; shot++)
        {
            cell.Fire(1);
            TickThrough(cell, turn + 1, turn + 30);
            turn += 30;
        }

        Assert.Equal(Movement.Still, cell.MovementOf(2));
    }

    [Fact]
    public void TheConditionAndTheLastShotGoWithAHandOver()
    {
        var cell = FullLock();
        cell.Fire(1);
        cell.Tick(201);

        var target = cell.Release(2)!;
        Assert.Equal((60, 0), (target.Suit, target.Body));

        // The bridge shows the suit too.
        Assert.Equal(60, Entry(cell.Tick(202), 1, 2).Suit);

        var shooter = cell.Release(1)!;
        Assert.Equal(201u, shooter.ShotTurn);

        var other = new Cell();
        other.Adopt(target);
        other.Adopt(shooter);
        Assert.Equal(new You(60, 0, 0), YouOf(other.Tick(203), 2));
        Assert.Equal(201u, other.Copies.Single(c => c.PlayerId == 1).ShotTurn);

        // The shooter still shows: heard 20 m away at once, where a still body is not.
        Assert.Equal(Perception.Heard, (Perception)Entry(other.Tick(204), 1, 2).NoticesYou);
    }

    [Fact]
    public void ATargetHitAfterItsHandOverKeepsTheEarlierHits()
    {
        var cell = FullLock();
        cell.Fire(1);
        cell.Tick(201);

        // The target crosses to the neighbour; the shooter's next shot goes on its copy there.
        var east = new Cell();
        east.Adopt(cell.Release(2)!);
        cell.SetShadows(2, [.. east.Copies], 202);
        Assert.Equal(100, Entry(TickThrough(cell, 202, 231), 1, 2).YourLock);

        var shot = cell.Fire(1);
        Assert.Equal(new Shot(1, 2, 40, null), shot);
        east.SetShadows(1, [.. cell.Copies], 232);

        Assert.Equal(new You(20, 0, 40), YouOf(east.Tick(232), 2));
    }

    [Fact]
    public void AShotAcrossTheBorderLandsOnceOnTheTargetsOwnCell()
    {
        // Shooter 1 on the west server, target 2 on the east one, 20 m apart and still; each server sends the other its
        // copies every turn, as the cell servers do with the shadows. The target locks the shooter too.
        var west = new Cell();
        var east = new Cell();
        west.Join(1, Origin, "abc");
        east.Join(2, new State(2000, 0, 0), "abc");
        west.SetShadows(2, [.. east.Copies], 0);
        east.SetShadows(1, [.. west.Copies], 0);
        west.Tick(0);
        east.Tick(0);
        Assert.Equal(2, west.Mark(1, west.Turn));
        Assert.Equal(1, east.Mark(2, east.Turn));
        for (uint turn = 1; turn <= 200; turn++)
        {
            east.SetShadows(1, [.. west.Copies], turn);
            west.SetShadows(2, [.. east.Copies], turn);
            west.Tick(turn);
            east.Tick(turn);
        }

        var shot = west.Fire(1);
        Assert.Equal(new Shot(1, 2, 40, null), shot);

        // The shot travels on the shooter's copy; the copy that comes twice is taken once.
        var copies = west.Copies;
        Assert.Equal(new Shot(1, 2, 40, new Condition(60, BodyState.Healthy)), east.SetShadows(1, [.. copies], 201).Single());
        Assert.Empty(east.SetShadows(1, [.. copies], 201));
        Assert.Equal(700, east.Copies.Single().LockQuality);

        var eastTick = east.Tick(201);
        Assert.Equal(new You(60, 0, 40), YouOf(eastTick, 2));
        Assert.Equal(70, Entry(eastTick, 2, 1).YourLock);
        Assert.Equal(700, east.Copies.Single().LockQuality);

        // The next copies carry no shot; the west side sees the suit when the target's next copy comes.
        west.SetShadows(2, [.. east.Copies], 201);
        Assert.Equal(60, Entry(west.Tick(201), 1, 2).Suit);
        Assert.Empty(east.SetShadows(1, [.. west.Copies], 202));
        Assert.Equal(new You(60, 0, 0), YouOf(east.Tick(202), 2));
    }

    [Fact]
    public void AShotOnAShadowThatIsNotHereIsNotTaken()
    {
        var cell = new Cell();
        cell.Join(2, Origin, "abc");

        Assert.Empty(cell.SetShadows(5, [new Other(7, new State(2000, 0, 0), ShotTurn: 3, ShotTarget: 9, ShotDamage: 40)], 3));
        Assert.Equal(new You(100, 0, 0), YouOf(cell.Tick(3), 2));
    }

    [Fact]
    public void ATakenShotIsRememberedUntilItIsTooOldToCome()
    {
        var shadow = new Other(7, new State(2000, 0, 0), ShotTurn: 3, ShotTarget: 2, ShotDamage: 40);
        var cell = new Cell();
        cell.Join(2, Origin, "abc");
        Assert.Single(cell.SetShadows(5, [shadow], 3));

        // The same copy again, even from another server, is not taken again; the shooter's next shot is.
        cell.Tick(3 + Cell.ShadowLifetimeTurns - 1);
        Assert.Empty(cell.SetShadows(6, [shadow], 3 + Cell.ShadowLifetimeTurns - 1));
        Assert.Single(cell.SetShadows(5, [shadow with { ShotTurn = 33 }], 33));
        Assert.Equal(new You(20, 0, 40), YouOf(cell.Tick(3 + Cell.ShadowLifetimeTurns), 2));
    }

    [Fact]
    public void AShotGoesOnlyToTheServerItsTargetCameFrom()
    {
        // Shooter 1 here; target 7 is a shadow from server 5, and player 8 one from server 6.
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.SetShadows(5, [new Other(7, new State(2000, 0, 0))], 0);
        cell.SetShadows(6, [new Other(8, new State(-2000, 0, 0))], 0);
        cell.Tick(0);
        Assert.Equal(7, cell.Mark(1, cell.Turn));
        for (uint turn = 1; turn <= 200; turn++)
        {
            cell.SetShadows(5, [new Other(7, new State(2000, 0, 0))], turn);
            cell.SetShadows(6, [new Other(8, new State(-2000, 0, 0))], turn);
            cell.Tick(turn);
        }

        Assert.Equal(new Shot(1, 7, 40, null), cell.Fire(1));

        var toTarget = cell.CopiesFor(5).Single();
        var toOther = cell.CopiesFor(6).Single();
        Assert.Equal((201u, 7, 40), (toTarget.ShotTurn, toTarget.ShotTarget, toTarget.ShotDamage));
        Assert.Equal((201u, 0, 0), (toOther.ShotTurn, toOther.ShotTarget, toOther.ShotDamage));

        cell.Tick(201);
        Assert.Equal((201u, 0, 0), (cell.CopiesFor(5).Single().ShotTurn, cell.CopiesFor(5).Single().ShotTarget, cell.CopiesFor(5).Single().ShotDamage));
    }

    [Fact]
    public void AShotAtATargetInTransitDoesNothing()
    {
        var cell = FullLock();
        cell.Release(2);

        Assert.Null(cell.Fire(1));
    }

    [Fact]
    public void AShotTooOldToBeRememberedIsNotTaken()
    {
        var cell = new Cell();
        cell.Join(2, Origin, "abc");
        cell.Tick(3 + Cell.ShadowLifetimeTurns);

        Assert.Empty(cell.SetShadows(5, [new Other(7, new State(2000, 0, 0), ShotTurn: 3, ShotTarget: 2, ShotDamage: 40)], 53));
        Assert.Single(cell.SetShadows(5, [new Other(7, new State(2000, 0, 0), ShotTurn: 4, ShotTarget: 2, ShotDamage: 40)], 53));
    }

    [Fact]
    public void AShooterAcrossTheBorderIsLockedAsRunningForFiftyTurns()
    {
        var cell = new Cell();
        cell.Join(2, Origin, "abc");
        cell.SetShadows(5, [new Other(7, new State(6000, 0, 0))], 0);
        cell.Tick(0);
        Assert.Equal(7, cell.Mark(2, cell.Turn));
        for (uint turn = 1; turn <= 80; turn++)
        {
            cell.SetShadows(5, [new Other(7, new State(6000, 0, 0))], turn);
            cell.Tick(turn);
        }

        var locks = new List<byte>();
        for (uint turn = 81; turn <= 131; turn++)
        {
            cell.SetShadows(5, [new Other(7, new State(6000, 0, 0), ShotTurn: 81)], turn);
            locks.Add(Entry(cell.Tick(turn), 2, 7).YourLock);
        }

        Assert.Equal(42, locks[0]);
        Assert.Equal(100, locks[49]);
        Assert.Equal(99, locks[50]);
    }

    [Fact]
    public void AReleasedShooterGoesOnAsShownOnItsBridge()
    {
        var cell = FullLock();
        Assert.Equal(1, cell.Mark(2, cell.Turn));
        cell.Fire(1);
        cell.Tick(201);
        cell.Release(1);

        // Player 2's lock on player 1 climbs at the running rate on the bridge: 0 + 25 + 25.
        cell.ClearMark(2);
        cell.Mark(2, cell.Turn);
        Assert.Equal(5, Entry(TickThrough(cell, 202, 203), 2, 1).YourLock);
    }

    [Fact]
    public void AShadowDroppedForAReplacedServerKeepsItsConditionAsABridge()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.SetShadows(5, [new Other(7, new State(1000, 0, 0), Suit: 20, Body: 1)], 0);
        cell.DropShadowsOf(5);

        var seen = Entry(cell.Tick(1), 1, 7);

        Assert.Equal((20, 1), (seen.Suit, seen.Body));
    }

    [Fact]
    public void TheShotFieldsNeverReachAClient()
    {
        var cell = FullLock();
        cell.SetShadows(5, [new Other(7, new State(-2000, 0, 0), ShotTurn: 3, ShotTarget: 9, ShotDamage: 40)], 201);
        cell.Fire(1);

        var others = cell.Tick(201).SelectMany(t => t.Message.Others).ToList();

        Assert.All(others, o => Assert.Equal((0u, 0, 0), (o.ShotTurn, o.ShotTarget, o.ShotDamage)));
    }

    [Fact]
    public void ACopyCarriesTheLastShotAndAShotOnlyUntilTheTick()
    {
        var cell = FullLock();
        cell.Fire(1);

        // The target is on this cell: the shot is not on the copy.
        Assert.Equal((201u, 0, 0), (cell.Copies.Single(c => c.PlayerId == 1).ShotTurn, cell.Copies.Single(c => c.PlayerId == 1).ShotTarget, cell.Copies.Single(c => c.PlayerId == 1).ShotDamage));
        cell.Tick(201);
        Assert.Equal(201u, cell.Copies.Single(c => c.PlayerId == 1).ShotTurn);
    }
}
