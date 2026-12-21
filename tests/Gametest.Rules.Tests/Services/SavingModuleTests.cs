using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Services.Saving;

namespace Gametest.Rules.Tests.Services;

public class SavingModuleTests
{
    private const string Responsibility = "The only one that writes state and condition to storage";

    private static HandOver Hand(int id, int[]? carried = null) =>
        new(id, new State(1, 2, 3), 4, Carried: carried);

    private static SavedPlayer Player(int id, int level, int[]? carried = null) => new(Hand(id, carried), level, -1, 0);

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

    [Fact]
    public async Task ASaveIsAnsweredWithItsCounts()
    {
        var module = new SavingModule(new MemorySaveStore());

        var reply = await SaveAsync(module, new SaveRequest(1, 7, 1025, [Player(7, 0, [3]), Player(8, 0)]));

        Assert.Equal(new SaveReply(1025, 2, 0), reply);
    }

    [Fact]
    public async Task ALoadGivesBackWhatWasSaved()
    {
        var module = new SavingModule(new MemorySaveStore());
        await SaveAsync(module, new SaveRequest(1, 7, 1025, [Player(7, 0, [3]), Player(8, 2)]));

        var reply = await LoadAsync(module, 1);

        Assert.NotNull(reply);
        Assert.Equal(1, reply.Server);
        Assert.Equal(2, reply.Players.Length);
        Assert.Equal(Hand(7, [3]), reply.Players[0].Player);
        Assert.Equal(Hand(8), reply.Players[1].Player);
        Assert.All(reply.Players, p =>
        {
            Assert.Equal(1025u, p.Turn);
            Assert.Equal(7, p.Fence);
        });
        Assert.Equal(0, reply.Players[0].CellLevel);
        Assert.Equal(2, reply.Players[1].CellLevel);
    }

    [Fact]
    public async Task AnOlderSaveIsKept()
    {
        var module = new SavingModule(new MemorySaveStore());
        await SaveAsync(module, new SaveRequest(1, 7, 1025, [Player(7, 0), Player(8, 0)]));

        var reply = await SaveAsync(module, new SaveRequest(2, 9, 1000, [Player(7, 0)]));

        Assert.Equal(new SaveReply(1000, 0, 1), reply);
        Assert.Empty((await LoadAsync(module, 2))!.Players);
    }

    [Fact]
    public async Task ABrokenRequestGetsNoAnswer()
    {
        var module = new SavingModule(new MemorySaveStore());

        Assert.Null(await module.AnswerSavingAsync(Subjects.SavingSave, [0xC1], CancellationToken.None));
        Assert.Null(await module.AnswerSavingAsync(Subjects.SavingLoad, [0xC1], CancellationToken.None));
        Assert.Null(await SaveAsync(module, new SaveRequest(0, 7, 1, [Player(7, 0)])));
        Assert.Null(await LoadAsync(module, 0));
        Assert.Null(await module.AnswerSavingAsync("service.saving.other", Codec.EncodeInternal(new LoadRequest(1)), CancellationToken.None));
    }

    [Fact]
    public async Task AStoredStateThatDoesNotReadIsLeftOut()
    {
        var store = new MemorySaveStore();
        await store.SaveAsync([new SavedRow(7, 1, 7, 1025, 0, -1, 0, [0xC1])], CancellationToken.None);
        var module = new SavingModule(store);

        var reply = await LoadAsync(module, 1);

        Assert.NotNull(reply);
        Assert.Equal(1, reply.Server);
        Assert.Empty(reply.Players);
    }

    private static SavedSilo Silo(int ore = 900) => new([0, 1], ore, 0, 80, 20, true, 0, [4], [100], [false]);

    [Fact]
    public async Task ASiloIsSavedAndLoadedWithThePlayers()
    {
        var module = new SavingModule(new MemorySaveStore());
        var silo = Silo();
        await SaveAsync(module, new SaveRequest(1, 7, 1025, [Player(7, 0)], silo));

        var reply = await LoadAsync(module, 1);

        Assert.NotNull(reply);
        Assert.Single(reply.Players);
        Assert.NotNull(reply.Silo);
        Assert.Equal(silo.Done, reply.Silo.Done);
        Assert.Equal((900, 0, 80, 20, true), (reply.Silo.Ore, reply.Silo.LockNow, reply.Silo.LockMax, reply.Silo.LockLowered, reply.Silo.LockBroke));
        Assert.Equal(silo.Holders, reply.Silo.Holders);
        Assert.Null((await LoadAsync(module, 2))!.Silo);
    }

