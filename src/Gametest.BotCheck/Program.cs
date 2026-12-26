using System.Globalization;
using Gametest.BotCheck;
using Gametest.Rules;
using Gametest.Rules.BotCheck;
using Gametest.Rules.BotCheck.Money;
using Npgsql;

// dotnet Gametest.BotCheck.dll --registry <connection string> --bots <report path> --cell-moves <n> [--floors <path>] [--deals-of-each-at-least <n>] [--backpacks-at-least <n>]
//     [--fault <killed|frozen> --fault-server <n> --fault-at <time>] [--frozen-server <n> --frozen-at <time> [--frozen-stopped]]
//
// Reads the ownership history, the bots' records and the floors, and prints the verdict. Exits 0 when green, 1 when
// red, and 2 when its inputs could not be read, which is red too. What needs no database is in Verdict and
// OwnershipCounts, in the rule library, and tested there. --frozen-stopped, a flag with no value, says the frozen
// server's log showed that it stopped after it was woken (measurement 5).
//
// dotnet Gametest.BotCheck.dll --registry <connection string> --page <dir> --diary <path> [--alone]
//
// The page of figures of bots with a trade: MakeThePageAsync, last in this file. What it is made of is in BotCheck/Money.
if (args.Contains("--page", StringComparer.Ordinal))
{
    return await MakeThePageAsync(args);
}

var frozenStopped = args.Contains("--frozen-stopped", StringComparer.Ordinal);
var paired = args.Where(a => a != "--frozen-stopped").ToArray();
var options = new Dictionary<string, string>(StringComparer.Ordinal);
for (var i = 0; i + 1 < paired.Length; i += 2)
{
    options[paired[i]] = paired[i + 1];
}

if (!options.TryGetValue("--registry", out var registry) || registry.Length == 0
    || !options.TryGetValue("--bots", out var botsPath) || botsPath.Length == 0
    || !options.TryGetValue("--cell-moves", out var movesText) || !int.TryParse(movesText, NumberStyles.None, CultureInfo.InvariantCulture, out var cellMoves))
{
    return await Usage();
}

var dealsAtLeast = 0;
if (options.TryGetValue("--deals-of-each-at-least", out var dealsText) && !int.TryParse(dealsText, NumberStyles.None, CultureInfo.InvariantCulture, out dealsAtLeast))
{
    return await Usage();
}

var backpacksAtLeast = 0;
if (options.TryGetValue("--backpacks-at-least", out var backpacksText) && !int.TryParse(backpacksText, NumberStyles.None, CultureInfo.InvariantCulture, out backpacksAtLeast))
{
    return await Usage();
}

// The fault is all three options or none.
string? faultKind = null;
var faultServer = 0;
var faultAt = default(DateTimeOffset);
var faultGiven = (options.ContainsKey("--fault") ? 1 : 0) + (options.ContainsKey("--fault-server") ? 1 : 0) + (options.ContainsKey("--fault-at") ? 1 : 0);
if (faultGiven is not (0 or 3))
{
    return await Usage();
}

