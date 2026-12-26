using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// The server the bots with a trade play on in a test: the preset's two cell servers and one ledger, in steps of a turn. What
// a bot sends is handled, and what it is sent is made, as CellHost.TurnAsync does it and in the same order, a server at a time.
// What a server sends another, or a bot sends, waits in the other's queue until its turn, as it does on NATS. The world module
// is a clock that is let go when someone leaves town. The log, the saves, the reports and the distress signal are left out: the
// preset has no signal.
internal sealed class TradeWorld
{
    private static readonly DateTimeOffset Start = new(2026, 12, 26, 17, 0, 0, TimeSpan.Zero);
    private static readonly Preset Preset = OutpostPresetTests.Load("expedition");

    private readonly OutpostWorld ledger = new();
    private readonly SortedDictionary<int, Server> servers = [];
    private readonly SortedDictionary<int, Player> players = [];
    private WorldClock clock = WorldClock.Start(Preset.Clock, Start.ToUnixTimeMilliseconds());
    private uint turn = TurnClock.TurnAt(Start);
    private uint lateTurns;

    public TradeWorld(params ITrade[] trades)
        : this(null, trades)
    {
    }

    // Players 1, 2, … with a trade each, welcomed at the preset's places, or all at one.
    public TradeWorld(State? welcomedAt, params ITrade[] trades)
    {
        Assert.False(Preset.Distress || Preset.Crates.Count > 0 || Preset.StartOre > 0, "the preset has something this world leaves out");
        foreach (var number in Preset.Partition.Servers)
        {
            servers[number] = new(number, NewCell());
        }

        Run(TimeSpan.FromSeconds(3));
        foreach (var (trade, i) in trades.Select((t, i) => (t, i)))
        {
            var window = new BotWindow();
            var place = welcomedAt ?? Preset.PlaceFor(i);
            var server = servers[Preset.Partition.OwnerOf(place.XCm, place.ZCm)];
            players[i + 1] = new(window, new TradeBot(window, trade), server.Number);
            server.Come.Enqueue(() => Join(server, i, place));
        }
    }

    public LedgerBook Book => ledger.Book;

    public DateTimeOffset Now => Start + TimeSpan.FromMilliseconds((turn - TurnClock.TurnAt(Start)) * (long)TurnClock.TurnMilliseconds);

    public BotWindow Window(int player) => players[player].Window;

    // Every message the player sent, in order, also those that never arrived.
    public IReadOnlyList<IMessage> Sent(int player) => players[player].Sent;

    // The cell servers the player has been on, in order.
    public IReadOnlyList<int> Servers(int player) => players[player].Servers;

    // The player's messages stop arriving.
    public void Silent(int player) => players[player].Silent = true;

    // The ledger books as before, and each of its answers comes so much later.
    public void LateLedger(TimeSpan late) => lateTurns = (uint)(late.TotalMilliseconds / TurnClock.TurnMilliseconds);

    public void Run(TimeSpan time)
    {
        for (var end = Now + time; Now < end;)
        {
            RunTurn();
        }
    }

    public void RunUntil(Func<bool> so, TimeSpan limit)
    {
        for (var end = Now + limit; !so();)
        {
            Assert.True(Now < end, $"it did not come to that in {limit}");
            RunTurn();
        }
    }

    private static Cell NewCell() => new(Ground.SmallWorld)
    {
        WorkSites = Preset.WorkSites, Silo = Preset.Silo, Disturbs = Preset.Silo, SideBySide = Preset.Silo, TwoHands = Preset.Silo, TakesOre = Preset.Silo,
        Repairs = Preset.Repair, Outpost = Preset.Outpost, BuoyLine = Preset.BuoyLine,
    };

    private long NowMs => Now.ToUnixTimeMilliseconds();

    private void RunTurn()
    {
        turn++;
        foreach (var (id, player) in players)
        {
            foreach (var message in player.Bot.Step(Now))
            {
                player.Sent.Add(message);
                if (!player.Silent)
                {
                    var server = servers[player.Servers[^1]];
                    server.Come.Enqueue(() => Hear(server, id, message));
                }
            }
        }

        foreach (var server in servers.Values)
        {
            RunTurn(server);
        }

        clock = servers.Values.Any(s => s.Cell.SomeoneIsOut) ? clock.LetGo(NowMs) : clock;
    }

