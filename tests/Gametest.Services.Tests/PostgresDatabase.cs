using Gametest.Services.Economy;
using Npgsql;

namespace Gametest.Services.Tests;

/// <summary>A new, empty database for one test, dropped after it.</summary>
internal sealed class PostgresDatabase : IAsyncDisposable
{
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
    public NpgsqlDataSource OpenAnew() => NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(PostgresFactAttribute.ConnectionString) { Database = name, Pooling = true });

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
