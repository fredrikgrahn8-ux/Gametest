using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.CellServer;

// The distress signal at the cell server: what the cell says of it (Cell.Distress.cs), sent and logged.
public sealed partial class CellHost
{
    private void TellTheWoken(List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        foreach (var (playerId, up, place, backpack) in cell.WokenToTell())
        {
            log.WriteLine($"distress: player {playerId} wakes in the outpost");
            toPlayers.Add((playerId, true, up));
            toPlayers.Add((playerId, true, place));
            toPlayers.Add((playerId, true, backpack));
        }
    }

    private void TellOfDistress(List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        foreach (var (playerId, message) in cell.DistressToTell())
        {
            toPlayers.Add((playerId, true, message));
        }

        foreach (var (playerId, message, from) in cell.EmptiedToTell())
        {
            log.WriteLine(from == Silo.ThingId ? JobText.FetchLine(playerId, message) : EmptiedLine(playerId, message));
            toPlayers.Add((playerId, true, message));
            if (cell.BackpackOf(playerId) is { } backpack)
            {
                toPlayers.Add((playerId, true, backpack));
            }
        }

        foreach (var (playerId, message) in cell.BackpacksToTell())
        {
            toPlayers.Add((playerId, true, message));
        }
    }

    // A press at a backpack, or at the open silo: its booking goes into the outbox as a deal's does; what is told instead goes
    // to the player at once. A booking that the outbox has no room for would never be answered, and is refused here and now: what
    // came of it is told later in this turn (TellOfDistress).
    private void Empty(int playerId, (BookRequest? Booking, Emptied? Told) press, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, uint turn)
    {
        if (press.Booking is { } booking)
        {
            if (bookings.Waiting >= BookingOutbox.MaxWaiting)
            {
                log.WriteLine($"the booking outbox is full; {booking.Key} is refused");
                _ = cell.SettleDistress(booking.Key, BookOutcome.Invalid, turn) || cell.SettleFetch(booking.Key, BookOutcome.Invalid, turn);
                return;
            }

            bookings.Add(booking, bookingClock.ElapsedMilliseconds);
        }
        else if (press.Told is { } told)
        {
            toPlayers.Add((playerId, true, told));
        }
    }

    private static string EmptiedLine(int playerId, Emptied message) => string.Create(
        CultureInfo.InvariantCulture,
        $"distress: player {playerId} at a backpack: {(EmptiedWhat)message.What}, {message.Ore} ore and {message.Things} things, left {message.OreLeft} ore and {message.ThingsLeft} things");
}
