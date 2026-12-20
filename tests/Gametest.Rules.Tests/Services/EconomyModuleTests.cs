using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Services.Economy;

namespace Gametest.Rules.Tests.Services;

public class EconomyModuleTests
{
    private static BookRequest Grant(string key, long amount = 10) => new(key, "source:trial-grant", "player:1", amount, "grant");

    private static async Task<BookReply> BookAsync(EconomyModule module, BookRequest request) =>
        Codec.DecodeInternal<BookReply>((await module.AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(request), CancellationToken.None))!);

    [Fact]
    public async Task ABookRequestAnswersTheOutcomeUnderItsKey()
    {
        var module = new EconomyModule(new MemoryLedgerStore());

        Assert.Equal(new BookReply("a", (byte)BookOutcome.Booked), await BookAsync(module, Grant("a")));
        Assert.Equal(new BookReply("a", (byte)BookOutcome.Duplicate), await BookAsync(module, Grant("a")));
        Assert.Equal(new BookReply("b", (byte)BookOutcome.UnknownAccount), await BookAsync(module, new BookRequest("b", "source:free-money", "player:1", 1, "")));
        Assert.Equal(new BookReply("c", (byte)BookOutcome.Lacking), await BookAsync(module, new BookRequest("c", "player:1", "sink:trial-upkeep", 11, "")));
    }

    [Fact]
    public async Task AGarbagePayloadAnswersNothing()
    {
        var module = new EconomyModule(new MemoryLedgerStore());

        Assert.Null(await module.AnswerLedgerAsync(Subjects.EconomyBook, [1, 2, 3], CancellationToken.None));
        Assert.Null(await module.AnswerLedgerAsync(Subjects.EconomySum, [1, 2, 3], CancellationToken.None));
        Assert.Null(await module.AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(new BookRequest("", "a", "b", 1, "")), CancellationToken.None));
        Assert.Null(await module.AnswerLedgerAsync("service.economy.other", Codec.EncodeInternal(Grant("a")), CancellationToken.None));
    }

    [Fact]
    public async Task ALedgerSumRequestAnswersTheSum()
    {
        var module = new EconomyModule(new MemoryLedgerStore());
        await BookAsync(module, Grant("a"));
        await BookAsync(module, new BookRequest("b", "player:1", "sink:trial-upkeep", 4, ""));

        var reply = Codec.DecodeInternal<LedgerSumReply>((await module.AnswerLedgerAsync(Subjects.EconomySum, Codec.EncodeInternal(new LedgerSumRequest()), CancellationToken.None))!);

        Assert.Equal(new LedgerSumReply(6, 10, 4, 2), reply);
    }

    [Fact]
    public async Task TheMemoryStoreBooksOnceWhenTheSameKeyArrivesTogether()
    {
        var store = new MemoryLedgerStore();

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            Task.Run(() => store.BookAsync(new Transfer("k", "source:trial-grant", "player:1", 5, ""), CancellationToken.None))));

        Assert.Single(outcomes, o => o == BookOutcome.Booked);
        Assert.Equal(19, outcomes.Count(o => o == BookOutcome.Duplicate));
        Assert.True((await store.SumAsync(CancellationToken.None)).Holds);
    }
}
