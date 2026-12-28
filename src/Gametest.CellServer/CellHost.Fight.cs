using System.Globalization;
using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.CellServer;

// The fight at the cell server, where the preset has one: the cell's turn of it, what each who pressed is answered, and the log's
// lines. It only reads the fighters: the cell alone changes them, since what everybody is shown is a copy of them.
public sealed partial class CellHost
{
    // Straight after the turn's messages, and before anybody is handed over, copied or shown the turn: so the answer to a press and
    // what the shot did leave in the turn it came in.
    private void RunFight(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        foreach (var told in cell.RunFight(turn))
        {
            LogFight(told);
        }

        foreach (var playerId in cell.StoppedByTown())
        {
            TellBarred(playerId, toPlayers);
        }

        foreach (var (playerId, answer) in cell.AnswersToTell())
        {
            toPlayers.Add((playerId, true, answer));
        }
    }

    // Its own window says so before it asks; one that asks anyway is told once a second.
    private void TellBarred(int playerId, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (cell.TellsBarred(playerId))
        {
            log.WriteLine($"{playerId} did not shoot: town");
            toPlayers.Add((playerId, true, new Told((byte)ToldWhat.NoShotsInTown)));
        }
    }

    // What the suit and the body have left is said as it is when the turn is over: of two who hit the same one in it both lines say
    // the same.
    private void LogFight(FightEvent told)
    {
        if (told.Kind == FightEventKind.Fell)
        {
            log.WriteLine($"fight: player {told.Who} falls");
        }
        else if (told is { Kind: FightEventKind.Went, At: { } at })
        {
            var left = cell.FighterOf(at) is { } he
                ? $", suit {Points(he.SuitTenths)}, body {Points(he.BodyTenths)}"
                : string.Empty;
            log.WriteLine($"fight: player {told.Who} at player {at}, {NameOf(told.Ability)}, {Points(told.HarmTenths)} ({NameOf(told.Heft)}){left}");
        }
    }

    private static string Points(int tenths) => (tenths / 10m).ToString("0.#", CultureInfo.InvariantCulture);

    private static string NameOf(FightAbility? ability) => ability switch
    {
        FightAbility.ControlledBurst => "Controlled Burst",
        _ => $"{ability}", // no other is open yet
    };

    private static string NameOf(FightHeft heft) => heft switch
    {
        FightHeft.Graze => "graze",
        FightHeft.Hit => "hit",
        FightHeft.Bite => "bite",
        _ => "no harm",
    };
}
