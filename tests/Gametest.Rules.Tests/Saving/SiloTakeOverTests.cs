using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Ledger;
using Gametest.Rules.Tests.Outposts;
using Gametest.Services.Saving;

namespace Gametest.Rules.Tests.Saving;

// The whole path of a silo save: a cell, the host's request (Saves), the saving module with its fences, the load, and
// a second cell taking it up. Member 1 stands at the silo and member 2 two metres east, as in CellSiloSaveTests.
public class SiloTakeOverTests
{
    private static readonly (int X, int Z)[] Places = [(Silo.XCm, 0), (Silo.XCm + 200, Silo.ZCm)];

    private static readonly Partition Border = Partition.SplitAtX(0, 1, 2);

    // After server 1 fell: server 2 owns every cell, the silo's place included.
    private static readonly Partition AfterTakeOver = Partition.SplitAtX(0, 2, 2);

    private static Cell Build()
    {
        var cell = new Cell
        {
            Silo = true,
            Disturbs = true,
            SideBySide = true,
            TwoHands = true,
            TakesOre = true,
            Repairs = true,
            SiloNumbers = new SiloNumbers(30, 9),
        };
        foreach (var id in new[] { 1, 2 })
        {
            cell.Join(id, new State(Places[id - 1].X, Places[id - 1].Z, 0), "abc");
        }

        return cell;
    }

    private static void Run(Cell cell, uint from, uint to, WorkWay? one, WorkWay? two)
    {
        WorkWay?[] ways = [one, two];
        for (var turn = from; turn <= to; turn++)
        {
            for (var i = 0; i < 2; i++)
            {
                cell.Update(i + 1, PlayerState.Of(turn, new State(Places[i].X, Places[i].Z, 0), false, ways[i] is not null, (byte)(ways[i] ?? WorkWay.Fast)));
            }

            cell.Work(turn);
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }
    }

    // The casing done by both, then the lock broken fast by the first: steps 0 and 1, the lock at 0 of 100.
    private static Cell LockBroken()
    {
        var cell = Build();
        Run(cell, 1, 400, WorkWay.Fast, WorkWay.Fast);
        Run(cell, 401, 700, WorkWay.Fast, null);
        Run(cell, 701, 750, null, WorkWay.Fast);
        return cell;
    }

    private static HandOver Hand(int id) => new(id, new State(-15_000, 0, 0), 40);

    private static async Task<T?> AskAsync<T>(SavingModule module, string subject, byte[] payload)
        where T : class, IInternalMessage
    {
        var reply = await module.AnswerSavingAsync(subject, payload, CancellationToken.None);
        return reply is null ? null : Codec.DecodeInternal<T>(reply);
    }

    private static Task<SaveReply?> SaveAsync(SavingModule module, SaveRequest request) =>
        AskAsync<SaveReply>(module, Subjects.SavingSave, Codec.EncodeInternal(request));

    private static Task<LoadReply?> LoadAsync(SavingModule module, int server) =>
        AskAsync<LoadReply>(module, Subjects.SavingLoad, Codec.EncodeInternal(new LoadRequest(server)));

    private static SavingModule ModuleWithServerOneAtFenceOne()
    {
        var module = new SavingModule(new MemorySaveStore());
        module.Fences.Take(new PartitionMap(1, [], 1, [new ServerFence(1, 1, 1, false)]));
        return module;
    }

    private static void ServerOneReplaced(SavingModule module) =>
        module.Fences.Take(new PartitionMap(2, [], 1, [new ServerFence(1, 1, 1, true), new ServerFence(2, 2, 2, false)]));

