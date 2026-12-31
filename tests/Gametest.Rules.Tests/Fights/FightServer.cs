using System.Diagnostics;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// A cell server's turn without its network: what <c>CellHost.SendWorld</c> does, on today's <see cref="Cell"/>, and the encoding
/// after it. The world is the evening's, or another that is asked for. With figures the fight is in the cell, and what the crowd
/// presses goes to it as <c>CellHost</c> gives it what the windows press; the crowd's own fighters are then not asked. In the
/// evening's world the crowd's walls are not in the cell, so every shot hits: more work than a fight with cover. The car's things are.
/// </summary>
internal sealed class FightServer
{
    /// <summary>The preset of the world with the fallen car, where a crowd <see cref="FightSpread.AtTheCar"/> belongs.</summary>
    public const string TheCarsWorld = "fight-car";

    private readonly FightCrowd _crowd;
    private readonly Cell _cell;
    private readonly WorldClock _clock;
    private readonly Dictionary<int, Outbox> _outboxes = [];
    private readonly List<(int PlayerId, bool Reliable, IMessage Message)> _toPlayers = [];
    private readonly Dictionary<int, uint> _firedIn = []; // the turn of each one's last shot of today's that went
    private readonly FightFigures? _figures;
    private readonly int _fellsAtMost; // tenths of a point: the most that one shot can do
    private readonly int[] _bytesTo; // by his number, of one turn
    private Neighbourhood? _grid;

    /// <summary>
    /// A server where everybody in the crowd has joined and marked somebody, with today's shots or, with figures, with the fight. The
    /// world is the preset's of that name.
    /// </summary>
    public FightServer(FightCrowd crowd, FightFigures? fight = null, string world = "evening")
    {
        _crowd = crowd;
        _figures = fight;
        _fellsAtMost = fight is null ? 0 : (int)Math.Ceiling(fight.Abilities.Values.Max(a => a.HarmTenths) * (1 + (fight.HarmVariesPerMille / 1000.0)) * Math.Max(1, fight.OverHarmPerMille / 1000.0));
        _bytesTo = new int[crowd.People.Keys.Max() + 1];
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", $"{world}.json"));
        _cell = new Cell(Ground.SmallWorld)
        {
            WorkSites = preset.WorkSites,
            Silo = preset.Silo,
            Car = preset.Car,
            Disturbs = preset.Silo,
            SideBySide = preset.Silo,
            TwoHands = preset.Silo,
            TakesOre = preset.Silo,
            Repairs = preset.Repair,
            Outpost = preset.Outpost,
            BuoyLine = preset.BuoyLine,
            Distress = preset.Distress,
            Trial = preset.Trial is { } trial ? new TrialWorld(trial, preset.PlaceFor) : null,
            Fight = fight is null ? null : new(fight, 0x9E37_79B9_7F4A_7C15, "{}"),
        };
        _clock = WorldClock.Start(preset.Clock, 0);
        _cell.SetDay(_clock, 0);
        foreach (var id in crowd.People.Keys)
        {
            _cell.Join(id, crowd.At(id), "test");
        }

        if (fight is not null)
        {
            crowd.OnlyWalks = OnlyWalks;
        }

        foreach (var id in crowd.People.Keys)
        {
            LookUp(id);
        }
    }

    /// <summary>
    /// How long the fight of the last turn took: taking the presses, the fight itself and the answers (<see cref="Fight"/>), and after
    /// <see cref="Turn"/> also who is told of its shots, and how many bytes that is. Not in it, for it is done one by one inside the tick
    /// and cannot be timed apart: to note who sees those that the shots are about. Nor what is heard of them. Both are in the whole turn.
    /// </summary>
    public TimeSpan FightTook { get; private set; }

    /// <summary>How many bytes the shots of the last <see cref="Turn"/> took, seen and heard, of all that it sent.</summary>
    public long ShotBytes { get; private set; }

