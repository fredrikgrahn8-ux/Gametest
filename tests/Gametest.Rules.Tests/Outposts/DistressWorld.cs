using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Ledger;
using Gametest.Rules.Tests.Solids;

namespace Gametest.Rules.Tests.Outposts;

// The outpost's cell server and the silo's, a ledger they reach through their outboxes, and clients that stand where they are
// put, all turned as the cell server turns them (CellHost.TurnAsync). The ledger can be silent, its answers can be lost, and a
// server can fall and be replaced from its last save. Where one can log out, a body stands on without its window (CloseWindow,
// OpenWindow), and nothing is told to one who has none.
internal sealed class DistressWorld
{
    public static readonly State AtSilo = new(Silo.XCm - 900, Silo.ZCm, 9_000);

    private static readonly Partition TwoServers = OutpostPresetTests.Load("expedition").Partition;

    private readonly bool distress;
    private readonly bool outpost;
    private readonly bool logOut;
    private readonly OutpostWorld world = new();
    private readonly SortedDictionary<int, Server> servers = [];
    private readonly SortedDictionary<int, Client> clients = [];
    private readonly List<(uint At, Action Do)> onTheWay = [];

    // Where those stood whose bodies have gone, as the world module remembers it; and when who opens a window again.
    private readonly SortedDictionary<int, LastSeen> gone = [];
    private readonly SortedDictionary<int, uint> opensAt = [];

