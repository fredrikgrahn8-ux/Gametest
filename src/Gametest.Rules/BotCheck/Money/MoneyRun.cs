namespace Gametest.Rules.BotCheck.Money;

/// <summary>What went wrong around the evening, that neither the ledger nor the diary can show: the one who ran it saw it.</summary>
public enum MoneyFault
{
    /// <summary>More went out on the bots' connections than their trades sent.</summary>
    SentPast,

    /// <summary>The bots' program did not end by itself, or ended in error.</summary>
    Stopped,

    /// <summary>The ledger was still being written when it was read, or could not be asked.</summary>
    NotStill,

    /// <summary>A cell was to be taken as a trial, and no one had one.</summary>
    NothingTaken,
}

/// <summary>How the evening was run.</summary>
/// <param name="IsAlone">Whether one bot went alone.</param>
/// <param name="IsTampered">Whether a cell was taken from a stored balance before the ledger was read, as a trial.</param>
/// <param name="Faults">What went wrong around it.</param>
public sealed record MoneyRun(bool IsAlone, bool IsTampered, IReadOnlyList<MoneyFault> Faults);

/// <summary>What the page is asked for on the command line.</summary>
/// <param name="Registry">The connection string of the ledger's database.</param>
/// <param name="Folder">Where the files go.</param>
/// <param name="Diary">The bots' diary.</param>
/// <param name="Run">How the evening was run.</param>
public sealed record MoneyAsk(string Registry, string Folder, string Diary, MoneyRun Run)
{
    /// <summary>How it is asked.</summary>
    public const string Usage = "--registry <connection string> --page <dir> --diary <path> [--alone] [--tampered] [--fault sent-past|stopped|not-still|nothing-taken]...";

    /// <summary>Reads the command line.</summary>
    /// <param name="args">Its words, in any order.</param>
    /// <returns>What is asked for; null when it is not as <see cref="Usage"/> says.</returns>
    public static MoneyAsk? Of(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var given = new Dictionary<string, string>(StringComparer.Ordinal);
        List<MoneyFault> faults = [];
        var words = new Queue<string>(args);
        while (words.TryDequeue(out var word))
        {
            var isFlag = word is "--alone" or "--tampered";
            var value = isFlag ? word : words.TryDequeue(out var next) ? next : string.Empty;
            if (word == "--fault" && FaultOf(value) is { } fault)
            {
                faults.Add(fault);
            }
            else if (!(isFlag || word is "--registry" or "--page" or "--diary") || value.Length == 0 || !given.TryAdd(word, value))
            {
                return null;
            }
        }

        return given.TryGetValue("--registry", out var registry) && given.TryGetValue("--page", out var folder) && given.TryGetValue("--diary", out var diary)
            ? new(registry, folder, diary, new(given.ContainsKey("--alone"), given.ContainsKey("--tampered"), faults))
            : null;
    }

    private static MoneyFault? FaultOf(string name) => name switch
    {
        "sent-past" => MoneyFault.SentPast,
        "stopped" => MoneyFault.Stopped,
        "not-still" => MoneyFault.NotStill,
        "nothing-taken" => MoneyFault.NothingTaken,
        _ => null,
    };
}
