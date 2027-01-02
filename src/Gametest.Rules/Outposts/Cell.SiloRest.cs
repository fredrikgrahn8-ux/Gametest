using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Fetching the ore of the open silo (design of 26 December 2026; all of it since the lift gives nothing, 30 December 2026): anybody who stands at it takes as much as it asks
// for and has room for, and the rest stays; and by the design of 27 December 2026 it puts ore back (Cell.Beside.cs), on the same path. As with a backpack (Cell.Emptying.cs) nothing is carried before the ledger has booked it, and
// the ledger books either only while just what this cell thought lies there: one of two, on whichever cell servers they are.
public sealed partial class Cell
{
    // The fetches, what is put back and what is thrown away, on their way to the ledger, by key.
    private readonly Dictionary<string, Fetch> fetches = [];

    // What came of those the ledger has answered, until it is asked for.
    private readonly List<OreMoved> oreMoved = [];

    // The turn one was last booked in.
    private uint? fetchedAt;

    // Which silo this cell holds: another number each time it has taken one up from a save, or forgotten it.
    private int siloHeld;

    /// <summary>
    /// Whether the ledger has booked a fetch here, or ore put back, since the last <see cref="Work"/>, or had in the turn of that call: the silo is
    /// saved now, as in the turn of a lift.
    /// </summary>
    public bool OreFetched => fetchedAt is { } at && at >= (workedAt ?? 0);

    /// <summary>
    /// A member asks to take ore out of the open silo (<see cref="SiloOre"/>): as much as it asks for, what lies there and what it has room for. Returns the booking
    /// to send, on its way until <see cref="SettleFetch"/>, or what to tell instead, in this order: the silo is out of reach;
    /// something of the member's, or of the silo's ore, is on its way, or the ledger has yet to say what one who joined holds; nothing is left, told as out of reach is; no room for any
    /// of it. Nothing for a player that is not a member, one that is down, a silo that is not open, and without
    /// <see cref="TakesOre"/>. It asks for neither the outpost nor the distress signal.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="asked">The most ore it asks for; below 1 it asks for all there is.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Emptied? Told) TryFetchOre(int playerId, BookedBy by, uint turn, int asked = 0)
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

        var room = RoomForOreOf(playerId);
        if (room < 1)
        {
            return (null, new((byte)EmptiedWhat.NoRoom, OreLeft: SiloOre, Stays: (byte)EmptiedStays.Room));
        }

