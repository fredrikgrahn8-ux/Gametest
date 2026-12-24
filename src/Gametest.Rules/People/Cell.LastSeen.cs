using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Where a player that leaves was last judged to be, for the world module (World.Saw), so that it comes back there.
public sealed partial class Cell
{
    /// <summary>A member's last good place and its condition; null for one that is not a member.</summary>
    /// <param name="playerId">The player.</param>
    public LastSeen? LastSeenOf(int playerId) =>
        members.TryGetValue(playerId, out var member)
            ? new LastSeen(member.State, (byte)member.Condition.Suit, (byte)member.Condition.Body)
            : null;
}