    [Fact]
    public async Task TheNewServerLoadsTheSiloTheOldOneSaved()
    {
        var module = ModuleWithServerOneAtFenceOne();
        var a = LockBroken();
        var request = Saves.Request(1, 1, 750, [Hand(1)], Border, Saves.SiloFor(a, Border, 1, 750, true));
        Assert.Equal(new SaveReply(750, 1, 0, false), await SaveAsync(module, request));
        ServerOneReplaced(module);

        var reply = await LoadAsync(module, 1);

        Assert.NotNull(reply?.Silo);
        var b = Build();
        Assert.Equal(SiloTake.Taken, b.TryTakeSiloSave(reply.Silo));
        Assert.Equal([(byte)0, (byte)1], reply.Silo.Done);
        Assert.Equal(0, b.SiloLock.Now);
        Assert.Equal(100, b.SiloLock.Max);
        Assert.Equal(a.SiloOre, b.SiloOre);
    }

    [Fact]
    public async Task ALateSiloFromTheReplacedServerIsRefused()
    {
        var module = ModuleWithServerOneAtFenceOne();
        var a = LockBroken();
        await SaveAsync(module, Saves.Request(1, 1, 750, [Hand(1)], Border, Saves.SiloFor(a, Border, 1, 750, true)));
        ServerOneReplaced(module);
        Run(a, 751, 1400, WorkWay.Fast, WorkWay.Fast);
        var later = a.SiloSave()!;
        Assert.True(later.Done.Length > 2);

        var refused = await SaveAsync(module, Saves.Request(1, 1, 1400, [Hand(1)], Border, later));

        Assert.True(refused!.Fenced);
        Assert.Equal(new byte[] { 0, 1 }, (await LoadAsync(module, 1))!.Silo!.Done);
        var b = Build();
        var reply = await LoadAsync(module, 1);
        Assert.Equal(SiloTake.Taken, b.TryTakeSiloSave(reply!.Silo!));
        Run(b, 1501, 1600, WorkWay.Fast, WorkWay.Fast);
        var silo = Saves.SiloFor(b, AfterTakeOver, 2, 1525, false);
        Assert.NotNull(silo);
        Assert.True(silo.IsValid());
        var written = await SaveAsync(module, Saves.Request(2, 2, 1525, [Hand(2)], AfterTakeOver, silo));
        Assert.Equal(new SaveReply(1525, 1, 0, false), written);
        Assert.Equal(b.SiloSave()!.Done, (await LoadAsync(module, 2))!.Silo!.Done);
    }

    [Fact]
    public async Task TheNewServerSendsNoSiloUntilItsLoadIsAnswered()
    {
        var module = ModuleWithServerOneAtFenceOne();
        var a = LockBroken();
        await SaveAsync(module, Saves.Request(1, 1, 750, [Hand(1)], Border, Saves.SiloFor(a, Border, 1, 750, true)));
        ServerOneReplaced(module);
        var b = Build();

        Assert.Null(Saves.SiloFor(b, AfterTakeOver, 2, 775, false, loadPending: true));
        Assert.Null(Saves.SiloFor(b, AfterTakeOver, 2, 775, false));
        var request = Saves.Request(2, 2, 775, [Hand(2)], AfterTakeOver, Saves.SiloFor(b, AfterTakeOver, 2, 775, false, loadPending: true));
        Assert.Equal(new SaveReply(775, 1, 0, false), await SaveAsync(module, request));

        var reply = await LoadAsync(module, 1);
        Assert.Equal(new byte[] { 0, 1 }, reply!.Silo!.Done);
        b.TakeSave(reply.Players);
        Assert.Equal(SiloTake.Taken, b.TryTakeSiloSave(reply.Silo));
        Assert.Equal(new byte[] { 0, 1 }, Saves.SiloFor(b, AfterTakeOver, 2, 825, false)!.Done);
    }

    [Fact]
    public async Task AnOlderStoreWithoutTheSiloGivesAFreshSilo()
    {
        var module = ModuleWithServerOneAtFenceOne();
        await SaveAsync(module, Saves.Request(1, 1, 750, [Hand(1)], Border));
        ServerOneReplaced(module);

        var reply = await LoadAsync(module, 1);

        Assert.NotNull(reply);
        Assert.Null(reply.Silo);
        Assert.Single(reply.Players);
        Assert.Equal(1, new Cell().TakeSave(reply.Players));
        var b = Build();
        b.TakeSave(reply.Players);
        Assert.Empty(b.SiloSave()!.Done);
        Assert.Equal(Silo.Ore, b.SiloOre);
        Assert.False(b.SiloSave()!.LockBroke);
    }

