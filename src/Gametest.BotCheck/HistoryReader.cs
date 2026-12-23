using Gametest.Rules.BotCheck;
using Npgsql;

namespace Gametest.BotCheck;

/// <summary>Reads the registry's ownership history from PostgreSQL, in <c>seq</c> order, and a cell server's registered fencing number.</summary>
internal static class HistoryReader
{
    public static async Task<IReadOnlyList<HistoryRow>> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
        await using var command = dataSource.CreateCommand(
            "SELECT seq, server, players, fence, current_fence, written_at, replaced FROM owned_history ORDER BY seq");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<HistoryRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new HistoryRow(
                reader.GetInt64(0),
                reader.GetInt32(1),
                reader.GetFieldValue<int[]>(2),
                reader.GetInt64(3),
                reader.GetInt64(4),
                reader.GetFieldValue<DateTimeOffset>(5),
                reader.GetBoolean(6)));
        }

        return rows;
    }

    /// <summary>The fencing number a cell server is registered with now (the registry's <c>servers.registered</c>), or null when it has none.</summary>
    public static async Task<long?> RegisteredAsync(string connectionString, int server, CancellationToken cancellationToken)
    {
        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
        await using var command = dataSource.CreateCommand("SELECT registered FROM servers WHERE server = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = server });
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is long registered ? registered : null;
    }
}
