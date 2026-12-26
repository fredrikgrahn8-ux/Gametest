using System.Security.Cryptography;
using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Services.Saving;

namespace Gametest.Rules.Tests.Saving;

/// <summary>Who each window is, and what each player had, as the saving service keeps it from one evening to the next.</summary>
public class KnownPersonsTests
{
    private static readonly byte[] One = SHA256.HashData([1]);
    private static readonly byte[] Two = SHA256.HashData([2]);

    private readonly SavingModule saving = new(new MemorySaveStore());

    [Fact]
    public async Task APersonIsKeptAndGivenBack()
    {
        Assert.Equal(new RememberReply(3, true), await RememberAsync(One, 3));
        Assert.Equal(new RememberReply(1, true), await RememberAsync(Two, 1));

        Assert.Equal([(Convert.ToHexString(Two), 1), (Convert.ToHexString(One), 3)], await KeptAsync());
    }

    // The answer to the first was lost, and it is asked again.
    [Fact]
    public async Task TheSameTwiceIsKept()
    {
        Assert.True((await RememberAsync(One, 1)).Kept);
        Assert.True((await RememberAsync(One, 1)).Kept);

        Assert.Equal([(Convert.ToHexString(One), 1)], await KeptAsync());
    }

    [Fact]
    public async Task ANumberThatAnotherHasIsNotKept()
    {
        await RememberAsync(One, 1);

        Assert.Equal(new RememberReply(1, false), await RememberAsync(Two, 1));
        Assert.Equal([(Convert.ToHexString(One), 1)], await KeptAsync());
    }

    [Fact]
    public async Task AKeyThatHasAnotherNumberIsNotKept()
    {
        await RememberAsync(One, 1);

        Assert.Equal(new RememberReply(2, false), await RememberAsync(One, 2));
        Assert.Equal([(Convert.ToHexString(One), 1)], await KeptAsync());
    }

    // A window without a key has a saved row and no hash: its number is taken all the same.
    [Fact]
    public async Task TheHighestIsOfPersonsAndSaves()
    {
        Assert.Equal(0, (await PersonsAsync()).HighestPlayer);
        await RememberAsync(One, 3);
        Assert.Equal(3, (await PersonsAsync()).HighestPlayer);
        await SaveAsync(1, 6);
        Assert.Equal(6, (await PersonsAsync()).HighestPlayer);
        await RememberAsync(Two, 8);
        Assert.Equal(8, (await PersonsAsync()).HighestPlayer);
    }

    [Fact]
    public async Task PlayersAreLoadedWhicheverServerSavedThem()
    {
        await SaveAsync(1, 1, 4);
        await SaveAsync(2, 2);

        var reply = await LoadAsync(4, 2, 9);

        Assert.Equal([4, 2, 9], reply.Asked);
        Assert.Equal([2, 4], reply.Players.Select(p => p.Player.PlayerId));
        Assert.All(reply.Players, p => Assert.Equal((1025u, 7L), (p.Turn, p.Fence)));
    }

    [Fact]
    public async Task NoNumbersLoadsAll()
    {
        await SaveAsync(1, 1, 4);
        await SaveAsync(2, 2);

        var reply = await LoadAsync();

        Assert.Empty(reply.Asked);
        Assert.Equal([1, 2, 4], reply.Players.Select(p => p.Player.PlayerId));
    }

    [Fact]
    public async Task ABrokenAskGetsNoAnswer()
    {
        Assert.Null(await saving.AnswerSavingAsync(Subjects.SavingPersons, [0xC1], CancellationToken.None));
        Assert.Null(await saving.AnswerSavingAsync(Subjects.SavingRemember, Codec.EncodeInternal(new KnownPerson(One[1..], 1)), CancellationToken.None));
        Assert.Null(await saving.AnswerSavingAsync(Subjects.SavingLoadPlayers, Codec.EncodeInternal(new LoadPlayersRequest([0])), CancellationToken.None));
        Assert.Empty(await KeptAsync());
    }

    private async Task<TReply> AskAsync<TReply, TRequest>(string subject, TRequest request)
        where TReply : class, IInternalMessage
        where TRequest : class, IInternalMessage =>
        Codec.DecodeInternal<TReply>((await saving.AnswerSavingAsync(subject, Codec.EncodeInternal(request), CancellationToken.None))!);

    private Task<RememberReply> RememberAsync(byte[] hash, int playerId) =>
        AskAsync<RememberReply, KnownPerson>(Subjects.SavingRemember, new KnownPerson(hash, playerId));

    private Task<PersonsReply> PersonsAsync() => AskAsync<PersonsReply, PersonsRequest>(Subjects.SavingPersons, new PersonsRequest());

    private async Task<IEnumerable<(string Hash, int PlayerId)>> KeptAsync() =>
        (await PersonsAsync()).Persons.Select(p => (Convert.ToHexString(p.KeyHash), p.PlayerId));

    private Task<LoadPlayersReply> LoadAsync(params int[] playerIds) =>
        AskAsync<LoadPlayersReply, LoadPlayersRequest>(Subjects.SavingLoadPlayers, new LoadPlayersRequest(playerIds));

    private Task<SaveReply> SaveAsync(int server, params int[] playerIds) =>
        AskAsync<SaveReply, SaveRequest>(
            Subjects.SavingSave,
            new SaveRequest(server, 7, 1025, [.. playerIds.Select(id => new SavedPlayer(new HandOver(id, new State(1, 2, 3), 4), 0, -1, 0))]));
}
