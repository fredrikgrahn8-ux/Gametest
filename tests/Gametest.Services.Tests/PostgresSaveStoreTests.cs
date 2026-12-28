using System.Security.Cryptography;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Services.Saving;

namespace Gametest.Services.Tests;

/// <summary>Who each window is, in a real PostgreSQL: that it answers as the store in memory does, and what only it can do wrong.</summary>
public class PostgresSaveStoreTests
{
    private static readonly byte[] One = SHA256.HashData([1]);
    private static readonly byte[] Two = SHA256.HashData([2]);

    [PostgresFact]
    public async Task ItKeepsPersonsAndFindsPlayersAsTheStoreInMemoryDoes()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var postgres = await PostgresSaveStore.ConnectAsync(database.Source, TextWriter.Null, CancellationToken.None);
        var memory = new MemorySaveStore();

        await SameAsync(async s => Told(await s.LoadPersonsAsync(CancellationToken.None)));
        foreach (var person in new KnownPerson[] { new(One, 3), new(One, 3), new(Two, 3), new(One, 1), new(Two, 1) })
        {
            await SameAsync(s => s.RememberAsync(person, CancellationToken.None));
            await SameAsync(async s => Told(await s.LoadPersonsAsync(CancellationToken.None)));
        }

        SavedRow[] rows = [new(4, 1, 7, 1025, 0, -1, 0, [4]), new(2, 2, 8, 1030, 1, 2, 3, [2]), new(9, 1, 7, 1025, -1, 0, 0, [9])];
        await SameAsync(s => s.SaveAsync(rows, CancellationToken.None));
        await SameAsync(async s => Told(await s.LoadPersonsAsync(CancellationToken.None)));
        foreach (var asked in new int[][] { [], [4, 2, 77], [77], [9] })
        {
            await SameAsync(async s => string.Join('\n', (await s.LoadPlayersAsync(asked, CancellationToken.None)).Select(r => $"{r with { State = [] }} {Convert.ToHexString(r.State)}")));
        }

        var last = await postgres.LoadPersonsAsync(CancellationToken.None);
        Assert.Equal((2, 9), (last.Persons.Length, last.HighestPlayer));

        async Task SameAsync<T>(Func<ISaveStore, Task<T>> ask) => Assert.Equal(await ask(memory), await ask(postgres));
    }

    // The same window's question comes again before the first is answered, and another's with the same number.
    [PostgresFact]
    public async Task OfManyAtOnceWithOneNumberOnePersonIsKept()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var store = await PostgresSaveStore.ConnectAsync(database.Source, TextWriter.Null, CancellationToken.None);

        var kept = await Task.WhenAll(Enumerable.Range(0, 16).Select(i => Task.Run(async () => (Which: i % 2, Kept: await store.RememberAsync(new KnownPerson(i % 2 == 0 ? One : Two, 1), CancellationToken.None)))));

        var person = Assert.Single((await store.LoadPersonsAsync(CancellationToken.None)).Persons);
        var won = person.KeyHash.SequenceEqual(One) ? 0 : 1;
        Assert.All(kept, k => Assert.Equal(k.Which == won, k.Kept));
    }

    private static string Told(PersonsReply reply) =>
        $"{reply.HighestPlayer}: {string.Join(", ", reply.Persons.Select(p => $"{p.PlayerId} {Convert.ToHexString(p.KeyHash)}"))}";
}
