using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Solids;

namespace Gametest.Rules.Tests.Outposts;

// The outpost's cell server and the silo's, a ledger they reach through their outboxes, and clients that stand where they are
// put, all turned as the cell server turns them (CellHost.TurnAsync). The ledger can be silent, its answers can be lost, and a
// server can fall and be replaced from its last save.
internal sealed class DistressWorld
{
    public static readonly State AtSilo = new(Silo.XCm - 900, Silo.ZCm, 9_000);

    private static readonly Partition TwoServers = OutpostPresetTests.Load("expedition").Partition;

    private readonly bool distress;
    private readonly bool outpost;
    private readonly OutpostWorld world = new();
    private readonly SortedDictionary<int, Server> servers = [];
    private readonly SortedDictionary<int, Client> clients = [];
    private readonly List<(uint At, Action Do)> onTheWay = [];

    public DistressWorld(bool distress = true, bool outpost = true)
    {
        this.distress = distress;
        this.outpost = outpost;
        servers[1] = new(NewCell(), 10);
        servers[2] = new(NewCell(), 20);
        Run(25);
    }

    public LedgerBook Book => world.Book;

    public uint Turn { get; private set; } = 1_000;

    // Every message to a player, in order.
    public List<(uint Turn, int Player, IMessage Message)> Told { get; } = [];

    // Every booking the ledger was asked for, each time it was sent, with its answer.
    public List<(BookRequest Request, BookOutcome Outcome)> Asked { get; } = [];

    // While it is silent nothing sent to the ledger comes there; while it is deaf all is booked and no answer comes back.
    public bool Silent { get; set; }

    public bool Unanswered { get; set; }

    // How many turns longer than its other answers it takes to say where the things are.
    public uint ThingsLate { get; set; }

    // Everything to and from the ledger takes so many turns each way: none, or as the test says, in any order.
    public Func<int>? Way { get; set; }

    public IEnumerable<BookRequest> Falls => Booked("fall-");

    public IEnumerable<BookRequest> Booked(string prefix) => Asked.Where(a => a.Outcome == BookOutcome.Booked && a.Request.Key.StartsWith(prefix, StringComparison.Ordinal)).Select(a => a.Request);

    public bool Has(int player) => servers.Values.Any(s => s.Cell.Members.Any(m => m.PlayerId == player));

    public int ServerOf(int player) => servers.Single(s => s.Value.Cell.Members.Any(m => m.PlayerId == player)).Key;

    public Cell Cell(int player) => servers[ServerOf(player)].Cell;

    public Cell CellOf(int server) => servers[server].Cell;

    public State Place(int player) => Cell(player).Members.Single(m => m.PlayerId == player).State;

    public State ClientPlace(int player) => clients[player].At;

    public BodyState Body(int player) => (BodyState)Cell(player).LastSeenOf(player)!.Body;

    public bool IsAwake(int player) => Body(player) != BodyState.Downed;

    // The things on an account; who has a backpack is told by Holder.
    public string[] Owned(string account) => [.. Book.Things().Where(t => t.Owner == account && LedgerAssets.BackpackOwner(t.Asset) == 0).Select(t => t.Asset)];

    public string Holder(int thing) => Book.Things().Single(t => t.Asset == LedgerAssets.Crate(thing)).Owner;

    public ThingsReply Answer() => world.Answer();

    public long Ore(string account) => Book.BalanceOf(account, LedgerAssets.Ore);

    public IEnumerable<T> ToldTo<T>(int player)
        where T : IMessage => Told.Where(t => t.Player == player).Select(t => t.Message).OfType<T>();