    [Fact]
    public async Task ASiloOfANewerTurnWinsAndAnOlderIsKept()
    {
        var module = new SavingModule(new MemorySaveStore());
        await SaveAsync(module, new SaveRequest(1, 7, 1025, [], Silo(900)));
        await SaveAsync(module, new SaveRequest(1, 7, 1075, [], Silo(800)));
        await SaveAsync(module, new SaveRequest(1, 7, 1050, [], Silo(850)));

        Assert.Equal(800, (await LoadAsync(module, 1))!.Silo!.Ore);
    }

    [Fact]
    public async Task ALoadOfAServerWithoutASiloAnswersNone()
    {
        var module = new SavingModule(new MemorySaveStore());
        await SaveAsync(module, new SaveRequest(1, 7, 1025, [Player(7, 0)]));

        var reply = await LoadAsync(module, 1);

        Assert.Single(reply!.Players);
        Assert.Null(reply.Silo);
    }

    [Fact]
    public async Task AStoredSiloThatDoesNotReadIsLeftOut()
    {
        var store = new MemorySaveStore();
        await store.SaveAsync([new SavedRow(7, 1, 7, 1025, 0, -1, 0, Codec.EncodeInternal(Hand(7)))], CancellationToken.None);
        await store.SaveThingAsync(new SavedThing(Gametest.Logic.Work.Silo.ThingId, 1, 7, 1025, [0xC1]), CancellationToken.None);
        var module = new SavingModule(store);

        var reply = await LoadAsync(module, 1);

        Assert.Single(reply!.Players);
        Assert.Null(reply.Silo);
    }

    [Fact]
    public async Task AStoredSiloThatIsNotValidIsLeftOut()
    {
        var store = new MemorySaveStore();
        await store.SaveThingAsync(new SavedThing(Gametest.Logic.Work.Silo.ThingId, 1, 7, 1025, Codec.EncodeInternal(Silo(1001))), CancellationToken.None);

        Assert.Null((await LoadAsync(new SavingModule(store), 1))!.Silo);
    }

