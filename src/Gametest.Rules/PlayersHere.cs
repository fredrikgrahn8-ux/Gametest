using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Every player in the world, as the cell servers' newest reports say: those each has and those it is handing over. The
/// world module keeps it and tells it back, so that a cell server knows who is gone and not only who is elsewhere.
/// </summary>
public sealed class PlayersHere
{
    private readonly Dictionary<int, int[]> byServer = [];

    /// <summary>Every player some cell server has, each once, in ascending order.</summary>
    public int[] Now => [.. byServer.Values.SelectMany(p => p).Distinct().Order()];

    /// <summary>Takes a cell server's report in place of its last.</summary>
    /// <param name="report">The report.</param>
    public void Take(OwnedReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        byServer[report.Server] = [.. report.Players, .. report.Transit.Select(t => t.PlayerId)];
    }

    /// <summary>Forgets a cell server that was replaced: its players are told of by the one that got its cells.</summary>
    /// <param name="server">The cell server.</param>
    public void Forget(int server) => byServer.Remove(server);
}
