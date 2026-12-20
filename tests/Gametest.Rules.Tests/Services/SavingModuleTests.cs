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
}
