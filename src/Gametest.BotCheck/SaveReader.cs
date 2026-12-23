using Gametest.Rules.BotCheck;
using Npgsql;

namespace Gametest.BotCheck;

/// <summary>Reads the saving service's <c>saved_players</c> table from PostgreSQL: how many players, by how many cell servers.</summary>
internal static class SaveReader
{
    public static async Task<SavedCounts> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT COUNT(*), COUNT(DISTINCT server) FROM saved_players", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new SavedCounts(checked((int)reader.GetInt64(0)), checked((int)reader.GetInt64(1)));
    }

    /// <summary>Every save with the cell server that sent it, its fencing number and when it was saved.</summary>
    public static async Task<IReadOnlyList<FencedRow>> FencedAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
        await using var command = dataSource.CreateCommand("SELECT server, fence, saved_at FROM saved_players WHERE server > 0");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<FencedRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new FencedRow(reader.GetInt32(0), reader.GetInt64(1), reader.GetFieldValue<DateTimeOffset>(2)));
        }

        return rows;
    }
}
