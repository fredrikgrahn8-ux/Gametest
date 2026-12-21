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
        await using (var command = new NpgsqlCommand("SELECT key, from_account, to_account, amount, asset FROM ledger_transfers", connection, transaction))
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

        await transaction.CommitAsync(cancellationToken);
        return LedgerCounts.Count(entries, transfers, balances, duplicates, refused);
    }
}
