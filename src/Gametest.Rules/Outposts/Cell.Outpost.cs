using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The outpost's rules in the cell: the zones. Pure functions of the place, so every cell server says the same.
public sealed partial class Cell
{
    /// <summary>
    /// Whether the world has the outpost (<see cref="Gametest.Logic.Outposts.Outpost"/>): every <see cref="Welcome"/> says
    /// so, every <see cref="You"/> tells the zone, and no shot is fired in town. The cell server sets it from the preset's
    /// <c>"outpost"</c>; false by default, so a cell that is not told has no zones, as before.
    /// </summary>
    public bool Outpost { get; init; }

    /// <summary>
    /// Whether town keeps a member from shooting: it stands in town, or the one it has marked does. False without
    /// <see cref="Outpost"/> and for a player that is not a member.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>True when no shot of it is fired now.</returns>
    public bool BarredFromShooting(int playerId)
    {
        if (!Outpost || !members.TryGetValue(playerId, out var member))
        {
            return false;
        }

        return InTown(member.State)
            || (locks.TryGetValue(playerId, out var held)
                && Seen().FirstOrDefault(o => o.PlayerId == held.Target) is { } target
                && InTown(target.State));
    }

    private byte? ZoneOf(State at) => Outpost ? (byte)Gametest.Logic.Outposts.Outpost.ZoneAt(at.XCm, at.ZCm) : null;

    private bool InTown(State at) => ZoneOf(at) == (byte)Zone.Town;
}