    [Fact]
    public async Task APlayerSaveSurvivesASiloThatDoesNotFitAndIsLogged()
    {
        using var log = new StringWriter();
        var store = new MemorySaveStore();
        var module = new SavingModule(store, log);

        var reply = await SaveAsync(module, new SaveRequest(3, 9, 1025, [Player(7, 0)], Silo(1001)));

        Assert.Equal(new SaveReply(1025, 1, 0), reply);
        Assert.Single((await LoadAsync(module, 3))!.Players);
        Assert.Empty(await store.LoadThingsAsync(3, CancellationToken.None));
        Assert.Equal(["saving: a silo from cell server 3 does not fit; not kept"], log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task TheCombinedSaveWritesPlayersAndThingAndKeepsAnOlderThing()
    {
        var store = new MemorySaveStore();
        var row = new SavedRow(7, 1, 7, 1025, 0, -1, 0, Codec.EncodeInternal(Hand(7)));
        var thing = new SavedThing(Gametest.Logic.Work.Silo.ThingId, 1, 7, 1025, [1]);

        var first = await store.SaveAsync([row], thing, CancellationToken.None);
        var older = await store.SaveAsync([row with { Turn = 1000 }], thing with { Turn = 1000, State = [2] }, CancellationToken.None);

        Assert.Equal((new SaveCounts(1, 0), true), first);
        Assert.Equal((new SaveCounts(0, 1), false), older);
        Assert.Equal(new byte[] { 1 }, Assert.Single(await store.LoadThingsAsync(1, CancellationToken.None)).State);
        Assert.Equal((new SaveCounts(1, 0), false), await store.SaveAsync([row], null, CancellationToken.None));
    }

    [Fact]
    public async Task ASiloFromAReplacedInstanceIsNotWritten()
    {
        var store = new MemorySaveStore();
        var module = new SavingModule(store);
        module.Fences.Take(new PartitionMap(1, [], 1, [new ServerFence(1, 5, 5, true)]));

        var reply = await SaveAsync(module, new SaveRequest(1, 5, 1025, [], Silo()));

        Assert.True(reply!.Fenced);
        Assert.Empty(await store.LoadThingsAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task ASiloIsKeyedByTheThingAndNamesServerFenceAndTurn()
    {
        var store = new MemorySaveStore();
        var module = new SavingModule(store);
        await SaveAsync(module, new SaveRequest(3, 9, 1025, [], Silo()));

        var row = Assert.Single(await store.LoadThingsAsync(3, CancellationToken.None));

        Assert.Equal((Gametest.Logic.Work.Silo.ThingId, 3, 9L, 1025u), (row.ThingId, row.Server, row.Fence, row.Turn));
    }

    [Fact]
    public void HelloIsStillAnswered()
    {
        var module = new SavingModule(new MemorySaveStore());

        var reply = module.Answer(Codec.EncodeInternal(new HelloRequest("test")));

        Assert.Equal(new HelloReply("saving", Responsibility), Codec.DecodeInternal<HelloReply>(reply!));
    }
    [Fact]
    public async Task ASaveFromAReplacedInstanceIsNotWritten()
    {
        using var log = new StringWriter();
        var module = new SavingModule(new MemorySaveStore(), log);
        module.Fences.Take(new PartitionMap(1, [], 1, [new ServerFence(1, 5, 5, true)]));

        var reply = await SaveAsync(module, new SaveRequest(1, 5, 1025, [Player(7, 0)]));

        Assert.Equal(new SaveReply(1025, 0, 0, true), reply);
        Assert.Empty((await LoadAsync(module, 1))!.Players);
        Assert.Equal(["saving: refused a save of cell server 1: fencing number 5 is old"], log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task ASaveFromTheRunningInstanceIsWritten()
    {
        var module = new SavingModule(new MemorySaveStore());
        module.Fences.Take(new PartitionMap(1, [], 1, [new ServerFence(1, 5, 9, false)]));

        var reply = await SaveAsync(module, new SaveRequest(1, 9, 1025, [Player(7, 0)]));

        Assert.Equal(new SaveReply(1025, 1, 0, false), reply);
    }

    private static Task<LoadThingReply?> LoadThingAsync(SavingModule module, int thingId) =>
        AskAsync<LoadThingReply>(module, Subjects.SavingLoadThing, Codec.EncodeInternal(new LoadThingRequest(thingId)));

    [Fact]
    public async Task ALoadThingAnswersTheSilosRow()
    {
        var module = new SavingModule(new MemorySaveStore());
        var silo = Silo(700);
        await SaveAsync(module, new SaveRequest(2, 7, 1025, [], silo));

        var reply = await LoadThingAsync(module, Gametest.Logic.Work.Silo.ThingId);

        Assert.NotNull(reply);
        Assert.Equal((Gametest.Logic.Work.Silo.ThingId, 2), (reply.ThingId, reply.Server));
        Assert.Equal(silo.Done, reply.Silo!.Done);
        Assert.Equal(700, reply.Silo.Ore);
    }

    [Fact]
    public async Task ALoadThingWithoutARowAnswersNoSilo()
    {
        var module = new SavingModule(new MemorySaveStore());

        var reply = await LoadThingAsync(module, Gametest.Logic.Work.Silo.ThingId);

        Assert.Equal(new LoadThingReply(Gametest.Logic.Work.Silo.ThingId, 0), reply);
    }

    [Fact]
    public async Task ALoadThingWhoseRowDoesNotDecodeAnswersNoSilo()
    {
        var store = new MemorySaveStore();
        await store.SaveThingAsync(new SavedThing(Gametest.Logic.Work.Silo.ThingId, 1, 7, 1025, [0xC1]), CancellationToken.None);

        var reply = await LoadThingAsync(new SavingModule(store), Gametest.Logic.Work.Silo.ThingId);

        Assert.Equal((Gametest.Logic.Work.Silo.ThingId, 1), (reply!.ThingId, reply.Server));
        Assert.Null(reply.Silo);
    }
}