    // CellHost.TurnAsync.
    private void RunTurn(Server server)
    {
        var cell = server.Cell;
        TakeLedgerReplies(server);
        while (server.Come.TryDequeue(out var come))
        {
            come();
        }

        Tell(cell.TakeUpBackpacks());
        var released = Release(server);
        var shadows = ShadowsFor(server);
        Tell(cell.Work(turn));
        Tell(cell.HoldingsToTell());
        Tell(cell.TakersToTell());
        Tell(cell.OutpostToTell());
        Tell(cell.OrderToTell());
        Tell(cell.LockersToTell());
        SendWorld(server);
        foreach (var (to, handOver) in released)
        {
            var latest = cell.Latest(handOver);
            servers[to].Come.Enqueue(() => Adopt(servers[to], latest));
            server.Forwards[handOver.PlayerId] = to;
        }

        foreach (var (to, send) in shadows)
        {
            servers[to].Come.Enqueue(send);
        }

        Tell(cell.DrawLamps(turn));
        Tell(cell.FinishMoves(turn));
        SendBookings(server);
        if (cell.AsksThings(turn))
        {
            server.Things.Enqueue((turn + lateTurns, turn, ledger.Answer()));
        }
    }

    private void TakeLedgerReplies(Server server)
    {
        var cell = server.Cell;
        while (server.Booked.TryPeek(out var next) && next.Due < turn)
        {
            var (_, key, outcome) = server.Booked.Dequeue();
            var resent = server.Outbox.Sends(key) > 1;
            server.Outbox.Settle(key, outcome);
            Tell(cell.Settle(key, outcome, turn, resent));
            cell.SettleLump(key, outcome, resent);
            cell.SettleOre(key, outcome);
            cell.SettleTake(key, outcome);
            if (cell.SettleDeal(key, outcome, turn, resent) is { } settled)
            {
                Tell(settled.PlayerId, settled.Message);
            }
        }

        while (server.Things.TryPeek(out var next) && next.Due < turn)
        {
            var (_, asked, reply) = server.Things.Dequeue();
            Tell(cell.TakeThings(reply, asked));
        }
    }

    // CellHost.Join, of what the world module answered.
    private void Join(Server server, int index, State place)
    {
        var id = index + 1;
        server.Cell.SetDay(clock, NowMs);
        Tell(id, server.Cell.Join(id, place, "abc", (byte)id, Preset.HelmetFor(index)));
        Tell(id, server.Cell.BackpackOf(id)!);
        foreach (var booking in OutpostBookings.StockLocker(id))
        {
            server.Outbox.Add(booking, NowMs);
        }
    }

    // CellHost.Handle and TakeAtOutpost, of what a bot may send.
    private void Hear(Server server, int id, IMessage message)
    {
        var cell = server.Cell;
        if (server.Forwards.TryGetValue(id, out var to))
        {
            if (message is PlayerState forwarded && cell.UpdateBridge(id, forwarded, out var bridge) == UpdateResult.Refused)
            {
                TellRefusal(id, bridge);
                return;
            }

            servers[to].Come.Enqueue(() => Hear(servers[to], id, message));
            return;
        }

        switch (message)
        {
            case PlaceThing place:
                if (cell.TryPlace(id, place.ThingId, place.Place, turn) is { } placed && cell.BackpackOf(id, placed) is { } backpack)
                {
                    Tell(id, backpack);
                }

                break;
            case UseAbility use:
                if (cell.TryUseAbility(id, use.ThingId, use.Slot) is { } press)
                {
                    Tell(id, press.Refusal == ThingRefusal.None ? new AbilityUsed(use.ThingId, use.Slot) : cell.BackpackOf(id, press.Refusal)!);
                }

                break;
            case SellOre:
                Deal(server, id, cell.TrySell(id, server.By, turn));
                break;
            case TakeOrder:
                Deal(server, id, cell.TryTakeOrder(id, server.By, turn));
                break;
            case DeliverOre deliver:
                Deal(server, id, cell.TryDeliver(id, server.By, turn, deliver.Taker));
                break;
            case MoveLocker locker:
                Act(server, id, cell.TryMoveLocker(id, locker.ThingId, locker.Out, turn));
                break;
            case PlayerState state:
                if (cell.Update(id, state, out var refusal) == UpdateResult.Refused)
                {
                    TellRefusal(id, refusal);
                }

                break;
            default:
                Assert.Fail($"a bot with a trade does not send {message.GetType().Name}");
                break;
        }
    }

    private void Deal(Server server, int id, (BookRequest? Booking, Told? Told) deal)
    {
        if (deal.Booking is { } booking)
        {
            server.Outbox.Add(booking, NowMs);
        }
        else if (deal.Told is { } told)
        {
            Tell(id, told);
        }
    }

    private void Act(Server server, int id, ThingAction action)
    {
        if (action.Booking is { } booking)
        {
            server.Outbox.Add(booking, NowMs);
        }
        else if (action.Refusal != ThingRefusal.None && server.Cell.BackpackOf(id, action.Refusal) is { } refused)
        {
            Tell(id, refused);
        }
    }

    // CellHost.HandOverLeavers. The report is accepted in the turn it is sent.
    private List<(int To, HandOver HandOver)> Release(Server server)
    {
        var leavers = server.Cell.Leavers(Preset.Partition, server.Number, turn);
        server.Cell.KeepWaitsOf(leavers.Select(l => l.PlayerId));
        return [.. leavers.Where(l => !server.Cell.WaitsForThings(l.PlayerId, turn)).Select(l => (l.Owner, server.Cell.Release(l.PlayerId)!))];
    }

