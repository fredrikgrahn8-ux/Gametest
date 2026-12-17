namespace Gametest.Rules;

/// <summary>
/// The gateway's route per player: which cell server its messages go to. Not thread-safe: the gateway's one
/// loop is the only caller.
/// </summary>
public sealed class Routes
{
    private readonly Dictionary<int, int> servers = [];

    /// <summary>Sends the player's messages to <paramref name="server"/> from now on.</summary>
    public void Set(int playerId, int server) => servers[playerId] = server;

    /// <summary>The player's cell server, or null when the player has no route.</summary>
    public int? ServerOf(int playerId) => servers.TryGetValue(playerId, out var server) ? server : null;

    /// <summary>Routes every player on <paramref name="from"/> to <paramref name="to"/>; returns them in ascending order.</summary>
    public IReadOnlyList<int> Move(int from, int to)
    {
        var moved = servers.Where(route => route.Value == from).Select(route => route.Key).Order().ToList();
        foreach (var playerId in moved)
        {
            servers[playerId] = to;
        }

        return moved;
    }

    /// <summary>Forgets the player's route; false when it had none.</summary>
    public bool Remove(int playerId) => servers.Remove(playerId);
}
