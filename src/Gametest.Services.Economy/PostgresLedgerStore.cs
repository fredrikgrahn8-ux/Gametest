using System.Diagnostics;
using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Npgsql;

namespace Gametest.Services.Economy;

/// <summary>
/// The ledger in PostgreSQL: four tables dropped and made again at start, and one transaction per booking. The order is
/// that of <see cref="LedgerBook.Book"/>: <see cref="Transfer.Check"/> first, then the key, then the balance of a holder.
/// A refusal is rolled back, and one row in <c>ledger_rejected</c> is written after it.
/// </summary>
public sealed class PostgresLedgerStore : ILedgerStore
{
    /// <summary>How long the service host waits for PostgreSQL at start, trying once a second.</summary>
    public static readonly TimeSpan WaitAtStart = TimeSpan.FromSeconds(30);

    private const string Schema = """
        DROP TABLE IF EXISTS ledger_rejected, ledger_entries, ledger_balances, ledger_transfers;
        CREATE TABLE ledger_transfers (key text PRIMARY KEY, from_account text, to_account text, amount bigint CHECK (amount > 0), reason text, booked_at timestamptz);
        CREATE TABLE ledger_entries (id bigserial PRIMARY KEY, transfer_key text NOT NULL REFERENCES ledger_transfers (key), account text NOT NULL, amount bigint NOT NULL);
        CREATE TABLE ledger_balances (account text PRIMARY KEY, balance bigint NOT NULL);
        CREATE TABLE ledger_rejected (id bigserial PRIMARY KEY, key text NOT NULL, outcome smallint NOT NULL, at timestamptz NOT NULL);
        """;

    private const string InsertTransfer =
        "INSERT INTO ledger_transfers (key, from_account, to_account, amount, reason, booked_at) VALUES ($1, $2, $3, $4, $5, now()) ON CONFLICT DO NOTHING";

    // Both accounts get a row, in name order, then both rows are locked in name order: two opposite transfers never wait on each other in a circle.
    private const string EnsureBalances =
        "INSERT INTO ledger_balances (account, balance) SELECT a, 0 FROM unnest($1::text[]) AS t(a) ORDER BY a ON CONFLICT DO NOTHING";

    private const string LockBalances =
        "SELECT account, balance FROM ledger_balances WHERE account = ANY($1::text[]) ORDER BY account FOR UPDATE";

    private const string AddToBalance = "UPDATE ledger_balances SET balance = balance + $2 WHERE account = $1";

    private const string InsertEntry = "INSERT INTO ledger_entries (transfer_key, account, amount) VALUES ($1, $2, $3)";

    private const string InsertRejected = "INSERT INTO ledger_rejected (key, outcome, at) VALUES ($1, $2, now())";

    private const string SumQuery = """
        SELECT
          (SELECT COALESCE(SUM(balance), 0)::bigint FROM ledger_balances WHERE account LIKE 'player:%'),
          (SELECT COALESCE(SUM(amount), 0)::bigint FROM ledger_transfers WHERE from_account LIKE 'source:%'),
          (SELECT COALESCE(SUM(amount), 0)::bigint FROM ledger_transfers WHERE to_account LIKE 'sink:%'),
          (SELECT COUNT(*) FROM ledger_transfers)
        """;

    private readonly NpgsqlDataSource dataSource;

    private PostgresLedgerStore(NpgsqlDataSource dataSource) => this.dataSource = dataSource;

    /// <summary>
    /// Connects, and drops and makes the tables, trying once a second for <see cref="WaitAtStart"/> and saying
    /// <c>waiting for PostgreSQL</c> once. The last failure is thrown.
    /// </summary>
    public static async Task<PostgresLedgerStore> ConnectAsync(NpgsqlDataSource dataSource, TextWriter log, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(log);
        var waited = Stopwatch.StartNew();
        var said = false;
        while (true)
        {
            try
            {
                var command = dataSource.CreateCommand(Schema);
                await using (command.ConfigureAwait(false))
                {
                    await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                return new PostgresLedgerStore(dataSource);
            }
            catch (NpgsqlException) when (waited.Elapsed < WaitAtStart && !cancellationToken.IsCancellationRequested)
            {
                if (!said)
                {
                    await log.WriteLineAsync("waiting for PostgreSQL").ConfigureAwait(false);
                    said = true;
                }

                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public async Task<BookOutcome> BookAsync(Transfer transfer, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        var outcome = Transfer.Check(transfer);
        if (outcome == BookOutcome.Booked)
        {
            outcome = await TryBookAsync(transfer, cancellationToken).ConfigureAwait(false);
        }

        if (outcome != BookOutcome.Booked)
        {
            await RejectAsync(transfer.Key ?? string.Empty, outcome, cancellationToken).ConfigureAwait(false);
        }

        return outcome;
    }

    public async Task<LedgerSum> SumAsync(CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(SumQuery);
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
                return new LedgerSum(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3));
            }
        }
    }

    private async Task<BookOutcome> TryBookAsync(Transfer t, CancellationToken cancellationToken)
    {
        _ = LedgerAccount.TryParse(t.From, out var from);
        var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var inserted = await RunAsync(connection, transaction, InsertTransfer, cancellationToken, t.Key, t.From, t.To, t.Amount, t.Reason).ConfigureAwait(false);
                if (inserted == 0)
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return BookOutcome.Duplicate;
                }

                var accounts = new[] { t.From, t.To }.Order(StringComparer.Ordinal).ToArray();
                await RunAsync(connection, transaction, EnsureBalances, cancellationToken, new object[] { accounts }).ConfigureAwait(false);
                var fromBalance = await LockAsync(connection, transaction, t.From, accounts, cancellationToken).ConfigureAwait(false);
                if (from.Kind == AccountKind.Holder && fromBalance < t.Amount)
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return BookOutcome.Lacking;
                }

                await RunAsync(connection, transaction, InsertEntry, cancellationToken, t.Key, t.From, -t.Amount).ConfigureAwait(false);
                await RunAsync(connection, transaction, InsertEntry, cancellationToken, t.Key, t.To, t.Amount).ConfigureAwait(false);
                await RunAsync(connection, transaction, AddToBalance, cancellationToken, t.From, -t.Amount).ConfigureAwait(false);
                await RunAsync(connection, transaction, AddToBalance, cancellationToken, t.To, t.Amount).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return BookOutcome.Booked;
            }
        }
    }

    private static async Task<long> LockAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string from, string[] accounts, CancellationToken cancellationToken)
    {
        var command = new NpgsqlCommand(LockBalances, connection, transaction) { Parameters = { new() { Value = accounts } } };
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                var balance = 0L;
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (reader.GetString(0) == from)
                    {
                        balance = reader.GetInt64(1);
                    }
                }

                return balance;
            }
        }
    }

    private async Task RejectAsync(string key, BookOutcome outcome, CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(InsertRejected);
        await using (command.ConfigureAwait(false))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = key.Length > 96 ? key[..96] : key });
            command.Parameters.Add(new NpgsqlParameter { Value = (short)outcome });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<int> RunAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, CancellationToken cancellationToken, params object[] values)
    {
        var command = new NpgsqlCommand(sql, connection, transaction);
        await using (command.ConfigureAwait(false))
        {
            foreach (var value in values)
            {
                command.Parameters.Add(new NpgsqlParameter { Value = value });
            }

            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
