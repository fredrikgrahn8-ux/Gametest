using Gametest.Services.Economy;
using Npgsql;

namespace Gametest.Services.Tests;

/// <summary>A new, empty database for one test, dropped after it.</summary>
internal sealed class PostgresDatabase : IAsyncDisposable
{
    /// <summary>
    /// The most connections a test takes at once; what more it asks for waits for one of them. A PostgreSQL as it is delivered
    /// takes 100 in all, and the driver would give each test that many. The classes with a database run side by side, and four
    /// of them take all they get: 64 together, with room for the others.
    /// </summary>
    private const int MostConnections = 16;

    /// <summary>Seconds that one waits for a connection: long enough for bookings that lock each other to be told of as just that.</summary>
    private const int MostWaited = 60;

    private readonly string name = $"ledger_test_{Guid.NewGuid():N}";

    private PostgresDatabase()
    {
        Source = OpenAnew();
    }

    public NpgsqlDataSource Source { get; }

    public static async Task<PostgresDatabase> NewAsync()
    {
        var database = new PostgresDatabase();
        await AdministerAsync($"CREATE DATABASE {database.name}");
        return database;
    }

    /// <summary>Connections of its own to it, as the programs of another evening have.</summary>
    public NpgsqlDataSource OpenAnew() => NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(PostgresFactAttribute.ConnectionString) { Database = name, Pooling = true, MaxPoolSize = MostConnections, Timeout = MostWaited });

    /// <summary>The ledger in it, as the service host opens it at start.</summary>
    public Task<PostgresLedgerStore> LedgerAsync() => PostgresLedgerStore.ConnectAsync(Source, TextWriter.Null, CancellationToken.None);

    /// <summary>What a query of one column gives, each as text.</summary>
    public async Task<IReadOnlyList<string>> TextsAsync(string query)
    {
        await using var command = Source.CreateCommand(query);
        await using var reader = await command.ExecuteReaderAsync();
        List<string> texts = [];
        while (await reader.ReadAsync())
        {
            texts.Add(reader.GetString(0));
        }

        return texts;
    }

    public async ValueTask DisposeAsync()
    {
        await Source.DisposeAsync();
        await AdministerAsync($"DROP DATABASE {name} WITH (FORCE)");
    }

    private static async Task AdministerAsync(string statement)
    {
        await using var source = NpgsqlDataSource.Create(PostgresFactAttribute.ConnectionString!);
        await using var command = source.CreateCommand(statement);
        await command.ExecuteNonQueryAsync();
    }
}
