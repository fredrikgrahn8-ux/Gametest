using Gametest.Rules.BotCheck;
using Npgsql;

namespace Gametest.BotCheck;

/// <summary>Reads the registry's ownership history from PostgreSQL, in <c>seq</c> order.</summary>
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
}
