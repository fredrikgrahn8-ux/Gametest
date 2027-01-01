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
        var events = cell.RunFight(turn);

        // Those from the neighbours first, since a fall is the last that happened.
        foreach (var shot in cell.ShotsFelt())
        {
            LogShot(shot.Who, " across the border", shot.At, (FightAbility)shot.Ability, shot.HarmTenths, (FightHeft)shot.Heft);
        }

        foreach (var shot in cell.ShotsNotTaken())
        {
            log.WriteLine($"fight: player {shot.Who} across the border at player {shot.At}, {NameOf((FightAbility)shot.Ability)}, {Points(shot.HarmTenths)}: not taken, {(cell.FighterOf(shot.At) is null ? "not here" : "in town")}");
        }

        foreach (var told in events)
        {
            LogFight(told);
        }

        foreach (var playerId in cell.StoppedByTown())
        {
            TellBarred(playerId, turn, toPlayers);
        }

        foreach (var (playerId, answer) in cell.AnswersToTell())
        {
            toPlayers.Add((playerId, true, answer));
        }

        LogTheWatchsAnswers();
    }

    // Its own window says so before it asks; one that asks anyway is told once a second.
    private void TellBarred(int playerId, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (cell.TellsBarred(playerId, turn))
        {
            log.WriteLine($"{playerId} did not shoot: town");
            toPlayers.Add((playerId, true, new Told((byte)ToldWhat.NoShotsInTown)));
        }
    }

    private void LogFight(FightEvent told)
    {
        if (told.Kind == FightEventKind.Fell)
        {
            log.WriteLine($"fight: player {told.Who} falls");
        }
        else if (told is { Kind: FightEventKind.Went, At: { } at })
        {
            LogShot(told.Who, string.Empty, at, told.Ability, told.HarmTenths, told.Heft);
        }
        else if (told.Kind == FightEventKind.Began)
        {
            log.WriteLine($"fight: player {told.Who} takes aim, goes in turn {told.Until}");
        }
        else if (told.Kind == FightEventKind.BeganOver)
        {
            log.WriteLine($"fight: player {told.Who} takes aim at player {told.At} instead, goes in turn {told.Until}");
        }
        else if (told.Kind is FightEventKind.Broke or FightEventKind.Stopped)
        {
            log.WriteLine($"fight: player {told.Who}'s aim is {(told.Kind == FightEventKind.Broke ? "broken" : "stopped")}");
        }
    }

    // What the suit and the body have left is said as it is when the turn is over: of two who hit the same one in it both lines say
    // the same. Of one on another server it is not known here, and that one's own log says it when the shot has come.
    private void LogShot(int who, string where, int at, FightAbility? ability, int harmTenths, FightHeft heft)
    {
        var left = cell.FighterOf(at) is { } he
            ? $", suit {Points(he.SuitTenths)}, body {Points(he.BodyTenths)}"
            : string.Empty;
        log.WriteLine($"fight: player {who}{where} at player {at}, {NameOf(ability)}, {Points(harmTenths)} ({NameOf(heft)}){left}");
    }

    private static string Points(int tenths) => (tenths / 10m).ToString("0.#", CultureInfo.InvariantCulture);

    private static string NameOf(FightAbility? ability) => ability switch
    {
        FightAbility.ControlledBurst => "Controlled Burst",
        FightAbility.CoveringFire => "Covering Fire",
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
