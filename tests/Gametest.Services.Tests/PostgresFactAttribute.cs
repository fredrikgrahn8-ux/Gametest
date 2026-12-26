namespace Gametest.Services.Tests;

/// <summary>
/// A test against a real PostgreSQL, the one that the connection string in <see cref="Variable"/> names. With none it is
/// skipped, by name and with the reason, so that no one takes a run without a database for a run with one.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PostgresFactAttribute : FactAttribute
{
    /// <summary>The environment variable with the connection string of a user who may make and drop databases.</summary>
    public const string Variable = "GAMETEST_TEST_POSTGRES";

    /// <summary>Skips the test where no database is named.</summary>
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            Skip = $"DID NOT RUN: {Variable} names no PostgreSQL, so the ledger's own store is not tested here";
        }
    }

    /// <summary>The connection string; null or empty for none.</summary>
    public static string? ConnectionString => Environment.GetEnvironmentVariable(Variable);
}