    // CellHost.Adopt; the gateway sends the player's messages here from now on.
    private void Adopt(Server server, HandOver handOver)
    {
        var id = handOver.PlayerId;
        server.Cell.Adopt(handOver);
        server.Forwards.Remove(id);
        players[id].Servers.Add(server.Number);
        Tell(id, server.Cell.BackpackOf(id)!);
        Tell(id, server.Cell.JobOf(id)!);
    }

    // CellHost.CastShadows: made now, sent after the turn's hand-overs.
    private List<(int To, Action Send)> ShadowsFor(Server server)
    {
        LoudSound[] loud = [.. server.Cell.LoudHere];
        List<(int, Action)> shadows = [];
        foreach (var (to, neighbour) in servers.Where(s => s.Key != server.Number))
        {
            Other[] near = [.. server.Cell.CopiesFor(to).Where(m => Preset.Partition.NeighboursWithin(server.Number, m.State.XCm, m.State.ZCm, Partition.ShadowRangeCm).Contains(to))];
            shadows.Add((to, () =>
            {
                neighbour.Cell.HearFrom(server.Number, loud, turn);
                neighbour.Cell.SetShadows(server.Number, near, turn);
            }));
        }

        return shadows;
    }

    private void SendWorld(Server server)
    {
        var cell = server.Cell;
        var states = cell.Members.ToDictionary(m => m.PlayerId, m => m.State);
        cell.SetDay(clock, NowMs);
        var ticks = cell.Tick(turn);
        Tell(cell.CallsToTell());
        if (server.Grid is null || turn % Outbox.RecomputeEveryTurns == 0)
        {
            server.Grid = new Neighbourhood(ticks.SelectMany(t => t.Message.Others.Select(o => (o.PlayerId, o.State))).Concat(states.Select(s => (s.Key, s.Value))));
        }

        Tell(cell.TracesToSend(turn));
        Tell(cell.CoarseToSend(turn));
        Tell(cell.HeardToSend(turn));
        Tell(cell.ThingsToSend(turn));
        foreach (var (id, full) in ticks)
        {
            var outbox = server.Outboxes.TryGetValue(id, out var known) ? known : server.Outboxes[id] = new(id);
            foreach (var (_, message) in outbox.Next(full, states.GetValueOrDefault(id), server.Grid))
            {
                Tell(id, message);
            }
        }

        foreach (var gone in server.Outboxes.Keys.Except(ticks.Select(t => t.PlayerId)).ToList())
        {
            server.Outboxes.Remove(gone);
        }
    }

    private void SendBookings(Server server)
    {
        var cell = server.Cell;
        foreach (var booking in cell.Lumps(turn, server.Number, server.By.Fence, BookingOutbox.MaxWaiting - server.Outbox.Waiting).Concat(cell.OreLosses(turn)).Concat(cell.OreTakes(turn)))
        {
            server.Outbox.Add(booking, NowMs);
        }

        foreach (var booking in server.Outbox.Due(NowMs))
        {
            server.Booked.Enqueue((turn + lateTurns, booking.Key, Book.Book(OutpostWorld.ToTransfer(booking), booking.XCm, booking.ZCm)));
        }
    }

    private void TellRefusal(int id, StepRefusal? refusal)
    {
        if (refusal?.PutBack is { } back)
        {
            Tell(id, back);
        }
    }

    private void Tell<T>(IEnumerable<(int PlayerId, T Message)> told)
        where T : IMessage
    {
        foreach (var (id, message) in told)
        {
            Tell(id, message);
        }
    }

    private void Tell(int id, IMessage message) => players[id].Window.Take(message, Now);

    private sealed class Player(BotWindow window, TradeBot bot, int server)
    {
        public BotWindow Window { get; } = window;

        public TradeBot Bot { get; } = bot;

        public List<IMessage> Sent { get; } = [];

        public List<int> Servers { get; } = [server];

        public bool Silent { get; set; }
    }

    private sealed class Server(int number, Cell cell)
    {
        public int Number { get; } = number;

        public Cell Cell { get; } = cell;

        public BookedBy By { get; } = OutpostWorld.By(number);

        // What has come and is handled in the server's turn, in the order it came.
        public Queue<Action> Come { get; } = [];

        public BookingOutbox Outbox { get; } = new();

        public Queue<(uint Due, string Key, BookOutcome Outcome)> Booked { get; } = [];

        public Queue<(uint Due, uint Asked, ThingsReply Reply)> Things { get; } = [];

        public Dictionary<int, int> Forwards { get; } = [];

        public Dictionary<int, Outbox> Outboxes { get; } = [];

        public Neighbourhood? Grid { get; set; }
    }
}