    // A player who joins somewhere, with ore and things out of its locker as the ledger has them.
    public void Join(int player, State at, int ore = 0, int[]? rows = null, BodyState body = BodyState.Healthy, uint calledAt = 0)
    {
        var server = servers[TwoServers.OwnerOf(at.XCm, at.ZCm)];
        foreach (var booking in OutpostBookings.StockLocker(player))
        {
            world.Book.Book(OutpostWorld.ToTransfer(booking));
        }

        if (ore > 0)
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.StartOre(player, ore))));
        }

        foreach (var row in rows ?? [])
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.TakeFromLocker(Locker.StockOf(player)[row - 1].Id, player, 1))));
        }

        Come(player, server, new LastSeen(at, body == BodyState.Downed ? (byte)0 : (byte)100, (byte)body, calledAt));
        Run(25);
    }

    // The window is closed, and what the world module is told; and opened again, where it says.
    public LastSeen Close(int player)
    {
        var cell = Cell(player);
        var last = cell.LastSeenOf(player)!;
        cell.Leave(player);
        clients.Remove(player);
        return last;
    }

    public void Open(int player, LastSeen last) => Come(player, servers[TwoServers.OwnerOf(last.Place.XCm, last.Place.ZCm)], last);

    // One shoots another down, as it is done: a mark, a lock, and shots until it lies there.
    public void ShootDown(int target, int shooter)
    {
        Assert.Equal(target, Cell(shooter).Mark(shooter));
        while (IsAwake(target))
        {
            Assert.True(Turn < 20_000, "nobody fell");
            Run(1);
            Cell(shooter).Fire(shooter);
        }
    }

    // The lift is done, by players 1 and 2: what they took is in the ledger, and the silo's server has it all as another left it.
    public void OpenSilo(int one = 475, int two = 500)
    {
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.TakeOre(1, one))));
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.TakeOre(2, two))));
        var cell = servers[TwoServers.OwnerOf(Silo.XCm, Silo.ZCm)].Cell;
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new([0, 1, 2, 3], Silo.Ore - one - two, 100, 100, 0, false, 0, [1, 2], [one, two], [false, false])));
        Run(25);
    }

    public void Walk(int player, State to) => clients[player].At = to;

    public Emptied? Empty(int player, int backpack)
    {
        var server = servers[ServerOf(player)];
        var (booking, told) = server.Cell.TryEmpty(player, backpack, server.By(ServerOf(player)), Turn);
        if (booking is not null)
        {
            server.Outbox.Add(booking, NowMs);
        }

        return told;
    }

    public Emptied? Fetch(int player)
    {
        var server = servers[ServerOf(player)];
        var (booking, told) = server.Cell.TryFetchOre(player, server.By(ServerOf(player)), Turn);
        if (booking is not null)
        {
            server.Outbox.Add(booking, NowMs);
        }

        return told;
    }

    public ThingRefusal PickUp(int player, int thing)
    {
        var server = servers[ServerOf(player)];
        var action = server.Cell.TryPickUp(player, thing, Turn);
        if (action.Booking is { } booking)
        {
            server.Outbox.Add(booking, NowMs);
        }

        return action.Refusal;
    }

    public void Sell(int player)
    {
        var server = servers[ServerOf(player)];
        server.Outbox.Add(server.Cell.TrySell(player, server.By(ServerOf(player)), Turn).Booking!, NowMs);
    }

    public void PutDown(int player, int thing)
    {
        var server = servers[ServerOf(player)];
        server.Outbox.Add(server.Cell.TryPutDown(player, thing, Turn).Booking!, NowMs);
    }

    // A cell server falls: another starts with its last save and the players' next states. An older save of the silo, when
    // the last one never came.
    public void Fall(int number, SavedSilo? silo = null)
    {
        var fallen = servers[number];
        var players = fallen.Cell.Members.Select(m => m.PlayerId).ToArray();
        var next = servers[number] = new(NewCell(), fallen.Fence + 100);
        next.Cell.TakeSave(fallen.Saved);
        if ((silo ?? fallen.SavedSilo) is { } saved)
        {
            Assert.Equal(SiloTake.Taken, next.Cell.TryTakeSiloSave(saved));
        }

        foreach (var player in players)
        {
            next.Cell.Expect(player);
        }
    }

    public void Run(int turns)
    {
        for (var i = 0; i < turns; i++)
        {
            RunTurn();
        }
    }

    public void RunUntil(Func<bool> so, int atMost = 4_000)
    {
        for (var i = 0; !so(); i++)
        {
            Assert.True(i < atMost, $"it did not come to that in {atMost} turns");
            RunTurn();
        }
    }

    public void Holds()
    {
        world.Holds();
        Assert.All(Book.Things(), t => Assert.False(Backpacks.Is(int.Parse(t.Asset["crate-".Length..], System.Globalization.CultureInfo.InvariantCulture)) && t.Owner == LedgerAccount.Ground
            && Ore("thing:" + t.Asset["crate-".Length..]) == 0 && Owned("thing:" + t.Asset["crate-".Length..]).Length == 0, $"{t.Asset} lies there empty"));
        var home = Book.Things().Where(t => LedgerAssets.BackpackOwner(t.Asset) != 0 && t.Owner != LedgerAccount.Ground).Select(t => "thing:" + t.Asset["crate-".Length..]).ToList();
        Assert.All(home, account => Assert.True(Ore(account) == 0 && Owned(account).Length == 0, $"goods are left in {account}, which is its owner's again"));
    }

    private long NowMs => Turn * 100L;

    private Cell NewCell()
    {
        var cell = new Cell(Ground.SmallWorld) { Outpost = outpost, Silo = true, TakesOre = true, SideBySide = true, TwoHands = true, Distress = distress };
        cell.Tick(Turn);
        return cell;
    }

    private void Come(int player, Server server, LastSeen last)
    {
        Tell(player, server.Cell.Join(player, last.Place, "abc", condition: new Condition(last.Suit, (BodyState)last.Body), calledAt: last.CalledAt, unheard: true));
        clients[player] = new Client { At = last.Place };
        if (distress)
        {
            server.Outbox.Add(BackpackBookings.First(player), NowMs);
        }
    }

    private void Tell(int player, IMessage message)
    {
        Told.Add((Turn, player, message));
        if (message is PutBack back && clients.TryGetValue(player, out var client))
        {
            client.At = back.State;
        }
    }

    private void TellAll<T>(IEnumerable<(int PlayerId, T Message)> told)
        where T : IMessage
    {
        foreach (var (player, message) in told)
        {
            Tell(player, message);
        }
    }

    private void RunTurn()
    {
        Turn++;
        foreach (var due in onTheWay.Where(n => n.At <= Turn).ToList())
        {
            onTheWay.Remove(due);
            due.Do();
        }

        foreach (var server in servers.Values)
        {
            TakeAnswers(server);
        }

        TakeStates();
        servers[1].Cell.SetShadows(2, [.. servers[2].Cell.CopiesFor(1)], Turn);
        servers[2].Cell.SetShadows(1, [.. servers[1].Cell.CopiesFor(2)], Turn);
        foreach (var (number, server) in servers)
        {
            foreach (var (player, up, place, backpack) in server.Cell.WokenToTell())
            {
                Tell(player, up);
                Tell(player, place);
                Tell(player, backpack);
            }

            foreach (var (player, owner) in server.Cell.Leavers(TwoServers, number, Turn).Where(l => !server.Cell.WaitsForThings(l.PlayerId, Turn)))
            {
                servers[owner].Cell.Adopt(server.Cell.Release(player)!);
            }
        }

        foreach (var (number, server) in servers)
        {
            Finish(number, server);
        }
    }

    private void TakeAnswers(Server server)
    {
        while (server.Answers.TryDequeue(out var answer))
        {
            var resent = server.Outbox.Sends(answer.Key) > 1;
            server.Outbox.Settle(answer.Key, answer.Outcome);
            TellAll(server.Cell.Settle(answer.Key, answer.Outcome, Turn, resent));
            server.Cell.SettleTake(answer.Key, answer.Outcome);
            if (server.Cell.SettleDeal(answer.Key, answer.Outcome, Turn, resent) is { } dealt)
            {
                Tell(dealt.PlayerId, dealt.Message);
            }

            server.Cell.SettleOre(answer.Key, answer.Outcome);
            server.Cell.SettleDistress(answer.Key, answer.Outcome, Turn, resent);
            server.Cell.SettleFetch(answer.Key, answer.Outcome, Turn, resent);
        }

        while (server.Things.TryPeek(out var things) && things.Asked + ThingsLate < Turn)
        {
            server.Things.Dequeue();
            TellAll(server.Cell.TakeThings(things.Reply, things.Asked));
        }
    }

    // A state every other turn, three client turns apart, from each client that has not let go.
    private void TakeStates()
    {
        foreach (var (player, client) in clients.Where(_ => Turn % 2 == 0))
        {
            var state = PlayerState.Of(Turn * 3 / 2, client.At, false, false, 0);
            foreach (var server in servers.Values)
            {
                if (server.Cell.Update(player, state, out var refusal) == UpdateResult.Refused && refusal?.PutBack is { } back)
                {
                    Tell(player, back);
                }
            }
        }
    }

    private void Finish(int number, Server server)
    {
        var cell = server.Cell;
        TellAll(cell.Work(Turn));
        TellAll(cell.HoldingsToTell());
        TellAll(cell.OutpostToTell());
        TellAll(cell.LockersToTell());
        TellAll(cell.DistressToTell());
        TellAll(cell.EmptiedToTell().Select(e => (e.PlayerId, e.Message)));
        TellAll(cell.BackpacksToTell());
        TellAll(cell.Tick(Turn));
        TellAll(cell.ThingsToSend(Turn));
        TellAll(cell.FinishMoves(Turn));
        foreach (var booking in cell.OreLosses(Turn).Concat(cell.Falls(server.By(number), Turn)).Concat(cell.OreTakes(Turn)))
        {
            server.Outbox.Add(booking, NowMs);
        }

        foreach (var booking in server.Outbox.Due(NowMs).Where(_ => !Silent))
        {
            After(() => Ask(server, booking));
        }

        if (cell.AsksThings(Turn) && !Silent && !Unanswered)
        {
            var asked = Turn;
            After(() =>
            {
                var answer = world.Answer();
                After(() => server.Things.Enqueue((asked, answer)));
            });
        }

        if (Gametest.Rules.Cell.SavesAt(Turn))
        {
            server.Saved = [.. cell.Saves().Select(s => new SavedPlayer(s, 0, 0, 0, Turn, server.Fence))];
        }

        server.SavedSilo = Gametest.Rules.Saving.Saves.SiloFor(cell, TwoServers, number, Turn, cell.Finished.Count > 0 || cell.Taken.Count > 0 || cell.OreFetched) ?? server.SavedSilo;
    }

    private void Ask(Server server, BookRequest booking)
    {
        var outcome = Book.Book(OutpostWorld.ToTransfer(booking), booking.XCm, booking.ZCm);
        Asked.Add((booking, outcome));
        if (!Unanswered)
        {
            After(() => server.Answers.Enqueue((booking.Key, outcome)));
        }
    }

    private void After(Action what)
    {
        if (Way is null)
        {
            what();
            return;
        }

        onTheWay.Add((Turn + (uint)Way(), what));
    }

    private sealed class Client
    {
        public State At { get; set; }
    }

    private sealed class Server(Cell cell, long fence)
    {
        public Cell Cell { get; } = cell;

        public long Fence { get; } = fence;

        public BookingOutbox Outbox { get; } = new();

        public Queue<(string Key, BookOutcome Outcome)> Answers { get; } = [];

        public Queue<(uint Asked, ThingsReply Reply)> Things { get; } = [];

        public SavedPlayer[] Saved { get; set; } = [];

        public SavedSilo? SavedSilo { get; set; }

        public BookedBy By(int number) => new(number, Fence);
    }
}
