using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Fetching what the lift left in the open silo (design of 26 December 2026): anybody who stands at it takes as much as there is
// room for, and the rest stays. As with a backpack (Cell.Emptying.cs) nothing is carried before the ledger has booked it, and
// the ledger books a fetch only while just what this cell thought lies there: one of two, on whichever cell servers they are.
public sealed partial class Cell
{
    // The fetches on their way to the ledger, by key.
    private readonly Dictionary<string, Fetch> fetches = [];

    // The turn a fetch was last booked in.
    private uint? fetchedAt;

    /// <summary>
    /// Whether the ledger has booked a fetch here since the last <see cref="Work"/>, or had in the turn of that call: the silo is
    /// saved now, as in the turn of a lift.
    /// </summary>
    public bool OreFetched => fetchedAt is { } at && at >= (workedAt ?? 0);

    /// <summary>
    /// A member asks to take what it has room for of the ore left in the open silo (<see cref="SiloOre"/>). Returns the booking
    /// to send, on its way until <see cref="SettleFetch"/>, or what to tell instead, in this order: the silo is out of reach;
    /// something of the member's, or of the silo's ore, is on its way, or the ledger has yet to say what one who joined holds; nothing is left, told as out of reach is; no room for any
    /// of it. Nothing for a player that is not a member, one that is down, a silo that is not open, and without
    /// <see cref="TakesOre"/>. It asks for neither the outpost nor the distress signal.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Emptied? Told) TryFetchOre(int playerId, BookedBy by, uint turn)
    {
        Stays(playerId);
        if (!TakesOre || !silo.Done || !members.TryGetValue(playerId, out var member) || member.Condition.Body == BodyState.Downed)
        {
            return default;
        }

        if (!Gametest.Logic.Work.Silo.InReach(member.State.XCm, member.State.ZCm))
        {
            return (null, new((byte)EmptiedWhat.NotHere));
        }

        if (member.IsUnheard || IsBooking(playerId) || SiloOreIsOnItsWay)
        {
            return (null, new((byte)EmptiedWhat.OneAtATime));
        }

        if (SiloOre < 1)
        {
            return (null, new((byte)EmptiedWhat.NotHere));
        }

        var ore = Math.Min(SiloOre, RoomForOreOf(playerId));
        if (ore < 1)
        {
            return (null, new((byte)EmptiedWhat.NoRoom, OreLeft: SiloOre, Stays: (byte)EmptiedStays.Room));
        }

        var booking = ThingBookings.FetchOre(playerId, ore, SiloOre, by, turn);
        fetches[booking.Key] = new(playerId, ore, SiloOre - ore);
        return (booking, null);
    }

    /// <summary>
    /// The ledger's answer to a fetch. Booked, or a Duplicate of a <paramref name="resent"/> key, puts the ore on the player,
    /// if it is here, and takes it out of the silo. Anything else moves nothing, and the ledger's next answer to what each holds says
    /// what lies there. The player is told either way (<see cref="EmptiedToTell"/>).
    /// </summary>
    /// <param name="key">The booking's key.</param>
    /// <param name="outcome">The ledger's answer.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="resent">Whether the booking was sent more than once.</param>
    /// <returns>Whether it was a fetch of this cell's on its way.</returns>
    public bool SettleFetch(string key, BookOutcome outcome, uint turn, bool resent = false)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!fetches.Remove(key, out var fetch))
        {
            return false;
        }

        siloOreAt = turn;
        if (outcome != BookOutcome.Booked && !(outcome == BookOutcome.Duplicate && resent))
        {
            emptied.Add((fetch.PlayerId, new((byte)EmptiedWhat.SomebodyWasFirst), Gametest.Logic.Work.Silo.ThingId));
            return true;
        }

        // What the ledger had left after it: nothing is ever put back, so an open silo holds no more. The silo here may be
        // another by now, which has gone to another server and perhaps come back, and a shut one was not fetched from.
        if (silo.Done)
        {
            SiloOre = Math.Min(SiloOre, fetch.Left);
        }

        fetchedAt = turn;
        emptied.Add((fetch.PlayerId, new((byte)EmptiedWhat.Took, fetch.Ore, OreLeft: fetch.Left, Stays: fetch.Left > 0 ? (byte)EmptiedStays.Room : (byte)0), Gametest.Logic.Work.Silo.ThingId));
        if (members.TryGetValue(fetch.PlayerId, out var member))
        {
            member.Ore += fetch.Ore;
            member.HoldingsAt = turn;
        }

        return true;
    }

    // A fetch on its way: who takes how much, and what is left when it is booked.
    private sealed record Fetch(int PlayerId, int Ore, int Left);
}