    // A live move back: server 1, started again under fencing number 3, gets the silo's place back from server 2, which
    // held it under 2 since the takeover. The map has no moves (Registry.Manage).
    private static SavingModule ModuleWithBothLive()
    {
        var module = new SavingModule(new MemorySaveStore());
        module.Fences.Take(new PartitionMap(3, [], 1, [new ServerFence(1, 3, 3, false), new ServerFence(2, 2, 2, false)]));
        return module;
    }

    private static Task<LoadThingReply?> LoadThingAsync(SavingModule module) =>
        AskAsync<LoadThingReply>(module, Subjects.SavingLoadThing, Codec.EncodeInternal(new LoadThingRequest(Silo.ThingId)));

    // The loser's one last send, as the host makes it in the turn it takes the new map: against the old partition, as
    // a changed turn, alone in its request.
    private static SaveRequest LastSend(Cell loser, uint turn)
    {
        var silo = Saves.SiloFor(loser, AfterTakeOver, 2, turn, changedThisTurn: true, loadPending: false);
        Assert.NotNull(silo);
        return Saves.Request(2, 2, turn, [], Border, silo);
    }

    [Fact]
    public async Task TheSiloFollowsItsPlaceBetweenLiveServers()
    {
        var module = ModuleWithBothLive();
        var b = LockBroken();
        await SaveAsync(module, Saves.Request(2, 2, 750, [Hand(2)], AfterTakeOver, Saves.SiloFor(b, AfterTakeOver, 2, 750, true)));

        Assert.Equal(1, Saves.SiloLost(AfterTakeOver, Border, 2));
        Assert.False((await SaveAsync(module, LastSend(b, 751)))!.Fenced);
        b.ForgetSilo();
        Assert.False(b.SiloWorthSaving);
        Assert.Equal(2, Saves.SiloGained(AfterTakeOver, Border, 1, []));
        var reply = await LoadThingAsync(module);

        Assert.Equal(2, reply!.Server);
        var a = Build();
        Assert.Equal(SiloTake.Taken, a.TryTakeSiloSave(reply.Silo!));
        Assert.Equal(new byte[] { 0, 1 }, a.SiloSave()!.Done);
        Assert.Equal(0, a.SiloLock.Now);
        Assert.Equal(100, a.SiloLock.Max);
        Assert.True(a.SiloSave()!.LockBroke);
    }

    [Fact]
    public async Task TheLoserSendsItsSiloOnceWhenItLosesThePlace()
    {
        var module = ModuleWithBothLive();
        var b = Build();
        Run(b, 1, 400, WorkWay.Fast, WorkWay.Fast);
        await SaveAsync(module, Saves.Request(2, 2, 400, [Hand(2)], AfterTakeOver, Saves.SiloFor(b, AfterTakeOver, 2, 400, true)));
        Assert.Equal(new byte[] { 0 }, (await LoadThingAsync(module))!.Silo!.Done);
        Run(b, 401, 700, WorkWay.Fast, null);
        var turn = 701u;
        for (; b.SiloSave()!.Done.Length < 2; turn++)
        {
            Run(b, turn, turn, null, WorkWay.Fast);
        }

        // The step finished in the turn of the move: under the new map server 2 no longer sends the silo.
        var moved = turn - 1;
        Assert.Null(Saves.SiloFor(b, Border, 2, moved, true));
        await SaveAsync(module, LastSend(b, moved));
        b.ForgetSilo();
        var reply = await LoadThingAsync(module);

        Assert.Equal(2, reply!.Server);
        Assert.Equal(new byte[] { 0, 1 }, reply.Silo!.Done);
        Assert.True(reply.Silo.LockBroke);
    }

