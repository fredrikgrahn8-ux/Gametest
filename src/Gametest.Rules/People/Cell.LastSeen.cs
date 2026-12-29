using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Where a player that leaves was last judged to be, for the world module (World.Saw), so that it comes back there.
public sealed partial class Cell
{
    /// <summary>
    /// A member's last good place and its condition, in a fight with what its body has left; null for one that is not a member.
    /// Closing the window while down is a call for help, when there is one to be had and it has not called.
    /// </summary>
    /// <param name="playerId">The player.</param>
    public LastSeen? LastSeenOf(int playerId) =>
        members.TryGetValue(playerId, out var member)
            ? new LastSeen(
                member.State,
                (byte)member.Condition.Suit,
                (byte)member.Condition.Body,
                HasDistress && LiesDown(playerId, out _) ? member.CalledAt ?? Turn : 0,
                FighterOf(playerId)?.BodyTenths)
            : null;
}
