using System.Globalization;
using Gametest.BotCheck;
using Gametest.Rules.BotCheck;
using Npgsql;

// dotnet Gametest.BotCheck.dll --registry <connection string> --bots <report path> --cell-moves <n> [--floors <path>]
//
// Reads the ownership history, the bots' records and the floors, and prints the verdict. Exits 0 when green, 1 when
// red, and 2 when its inputs could not be read, which is red too. What needs no database is in Verdict and
// OwnershipCounts, in the rule library, and tested there.
var options = new Dictionary<string, string>(StringComparer.Ordinal);
for (var i = 0; i + 1 < args.Length; i += 2)
{
    options[args[i]] = args[i + 1];
}

if (!options.TryGetValue("--registry", out var registry) || registry.Length == 0
    || !options.TryGetValue("--bots", out var botsPath) || botsPath.Length == 0
    || !options.TryGetValue("--cell-moves", out var movesText) || !int.TryParse(movesText, NumberStyles.None, CultureInfo.InvariantCulture, out var cellMoves))
{
    await Console.Error.WriteLineAsync("usage: Gametest.BotCheck --registry <connection string> --bots <report path> --cell-moves <n> [--floors <path>]");
    return 2;
}

Floors? floors;
List<BotRecord> bots;
IReadOnlyList<HistoryRow> history;
LedgerCounts ledger;
SavedCounts saved;
var floorsPath = options.GetValueOrDefault("--floors");
try
{
    floors = Verdict.ParseFloors(floorsPath is not null && File.Exists(floorsPath) ? await File.ReadAllTextAsync(floorsPath) : null);
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
{
    return await CouldNotRead($"the floors in {floorsPath}", e);
}

try
{
    bots = [.. (await File.ReadAllLinesAsync(botsPath)).Where(l => l.Length > 0).Select(BotTally.ParseLine)];
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
{
    return await CouldNotRead($"the bots' records in {botsPath}", e);
}

try
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    history = await HistoryReader.ReadAsync(registry, timeout.Token);
}
catch (Exception e) when (e is NpgsqlException or ArgumentException or OperationCanceledException or InvalidCastException)
{
    return await CouldNotRead("the ownership history in PostgreSQL", e);
}

try
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    ledger = await LedgerReader.ReadAsync(registry, timeout.Token);
}
catch (Exception e) when (e is NpgsqlException or ArgumentException or OperationCanceledException or InvalidCastException)
{
    return await CouldNotRead("the ledger in PostgreSQL", e);
}

try
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    saved = await SaveReader.ReadAsync(registry, timeout.Token);
}
catch (Exception e) when (e is NpgsqlException or ArgumentException or OperationCanceledException or InvalidCastException or OverflowException)
{
    return await CouldNotRead("the saves in PostgreSQL", e);
}

var counts = OwnershipCounts.Count(history, bots);
var figures = new Figures(bots.Sum(b => b.HandOvers), cellMoves, bots.Count(b => b.Player != 0), bots.Count, history.Count,
    bots.Count(b => b.Cheater), bots.Where(b => b.Cheater).Sum(b => b.PutBacks), bots.Where(b => !b.Cheater).Sum(b => b.PutBacks),
    Figures.CheaterSecondsOf(bots), ThingCounts.Astray(bots, ledger.ThingOwners));
foreach (var line in Verdict.Lines(counts, figures, floors, ledger, saved))
{
    Console.WriteLine(line);
}

return Verdict.IsGreen(counts, figures, floors, ledger, saved) ? 0 : 1;

static async Task<int> CouldNotRead(string what, Exception e)
{
    Console.WriteLine($"bot check: red: could not read {what}: {e.Message}");
    return 2;
}
