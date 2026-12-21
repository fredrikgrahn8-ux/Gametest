using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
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
}
