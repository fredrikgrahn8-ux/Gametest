using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// What is loud and heard by those who may see nothing of it: a silo's alarm, and a shot. Each member within hearing is told, and
// no one else: that it is one, from what direction and roughly how far (CoarseMarker), never where or by whom. A
// neighbour's cell hears it by the same rule, from the list that goes with the shadows.
public sealed partial class Cell
{
    // How long a shot goes along to the neighbours, in turns, to be heard and in a fight to hit: the shadows may be lost on their way.
    private const uint ShotGoesAlongTurns = 5;

    // A shot from a neighbour older than this is not taken, and one is known again for as long.
    private const uint ShotIsNewsForTurns = 50;

    private readonly List<LoudSound> shotsHere = [];
    private readonly List<LoudSound> shotsToHear = [];
    private readonly HashSet<LoudSound> shotsTaken = [];

    // The alarms that sound: the own silo's under 0, and a neighbour's under its server.
    private readonly Dictionary<int, Alarm> alarms = [];

    // An alarm, the turn it is over by, and the turn it is told of next.
    private readonly record struct Alarm(LoudSound Sound, uint Until, uint NextAt);

    /// <summary>What is loud here and goes to a neighbour with the shadows: the shots of the last turns, and the silo's alarm while it sounds.</summary>
    public IReadOnlyList<LoudSound> LoudHere =>
        [.. shotsHere, .. alarms.TryGetValue(0, out var alarm) && Turn < alarm.Until ? [alarm.Sound] : Array.Empty<LoudSound>()];

    /// <summary>Takes what is loud at a neighbour: a shot once, an alarm until it no longer tells of it.</summary>
    /// <param name="fromServer">The neighbour.</param>
    /// <param name="sounds">Its list; null for none.</param>
    /// <param name="turn">The turn it came.</param>
    public void HearFrom(int fromServer, IReadOnlyList<LoudSound>? sounds, uint turn)
    {
        if (sounds?.Any(s => (LoudKind)s.Kind == LoudKind.Alarm) != true)
        {
            alarms.Remove(fromServer);
        }

        foreach (var sound in sounds ?? [])
        {
            if ((LoudKind)sound.Kind == LoudKind.Alarm)
            {
                var known = alarms.TryGetValue(fromServer, out var alarm) && alarm.Sound == sound;
                alarms[fromServer] = new Alarm(sound, turn + ShadowLifetimeTurns, known ? alarm.NextAt : 0);
            }
            else if (sound.Turn + ShotIsNewsForTurns > turn && shotsTaken.Add(sound))
            {
                shotsToHear.Add(sound);
            }
        }
    }

    /// <summary>
    /// What each member hears after the <see cref="Tick"/> of a turn: a shot once, and an alarm when it goes off and every
    /// <see cref="CoarseMarker.EveryTurns"/>th turn after that while it sounds. To be sent reliably. No one is told of its own shot, nor
    /// of one it is told of as seen (<see cref="ShotsToTell"/>); and one that waits to be told is not heard before either.
    /// </summary>
    /// <param name="turn">The turn just ticked.</param>
    /// <returns>A message for each member that hears anything.</returns>
    public IReadOnlyList<(int PlayerId, Heard Message)> HeardToSend(uint turn)
    {
        List<LoudSound> sounds = [.. shotsToHear.Where(s => !Waits(s)), .. AlarmsToTell(turn)];
        shotsToHear.RemoveAll(s => !Waits(s));
        shotsHere.RemoveAll(s => s.Turn + ShotGoesAlongTurns <= turn);
        shotsTaken.RemoveWhere(s => s.Turn + ShotIsNewsForTurns <= turn);
        if (sounds.Count == 0 && shotsBrought.Count == 0)
        {
            return [];
        }

        var conditions = CurrentConditions();
        int[] by = [.. sounds.Select(ToldWithShooter)];
        return
        [
            .. members
                .Select(m => (m.Key, Message: new Heard(turn, [.. sounds.Where((s, i) => s.PlayerId != m.Key && !m.Value.SeesInShot(by[i]) && !m.Value.Brought(s)).Concat(SoundsBrought(m.Key, m.Value)).Where(s => Hears(m.Value.State, s, conditions)).Select(s => HeardAt(m.Value.State, s))])))
                .Where(m => m.Message.Sounds.Length > 0),
        ];
    }

    private List<LoudSound> AlarmsToTell(uint turn)
    {
        List<LoudSound> told = [];
        foreach (var (server, alarm) in alarms.ToList())
        {
            if (turn >= alarm.Until)
            {
                alarms.Remove(server);
            }
            else if (turn >= alarm.NextAt)
            {
                told.Add(alarm.Sound);
                alarms[server] = alarm with { NextAt = turn + CoarseMarker.EveryTurns };
            }
        }

        return told;
    }

    private void ShotIsLoud(int shooterId, State from, uint shotTurn)
    {
        var shot = new LoudSound((byte)LoudKind.Shot, from.XCm, from.ZCm, shotTurn, shooterId);
        shotsHere.Add(shot);
        shotsToHear.Add(shot);
        if (Fight is not null)
        {
            // For whoever is handed over here before it is old (SoundsBrought).
            shotsTaken.Add(shot);
        }
    }

    private void SiloAlarmGoesOff(uint turn, uint until) =>
        alarms[0] = new Alarm(new LoudSound((byte)LoudKind.Alarm, Gametest.Logic.Work.Silo.XCm, Gametest.Logic.Work.Silo.ZCm, turn), until, 0);

    private void SiloAlarmIsForgotten() => alarms.Remove(0);

    // The distance first, for the line costs a sample each four metres. The alarm hangs on the silo's outside, so the silo itself does
    // not stand between.
    private bool Hears(State at, LoudSound sound, ChannelPercents conditions)
    {
        var kind = (LoudKind)sound.Kind;
        var distanceCm = DistanceCm(at, sound.XCm, sound.ZCm);
        if (!Loud.Hears(kind, distanceCm, true, conditions))
        {
            return false;
        }

        var clear = (ground is null || Sightline.Clear(ground, at.XCm, at.ZCm, sound.XCm, sound.ZCm))
            && (kind == LoudKind.Alarm || !Behind(at, sound.XCm, sound.ZCm));
        return Loud.Hears(kind, distanceCm, clear, conditions);
    }

    private static HeardSound HeardAt(State at, LoudSound sound) => new(
        sound.Kind,
        (short)CoarseMarker.BearingCentiDegrees(sound.XCm - at.XCm, sound.ZCm - at.ZCm),
        (ushort)CoarseMarker.RoughDistanceMetres(DistanceCm(at, sound.XCm, sound.ZCm)));
}
