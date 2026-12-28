using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// A cell server's turn without its network: what <c>CellHost.SendWorld</c> does, on today's <see cref="Cell"/>, and the encoding
/// after it. The world is the evening's.
/// </summary>
internal sealed class FightServer
{
    private readonly FightCrowd _crowd;
    private readonly Cell _cell;
    private readonly WorldClock _clock;
    private readonly Dictionary<int, Outbox> _outboxes = [];
    private Neighbourhood? _grid;

    /// <summary>A server where everybody in the crowd has joined and marked somebody.</summary>
    public FightServer(FightCrowd crowd)
    {
        _crowd = crowd;
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "evening.json"));
        _cell = new Cell(Ground.SmallWorld)
        {
            WorkSites = preset.WorkSites,
            Silo = preset.Silo,
            Disturbs = preset.Silo,
            SideBySide = preset.Silo,
            TwoHands = preset.Silo,
            TakesOre = preset.Silo,
            Repairs = preset.Repair,
            Outpost = preset.Outpost,
            BuoyLine = preset.BuoyLine,
            Distress = preset.Distress,
        };
        _clock = WorldClock.Start(preset.Clock, 0);
        _cell.SetDay(_clock, 0);
        foreach (var id in crowd.People.Keys)
        {
            _cell.Join(id, crowd.At(id), "test");
        }

        foreach (var id in crowd.People.Keys)
        {
            LookUp(id);
        }
    }

    /// <summary>Takes his state of a turn, as his client sends it.</summary>
    public UpdateResult Step(uint turn, int id) => _cell.Update(id, new PlayerState(FightCrowd.ClientTurn(turn), _crowd.At(id)));

    /// <summary>How the server sees him move.</summary>
    public Movement MovementOf(int id) => _cell.MovementOf(id);

    /// <summary>The tick, what each is to be sent of it, and all of that encoded, in its envelope too.</summary>
    /// <returns>How many bytes the messages are, without their envelopes.</returns>
    public long Turn(uint turn)
    {
        var toPlayers = new List<(int PlayerId, bool Reliable, IMessage Message)>();
        SendWorld(turn, toPlayers);
        long bytes = 0;
        foreach (var (playerId, reliable, message) in toPlayers)
        {
            var payload = Codec.Encode(message);
            _ = Codec.EncodeEnvelope(new Envelope(playerId, reliable, payload, 1, 1));
            bytes += payload.Length;
        }

        return bytes;
    }

    /// <summary>He marks anew, and for that everybody is built anew once, as each of today's shots does.</summary>
    public void LookUp(int id)
    {
        _cell.ClearMark(id);
        if (_cell.Mark(id, _cell.Turn) is null)
        {
            throw new InvalidOperationException($"{id} perceives nobody to mark, so this crowd is no fight");
        }
    }

    // Line for line as CellHost.SendWorld, but for the clock, which is the turn's.
    private void SendWorld(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        var states = _cell.Members.ToDictionary(m => m.PlayerId, m => m.State);
        _cell.SetDay(_clock, (long)turn * TurnClock.TurnMilliseconds);
        var ticks = _cell.Tick(turn);
        foreach (var (playerId, call) in _cell.CallsToTell())
        {
            toPlayers.Add((playerId, true, call));
        }

        if (_grid is null || turn % Outbox.RecomputeEveryTurns == 0)
        {
            _grid = new Neighbourhood(
                ticks.SelectMany(t => t.Message.Others.Select(o => (o.PlayerId, o.State)))
                    .Concat(states.Select(s => (s.Key, s.Value))));
        }

        foreach (var (playerId, traces) in _cell.TracesToSend(turn))
        {
            toPlayers.Add((playerId, false, traces));
        }

        foreach (var (playerId, coarse) in _cell.CoarseToSend(turn))
        {
            toPlayers.Add((playerId, false, coarse));
        }

        foreach (var (playerId, heard) in _cell.HeardToSend(turn))
        {
            toPlayers.Add((playerId, true, heard));
        }

        foreach (var (playerId, things) in _cell.ThingsToSend(turn))
        {
            toPlayers.Add((playerId, false, things));
        }

        var ticked = new HashSet<int>();
        foreach (var (playerId, full) in ticks)
        {
            ticked.Add(playerId);
            if (!_outboxes.TryGetValue(playerId, out var outbox))
            {
                outbox = new Outbox(playerId);
                _outboxes[playerId] = outbox;
            }

            foreach (var (reliable, message) in outbox.Next(full, states.GetValueOrDefault(playerId), _grid))
            {
                toPlayers.Add((playerId, reliable, message));
            }
        }

        foreach (var gone in _outboxes.Keys.Where(id => !ticked.Contains(id)).ToList())
        {
            _outboxes.Remove(gone);
        }
    }
}
