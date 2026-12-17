using System.Globalization;
using System.Net;
using Gametest.Bot;

// dotnet Gametest.Bot.dll --address <ip> --count <n> --seconds <s> --report <path>
var options = new Dictionary<string, string>(StringComparer.Ordinal);
for (var i = 0; i + 1 < args.Length; i += 2)
{
    options[args[i]] = args[i + 1];
}

if (!options.TryGetValue("--address", out var addressText) || !IPAddress.TryParse(addressText, out var address)
    || !options.TryGetValue("--count", out var countText) || !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count <= 0
    || !options.TryGetValue("--seconds", out var secondsText) || !int.TryParse(secondsText, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds <= 0
    || !options.TryGetValue("--report", out var report) || report.Length == 0)
{
    await Console.Error.WriteLineAsync("usage: Gametest.Bot --address <ip> --count <n> --seconds <s> --report <path>");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

Console.WriteLine($"bots: {count} for {seconds} s against {address}");
IReadOnlyList<Gametest.Rules.BotCheck.BotRecord> records;
try
{
    records = await new BotRun(address, count, TimeSpan.FromSeconds(seconds), Console.Out).RunAsync(stop.Token);
}
catch (OperationCanceledException)
{
    await Console.Error.WriteLineAsync("bots: stopped before the end of the run");
    return 1;
}

await File.WriteAllLinesAsync(report, records.Select(BotRun.ToLine));
Console.WriteLine($"bots: {records.Count(r => r.Player != 0)}/{count} welcomed, {records.Sum(r => r.HandOvers)} hand-overs; records in {report}");
return 0;
