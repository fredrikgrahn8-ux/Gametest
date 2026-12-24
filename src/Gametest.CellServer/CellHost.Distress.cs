using Gametest.Rules;
using Gametest.Rules.Protocol;

namespace Gametest.CellServer;

// The distress signal at the cell server: what the cell says of it (Cell.Distress.cs), sent and logged.
public sealed partial class CellHost
{
    private void TellTheWoken(List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        foreach (var (playerId, place, backpack) in cell.WokenToTell())
        {
            log.WriteLine($"distress: player {playerId} wakes in the outpost");
            toPlayers.Add((playerId, true, place));
            toPlayers.Add((playerId, true, backpack));
        }
    }

    private void TellOfDistress(List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        foreach (var (playerId, message) in cell.DistressToTell())
        {
            toPlayers.Add((playerId, true, message));
        }
    }
}
