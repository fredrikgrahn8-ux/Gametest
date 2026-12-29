using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A cell server saves its members every five seconds, half way between the lumps, and a save changes nothing in the cell.
public class CellSaveTests
{
    // A crate that is no cell kind, small enough to be carried beside a pack.
    private static readonly CrateRecipe SmallCrate = new(200, 200, 150, 30, 900, 5);

    // Crate 3 and pack 18 at 30 Wh; member 1 at place number 2 with the sensor helmet carries both, member 2 nothing.
    private static Cell Laid()
    {
        var cell = new Cell
        {
            GroundThings =
            [
                (3, 100, 0, SmallCrate),
                (18, 100, 0, CellThings.Pack),
            ],
            Charges = [(18, 30)],
        };
        cell.Join(1, new State(0, 0, 0), "abc", placeNumber: 2, helmet: HelmetKind.Sensor);
        cell.Join(2, new State(200, 0, 0), "abc");
        PickUp(cell, 1, 3, 1);
        PickUp(cell, 1, 18, 3);
        return cell;
    }

    private static void PickUp(Cell cell, int player, int thing, uint turn)
    {
        var action = cell.TryPickUp(player, thing, turn);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, turn + 1);
    }

    // Steps from one turn to another, both included: the tick, member 1's state with the lamp, and the lamps' draw.
    private static void Steps(Cell cell, uint from, uint to, bool lamp = true)
    {
        for (var turn = from; turn <= to; turn++)
        {
            cell.Tick(turn);
            cell.Update(1, new PlayerState(turn, new State(0, 0, 0), lamp));
            cell.DrawLamps(turn);
        }
    }

    [Fact]
    public void SavesFallHalfWayBetweenTheLumps()
    {
        Assert.Equal(50u, Cell.SaveEveryTurns);
        Assert.Equal(25u, Cell.SaveAtTurn);
        Assert.True(Cell.SavesAt(25));
        Assert.True(Cell.SavesAt(75));
        Assert.True(Cell.SavesAt(1025));
        Assert.False(Cell.SavesAt(0));
        Assert.False(Cell.SavesAt(50));
        Assert.False(Cell.SavesAt(24));
    }

    [Fact]
    public void ASaveHoldsTheWholePlayer()
    {
        var cell = Laid();
        Steps(cell, 5, 9, lamp: false);

        var saves = cell.Saves();

        Assert.Equal([1, 2], saves.Select(s => s.PlayerId));
        var one = saves[0];
        Assert.Equal(new State(0, 0, 0), one.State);
        Assert.Equal(9u, one.LastTurn);
        Assert.Equal(2, one.Place);
        Assert.Equal((byte)HelmetKind.Sensor, one.Helmet);
        Assert.Equal(100, one.Suit);
        Assert.Equal(0, one.Body);
        Assert.Equal(0u, one.ShotTurn);
        Assert.Equal([3, 18], one.Carried);
        Assert.Empty(one.ChargesWh);
        Assert.Empty(one.DrawnWh);
        Assert.True(one.IsValid());
        Assert.Equal(one, cell.SaveOf(1));
        Assert.Equal(new State(200, 0, 0), saves[1].State);
        Assert.Empty(saves[1].Carried);
        Assert.True(saves[1].IsValid());
    }

    [Fact]
    public void ASaveChangesNothing()
    {
        var saved = Laid();
        var unsaved = Laid();
        Steps(saved, 5, 30);
        Steps(unsaved, 5, 30);

        saved.Saves();
        saved.SaveOf(1);

        Assert.Equal(27, saved.ChargeOf(18));
        Assert.Equal(unsaved.ChargeOf(18), saved.ChargeOf(18));
        Assert.Contains(saved.Members, m => m.PlayerId == 1);
        var lump = Assert.Single(saved.Lumps(50, 2, 7, 10));
        Assert.Equal(ThingBookings.Burn(18, 3, 2, 7, 50), lump);
        Assert.Equal(unsaved.Lumps(50, 2, 7, 10), [lump]);

        var released = Laid();
        Steps(released, 5, 30);
        released.Saves();
        var handOver = released.Release(1)!;
        Assert.Equal([3, 18], handOver.Carried);
        Assert.Equal([0, 3], handOver.DrawnWh);
        Assert.Equal([0, 27], handOver.ChargesWh);
    }

    [Fact]
    public void ADownedPlayerIsSavedDowned()
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(2000, 0, 0), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        var turn = 1u;
        for (; turn <= 200; turn++)
        {
            cell.Tick(turn);
        }

        for (var shot = 0; shot < 5; shot++)
        {
            Assert.NotNull(cell.Fire(1));
            for (var end = turn + 30; turn < end; turn++)
            {
                cell.Tick(turn);
            }
        }

        var downed = cell.SaveOf(2)!;

        Assert.Equal((byte)BodyState.Downed, downed.Body);
        Assert.Equal(0, downed.Suit);
        Assert.True(downed.IsValid());
        Assert.NotEqual(0u, cell.SaveOf(1)!.ShotTurn);
    }

    [Fact]
    public void SaveOfANonMemberIsNull()
    {
        var cell = Laid();

        Assert.Null(cell.SaveOf(9));
        cell.Release(2);
        Assert.Null(cell.SaveOf(2));
        Assert.Equal([1], cell.Saves().Select(s => s.PlayerId));
    }
}