    /// <summary>
    /// How many times the last <see cref="Turn"/> asked whether one person sees another: once for everybody that each is told of, and in
    /// every fifth turn, when what each perceives is judged anew, once more for each of the others, for the whole crowd is within reach.
    /// The fight's own come to them, one a lock and one a shot. Counted from what is sent, so nobody may lie there.
    /// </summary>
    public int SightAsks { get; private set; }

    /// <summary>Whether the fallen car stands in the server's world, and not only among the crowd's walls.</summary>
    public bool HasTheCar => _cell.Car;

    /// <summary>The most bytes that one person got of the last <see cref="Turn"/>, of all that is sent and without the envelopes.</summary>
    public int MostToOne { get; private set; }

    /// <summary>How many have fallen so far, counted as they are made whole.</summary>
    public int Falls { get; private set; }

    /// <summary>How many times somebody was made whole so far.</summary>
    public int MadeWhole { get; private set; }

    /// <summary>How many take aim for a heavy shot now.</summary>
    public int Aiming => _crowd.People.Keys.Count(id => _cell.FighterOf(id)?.Aims is not null);

    /// <summary>How many lie there; none after <see cref="StandUpAgain"/>.</summary>
    public int Lying => _cell.Members.Count(m => IsDown(m.PlayerId));

    /// <summary>Whether what everybody perceives of everybody is judged anew in a turn.</summary>
    public static bool JudgesAnewIn(uint turn) => turn % Buoy.DecideEveryTurns == 0;

    /// <summary>Takes his state of a turn, as his client sends it.</summary>
    public UpdateResult Step(uint turn, int id) => _cell.Update(id, new PlayerState(FightCrowd.ClientTurn(turn), _crowd.At(id)));

    /// <summary>How the server sees him move.</summary>
    public Movement MovementOf(int id) => _cell.MovementOf(id);

    /// <summary>Whether a shot has slowed him so that he can only walk in a turn, as he was told after the last one (<see cref="You.OnlyWalksTurns"/>).</summary>
    public bool OnlyWalks(int id, uint turn) => _cell.FighterOf(id)?.OnlyWalks(turn) == true;

    /// <summary>What the crowd presses in a turn, judged in it as the host has it done: after the states, and before the tick.</summary>
    /// <returns>What happened, until the next turn.</returns>
    public IReadOnlyList<FightEvent> Fight(uint turn)
    {
        var from = Stopwatch.GetTimestamp();
        foreach (var press in _crowd.Presses)
        {
            _cell.Press(press.Who, (byte)press.Ability, (byte)((turn % byte.MaxValue) + 1), turn);
        }

        var events = _cell.RunFight(turn);
        foreach (var (playerId, answer) in _cell.AnswersToTell())
        {
            _toPlayers.Add((playerId, true, answer));
        }

        FightTook = Stopwatch.GetElapsedTime(from);
        return events;
    }

    /// <summary>
    /// Whoever fell stands again, whole and cold, and everybody who has nobody marked marks. To be called after each turn, outside
    /// the clock and the count of memory: so as many fight in every turn, and each one's state of the next is taken.
    /// </summary>
    public void StandUpAgain()
    {
        foreach (var id in _crowd.People.Keys)
        {
            if (IsDown(id))
            {
                Falls++;
                MakeWhole(id);
            }
        }

        MarkAgain();
    }

    /// <summary>
    /// Whoever's suit is spent is whole and cold again, and in the fight whoever the next shot could fell, for a heavy one goes through what
    /// a suit has left and the body too: so nobody falls, and an aim, a mark and a slow walk go on. To be called after each turn, instead of
    /// <see cref="StandUpAgain"/>. In the turn after somebody got up the cell judges anew what everybody perceives of everybody
    /// (<c>Cell.ForgetTheWoken</c>), which at a hundred people makes that turn half as dear again. Two ways of shooting that do not fell
    /// equally many can be compared only where nobody falls.
    /// </summary>
    public void KeepStanding()
    {
        foreach (var id in _crowd.People.Keys)
        {
            if (_cell.FighterOf(id) is { } he ? he.SuitTenths + he.BodyTenths <= _fellsAtMost : _cell.LastSeenOf(id)!.Suit == 0)
            {
                Falls += IsDown(id) ? 1 : 0;
                MakeWhole(id);
            }
        }

        MarkAgain();
    }

