using Gametest.Rules.Protocol;

namespace Gametest.Rules.Saving;

/// <summary>The saved players in memory, over <see cref="SaveBook"/>: for tests and for a service host with no PostgreSQL.</summary>
public sealed class MemorySaveStore : ISaveStore
{
    private readonly object gate = new();
    private readonly SaveBook book = new();
    private readonly SortedDictionary<int, KnownPerson> persons = [];

    public Task<SaveCounts> SaveAsync(IReadOnlyList<SavedRow> rows, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Save(rows));
        }
    }

    public Task<IReadOnlyList<SavedRow>> LoadAsync(int server, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Load(server));
        }
    }

    public Task<(SaveCounts Counts, bool ThingWritten)> SaveAsync(IReadOnlyList<SavedRow> rows, SavedThing? thing, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var counts = book.Save(rows);
            return Task.FromResult((counts, thing is not null && book.SaveThing(thing)));
        }
    }

    public Task<bool> SaveThingAsync(SavedThing row, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.SaveThing(row));
        }
    }

    public Task<IReadOnlyList<SavedThing>> LoadThingsAsync(int server, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.LoadThings(server));
        }
    }

    public Task<SavedThing?> LoadThingAsync(int thingId, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.LoadThing(thingId));
        }
    }

    public Task<PersonsReply> LoadPersonsAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var highest = persons.Keys.Concat(book.LoadPlayers([]).Select(r => r.PlayerId)).DefaultIfEmpty().Max();
            return Task.FromResult(new PersonsReply([.. persons.Values], highest));
        }
    }

    public Task<bool> RememberAsync(KnownPerson person, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(person);
        lock (gate)
        {
            var same = persons.Values.FirstOrDefault(p => p.PlayerId == person.PlayerId || p.KeyHash.AsSpan().SequenceEqual(person.KeyHash));
            if (same is null)
            {
                persons.Add(person.PlayerId, person);
                return Task.FromResult(true);
            }

            return Task.FromResult(same.PlayerId == person.PlayerId && same.KeyHash.AsSpan().SequenceEqual(person.KeyHash));
        }
    }

    public Task<IReadOnlyList<SavedRow>> LoadPlayersAsync(IReadOnlyList<int> playerIds, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.LoadPlayers(playerIds));
        }
    }
}