if (faultGiven == 3)
{
    faultKind = options["--fault"];
    if (faultKind is not ("killed" or "frozen")
        || !int.TryParse(options["--fault-server"], NumberStyles.None, CultureInfo.InvariantCulture, out faultServer) || faultServer < 1
        || !DateTimeOffset.TryParse(options["--fault-at"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out faultAt))
    {
        return await Usage();
    }
}

// The frozen server of measurement 5 is both options or neither, and --frozen-stopped goes only with them.
var frozenServer = 0;
var frozenAt = default(DateTimeOffset);
var frozenGiven = (options.ContainsKey("--frozen-server") ? 1 : 0) + (options.ContainsKey("--frozen-at") ? 1 : 0);
if (frozenGiven == 1 || (frozenStopped && frozenGiven == 0))
{
    return await Usage();
}

if (frozenGiven == 2
    && (!int.TryParse(options["--frozen-server"], NumberStyles.None, CultureInfo.InvariantCulture, out frozenServer) || frozenServer < 1
        || !DateTimeOffset.TryParse(options["--frozen-at"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out frozenAt)))
{
    return await Usage();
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
    if (dealsAtLeast > 0)
    {
        floors = (floors ?? new Floors(0, 0)) with { DealsAtLeast = Floors.InTown(dealsAtLeast) };
    }

    if (backpacksAtLeast > 0)
    {
        floors = (floors ?? new Floors(0, 0)) with { BackpacksAtLeast = backpacksAtLeast };
    }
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

MeasurementFive? five = null;
if (frozenGiven == 2)
{
    long? registeredNow;
    (IReadOnlyList<FencedRow> Booked, IReadOnlyList<FencedRow> Refused) sent;
    IReadOnlyList<FencedRow> saves;
    try
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        registeredNow = await HistoryReader.RegisteredAsync(registry, frozenServer, timeout.Token);
        sent = await LedgerReader.FencedAsync(registry, timeout.Token);
        saves = await SaveReader.FencedAsync(registry, timeout.Token);
    }
    catch (Exception e) when (e is NpgsqlException or ArgumentException or OperationCanceledException or InvalidCastException)
    {
        return await CouldNotRead($"what cell server {frozenServer} sent, in PostgreSQL", e);
    }

    if (registeredNow is not { } registered)
    {
        Console.WriteLine($"bot check: red: cell server {frozenServer} is not registered with the registry");
        return 2;
    }

    five = MeasurementFive.Of(frozenServer, frozenAt, registered, sent.Booked, sent.Refused, saves, frozenStopped);
}

var six = faultKind is null ? MeasurementSix.None : MeasurementSix.Of(bots, faultKind, faultServer, faultAt);
var counts = OwnershipCounts.Count(history, bots);
var figures = new Figures(bots.Sum(b => b.HandOvers), cellMoves, bots.Count(b => b.Player != 0), bots.Count, history.Count,
    bots.Count(b => b.Cheater), bots.Where(b => b.Cheater).Sum(b => b.PutBacks), bots.Where(b => !b.Cheater).Sum(b => b.PutBacks),
    Figures.CheaterSecondsOf(bots), ThingCounts.Astray(bots, ledger.ThingOwners), bots.Sum(b => b.HandOversCarrying));
foreach (var line in Verdict.Lines(counts, figures, floors, ledger, saved, six, five))
{
    Console.WriteLine(line);
}

return Verdict.IsGreen(counts, figures, floors, ledger, saved, six, five) ? 0 : 1;

static async Task<int> CouldNotRead(string what, Exception e)
{
    Console.WriteLine($"bot check: red: could not read {what}: {e.Message}");
    return 2;
}

static async Task<int> Usage()
{
    await Console.Error.WriteLineAsync("usage: Gametest.BotCheck --registry <connection string> --bots <report path> --cell-moves <n> [--floors <path>] [--deals-of-each-at-least <n>] [--backpacks-at-least <n>] [--fault <killed|frozen> --fault-server <n> --fault-at <time>] [--frozen-server <n> --frozen-at <time> [--frozen-stopped]]");
    return 2;
}

// Reads the ledger and the bots' diary, and writes page.html, page.txt, verdict.txt and missing.html (the page as it looks when a
// cell is missing) in the folder. A diary that cannot be read is one with no expedition in it, which is red. Exits 0 when there is
// nothing to say of the evening, 1 when there is, and 2 when the ledger could not be read or the files not be written.
static async Task<int> MakeThePageAsync(string[] args)
{
    var alone = args.Contains("--alone", StringComparer.Ordinal);
    if (args.Where(a => a != "--alone").ToArray() is not [var first, var one, var second, var two, var third, var three]
        || new Dictionary<string, string>(StringComparer.Ordinal) { [first] = one, [second] = two, [third] = three } is not { Count: 3 } given
        || !given.TryGetValue("--registry", out var registry) || !given.TryGetValue("--page", out var folder) || !given.TryGetValue("--diary", out var diaryPath))
    {
        await Console.Error.WriteLineAsync("usage: Gametest.BotCheck --registry <connection string> --page <dir> --diary <path> [--alone]");
        return 2;
    }

    string[] diary = [];
    try
    {
        diary = await File.ReadAllLinesAsync(diaryPath);
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine($"the page: the diary could not be read: {e.Message}");
    }

    try
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var rows = await LedgerReader.RowsAsync(registry, timeout.Token);
        var report = MoneyReport.Of(rows, diary, alone, BuildInfo.Read(typeof(LedgerReader).Assembly), DateTimeOffset.Now);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "page.html"), report.Page);
        await File.WriteAllTextAsync(Path.Combine(folder, "page.txt"), report.Text);
        await File.WriteAllTextAsync(Path.Combine(folder, "verdict.txt"), report.Verdict);
        if (report.Missing is { } missing)
        {
            await File.WriteAllTextAsync(Path.Combine(folder, "missing.html"), missing);
        }

        return report.IsGreen ? 0 : 1;
    }
    catch (Exception e) when (e is NpgsqlException or ArgumentException or OperationCanceledException or InvalidCastException)
    {
        Console.WriteLine($"the page: could not read the ledger in PostgreSQL: {e.Message}");
        return 2;
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine($"the page: could not write in {folder}: {e.Message}");
        return 2;
    }
}
