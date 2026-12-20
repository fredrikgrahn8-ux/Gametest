using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A carried cell's charge goes to its player beside the crate it is: the same ids, the same order.
public class CellChargeTests
{
    // A crate that is no cell kind, small enough to be carried beside two cassettes.
    private static readonly CrateRecipe SmallCrate = new(200, 200, 150, 30, 900, 5);

    private static Cell Laid()
    {
        var cell = new Cell
        {
            GroundThings =
            [
                (1, 100, 0, SmallCrate),
                (2, 100, 0, CellThings.Cassette),
                (3, 100, 0, CellThings.Cassette),
                (4, 100, 0, CellThings.Pack),
            ],
            Charges = [(2, 10_000), (3, 7250), (4, 500)],
        };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(200, 0, 0), "abc");
        return cell;
    }

    private static BackpackNow PickUp(Cell cell, int player, int thing, uint turn)
    {
        var action = cell.TryPickUp(player, thing, turn); Assert.Equal(ThingRefusal.None, action.Refusal); var booking = action.Booking!;
        return cell.Settle(booking.Key, BookOutcome.Booked, turn + 1).Single(s => s.PlayerId == player).Message;
    }

    [Fact]
    public void ChargeOfIsTheListedChargeAndZeroForACrateOrAnUnknownId()
    {
        var cell = Laid();

        Assert.Equal(10_000, cell.ChargeOf(2));
        Assert.Equal(7250, cell.ChargeOf(3));
        Assert.Equal(500, cell.ChargeOf(4));
        Assert.Equal(0, cell.ChargeOf(1));
        Assert.Equal(0, cell.ChargeOf(99));
        Assert.Empty(new Cell().Charges);
    }

    [Fact]
    public void EachPickUpSendsTheChargesOfEverythingCarriedInTheSameOrder()
    {
        var cell = Laid();

        var first = PickUp(cell, 1, 2, 1);
        var second = PickUp(cell, 1, 3, 3);
        var third = PickUp(cell, 1, 1, 5);

        Assert.Equal([2], first.Carried.Select(t => t.Id));
        Assert.Equal([10_000], first.ChargesWh!);
        Assert.Equal([2, 3], second.Carried.Select(t => t.Id));
        Assert.Equal([10_000, 7250], second.ChargesWh!);
        Assert.Equal([2, 3, 1], third.Carried.Select(t => t.Id));
        Assert.Equal([10_000, 7250, 0], third.ChargesWh!);
    }

    [Fact]
    public void AGiveSendsEachSideTheChargeOfWhatItCarriesNow()
    {
        var cell = Laid();
        PickUp(cell, 1, 2, 1);
        PickUp(cell, 1, 3, 3);

        var booking = cell.TryGive(1, 2, 2, 5).Booking!;
        var sent = cell.Settle(booking.Key, BookOutcome.Booked, 6);

        Assert.Equal([7250], sent.Single(s => s.PlayerId == 1).Message.ChargesWh!);
        Assert.Equal([10_000], sent.Single(s => s.PlayerId == 2).Message.ChargesWh!);
    }

    [Fact]
    public void APutDownLeavesTheChargeOutOfWhatIsSent()
    {
        var cell = Laid();
        PickUp(cell, 1, 2, 1);
        PickUp(cell, 1, 3, 3);

        var booking = cell.TryPutDown(1, 3, 5).Booking!;
        var sent = cell.Settle(booking.Key, BookOutcome.Booked, 6);

        var now = sent.Single(s => s.PlayerId == 1).Message;
        Assert.DoesNotContain(7250, now.ChargesWh!);
        Assert.Equal([10_000], now.ChargesWh!);
    }

    [Fact]
    public void ARefusedPickUpStillCarriesTheChargesOfWhatIsCarried()
    {
        var cell = Laid();
        PickUp(cell, 1, 2, 1);

        var refused = cell.BackpackOf(1, ThingRefusal.OutOfReach)!;

        Assert.Equal((byte)ThingRefusal.OutOfReach, refused.Refusal);
        Assert.Equal([10_000], refused.ChargesWh!);
    }

    [Fact]
    public void ABackpackWithAHeldHandOversIdsHasTheirChargesAndLeavesOutAnUnknownId()
    {
        var cell = Laid();

        var now = cell.BackpackWith([2, 77, 4], ThingRefusal.None);

        Assert.Equal([2, 4], now.Carried.Select(t => t.Id));
        Assert.Equal([10_000, 500], now.ChargesWh!);
    }

    [Fact]
    public void ALampNeverWantedChangesNoCharge()
    {
        var cell = Laid();
        PickUp(cell, 1, 2, 1);
        PickUp(cell, 1, 4, 3);

        for (uint turn = 5; turn <= 100; turn++)
        {
            cell.Tick(turn);
            cell.Update(1, new PlayerState(turn, new State(0, 0, 0)));
            Assert.Empty(cell.DrawLamps(turn));
        }

        Assert.Empty(cell.Lumps(100, 1, 1, 10));
        Assert.Equal(10_000, cell.ChargeOf(2));
        Assert.Equal(500, cell.ChargeOf(4));
        Assert.Equal(0, cell.BackpackOf(1)!.LampThingId);
    }
}
