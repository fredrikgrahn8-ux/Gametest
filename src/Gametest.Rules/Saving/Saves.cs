using Gametest.Rules.Protocol;

namespace Gametest.Rules.Saving;

/// <summary>What a cell server sends the saving service: each player with the leaf it stands in.</summary>
public static class Saves
{
    /// <summary>The player with the leaf of its state; level -1, x 0, z 0 in the default area.</summary>
    public static SavedPlayer Of(HandOver player, Partition partition)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(partition);
        return partition.LeafOf(player.State.XCm, player.State.ZCm) is { } leaf
            ? new SavedPlayer(player, leaf.Level, leaf.X, leaf.Z)
            : new SavedPlayer(player, -1, 0, 0);
    }

    /// <summary>A save of <paramref name="players"/>, in their order, by this server under its fencing number, as of this turn.</summary>
    public static SaveRequest Request(int server, long fence, uint turn, IEnumerable<HandOver> players, Partition partition)
    {
        ArgumentNullException.ThrowIfNull(players);
        return new SaveRequest(server, fence, turn, [.. players.Select(p => Of(p, partition))]);
    }
}
