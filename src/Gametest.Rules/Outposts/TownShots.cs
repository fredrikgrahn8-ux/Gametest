using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The rule that no shot is fired in town, as the shooter's own window can tell it before it asks the server.</summary>
public static class TownShots
{
    /// <summary>Whether town keeps the player from shooting: it stands in town, or the one it has marked does.</summary>
    /// <param name="zone">The zone the server last told the player (<see cref="You.Zone"/>); null in a world without zones.</param>
    /// <param name="marked">Where the marked player stands, or null for none.</param>
    /// <returns>True when the server would refuse the shot.</returns>
    public static bool Barred(byte? zone, State? marked) =>
        zone is { } own && (own == (byte)Zone.Town || (marked is { } at && Gametest.Logic.Outposts.Outpost.ZoneAt(at.XCm, at.ZCm) == Zone.Town));
}

// The cell's side of it: a client that asks anyway is told, but not for each press.
public sealed partial class Cell
{
    /// <summary>Whether one of this cell's players is out of town; false in a world without the outpost. The one who keeps <see cref="Watch"/> is none.</summary>
    public bool SomeoneIsOut => Outpost && members.Any(m => !IsWatch(m.Key) && !InTown(m.Value.State));

    /// <summary>
    /// Whether a member kept from shooting (<see cref="BarredFromShooting"/>) is to be told and the log to say so: at most
    /// once a second, however fast it asks. True counts as told.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="turn">The turn it asks in. It is not yet the cell's own (<see cref="Turn"/>), which is a second behind and more when the server has stood still.</param>
    /// <returns>True when it is to be told now.</returns>
    public bool TellsBarred(int playerId, uint turn)
    {
        Stays(playerId);
        if (!members.TryGetValue(playerId, out var member) || (member.BarredToldAt is { } last && turn - last < ServerTurnsPerSecond))
        {
            return false;
        }

        member.BarredToldAt = turn;
        return true;
    }
}
