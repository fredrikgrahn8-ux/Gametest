using System.Data;
using Gametest.Rules.BotCheck;
using Npgsql;

namespace Gametest.BotCheck;

/// <summary>
/// Reads the economy service's ledger tables from PostgreSQL, in one <c>REPEATABLE READ</c> transaction. The things'
/// figures come from the same rows: the holders of each thing asset with their accounts from <c>ledger_balances</c>, the
/// things made and the booked pick, give and drop keys from <c>ledger_transfers</c> (see <see cref="LedgerCounts"/>).
/// </summary>
internal static class LedgerReader
{
    private const short DuplicateOutcome = 1;

    public static async Task<LedgerCounts> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);

        var transfers = new List<LedgerTransferRow>();
        await using (var command = new NpgsqlCommand("SELECT key, from_account, to_account, amount, asset FROM ledger_transfers UNION ALL SELECT transfer_key, from_account, to_account, amount, asset FROM ledger_legs", connection, transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                transfers.Add(new LedgerTransferRow(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3), reader.GetString(4)));
            }
        }

        var balances = new List<LedgerBalanceRow>();
        await using (var command = new NpgsqlCommand("SELECT account, balance, asset FROM ledger_balances", connection, transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                balances.Add(new LedgerBalanceRow(reader.GetString(0), reader.GetInt64(1), reader.GetString(2)));
            }
        }

        var entries = new List<LedgerEntryRow>();
        await using (var command = new NpgsqlCommand("SELECT transfer_key, account, amount, asset FROM ledger_entries ORDER BY id", connection, transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                entries.Add(new LedgerEntryRow(reader.GetString(0), reader.GetString(1), reader.GetInt64(2), reader.GetString(3)));
            }
        }

        long duplicates;
        long refused;
        await using (var command = new NpgsqlCommand(
            "SELECT count(*) FILTER (WHERE outcome = @duplicate), count(*) FILTER (WHERE outcome <> @duplicate) FROM ledger_rejected WHERE asset = 'cells'", connection, transaction))
        {
            command.Parameters.AddWithValue("duplicate", DuplicateOutcome);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            duplicates = reader.GetInt64(0);
            refused = reader.GetInt64(1);
        }

        long dealsRefused;
        await using (var command = new NpgsqlCommand(
            "SELECT count(*) FROM ledger_rejected WHERE outcome <> @duplicate AND key LIKE ANY (@deals)", connection, transaction))
        {
            // A deal is refused under its first leg's asset, which is ore or a thing, never cells.
            command.Parameters.AddWithValue("duplicate", DuplicateOutcome);
            command.Parameters.AddWithValue("deals", LedgerCounts.DealPrefixes.Select(p => p + "%").ToArray());
            dealsRefused = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture);
        }

        await transaction.CommitAsync(cancellationToken);
        return LedgerCounts.Count(entries, transfers, balances, duplicates, refused) with { DealsRefused = dealsRefused };
    }

    /// <summary>
    /// The bookings and refusals a cell server sent with its fencing number (<c>server</c> above 0): from
    /// <c>ledger_transfers</c> (<c>booked_at</c>) and <c>ledger_rejected</c> (<c>at</c>), in one <c>REPEATABLE READ</c>
    /// transaction.
    /// </summary>
    public static async Task<(IReadOnlyList<FencedRow> Booked, IReadOnlyList<FencedRow> Refused)> FencedAsync(
        string connectionString, CancellationToken cancellationToken)
    {
        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var booked = await FencedRowsAsync(
            "SELECT server, fence, booked_at FROM ledger_transfers WHERE server > 0", connection, transaction, cancellationToken);
        var refused = await FencedRowsAsync(
            "SELECT server, fence, at FROM ledger_rejected WHERE server > 0", connection, transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (booked, refused);
    }

    private static async Task<List<FencedRow>> FencedRowsAsync(
        string sql, NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var rows = new List<FencedRow>();
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new FencedRow(reader.GetInt32(0), reader.GetInt64(1), reader.GetFieldValue<DateTimeOffset>(2)));
        }

        return rows;
    }
}