    [Fact]
    public async Task TheGainerSendsNoSiloWhileItsMoveAnswerIsAwaited()
    {
        var module = ModuleWithBothLive();
        await SaveAsync(module, LastSend(LockBroken(), 751));
        var a = Build();
        Run(a, 752, 1200, WorkWay.Fast, WorkWay.Fast);
        Assert.NotNull(Saves.SiloFor(a, Border, 1, 1200, true));

        var silo = Saves.SiloFor(a, Border, 1, 1200, true, loadPending: true);
        await SaveAsync(module, Saves.Request(1, 3, 1200, [Hand(1)], Border, silo));

        Assert.Null(silo);
        var reply = await LoadThingAsync(module);
        Assert.Equal(2, reply!.Server);
        Assert.Equal(new byte[] { 0, 1 }, reply.Silo!.Done);
    }

    [Fact]
    public async Task AMoveAnswerAfterTheWaitIsTakenOnlyWithoutWorkHere()
    {
        var module = ModuleWithBothLive();
        await SaveAsync(module, LastSend(LockBroken(), 751));
        var late = (await LoadThingAsync(module))!.Silo!;

        // No step finished here: nothing worth sending after the wait, and the late answer is taken.
        var idle = Build();
        Run(idle, 752, 780, null, null);
        Assert.Null(Saves.SiloFor(idle, Border, 1, 775, true));
        Assert.Equal(SiloTake.Taken, idle.TryTakeSiloSave(late));
        Assert.Equal(new byte[] { 0, 1 }, idle.SiloSave()!.Done);

        // A step finished here: its own silo is sent once the wait is over, and the late answer is not taken.
        var worked = Build();
        Run(worked, 752, 1200, WorkWay.Fast, WorkWay.Fast);
        var own = Saves.SiloFor(worked, Border, 1, 1200, true);
        Assert.NotNull(own);
        await SaveAsync(module, Saves.Request(1, 3, 1200, [Hand(1)], Border, own));
        Assert.Equal(SiloTake.WorkedHere, worked.TryTakeSiloSave(late));
        Assert.Equal(1, (await LoadThingAsync(module))!.Server);
    }

