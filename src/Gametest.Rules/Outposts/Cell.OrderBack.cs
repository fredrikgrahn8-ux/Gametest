using Gametest.Logic.Outposts;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The order's way back: a taker who leaves the world does not take the only order out of it.
public sealed partial class Cell
{
    /// <summary>
    /// How long the order waits for a taker who is gone, in turns: 5 minutes, time enough to open a closed window again. The
    /// AI's first figure of 23 December 2026.
    /// </summary>
    public const uint OrderKeptTurns = 5 * 60 * ServerTurnsPerSecond;

    // The taker that is gone, and the turn it was first seen to be.
    private (int Taker, uint Since)? takerGone;

    /// <summary>
    /// The booking that hangs the order on the board again, on its way until <see cref="SettleDeal"/>, once its taker has
    /// been gone from the whole world for <see cref="OrderKeptTurns"/>; what it delivered stays delivered and paid. Null
    /// otherwise. Asked only of the cell server that has the board.
    /// </summary>
    /// <param name="here">Every player in the world, on any cell server.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking, or null.</returns>
    public BookRequest? OrderToHangUpAgain(IReadOnlyCollection<int> here, BookedBy by, uint turn)
    {
        ArgumentNullException.ThrowIfNull(here);
        if (!Outpost || order is not { } known || known.Now.Taker <= OrderNow.NoOne
            || members.ContainsKey(known.Now.Taker) || here.Contains(known.Now.Taker))
        {
            takerGone = null;
            return null;
        }

        // Somebody's deal at the board says nothing of the taker: the wait goes on meanwhile.
        if (AtBoard)
        {
            return null;
        }

        var taker = known.Now.Taker;
        if (takerGone?.Taker != taker)
        {
            takerGone = (taker, turn);
        }

        if (turn - takerGone.Value.Since < OrderKeptTurns)
        {
            return null;
        }

        takerGone = null;
        var booking = OutpostBookings.HangUpAgain(taker, by, turn);
        deals[booking.Key] = new Deal(taker, ToldWhat.OrderIsBack, 0, 0);
        return booking;
    }
}