        var ore = Math.Min(asked < 1 ? SiloOre : Math.Min(asked, SiloOre), room);
        // Hands put to the silo end an aim, also of one who has not opened it.
        HasPutItsHandsTo(playerId, member, anew: true);
        var booking = ThingBookings.FetchOre(playerId, ore, SiloOre, by, turn);
        fetches[booking.Key] = new(playerId, ore, SiloOre - ore, OreGoes.FromSilo, siloHeld);
        return (booking, null);
    }

    /// <summary>
    /// The ledger's answer to a fetch, to ore put back (<see cref="TryBesideOre"/>), or to ore thrown away
    /// (<see cref="TryThrowOreAway"/>), which is nothing to the silo. Booked, or a Duplicate of a
    /// <paramref name="resent"/> key, puts the ore on the player, if it is here, and takes it out of the silo, or the other way.
    /// Anything else moves nothing, and the ledger's next answer to what each holds says what lies there. The player is told
    /// (<see cref="EmptiedToTell"/>), but not of ore it put back or threw away: its bag and the silo show that.
    /// </summary>
    /// <param name="key">The booking's key.</param>
    /// <param name="outcome">The ledger's answer.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="resent">Whether the booking was sent more than once.</param>
    /// <returns>Whether it was one of this cell's on its way.</returns>
    public bool SettleFetch(string key, BookOutcome outcome, uint turn, bool resent = false)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!fetches.Remove(key, out var fetch))
        {
            return false;
        }

        var isTheSilos = fetch.Goes != OreGoes.Away;
        if (isTheSilos)
        {
            siloOreAt = turn;
        }

        members.TryGetValue(fetch.PlayerId, out var member);
        if (member is not null)
        {
            member.HoldingsAt = turn;
        }

        if (outcome != BookOutcome.Booked && !(outcome == BookOutcome.Duplicate && resent))
        {
            // Nobody is first at what is in one's own bag: it had less than was thought, which Lacking says of who gives.
            var isOwn = !isTheSilos || (outcome == BookOutcome.Lacking && fetch.Goes == OreGoes.ToSilo);
            var why = isOwn ? EmptiedWhat.OneAtATime : EmptiedWhat.SomebodyWasFirst;
            emptied.Add((fetch.PlayerId, Came(fetch, new((byte)why)), isTheSilos ? Gametest.Logic.Work.Silo.ThingId : 0));
            return true;
        }

        if (!isTheSilos)
        {
            Came(fetch, new((byte)EmptiedWhat.Took, fetch.Ore));
            Loses(member, fetch.Ore);
            return true;
        }

        // What the ledger had there after it. The silo here may be another by now, which has gone to another server and perhaps come
        // back: then the ledger's next answer says what lies in it (SettleSiloOre).
        if (fetch.Silo == siloHeld)
        {
            SiloOre = fetch.Left;
        }

        fetchedAt = turn;
        if (fetch.Goes == OreGoes.ToSilo)
        {
            Came(fetch, new((byte)EmptiedWhat.Took, fetch.Ore, OreLeft: fetch.Left));
            Loses(member, fetch.Ore);
            return true;
        }

        if (member is not null)
        {
            member.Ore += fetch.Ore;
        }

        // Room is the reason only for one who has none left with this ore in its bag; else it asked for no more.
        var stays = fetch.Left > 0 && RoomForOreOf(fetch.PlayerId) < 1 ? EmptiedStays.Room : EmptiedStays.None;
        var took = new Emptied((byte)EmptiedWhat.Took, fetch.Ore, OreLeft: fetch.Left, ThingsLeft: ThingsThatStayInTheSilo(), Stays: (byte)stays);
        emptied.Add((fetch.PlayerId, Came(fetch, took), Gametest.Logic.Work.Silo.ThingId));
        return true;
    }

    /// <summary>What came of the ore the ledger has answered for since the last call, in order, for the log.</summary>
    /// <returns>Each booking's.</returns>
    public IReadOnlyList<OreMoved> OreMoves()
    {
        var moved = oreMoved.ToArray();
        oreMoved.Clear();
        return moved;
    }

    // The things in the silo that are not on their way out of it: the press that asks for ore may have asked for them too.
    private int ThingsThatStayInTheSilo() => inTheSilo.Count(id => !(pending.TryGetValue(id, out var move) && move.Move == ThingMove.FromBox));

    private static void Loses(Member? member, int ore)
    {
        if (member is not null)
        {
            member.Ore = Math.Max(0, member.Ore - ore);
        }
    }

    // What came of one, for the log, and as it is told.
    private Emptied Came(Fetch fetch, Emptied message)
    {
        oreMoved.Add(new(fetch.PlayerId, fetch.Goes, message));
        return message;
    }

    // Ore on its way: whose and how much, what lies in the silo when it is booked (0 when it is thrown away), where it goes, and which silo that was (siloHeld).
    private sealed record Fetch(int PlayerId, int Ore, int Left, OreGoes Goes, int Silo);
}

/// <summary>Where ore that is booked by itself goes.</summary>
public enum OreGoes
{
    /// <summary>Out of the open silo, into a bag.</summary>
    FromSilo,

    /// <summary>Out of a bag, back into the open silo.</summary>
    ToSilo,

    /// <summary>Out of a bag, away for good.</summary>
    Away,
}

/// <summary>What came of one booking of ore.</summary>
/// <param name="PlayerId">Whose bag it is.</param>
/// <param name="Goes">Which way.</param>
/// <param name="Message">What moved and what is left in the silo, or why nothing did; not always told to the player.</param>
public sealed record OreMoved(int PlayerId, OreGoes Goes, Emptied Message);