    // The server falls after the lift, of which the save came, with none, one or both of the two bookings that followed in the ledger.
    // The next has it all in the silo by the save, and by the ledger what lies there: who has not had what it asked for asks again.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task AServerThatFallsBetweenTheLiftAndTheBookingGivesNobodyTwice(int reachedTheLedger)
    {
        (int Player, int Ore)[] take = [(1, 475), (2, 500)];
        var module = ModuleWithServerOneAtFenceOne();
        var world = new OutpostWorld();
        var a = Build();
        var turn = 0u;
        while (a.SiloSave()!.Done.Length < Silo.Steps.Count && turn < 5_000)
        {
            turn++;
            Run(a, turn, turn, WorkWay.Safe, WorkWay.Safe);
        }

        Assert.Empty(a.OreLosses(turn));
        await SaveAsync(module, Saves.Request(1, 1, turn, [Hand(1)], Border, Saves.SiloFor(a, Border, 1, turn, true)));
        foreach (var (player, ore) in take.Take(reachedTheLedger))
        {
            Assert.Equal(BookOutcome.Booked, Fetches(a, 1, player, ore));
        }

        ServerOneReplaced(module);
        var b = Build();
        b.Tick(turn);
        Assert.Equal(SiloTake.Taken, b.TryTakeSiloSave((await LoadAsync(module, 1))!.Silo!));
        Assert.Equal((0, 0, Silo.Ore), (b.OreOf(1), b.OreOf(2), b.SiloOre));
        world.Tell(b, turn + 1);
        var had = take.Take(reachedTheLedger).Sum(t => t.Ore);
        Assert.Equal((had, Silo.Ore - had), (b.OreOf(1) + b.OreOf(2), b.SiloOre));

        foreach (var (player, ore) in take.Skip(reachedTheLedger))
        {
            Assert.Equal(BookOutcome.Booked, Fetches(b, 2, player, ore));
        }

        b.Tick(turn + 1);
        world.Tell(b, turn + 1);

        Assert.Equal((475, 500, 25), (b.OreOf(1), b.OreOf(2), b.SiloOre));
        Assert.Equal((475L, 500L, 25L), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2)), world.Ore(LedgerAccount.Thing(Silo.ThingId))));
        world.Holds();

        BookOutcome Fetches(Cell cell, int server, int player, int ore)
        {
            var (booking, _) = cell.TryFetchOre(player, OutpostWorld.By(server), cell.Turn, ore);
            Assert.Equal(ore, booking!.Amount);
            var outcome = world.Book.Book(OutpostWorld.ToTransfer(booking));
            Assert.True(cell.SettleFetch(booking.Key, outcome, cell.Turn));
            return outcome;
        }
    }

    // What a world saved before this rule can hold: two have 475 and 500 of it by the save, and the ledger had booked none, one or both.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AnOlderSaveThatGaveTheOreOutIsReadByWhatTheLedgerHas(int reachedTheLedger)
    {
        var world = new OutpostWorld();
        var silo = LedgerAccount.Thing(Silo.ThingId);
        (int Player, int Ore)[] took = [(1, 475), (2, 500)];
        foreach (var (player, ore) in took.Take(reachedTheLedger))
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OldBookings.TakeOre(player, ore))));
        }

        var cell = Build();
        cell.Tick(100);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [1, 2], [475, 500], [true, true])));
        world.Tell(cell, 101);

        var (one, two) = (reachedTheLedger > 0 ? 475 : 0, reachedTheLedger > 1 ? 500 : 0);
        Assert.Equal((one, two, 1_000 - one - two), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        Assert.Equal((one, two, 1_000 - one - two), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2)), world.Ore(silo)));
        Assert.Empty(cell.SiloSave()!.Holders);
        world.Holds();
    }

    // The lift and a fetch are done, and the next server has the silo from before the lift.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AServerWithTheSiloFromBeforeTheLiftGivesNobodyTwice(bool hearsTheLedgerFirst)
    {
        var world = new OutpostWorld();
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.FetchOre(1, 750, 1_000, new(7, 7), 5))));
        var b = Build();
        if (hearsTheLedgerFirst)
        {
            world.Tell(b, b.Turn + 1);
            Assert.Equal((750, 250), (b.OreOf(1), b.SiloOre));
        }

        for (var turn = 1u; turn < 5_000 && b.SiloSave()!.Done.Length < Silo.Steps.Count; turn++)
        {
            Run(b, turn, turn, WorkWay.Safe, WorkWay.Safe);
        }

        // Asked for each turn by the server: until then the cell neither follows the ledger nor lets anybody fetch.
        Assert.Empty(b.OreLosses(b.Turn));
        Assert.Equal((0, hearsTheLedgerFirst ? 250 : 1_000), (b.OreOf(2), b.SiloOre));

        // A press before the ledger is heard goes by the old figure, and the ledger refuses it.
        Assert.Equal(hearsTheLedgerFirst ? BookOutcome.Booked : BookOutcome.Changed, Fetches(2));
        b.Tick(b.Turn + 1);
        world.Tell(b, b.Turn);
        if (!hearsTheLedgerFirst)
        {
            Assert.Equal((750, 0, 250), (b.OreOf(1), b.OreOf(2), b.SiloOre));
            Assert.Equal(BookOutcome.Booked, Fetches(2));
            b.Tick(b.Turn + 1);
            world.Tell(b, b.Turn);
        }

        Assert.Equal((750, 250, 0), (b.OreOf(1), b.OreOf(2), b.SiloOre));
        Assert.Equal((750, 250, 0), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2)), world.Ore(LedgerAccount.Thing(Silo.ThingId))));
        world.Holds();

        BookOutcome Fetches(int player)
        {
            var (booking, _) = b.TryFetchOre(player, OutpostWorld.By(), b.Turn);
            var outcome = world.Book.Book(OutpostWorld.ToTransfer(booking!));
            Assert.True(b.SettleFetch(booking!.Key, outcome, b.Turn));
            return outcome;
        }
    }
}
