using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

namespace Gametest.Rules.Tests.Places;

/// <summary>
/// A trial on two cell servers with a border between them, on the small world's ground, and each player's window
/// (<see cref="SimulatedClient"/>). They are turned as the cell server turns them (CellHost.TurnAsync): what came from the windows,
/// the hand-overs, the shadows, the tick, and what is told. A hand-over is held for a turn and is one more on its way, with the
/// states behind it, and the window's states go to the old server a turn longer. A server can fall and be replaced out of its last
/// save, or its neighbour takes its cells.
/// </summary>
internal sealed class TrialOnTwoServers
{
    /// <summary>The border: server 1 has what is west of it, server 2 the rest.</summary>
    public const int BorderXCm = -125_000;

    /// <summary>The south-north place of everybody to begin with.</summary>
    public const int ZCm = -38_936;

    private const int Afar = 90;

    private readonly State[] starts;
    private readonly int delayMs;
    private readonly Cell?[] cells = new Cell?[3];
    private readonly SavedPlayer[][] saved = [[], [], []];
    private readonly SortedDictionary<int, Seat> seats = [];
    private readonly List<OnTheWay> handedOver = [];
    private readonly List<(uint At, int Server, int Player, PlayerState State)> forwarded = [];
    private readonly Dictionary<int, int> isUpOn = [];
    private Partition sides = Partition.SplitAtX(BorderXCm, 1, 2);
    private uint shots;
    private long look;

    public TrialOnTwoServers(State[] starts, int delayMs = 40)
    {
        this.starts = starts;
        this.delayMs = delayMs;
        look = Turn * TurnClock.TurnMilliseconds * SimulatedClient.LooksPerSecond / 1000;
        cells[1] = NewCell();
        cells[2] = NewCell();
    }

    public uint Turn { get; private set; } = 1_000;

    /// <summary>
    /// Whether whoever stands up, or stands at its start as a server takes it up, is told where in that turn; without it only a
    /// refused state says so.
    /// </summary>
    public bool TellsWhere { get; set; } = true;

    /// <summary>Whether what is told now never comes to anybody: the server falls with it.</summary>
    public bool LosesWords { get; set; }

    /// <summary>The players in the order they were handed over.</summary>
    public List<(uint Turn, int Player, int To)> HandOvers { get; } = [];

    public State Starts(int player) => starts[player - 1];

    public Cell CellOf(int server) => cells[server]!;

    public SimulatedClient Client(int player) => seats[player].Client;

    /// <summary>The server that has the player; 0 when it is on its way, or its server has fallen.</summary>
    public int ServerOf(int player) => Enumerable.Range(1, 2).SingleOrDefault(s => cells[s]?.SaveOf(player) is not null);

    /// <summary>On how many servers it stands or lies.</summary>
    public int Bodies(int player) => cells.Count(c => c?.SaveOf(player) is not null);

    public HandOver Of(int player) => cells[ServerOf(player)]!.SaveOf(player)!;

    public State Place(int player) => Of(player).State;

    public Condition Condition(int player) => new(Of(player).Suit, (BodyState)Of(player).Body);

    public bool Lies(int player) => Of(player).Body == (byte)BodyState.Downed;

    public void Join(int player, State at, Condition? condition = null, int? server = null)
    {
        var on = server ?? sides.OwnerOf(at.XCm, at.ZCm);
        cells[on]!.Join(player, at, "abc", (byte)player, condition: condition);
        seats[player] = new Seat(new SimulatedClient(at, delayMs), on);
    }

    /// <summary>A shot of this harm on the player, in this turn, from somebody far off who is not seen again.</summary>
    public void Hit(int player, int damage)
    {
        var cell = cells[ServerOf(player)]!;
        cell.SetShadows(3, [new Other(Afar + (int)++shots, new State(-120_000, -30_000, 0), ShotTarget: player, ShotDamage: damage, ShotTurn: Turn)], Turn);
        cell.SetShadows(3, [], Turn);
    }

    /// <summary>The player is shot down, whatever it had left. The turn it fell in.</summary>
    public uint Fell(int player)
    {
        while (!Lies(player))
        {
            Hit(player, 100);
        }

        return Turn;
    }

    /// <summary>The players of a server are saved, as they are after this turn.</summary>
    public void Save(int server) => saved[server] = [.. cells[server]!.Saves().Select(p => Saves.Of(p, sides) with { Turn = Turn })];

    /// <summary>A server falls, and nobody has its cells; who is there is heard by nobody.</summary>
    public void Falls(int server) => cells[server] = null;

    /// <summary>Another server takes its place, with its last save.</summary>
    public void Back(int server, params int[] later)
    {
        var next = cells[server] = NewCell();
        isUpOn.Clear();
        foreach (var (player, _) in seats.Where(s => s.Value.Server == server && !later.Contains(s.Key)))
        {
            next.Expect(player);
        }

        next.TakeSave(Saves.OfTakeover(saved[server], Turn, keepsWorld: true, wakes: true));
    }