    /// <summary>Whether the pause after his last of today's shots is over. A press before that is none: his key counts down.</summary>
    public bool CanFire(int id, uint turn) => !_firedIn.TryGetValue(id, out var last) || turn - last >= AimedShot.CooldownTurns;

    /// <summary>He presses the key of today's shot, and it is done as the host does it. It hits, for the crowd's walls are not here.</summary>
    /// <returns>Whether it went.</returns>
    public bool Fire(int id, uint turn)
    {
        if (_cell.BarredFromShooting(id) || _cell.Fire(id) is null)
        {
            return false;
        }

        _firedIn[id] = turn;
        return true;
    }

    /// <summary>The tick, what each is to be sent of it, and all of that encoded, in its envelope too.</summary>
    /// <returns>How many bytes the messages are, without their envelopes.</returns>
    public long Turn(uint turn)
    {
        List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers = [.. _toPlayers];
        _toPlayers.Clear();
        SendWorld(turn, toPlayers);
        var (bytes, shotBytes) = (0L, 0L);
        Array.Clear(_bytesTo);
        foreach (var (playerId, reliable, message) in toPlayers)
        {
            var payload = Codec.Encode(message);
            _ = Codec.EncodeEnvelope(new Envelope(playerId, reliable, payload, 1, 1));
            bytes += payload.Length;
            _bytesTo[playerId] += payload.Length;
            shotBytes += message is ShotsTold or Heard ? payload.Length : 0;
        }

        ShotBytes = shotBytes;
        MostToOne = _bytesTo.Max();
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

    private void MakeWhole(int id)
    {
        MadeWhole++;
        var stands = !IsDown(id);
        var he = _cell.Release(id)!;
        _cell.Adopt(he with
        {
            Suit = (byte)Condition.Fresh.Suit,
            Body = (byte)Condition.Fresh.Body,
            DownedAt = 0,
            CalledAt = 0,
            Fight = stands && he.Fight is { } fight ? fight with { SuitTenths = _figures!.SuitTenths, BodyTenths = _figures.BodyTenths, Heat = 0 } : null,
            Shots = null,
        });
    }

    // Of one who has marked somebody it changes nothing.
    private void MarkAgain()
    {
        foreach (var id in _crowd.People.Keys)
        {
            _cell.Mark(id, _cell.Turn);
        }
    }

    private bool IsDown(int id) => _cell.LastSeenOf(id)!.Body == (byte)BodyState.Downed;

    // Line for line as CellHost.SendWorld, but for the clock, which is the turn's.
    private void SendWorld(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        var states = _cell.Members.ToDictionary(m => m.PlayerId, m => m.State);
        _cell.SetDay(_clock, (long)turn * TurnClock.TurnMilliseconds);
        var ticks = _cell.Tick(turn);
        SightAsks = JudgesAnewIn(turn) ? states.Count * (states.Count - 1) : 0;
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

        var from = Stopwatch.GetTimestamp();
        var ofShots = new Dictionary<int, int>();
        foreach (var (playerId, shots) in _cell.ShotsToTell())
        {
            toPlayers.Add((playerId, true, shots));
            ofShots[playerId] = Codec.Encode(shots).Length;
        }

        FightTook += Stopwatch.GetElapsedTime(from);

        foreach (var (playerId, things) in _cell.ThingsToSend(turn))
        {
            toPlayers.Add((playerId, false, things));
        }

        var ticked = new HashSet<int>();
        foreach (var (playerId, full) in ticks)
        {
            ticked.Add(playerId);
            SightAsks += full.Others.Length;
            if (!_outboxes.TryGetValue(playerId, out var outbox))
            {
                outbox = new Outbox(playerId);
                _outboxes[playerId] = outbox;
            }

            foreach (var (reliable, message) in outbox.Next(full, states.GetValueOrDefault(playerId), _grid, ofShots.GetValueOrDefault(playerId)))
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
