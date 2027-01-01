using System.Globalization;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.CellServer;

// The one who keeps watch where one practises (Cell.Watch.cs), at the cell server that owns his first post. He is a member of the cell, and a
// player of nobody's: the report, the load and the bookings are of cell.Steered, the cell leaves him out of its saves itself (Cell.Saves), and
// TellPlayersAsync sends nothing with his number.
public sealed partial class CellHost
{
    // After the turn's messages and before the fight, in every turn, also in one where he is not here. A map taken in this turn counts at once: he is not
    // handed over but let go here and born there, so there is no walk to and fro over a line that the inertia of a player would be for.
    private void TendTheWatch(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (cell.Watch is not { } watch)
        {
            return;
        }

        var post = watch.FirstPost;
        foreach (var (playerId, left) in cell.KeepWatch(turn, partition.OwnerOf(post.XCm, post.ZCm) == server))
        {
            toPlayers.Add((playerId, true, left));
        }

        cell.Steer(turn);
        foreach (var said in cell.WatchToLog())
        {
            log.WriteLine(string.Create(CultureInfo.InvariantCulture, $"watch: {Line(said)}"));
        }
    }

    private static string Line(WatchSaid said) => said.Did switch
    {
        WatchDid.Born => "born",
        WatchDid.LetGo => "let go",
        WatchDid.Looks => $"looks at player {said.Whom}",
        WatchDid.Raises => $"raises the weapon at player {said.Whom}",
        WatchDid.Lowers => $"lowers the weapon, from player {said.Whom}",
        WatchDid.AtPost => "comes to a post",
        WatchDid.Refused => "a step of his is refused",
        _ => throw new InvalidOperationException($"{said.Did} has no line in the log"),
    };
}