    /// <summary>A server falls and its neighbour takes its cells, and its last save if there is one.</summary>
    public void TakenOver(int server, bool withSave)
    {
        var other = 3 - server;
        cells[server] = null;
        sides = sides.Reassign(server, other);
        cells[other]!.DropShadowsOf(server);
        foreach (var seat in seats.Where(s => s.Value.Server == server).ToList())
        {
            cells[other]!.Expect(seat.Key);
            seats[seat.Key] = seat.Value with { Server = other };
        }

        if (withSave)
        {
            cells[other]!.TakeSave(Saves.OfTakeover(saved[server], Turn, keepsWorld: true, wakes: true));
        }
    }

    /// <summary>Hands a player to the other server now, wherever it stands.</summary>
    public void HandOver(int player)
    {
        var from = ServerOf(player);
        Hold(player, from, 3 - from);
    }

    public void RunTo(uint turn, Action? each = null)
    {
        while (Turn < turn)
        {
            RunTurn();
            each?.Invoke();
        }
    }

    private long NowMs => Turn * TurnClock.TurnMilliseconds;

    private Cell NewCell()
    {
        var cell = new Cell(Ground.SmallWorld) { Trial = new TrialWorld(new TrialRules(60, 100), place => starts[place]) };
        cell.Tick(Turn);
        return cell;
    }

    private void RunTurn()
    {
        Turn++;
        ArriveTheHandedOver();
        foreach (var (player, seat) in seats)
        {
            foreach (var state in seat.Client.Arrived(NowMs))
            {
                Take(player, seat, state);
            }
        }

        foreach (var late in forwarded.Where(f => f.At <= Turn).ToList())
        {
            forwarded.Remove(late);
            Tell(late.Player, Judged(late.Server, late.Player, late.State));
        }

        foreach (var from in Enumerable.Range(1, 2).Where(s => cells[s] is not null))
        {
            foreach (var (player, to) in cells[from]!.Leavers(sides, from, Turn))
            {
                Hold(player, from, to);
            }
        }

        var stood = seats.Keys.Where(p => ServerOf(p) != 0 && !Lies(p) && isUpOn.GetValueOrDefault(p) == ServerOf(p)).ToHashSet();
        Shadow(1, 2);
        Shadow(2, 1);
        foreach (var cell in cells.OfType<Cell>())
        {
            var told = cell.Tick(Turn);
            foreach (var one in cell.Saves().Where(p => TellsWhere && !stood.Contains(p.PlayerId) && p.State == Starts(p.PlayerId)))
            {
                Tell(one.PlayerId, new PutBack(one.LastTurn ?? 0, one.State));
            }

            foreach (var (player, state) in told)
            {
                Tell(player, state);
            }
        }

        foreach (var player in seats.Keys.Where(p => ServerOf(p) != 0))
        {
            isUpOn[player] = Lies(player) ? 0 : ServerOf(player);
        }

        for (; look * 1000 / SimulatedClient.LooksPerSecond < NowMs + TurnClock.TurnMilliseconds; look++)
        {
            foreach (var seat in seats.Values)
            {
                seat.Client.Look(look * 1000 / SimulatedClient.LooksPerSecond);
            }
        }
    }

    // To the server the gateway knows: the one that has it, or the one that has handed it on, whose bridge judges it first.
    private void Take(int player, Seat seat, PlayerState state)
    {
        if (cells[seat.Server] is not { } cell)
        {
            return;
        }

        var result = cell.Update(player, state, out var refusal);
        if (result == UpdateResult.Ignored)
        {
            result = cell.UpdateBridge(player, state, out refusal);
            if (result != UpdateResult.Refused && handedOver.LastOrDefault(h => h.Player == player && h.From == seat.Server) is { IsSent: true } gone)
            {
                forwarded.Add((Turn + 1, gone.To, player, state));
            }
        }

        Tell(player, refusal?.PutBack);
    }

    private PutBack? Judged(int server, int player, PlayerState state)
    {
        StepRefusal? refusal = null;
        cells[server]?.Update(player, state, out refusal);
        return refusal?.PutBack;
    }

    private void Hold(int player, int from, int to)
    {
        handedOver.Add(new OnTheWay(player, from, to, Turn, cells[from]!.Release(player)!));
        HandOvers.Add((Turn, player, to));
    }

    private void ArriveTheHandedOver()
    {
        foreach (var one in handedOver)
        {
            if (Turn == one.Since + 1)
            {
                one.HandOver = cells[one.From]!.Latest(one.HandOver);
                one.IsSent = true;
            }
            else if (Turn == one.Since + 2)
            {
                cells[one.To]!.Adopt(one.HandOver);
            }
            else if (Turn == one.Since + 3)
            {
                seats[one.Player] = seats[one.Player] with { Server = one.To };
            }
        }

        handedOver.RemoveAll(h => Turn > h.Since + 3);
    }

    private void Shadow(int from, int to)
    {
        if (cells[from] is { } sees)
        {
            cells[to]?.SetShadows(from, [.. sees.CopiesFor(to)], Turn);
        }
    }

    private void Tell(int player, IMessage? message)
    {
        if (message is not null && !LosesWords)
        {
            seats[player].Client.Tell(message, NowMs);
        }
    }

    private sealed record Seat(SimulatedClient Client, int Server);

    private sealed class OnTheWay(int player, int from, int to, uint since, HandOver handOver)
    {
        public int Player => player;

        public int From => from;

        public int To => to;

        public uint Since => since;

        public HandOver HandOver { get; set; } = handOver;

        public bool IsSent { get; set; }
    }
}
