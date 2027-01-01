using System.Globalization;
using Gametest.Rules.Protocol;

namespace Gametest.CellServer;

// What follows a fall where one practises, at the cell server: what the cell says of it (Cell.Trial.cs), sent, saved and logged.
public sealed partial class CellHost
{
    // Whether somebody had fallen and not all were whole after the last turn.
    private bool wasTrialOn;

    // In the turn it happens, straight after the tick: whoever has stood up goes on saying where it lay until it is told. Whoever falls,
    // stands up or is first heard from its start is saved in this turn, for a server that begins with an older save would have it
    // stand where it fell, lie there still, or be called back from where it has walked to. The one who keeps watch is in no save.
    private void TellOfTrial(List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        foreach (var (playerId, up, place) in cell.RisenToTell())
        {
            log.WriteLine($"trial: player {playerId} stands up");
            SaveNow(playerId);
            toPlayers.Add((playerId, true, up));
            toPlayers.Add((playerId, true, place));
        }

        foreach (var (playerId, now) in cell.TrialToTell())
        {
            if (now.State == (byte)TrialState.Down)
            {
                log.WriteLine($"trial: player {playerId} is down{ByWhat(now)}");
                SaveNow(playerId);
            }

            toPlayers.Add((playerId, true, now));
        }

        saveNow.UnionWith(cell.HeardFromTheirStart());
        if (wasTrialOn && !cell.IsTrialOn)
        {
            log.WriteLine("trial: all are whole");
        }

        wasTrialOn = cell.IsTrialOn;

        void SaveNow(int playerId)
        {
            if (!cell.IsWatch(playerId))
            {
                saveNow.Add(playerId);
            }
        }
    }

    // Who shot is named by their place, as they are to the one who fell. That is another number than a player's own.
    private static string ByWhat(TrialNow now) =>
        now.What != (byte)TrialHit.AimedShot ? string.Empty
        : now.By == 0 ? ", an aimed shot"
        : string.Create(CultureInfo.InvariantCulture, $", an aimed shot by place {now.By}");
}
