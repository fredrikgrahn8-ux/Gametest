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
}
