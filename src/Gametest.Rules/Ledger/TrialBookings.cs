using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Ledger;

/// <summary>What a cell server books on a turn for the players on it, while the ledger's trial runs.</summary>
public static class TrialBookings
{
    /// <summary>Cells each member gets from the source every <see cref="GrantEvery"/> turns.</summary>
    public const long GrantAmount = 10;

    /// <summary>Cells a member hands to the next member.</summary>
    public const long HandOverAmount = 1;

    /// <summary>Cells each member pays to the sink.</summary>
    public const long UpkeepAmount = 5;

    /// <summary>The turn period of the grant.</summary>
    public const uint GrantEvery = 100;

    /// <summary>The reason of a hand-over booking; those are sent twice.</summary>
    public const string HandOverReason = "trial hand-over";

    private const string GrantSource = "source:trial-grant";
    private const string UpkeepSink = "sink:trial-upkeep";

    /// <summary>The most turns one call books, so a long stall books only the latest.</summary>
    public const uint CatchUpTurns = 10;

    /// <summary>The turns to book now: after the last booked one and after <see cref="CatchUpTurns"/> back, up to this turn.</summary>
    /// <param name="last">The last turn booked.</param>
    /// <param name="turn">The turn now.</param>
    /// <returns>The turns in order; none when this turn is not after the last booked.</returns>
    public static IReadOnlyList<uint> TurnsToBook(uint last, uint turn)
    {
        if (turn <= last)
        {
            return [];
        }

        var from = Math.Max(last, turn > CatchUpTurns ? turn - CatchUpTurns : 0);
        List<uint> turns = [];
        for (var t = from + 1; t <= turn; t++)
        {
            turns.Add(t);
        }

        return turns;
    }

    /// <summary>The bookings of one turn; the same turn, server, fence and members always give the same keys.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="server">The cell server's number.</param>
    /// <param name="fence">The cell server's fencing number, so a replaced instance's keys never collide with its successor's.</param>
    /// <param name="members">The players on the cell server; those below 0 are left out, the rest taken in order.</param>
    /// <returns>The requests to book, possibly none.</returns>
    public static IReadOnlyList<BookRequest> At(uint turn, int server, long fence, IReadOnlyList<int> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        var players = members.Where(p => p >= 0).Distinct().Order().ToList();
        List<BookRequest> bookings = [];
        if (turn % GrantEvery == 0)
        {
            foreach (var player in players)
            {
                bookings.Add(new BookRequest(KeyOf(server, fence, turn, 'g', player), GrantSource, LedgerAccount.Player(player), GrantAmount, "trial grant"));
            }
        }

        if (turn % 200 == 50 && players.Count >= 2)
        {
            for (var i = 0; i < players.Count; i++)
            {
                var to = players[(i + 1) % players.Count];
                bookings.Add(new BookRequest(KeyOf(server, fence, turn, 'h', players[i]), LedgerAccount.Player(players[i]), LedgerAccount.Player(to), HandOverAmount, HandOverReason));
            }
        }

        if (turn % 300 == 150)
        {
            foreach (var player in players)
            {
                bookings.Add(new BookRequest(KeyOf(server, fence, turn, 'u', player), LedgerAccount.Player(player), UpkeepSink, UpkeepAmount, "trial upkeep"));
            }
        }

        return bookings;
    }

    private static string KeyOf(int server, long fence, uint turn, char kind, int player) =>
        string.Create(CultureInfo.InvariantCulture, $"trial-{server}-{fence}-{turn}-{kind}-{player}");
}
