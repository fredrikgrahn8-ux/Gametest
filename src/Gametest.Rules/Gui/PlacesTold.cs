namespace Gametest.Rules.Gui;

/// <summary>
/// Which place each player has had, as last told: somebody who is far away, or gone from the picture, still has a name. A
/// place that another player has been given since is no longer the first one's. Not thread-safe.
/// </summary>
public sealed class PlacesTold
{
    private readonly Dictionary<byte, int> players = [];

    /// <summary>A player was told of.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="place">Its place, 0 when none was told.</param>
    public void Take(int playerId, byte place)
    {
        if (place == 0)
        {
            return;
        }

        // Whoever comes back to another place has left the one before.
        if (Of(playerId) is var before and not 0)
        {
            players.Remove(before);
        }

        players[place] = playerId;
    }

    /// <summary>The place of a player, 0 when it was never told or is another's now.</summary>
    /// <param name="playerId">The player.</param>
    public byte Of(int playerId) => players.FirstOrDefault(p => p.Value == playerId).Key;
}