    public DistressWorld(bool distress = true, bool outpost = true, bool logOut = false)
    {
        this.distress = distress;
        this.outpost = outpost;
        this.logOut = logOut;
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

    // Every window that was opened again: where its body stands then, and whether it is a new one, since the old had gone.
    public List<(uint Turn, int Player, State At, bool HadGone)> Opened { get; } = [];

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

    // On how many cell servers it stands.
    public int Bodies(int player) => servers.Values.Count(s => s.Cell.Members.Any(m => m.PlayerId == player));

    public bool HasWindow(int player) => clients.ContainsKey(player);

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

    // The window is closed where a body stands on, whatever goes on; it is opened again in a turn, or when that is said (OpenWindow).
    public void CloseWindow(int player)
    {
        clients.Remove(player);
        foreach (var server in servers.Values)
        {
            server.Cell.WindowLeft(player);
        }
    }

    public void OpenWindow(int player, uint turn) => opensAt[player] = turn;

    // Something happens to a player that no press of its own makes, with a window or without: it falls, or is somewhere else.
    public void Change(int player, Func<HandOver, HandOver> to)
    {
        var changed = to(Cell(player).Release(player)!);
        var server = servers[TwoServers.OwnerOf(changed.State.XCm, changed.State.ZCm)];
        server.Cell.Adopt(changed);
        Save(server, player);
        if (clients.TryGetValue(player, out var client))
        {
            client.At = changed.State;
        }
    }

    // One shoots another down, as it is done: a mark, a lock, and shots until it lies there.
    public void ShootDown(int target, int shooter)
    {
        Assert.Equal(target, Cell(shooter).Mark(shooter, Cell(shooter).Turn));
        while (IsAwake(target))
        {
            Assert.True(Turn < 20_000, "nobody fell");
            Run(1);
            Cell(shooter).Fire(shooter);
        }
    }

    // The lift is done, and players 1 and 2 have taken of it: that is in the ledger, and the silo's server has the silo as another left it.
    public void OpenSilo(int one = 475, int two = 500)
    {
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OldBookings.TakeOre(1, one))));
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OldBookings.TakeOre(2, two))));
        var cell = servers[TwoServers.OwnerOf(Silo.XCm, Silo.ZCm)].Cell;
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new([0, 1, 2, 3], Silo.Ore - one - two, 100, 100, 0, false, 0, [], [], [])));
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

    public Emptied? Fetch(int player, int asked = 0)
    {
        var server = servers[ServerOf(player)];
        var (booking, told) = server.Cell.TryFetchOre(player, server.By(ServerOf(player)), Turn, asked);
        if (booking is not null)
        {
            server.Outbox.Add(booking, NowMs);
        }

        return told;
    }

    // A press at the silo as the cell server takes it: ore one way, a thing and the box itself the other.
    public (Emptied? Told, ThingRefusal Refusal) Beside(int player, BesideDo what, int thing = 0, int ore = 0)
    {
        var server = servers[ServerOf(player)];
        var press = new BesidePress((byte)what, (byte)BesideKind.Silo, Thing: thing, Ore: ore);
        var (byOre, by) = (thing == 0 && what is (BesideDo.In or BesideDo.Out), server.By(ServerOf(player)));
        var (booking, told) = byOre ? server.Cell.TryBesideOre(player, press, by, Turn) : (null, null);
        var action = byOre ? ThingAction.Ignored : server.Cell.TryBeside(player, press, by, Turn);
        if ((booking ?? action.Booking) is { } sent)
        {
            server.Outbox.Add(sent, NowMs);
        }

        return (told, action.Refusal);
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

    // A press that may come to nothing: what it books is on its way.
    public void Press(int player, Func<Cell, BookedBy, BookRequest?> press)
    {
        var server = servers[ServerOf(player)];
        if (press(server.Cell, server.By(ServerOf(player))) is { } booking)
        {
            server.Outbox.Add(booking, NowMs);
        }
    }

    // The silo stands open where a player is, if that server has not seen it open, with what the ledger has in it.
    public void Lift(int player) => Cell(player).TryTakeSiloSave(new SavedSilo([0, 1, 2, 3], (int)Ore(LedgerAccount.Thing(Silo.ThingId)), 70, 100, 0, false, 0, [], [], []));

    // A cell server falls: another starts with its last save and the players' next states. An older save of the silo, when
    // the last one never came.
    public void Fall(int number, SavedSilo? silo = null)
    {
        var fallen = servers[number];
        var players = fallen.Cell.Members.Select(m => m.PlayerId).ToArray();
        var next = servers[number] = new(NewCell(), fallen.Fence + 100);
        next.Cell.TakeSave(fallen.Saved);

        // What was saved is kept until it is saved again: it may fall once more before that.
        (next.Saved, next.SavedSilo) = (fallen.Saved, silo ?? fallen.SavedSilo);
        if (next.SavedSilo is { } saved)
        {
            Assert.Equal(SiloTake.Taken, next.Cell.TryTakeSiloSave(saved));
        }

        foreach (var player in players)
        {
            next.Cell.Expect(player);
            if (logOut && !HasWindow(player))
            {
                Assert.False(next.Cell.WindowLeft(player));
            }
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
        var cell = new Cell(Ground.SmallWorld) { Outpost = outpost, Silo = true, TakesOre = true, SideBySide = true, TwoHands = true, Distress = distress, LogOut = logOut };
        cell.Tick(Turn);
        return cell;
    }

    private void Come(int player, Server server, LastSeen last, bool returns = false)
    {
        clients[player] = new Client { At = last.Place };
        Tell(player, server.Cell.Join(player, last.Place, "abc", condition: new Condition(last.Suit, (BodyState)last.Body), calledAt: last.CalledAt, unheard: true, returns: returns));
        Save(server, player);
        if (distress)
        {
            server.Outbox.Add(BackpackBookings.First(player), NowMs);
        }
    }

    // Whoever came to a server is saved in that turn (CellHost), so that no save is older than where it is.
    private void Save(Server server, int player)
    {
        if (logOut)
        {
            server.Saved = [.. server.Saved.Where(s => s.Player.PlayerId != player), new SavedPlayer(server.Cell.SaveOf(player)!, 0, 0, 0, Turn, server.Fence)];
        }
    }

    // The windows of this turn, as the gateway lets them in: to the body where it stands, and else where the world module saw it
    // last. One whose body is on its way to a server that has taken over waits.
    private void OpenWindows()
    {
        foreach (var player in opensAt.Where(o => o.Value <= Turn).Select(o => o.Key).ToList())
        {
            var hadGone = gone.Remove(player, out var last);
            if (hadGone)
            {
                Come(player, servers[TwoServers.OwnerOf(last!.Place.XCm, last.Place.ZCm)], last, returns: true);
            }
            else if (Has(player))
            {
                var server = servers[ServerOf(player)];
                Assert.True(server.Cell.WindowBack(player));
                clients[player] = new Client { At = Place(player), Since = Turn - 2 };
                Save(server, player);
            }
            else
            {
                continue;
            }

            opensAt.Remove(player);
            Opened.Add((Turn, player, Place(player), hadGone));
        }
    }

    // The bodies whose time is over leave the world, and the world module is told where they stood.
    private void LetGo()
    {
        foreach (var server in servers.Values)
        {
            foreach (var player in server.Cell.Leaving(Turn))
            {
                gone[player] = server.Cell.LastSeenOf(player)!;
                clients.Remove(player);
                server.Cell.Leave(player);
            }
        }
    }

    private void Tell(int player, IMessage message)
    {
        if (logOut && !HasWindow(player))
        {
            return;
        }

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

        OpenWindows();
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
                Save(servers[owner], player);
            }
        }

        foreach (var (number, server) in servers)
        {
            Finish(number, server);
        }

        LetGo();
    }

    private void TakeAnswers(Server server)
    {
        while (server.Answers.TryDequeue(out var answer))
        {
            var resent = server.Outbox.Sends(answer.Key) > 1;
            server.Outbox.Settle(answer.Key, answer.Outcome);
            TellAll(server.Cell.Settle(answer.Key, answer.Outcome, Turn, resent));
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
            var state = PlayerState.Of((Turn - client.Since) * 3 / 2, client.At, false, false, 0);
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
        TellAll(cell.BesideToTell(Turn));
        TellAll(cell.DistressToTell());
        TellAll(cell.EmptiedToTell().Select(e => (e.PlayerId, e.Message)));
        TellAll(cell.BackpacksToTell());
        TellAll(cell.Tick(Turn));
        TellAll(cell.ThingsToSend(Turn));
        TellAll(cell.FinishMoves(Turn));
        foreach (var booking in cell.OreLosses(Turn).Concat(cell.Falls(server.By(number), Turn)))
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

        server.SavedSilo = Gametest.Rules.Saving.Saves.SiloFor(cell, TwoServers, number, Turn, cell.Finished.Count > 0 || cell.OreFetched) ?? server.SavedSilo;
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

        // The turn it began to count in; a window that is opened again counts from the start.
        public uint Since { get; init; }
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
