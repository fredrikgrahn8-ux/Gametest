using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Crates on the ground: every tenth turn each member is sent the ones within range, also when there are none.
public class CellThingsTests
{
    private static Cell WithCrates(params (int Id, int XCm, int ZCm)[] crates)
    {
        var cell = new Cell
        {
            GroundThings = [.. crates.Select(c => (c.Id, c.XCm, c.ZCm, CrateRecipe.First))],
        };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(50_000, 0, 0), "abc");

        // The first things answer, which lists none yet, so the preset's crates stay; its own send is taken here.
        cell.TakeThings(new ThingsReply([]), 0);
        cell.ThingsToSend(0);
        return cell;
    }

    [Fact]
    public void AMemberIsSentTheCratesWithinRangeEveryTenthTurn()
    {
        var cell = WithCrates((1, 300, 0), (2, 99_000, 0));

        var sent = cell.ThingsToSend(10);

        var one = sent.Single(s => s.PlayerId == 1).Message;
        Assert.Equal(10u, one.Turn);
        Assert.Equal([1, 2], one.Things.Select(t => t.Id));
        Assert.Equal(new ThingSeen(1, 300, 0, CrateRecipeWire.Of(CrateRecipe.First)), one.Things[0]);
    }

    [Fact]
    public void ACrateBeyondRangeIsNotSent()
    {
        var cell = WithCrates((1, 100_001, 0), (2, 100_000, 0));

        var one = cell.ThingsToSend(10).Single(s => s.PlayerId == 1).Message;

        Assert.Equal([2], one.Things.Select(t => t.Id));
        Assert.Equal(2, cell.ThingsToSend(10).Single(s => s.PlayerId == 2).Message.Things.Length);
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(9u)]
    [InlineData(11u)]
    [InlineData(19u)]
    public void OtherTurnsSendNothing(uint turn) => Assert.Empty(WithCrates((1, 0, 0)).ThingsToSend(turn));

    [Fact]
    public void WithoutCratesTheMessageIsEmptyAllTheSame()
    {
        var sent = new Cell { GroundThings = [] };
        sent.Join(1, new State(0, 0, 0), "abc");

        var message = Assert.Single(sent.ThingsToSend(20)).Message;

        Assert.Empty(message.Things);
        Assert.Equal(20u, message.Turn);
    }

    [Fact]
    public void ACellWithoutTheKeyHasNoCrates() => Assert.Empty(new Cell().GroundThings);

    [Fact]
    public void OnlyTheNearestAreSentWhenThereAreMoreThanFit()
    {
        var crates = Enumerable.Range(1, Cell.MaxThingsSent + 5).Select(i => (i, i * 100, 0)).ToArray();
        var cell = WithCrates(crates);

        var one = cell.ThingsToSend(10).Single(s => s.PlayerId == 1).Message;

        Assert.Equal(Cell.MaxThingsSent, one.Things.Length);
        Assert.Equal(Enumerable.Range(1, Cell.MaxThingsSent), one.Things.Select(t => t.Id));
    }

    [Fact]
    public void ThingsComeEveryTenTurns() => Assert.Equal(10u, Cell.ThingsEveryTurns);

    // Pick up, put down and hand over: the cell checks, the ledger books, and only a Booked reply moves anything.
    private static readonly CrateRecipe Heavy = new(1200, 1200, 1000, 30, 900, 0);

    private static Cell Near(params (int Id, int XCm, int ZCm)[] crates)
    {
        var cell = new Cell { GroundThings = [.. crates.Select(c => (c.Id, c.XCm, c.ZCm, CrateRecipe.First))] };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(200, 0, 0), "abc");
        return cell;
    }

    // Small crates of 96 g, numbered from 1, that a member takes a slot with and hardly feels.
    private static Cell NearSmall(int count)
    {
        var small = new CrateRecipe(100, 100, 100, 6, 300, 1);
        var cell = new Cell { GroundThings = [.. Enumerable.Range(1, count).Select(id => (id, 100, 0, small))] };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(200, 0, 0), "abc");
        return cell;
    }

    private static void PickUpAll(Cell cell, int player, IEnumerable<int> things)
    {
        foreach (var id in things)
        {
            cell.Settle(cell.TryPickUp(player, id, 1).Booking!.Key, BookOutcome.Booked, 2);
        }
    }

    private static Cell Carrying(int player, int thing, params (int Id, int XCm, int ZCm)[] crates)
    {
        var cell = Near(crates);
        var booking = cell.TryPickUp(player, thing, 1).Booking!;
        cell.Settle(booking.Key, BookOutcome.Booked, 2);
        Assert.Equal([thing], cell.CarriedBy(player));
        return cell;
    }

    private static ThingsReply Ledger(params (int Thing, string Owner, int XCm, int ZCm)[] things) =>
        new([.. things.Select(t => new ThingOwner(LedgerAssets.Crate(t.Thing), t.Owner, t.XCm, t.ZCm))]);

    private static ThingSeen Carried(int id) => new(id, 0, 0, CrateRecipeWire.Of(CrateRecipe.First));

    [Fact]
    public void TwoMembersGrabTheSameCrateInOneTurnOneBookingGoesOutTheOtherIsNotFree()
    {
        var cell = Near((1, 100, 0));

        var first = cell.TryPickUp(1, 0, 5);
        var second = cell.TryPickUp(2, 0, 5);

        Assert.Equal(new BookRequest("pick-1-1-5", "ground", "player:1", 1, "pick up", "crate-1"), first.Booking);
        Assert.Equal(ThingRefusal.None, first.Refusal);
        Assert.Null(second.Booking);
        Assert.Equal(ThingRefusal.NotFree, second.Refusal);
        Assert.True(cell.IsPending(1));
        Assert.Equal([1], cell.GroundThings.Select(t => t.Id));
        Assert.Empty(cell.CarriedBy(1));
    }

    [Fact]
    public void ABookedPickUpMovesTheCrateFromTheGroundIntoTheBackpack()
    {
        var cell = Near((1, 100, 0));
        cell.TryPickUp(1, 0, 5);

        var sent = cell.Settle("pick-1-1-5", BookOutcome.Booked, 6);

        var (player, message) = Assert.Single(sent);
        Assert.Equal(1, player);
        Assert.Equal([Carried(1)], message.Carried);
        Assert.Equal(0, message.Refusal);
        Assert.Equal([1], cell.CarriedBy(1));
        Assert.Empty(cell.GroundThings);
        Assert.False(cell.IsPending(1));
    }

    [Fact]
    public void WhenTwoCellsRaceTheLedgerSaysLackingToOneAndThatCellAppliesNothing()
    {
        var a = new Cell { GroundThings = [(1, 100, 0, CrateRecipe.First)] };
        var b = new Cell { GroundThings = [(1, 100, 0, CrateRecipe.First)] };
        a.Join(1, new State(0, 0, 0), "abc");
        b.Join(2, new State(150, 0, 0), "abc");
        var toA = a.TryPickUp(1, 0, 5).Booking!;
        var toB = b.TryPickUp(2, 0, 5).Booking!;

        a.Settle(toA.Key, BookOutcome.Booked, 6);
        var sent = b.Settle(toB.Key, BookOutcome.Lacking, 6);

        Assert.Equal([1], a.CarriedBy(1));
        Assert.Empty(b.CarriedBy(2));
        Assert.Equal([1], b.GroundThings.Select(t => t.Id));
        Assert.False(b.IsPending(1));
        var (player, message) = Assert.Single(sent);
        Assert.Equal(2, player);
        Assert.Empty(message.Carried);
        Assert.Equal((byte)ThingRefusal.NotFree, message.Refusal);
    }

    [Fact]
    public void ASixthFirstCrateIsTooHeavyAndNothingIsBooked()
    {
        var cell = Near([.. Enumerable.Range(1, 6).Select(id => (id, 100, 0))]);
        PickUpAll(cell, 1, Enumerable.Range(1, 5));

        var action = cell.TryPickUp(1, 6, 9);

        Assert.Null(action.Booking);
        Assert.Equal(ThingRefusal.TooHeavy, action.Refusal);
        Assert.False(cell.IsPending(6));
        Assert.Equal([6], cell.GroundThings.Select(t => t.Id));
    }

    [Fact]
    public void ASeventeenthThingHasNoSlotAndNothingIsBooked()
    {
        var cell = NearSmall(17);
        PickUpAll(cell, 1, Enumerable.Range(1, 16));

        var action = cell.TryPickUp(1, 17, 9);

        Assert.Null(action.Booking);
        Assert.Equal(ThingRefusal.NoSlot, action.Refusal);
        Assert.False(cell.IsPending(17));
        Assert.Equal([17], cell.GroundThings.Select(t => t.Id));
    }

    [Fact]
    public void AHeavyCrateIsTooHeavy()
    {
        var cell = new Cell { GroundThings = [(1, 100, 0, Heavy)] };
        cell.Join(1, new State(0, 0, 0), "abc");

        Assert.Equal(new ThingAction(null, ThingRefusal.TooHeavy), cell.TryPickUp(1, 0, 3));
    }

    [Fact]
    public void ACratePendingForTheSameMemberCountsInItsBackpack()
    {
        var cell = NearSmall(17);
        PickUpAll(cell, 1, Enumerable.Range(1, 15));

        Assert.NotNull(cell.TryPickUp(1, 16, 3).Booking);
        Assert.Equal(ThingRefusal.NoSlot, cell.TryPickUp(1, 17, 4).Refusal);
    }

    [Fact]
    public void ACrateBeyondTwoMetresIsOutOfReach()
    {
        var cell = Near((1, 201, 0), (2, 0, -200));

        Assert.Equal(new ThingAction(null, ThingRefusal.OutOfReach), cell.TryPickUp(1, 1, 3));
        Assert.Equal(new ThingAction(null, ThingRefusal.OutOfReach), cell.TryPickUp(1, 99, 3));
        Assert.Equal("pick-2-1-3", cell.TryPickUp(1, 0, 3).Booking!.Key);
    }

    [Fact]
    public void WithoutAnIdTheNearestFreeCrateInReachIsTaken()
    {
        var cell = Near((1, 150, 0), (2, 60, 0), (3, 0, 0));
        cell.TryPickUp(2, 3, 3);

        Assert.Equal("pick-2-1-4", cell.TryPickUp(1, 0, 4).Booking!.Key);
    }

    [Fact]
    public void AnUnknownPlayerIsIgnored()
    {
        var cell = Near((1, 0, 0));

        Assert.Equal(new ThingAction(null, ThingRefusal.None), cell.TryPickUp(9, 0, 3));
        Assert.Equal(new ThingAction(null, ThingRefusal.None), cell.TryPutDown(9, 1, 3));
        Assert.Equal(new ThingAction(null, ThingRefusal.None), cell.TryGive(9, 1, 1, 3));
        Assert.Null(cell.BackpackOf(9));
    }

    [Fact]
    public void ACrateSomeoneCarriesIsNotFree()
    {
        var cell = Carrying(2, 1, (1, 100, 0));

        Assert.Equal(ThingRefusal.NotFree, cell.TryPickUp(1, 1, 5).Refusal);
    }

    [Fact]
    public void PuttingDownBooksTheCrateToTheGroundAtTheFeet()
    {
        var cell = Carrying(1, 1, (1, 100, 0));
        cell.Update(1, new PlayerState(1, new State(40, -30, 0)));

        var booking = cell.TryPutDown(1, 1, 9).Booking!;
        Assert.Equal(new BookRequest("drop-1-1-9", "player:1", "ground", 1, "put down", "crate-1", 40, -30), booking);
        Assert.Equal([1], cell.CarriedBy(1));

        var sent = cell.Settle(booking.Key, BookOutcome.Booked, 10);

        Assert.Empty(cell.CarriedBy(1));
        Assert.Equal([(1, 40, -30, CrateRecipe.First)], cell.GroundThings);
        Assert.Empty(Assert.Single(sent).Message.Carried);
    }

    [Fact]
    public void WithoutAnIdTheFirstCrateCarriedIsPutDown()
    {
        var cell = Carrying(1, 1, (1, 100, 0));

        Assert.Equal("drop-1-1-9", cell.TryPutDown(1, 0, 9).Booking!.Key);
    }

    [Fact]
    public void PuttingDownACrateNotCarriedIsNotYours()
    {
        var cell = Carrying(2, 1, (1, 100, 0));

        Assert.Equal(new ThingAction(null, ThingRefusal.NotYours), cell.TryPutDown(1, 1, 9));
        Assert.Equal(new ThingAction(null, ThingRefusal.NotYours), cell.TryPutDown(1, 0, 9));
        Assert.Equal(new ThingAction(null, ThingRefusal.NotYours), cell.TryGive(1, 1, 2, 9));
    }

    [Fact]
    public void ACrateWithABookingOnItsWayIsNotFreeForAnything()
    {
        var cell = Carrying(1, 1, (1, 100, 0));
        cell.TryPutDown(1, 1, 9);

        Assert.Equal(ThingRefusal.NotFree, cell.TryPutDown(1, 1, 10).Refusal);
        Assert.Equal(ThingRefusal.NotFree, cell.TryGive(1, 1, 2, 10).Refusal);
        Assert.Equal(ThingRefusal.NotFree, cell.TryPickUp(2, 1, 10).Refusal);
    }

    [Fact]
    public void LackingOnAPutDownIsNotYoursAndChangesNothing()
    {
        var cell = Carrying(1, 1, (1, 100, 0));
        var booking = cell.TryPutDown(1, 1, 9).Booking!;

        var (player, message) = Assert.Single(cell.Settle(booking.Key, BookOutcome.Lacking, 10));

        Assert.Equal(1, player);
        Assert.Equal((byte)ThingRefusal.NotYours, message.Refusal);
        Assert.Equal([Carried(1)], message.Carried);
        Assert.Equal([1], cell.CarriedBy(1));
        Assert.Empty(cell.GroundThings);
        Assert.False(cell.IsPending(1));
    }

    [Theory]
    [InlineData(BookOutcome.Duplicate)]
    [InlineData(BookOutcome.Invalid)]
    [InlineData(BookOutcome.UnknownAccount)]
    public void AnyOtherRefusalOfAKeySentOnceIsNotFree(BookOutcome outcome)
    {
        var cell = Carrying(1, 1, (1, 100, 0));
        var booking = cell.TryGive(1, 1, 2, 9).Booking!;

        var (_, message) = Assert.Single(cell.Settle(booking.Key, outcome, 10, resent: false));

        Assert.Equal((byte)ThingRefusal.NotFree, message.Refusal);
        Assert.Equal([1], cell.CarriedBy(1));
        Assert.Empty(cell.CarriedBy(2));
    }

    [Fact]
    public void AReplyToAKeyNotWaitingChangesNothing()
    {
        var cell = Near((1, 100, 0));

        Assert.Empty(cell.Settle("pick-1-1-5", BookOutcome.Booked, 6));
        Assert.Empty(cell.Settle("place-crate-1", BookOutcome.Booked, 6));
        Assert.Equal([1], cell.GroundThings.Select(t => t.Id));
    }

    [Fact]
    public void AHandOverWithinReachIsBookedAndMovesTheCrateBetweenBackpacks()
    {
        var cell = Carrying(1, 1, (1, 100, 0));

        var booking = cell.TryGive(1, 1, 2, 7).Booking!;
        Assert.Equal(new BookRequest("give-1-1-2-7", "player:1", "player:2", 1, "hand over", "crate-1"), booking);

        var sent = cell.Settle(booking.Key, BookOutcome.Booked, 8);

        Assert.Empty(cell.CarriedBy(1));
        Assert.Equal([1], cell.CarriedBy(2));
        Assert.Equal([1, 2], sent.Select(s => s.PlayerId).Order());
        Assert.Equal([Carried(1)], sent.Single(s => s.PlayerId == 2).Message.Carried);
        Assert.Empty(sent.Single(s => s.PlayerId == 1).Message.Carried);
    }

    [Fact]
    public void AHandOverToAPlayerOutOfReachOrNotHereIsNoOneToGiveToAndNothingMoves()
    {
        var cell = Carrying(1, 1, (1, 100, 0));
        cell.Join(3, new State(0, 301, 0), "abc");

        Assert.Equal(new ThingAction(null, ThingRefusal.NoOneToGive), cell.TryGive(1, 1, 3, 9));
        Assert.Equal(new ThingAction(null, ThingRefusal.NoOneToGive), cell.TryGive(1, 1, 4, 9));
        Assert.Equal(new ThingAction(null, ThingRefusal.NoOneToGive), cell.TryGive(1, 1, 1, 9));
        Assert.Equal([1], cell.CarriedBy(1));
        Assert.Empty(cell.CarriedBy(3));
        Assert.False(cell.IsPending(1));
    }

    [Fact]
    public void AHandOverToAFullBackpackHasNoSlot()
    {
        var cell = NearSmall(17);
        PickUpAll(cell, 1, [1]);
        PickUpAll(cell, 2, Enumerable.Range(2, 16));

        Assert.Equal(new ThingAction(null, ThingRefusal.NoSlot), cell.TryGive(1, 1, 2, 9));
    }

    [Fact]
    public void ACarriedCrateGoesWithTheHandOverAndIsNeverOnTheGroundThere()
    {
        var from = Carrying(1, 1, (1, 100, 0));
        var to = new Cell { GroundThings = [(1, 100, 0, CrateRecipe.First), (2, 500, 0, CrateRecipe.First)] };

        var handOver = from.Release(1)!;
        Assert.Equal([1], handOver.Carried);
        Assert.Equal([0], handOver.ChargesWh);
        Assert.Equal([0], handOver.DrawnWh);
        to.Adopt(handOver);

        Assert.Equal([1], to.CarriedBy(1));
        Assert.Equal([2], to.GroundThings.Select(t => t.Id));
        Assert.Equal([Carried(1)], to.BackpackOf(1)!.Carried);
        Assert.Empty(from.GroundThings);
    }

    [Fact]
    public void ABackpackNowNamesTheRecipesAndSkipsAnUnknownId()
    {
        var cell = new Cell { GroundThings = [(1, 100, 0, CrateRecipe.First)] };
        cell.Adopt(new HandOver(1, new State(0, 0, 0), null, Carried: [1, 77]));

        var now = cell.BackpackOf(1, ThingRefusal.OutOfReach)!;

        Assert.Equal([Carried(1)], now.Carried);
        Assert.Equal((byte)ThingRefusal.OutOfReach, now.Refusal);
        Assert.Null(new Cell().BackpackOf(1));
    }

    [Fact]
    public void TheLedgersAnswerReplacesTheGroundAndTheBackpacks()
    {
        var cell = Near((1, 100, 0), (2, 0, 0), (3, 5, 5));

        var sent = cell.TakeThings(Ledger((1, "player:2", 0, 0), (2, "ground", 70, 80), (3, "player:9", 0, 0)), 20);

        Assert.Equal([(2, 70, 80, CrateRecipe.First)], cell.GroundThings);
        Assert.Equal([1], cell.CarriedBy(2));
        Assert.Empty(cell.CarriedBy(1));
        var (player, message) = Assert.Single(sent);
        Assert.Equal(2, player);
        Assert.Equal([Carried(1)], message.Carried);
    }

    [Fact]
    public void TheAnswerSkipsAThingWithoutARecipeAndKeepsOneTheLedgerDoesNotListYet()
    {
        var cell = Near((1, 100, 0));

        cell.TakeThings(new ThingsReply([new ThingOwner("crate-5", "player:1", 0, 0), new ThingOwner("cells", "player:1", 0, 0)]), 20);

        Assert.Equal([1], cell.GroundThings.Select(t => t.Id));
        Assert.Empty(cell.CarriedBy(1));
    }

    [Fact]
    public void AChargeInTheAnswerForACrateSetsNothing()
    {
        var cell = Near((1, 100, 0));

        var sent = cell.TakeThings(new ThingsReply([new ThingOwner(LedgerAssets.Crate(1), "player:1", 0, 0, 40)]), 20);

        Assert.Equal([1], cell.CarriedBy(1));
        Assert.Equal(0, cell.ChargeOf(1));
        Assert.Equal([0], sent.Single(s => s.PlayerId == 1).Message.ChargesWh!);
    }

    [Fact]
    public void AStaleAnswerDoesNotUndoABookingTheCellMadeAfterAsking()
    {
        var cell = Near((1, 100, 0), (2, 150, 0));
        cell.Settle(cell.TryPickUp(1, 1, 25).Booking!.Key, BookOutcome.Booked, 26);
        cell.TryPickUp(2, 2, 27);

        // Asked at turn 20, before both: the ledger then had both on the ground.
        var sent = cell.TakeThings(Ledger((1, "ground", 100, 0), (2, "ground", 150, 0)), 20);

        Assert.Equal([1], cell.CarriedBy(1));
        Assert.Equal([2], cell.GroundThings.Select(t => t.Id));
        Assert.True(cell.IsPending(2));
        Assert.Empty(sent);
    }

    [Fact]
    public void AnAnswerAskedAfterTheChangeIsTaken()
    {
        var cell = Near((1, 100, 0));
        cell.Settle(cell.TryPickUp(1, 1, 25).Booking!.Key, BookOutcome.Booked, 26);

        cell.TakeThings(Ledger((1, "ground", 300, 0)), 40);

        Assert.Empty(cell.CarriedBy(1));
        Assert.Equal([(1, 300, 0, CrateRecipe.First)], cell.GroundThings);
    }

    [Fact]
    public void ThingsAreAskedEveryTwentyTurnsOnlyWithCrates()
    {
        var cell = Near((1, 100, 0));

        Assert.Equal(20u, Cell.ThingsAskEveryTurns);
        Assert.True(cell.AsksThings(20));
        Assert.True(cell.AsksThings(40));
        Assert.False(cell.AsksThings(10));
        Assert.False(cell.AsksThings(39));
        Assert.False(new Cell().AsksThings(20));
        Assert.False(new Cell { GroundThings = [] }.AsksThings(40));
    }

    [Fact]
    public void ACellThatKnewCratesStillAsksWhenNoneLieOnItsGround()
    {
        var cell = Carrying(1, 1, (1, 100, 0));

        Assert.Empty(cell.GroundThings);
        Assert.True(cell.AsksThings(60));
    }

    [Fact]
    public void TheReachesAreTwoAndThreeMetres()
    {
        Assert.Equal(200, Cell.PickUpReachCm);
        Assert.Equal(300, Cell.GiveReachCm);
    }

    [Fact]
    public void TheBookingsHaveTheirKeysAndAccountsExactly()
    {
        Assert.Equal(new BookRequest("place-crate-3", "source:world-placed", "ground", 1, "world placed", "crate-3", 10, -20), ThingBookings.Place(3, 10, -20));
        Assert.Equal("pick-4-12-4000000000", ThingBookings.PickUp(4, 12, 4_000_000_000).Key);
        Assert.Equal("drop-4-12-7", ThingBookings.PutDown(4, 12, 7, 1, 2).Key);
        Assert.Equal("give-4-12-13-7", ThingBookings.Give(4, 12, 13, 7).Key);
        foreach (var booking in new[] { ThingBookings.Place(3, 10, -20), ThingBookings.PickUp(4, 12, 7), ThingBookings.PutDown(4, 12, 7, 1, 2), ThingBookings.Give(4, 12, 13, 7) })
        {
            Assert.Equal(BookOutcome.Booked, Transfer.Check(new Transfer(booking.Key, booking.From, booking.To, booking.Amount, booking.Reason, booking.Asset)));
        }
    }

    [Fact]
    public void ADuplicateOfAResentKeyIsItsOwnFirstSendAndIsApplied()
    {
        var cell = Carrying(1, 1, (1, 100, 0));
        var booking = cell.TryGive(1, 1, 2, 9).Booking!;

        var sent = cell.Settle(booking.Key, BookOutcome.Duplicate, 10, resent: true);

        Assert.Empty(cell.CarriedBy(1));
        Assert.Equal([1], cell.CarriedBy(2));
        Assert.All(sent, s => Assert.Equal(0, s.Message.Refusal));
        Assert.False(cell.IsPending(1));
    }

    [Fact]
    public void AResentKeyRefusedForAnotherReasonIsStillRefused()
    {
        var cell = Near((1, 100, 0));
        var booking = cell.TryPickUp(1, 1, 9).Booking!;

        var (_, message) = Assert.Single(cell.Settle(booking.Key, BookOutcome.Lacking, 10, resent: true));

        Assert.Equal((byte)ThingRefusal.NotFree, message.Refusal);
        Assert.Empty(cell.CarriedBy(1));
    }

    [Fact]
    public void AMemberWithABookingOnItsWayWaitsBeforeLeavingAndGoesOnceItIsAnswered()
    {
        var cell = Carrying(1, 1, (1, 100, 0));
        Assert.False(cell.WaitsForThings(1, 50));

        var booking = cell.TryGive(1, 1, 2, 51).Booking!;
        Assert.True(cell.HasPendingThings(1));
        Assert.True(cell.HasPendingThings(2));
        Assert.False(cell.HasPendingThings(3));
        Assert.True(cell.WaitsForThings(1, 52));
        Assert.True(cell.WaitsForThings(2, 52));

        cell.Settle(booking.Key, BookOutcome.Booked, 53);

        Assert.False(cell.WaitsForThings(1, 53));
        Assert.False(cell.WaitsForThings(2, 53));
        Assert.Empty(cell.Release(1)!.Carried);
        Assert.Equal([1], cell.Release(2)!.Carried);
    }

    [Fact]
    public void AMemberWaitsForItsThingsAtMostFortyTurns()
    {
        var cell = Near((1, 100, 0));
        cell.TryPickUp(1, 1, 9);

        Assert.Equal(40u, Cell.ThingsWaitTurns);
        Assert.True(cell.WaitsForThings(1, 100));
        Assert.True(cell.WaitsForThings(1, 139));
        Assert.False(cell.WaitsForThings(1, 140));
        Assert.True(cell.IsPending(1));
    }

    [Fact]
    public void AWaitThatEndedStartsAfreshForTheNextBooking()
    {
        var cell = Near((1, 100, 0));
        var booking = cell.TryPickUp(1, 1, 9).Booking!;
        Assert.True(cell.WaitsForThings(1, 100));
        cell.Settle(booking.Key, BookOutcome.Booked, 110);
        Assert.False(cell.WaitsForThings(1, 120));

        cell.TryPutDown(1, 1, 130);

        Assert.True(cell.WaitsForThings(1, 150));
        Assert.True(cell.WaitsForThings(1, 189));
        Assert.False(cell.WaitsForThings(1, 190));
    }

    [Fact]
    public void AHeldPlayersBackpackIsMadeFromItsHandOver()
    {
        var cell = new Cell { GroundThings = [(1, 100, 0, CrateRecipe.First)] };

        var now = cell.BackpackWith([1, 77], ThingRefusal.NotFree);

        Assert.Equal([Carried(1)], now.Carried);
        Assert.Equal((byte)ThingRefusal.NotFree, now.Refusal);
    }

    [Fact]
    public void AKnownCrateHeldOnAnotherCellIsNotFreeNotOutOfReach()
    {
        var cell = Carrying(1, 1, (1, 100, 0), (2, 150, 0));
        cell.TakeThings(Ledger((1, "player:1", 0, 0), (2, "player:9", 0, 0)), 40);
        Assert.Empty(cell.GroundThings);

        Assert.Equal(new ThingAction(null, ThingRefusal.NotFree), cell.TryPickUp(2, 2, 41));
        Assert.Equal(new ThingAction(null, ThingRefusal.OutOfReach), cell.TryPickUp(2, 99, 41));
    }

    [Fact]
    public void AThingsAnswerAskedBeforeAnAdoptDoesNotTakeTheCrateBack()
    {
        var to = new Cell { GroundThings = [(1, 100, 0, CrateRecipe.First)] };
        to.Tick(10);

        // Asked after turn 10's tick; the player crosses carrying the crate in turn 11, before the answer comes.
        to.Adopt(new HandOver(1, new State(0, 0, 0), null, Carried: [1]));
        var sent = to.TakeThings(Ledger((1, "ground", 100, 0)), 10);

        Assert.Equal([1], to.CarriedBy(1));
        Assert.Empty(to.GroundThings);
        Assert.Empty(sent);
    }

    private static Cell Answered(params (int Id, int XCm, int ZCm)[] crates)
    {
        var cell = Near(crates);
        cell.TakeThings(new ThingsReply([]), 0);
        cell.ThingsToSend(0);
        return cell;
    }

    [Fact]
    public void AfterABookedPickUpTheNextTurnSendsTheGroundWithoutTheCrate()
    {
        var cell = Answered((1, 100, 0));
        Assert.Empty(cell.ThingsToSend(1));
        cell.Settle(cell.TryPickUp(1, 1, 2).Booking!.Key, BookOutcome.Booked, 3);

        var sent = cell.ThingsToSend(3);

        Assert.Equal([1, 2], sent.Select(s => s.PlayerId));
        Assert.All(sent, s => Assert.Empty(s.Message.Things));
        Assert.Empty(cell.ThingsToSend(4));
    }

    [Fact]
    public void AfterABookedPutDownTheNextTurnSendsTheCrate()
    {
        var cell = Answered((1, 100, 0));
        cell.Settle(cell.TryPickUp(1, 1, 2).Booking!.Key, BookOutcome.Booked, 3);
        cell.ThingsToSend(3);

        cell.Settle(cell.TryPutDown(1, 1, 4).Booking!.Key, BookOutcome.Booked, 5);
        var one = cell.ThingsToSend(5).Single(s => s.PlayerId == 1).Message;

        Assert.Equal([new ThingSeen(1, 0, 0, CrateRecipeWire.Of(CrateRecipe.First))], one.Things);
    }

    [Fact]
    public void ARefusedOrMovedBetweenBackpacksBookingSendsNothingOffTheBeat()
    {
        var cell = Answered((1, 100, 0));
        cell.Settle(cell.TryPickUp(1, 1, 2).Booking!.Key, BookOutcome.Lacking, 3);
        Assert.Empty(cell.ThingsToSend(3));

        cell.Settle(cell.TryPickUp(1, 1, 4).Booking!.Key, BookOutcome.Booked, 5);
        cell.ThingsToSend(5);
        cell.Settle(cell.TryGive(1, 1, 2, 6).Booking!.Key, BookOutcome.Booked, 7);
        Assert.Empty(cell.ThingsToSend(7));
    }

    [Fact]
    public void AnAdoptThatTakesACrateOffTheGroundSendsOnTheNextTurn()
    {
        var cell = Answered((1, 100, 0));

        cell.Adopt(new HandOver(3, new State(0, 0, 0), null, Carried: [1]));

        var sent = cell.ThingsToSend(1);

        Assert.Equal([1, 2, 3], sent.Select(s => s.PlayerId));
        Assert.All(sent, s => Assert.Empty(s.Message.Things));
    }

    [Fact]
    public void AThingsAnswerThatChangesTheGroundSendsOnTheNextTurnAndOneThatDoesNotWaitsForTheBeat()
    {
        var cell = Answered((1, 100, 0));

        cell.TakeThings(Ledger((1, "ground", 100, 0)), 20);
        Assert.Empty(cell.ThingsToSend(21));

        cell.TakeThings(Ledger((1, "ground", 300, 0)), 40);
        Assert.Equal(300, cell.ThingsToSend(41).Single(s => s.PlayerId == 1).Message.Things.Single().XCm);
    }

    [Fact]
    public void ACellWithCratesSendsNoneBeforeItsFirstThingsAnswer()
    {
        var cell = Near((1, 100, 0));

        Assert.Empty(cell.ThingsToSend(10));
        Assert.Empty(cell.ThingsToSend(20));

        cell.TakeThings(Ledger((1, "ground", 100, 0)), 20);

        Assert.Equal([1], cell.ThingsToSend(21).Single(s => s.PlayerId == 1).Message.Things.Select(t => t.Id));
    }

    [Fact]
    public void ACellWithoutCratesSendsOnTheBeatOnlyAsBefore()
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Adopt(new HandOver(2, new State(0, 0, 0), null));

        Assert.Empty(cell.ThingsToSend(1));
        Assert.Equal(2, cell.ThingsToSend(10).Count);
    }

    [Fact]
    public void AWaitOfAMemberThatIsNoLongerLeavingIsForgotten()
    {
        var cell = Near((1, 100, 0));
        cell.TryPickUp(1, 1, 9);
        Assert.True(cell.WaitsForThings(1, 100));

        // Turned back: not a leaver at turn 110, then leaves again at 200 with the booking still on its way.
        cell.KeepWaitsOf([]);

        Assert.True(cell.WaitsForThings(1, 200));
        Assert.True(cell.WaitsForThings(1, 239));
        Assert.False(cell.WaitsForThings(1, 240));
    }

    [Fact]
    public void AWaitOfAMemberStillLeavingIsKept()
    {
        var cell = Near((1, 100, 0));
        cell.TryPickUp(1, 1, 9);
        Assert.True(cell.WaitsForThings(1, 100));

        cell.KeepWaitsOf([1]);

        Assert.False(cell.WaitsForThings(1, 140));
    }

    // A player taken up after a server fell: the save's carried copy is the ledger's to correct, and the member is told.
    private static Cell TakenUpCarrying(params int[] carried)
    {
        var cell = new Cell { GroundThings = [(3, 100, 0, CrateRecipe.First)] };
        cell.TakeThings(new ThingsReply([]), 0);
        cell.Tick(1030);
        cell.Expect(7);
        var saved = new HandOver(7, new State(0, 0, 0), 100, Carried: carried);
        Assert.Equal(1, cell.TakeSave([new SavedPlayer(saved, 0, 0, 0, 1000)]));
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, new State(300, 0, 0))));
        return cell;
    }

    [Fact]
    public void TheLedgerWinsOverTheSavedCopy()
    {
        var cell = TakenUpCarrying(3);
        Assert.Equal([3], cell.CarriedBy(7));

        var sent = cell.TakeThings(Ledger((3, "ground", 500, 0)), 1031);

        Assert.Empty(cell.CarriedBy(7));
        Assert.Empty(sent.Single(s => s.PlayerId == 7).Message.Carried);
        Assert.Contains(cell.GroundThings, t => t.Id == 3 && t.XCm == 500);
    }

    [Fact]
    public void ATakenUpMemberIsToldWithTheNextAnswer()
    {
        var cell = TakenUpCarrying(3);

        var first = cell.TakeThings(Ledger((3, "player:7", 0, 0)), 1031);
        var second = cell.TakeThings(Ledger((3, "player:7", 0, 0)), 1051);

        Assert.Equal([Carried(3)], first.Single(s => s.PlayerId == 7).Message.Carried);
        Assert.DoesNotContain(second, s => s.PlayerId == 7);
    }

    [Fact]
    public void APlayerTakenUpWithNothingIsToldItCarriesNothing()
    {
        var cell = new Cell { GroundThings = [(3, 100, 0, CrateRecipe.First)] };
        cell.TakeThings(new ThingsReply([]), 0);
        cell.Tick(40);
        cell.Expect(7);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(41, new State(300, 0, 0))));

        Assert.Empty(cell.TakeUpBackpacks());
        var sent = cell.TakeThings(Ledger((3, "ground", 100, 0)), 41);

        Assert.Empty(sent.Single(s => s.PlayerId == 7).Message.Carried);
    }

    [Fact]
    public void ACellThatKnowsNoThingTellsAtTheTakeUp()
    {
        var cell = new Cell();
        cell.Tick(40);
        cell.Expect(7);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(41, new State(300, 0, 0))));

        var told = Assert.Single(cell.TakeUpBackpacks());

        Assert.Equal(7, told.PlayerId);
        Assert.Empty(told.Message.Carried);
        Assert.Empty(cell.TakeUpBackpacks());
    }
}
