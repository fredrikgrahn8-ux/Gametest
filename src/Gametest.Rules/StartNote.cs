namespace Gametest.Rules;

/// <summary>What one start of the match notes for the next on the same machine.</summary>
/// <param name="Made">What was to be made ready, in one word without spaces.</param>
/// <param name="IsAll">Whether all of it was put there and drawn: only then may the next start put it there at once.</param>
/// <param name="Without">The steps that went on without what they waited for.</param>
public sealed record StartNote(string Made, bool IsAll, IReadOnlyCollection<StartStep> Without)
{
    private const string All = "all";
    private const string Part = "part";

    /// <summary>The note as it is kept.</summary>
    public string Text => string.Join(' ', Without.Select(s => $"{s}").Prepend(IsAll ? All : Part).Prepend(Made));

    /// <summary>Reads one that was kept; null when it is none.</summary>
    public static StartNote? Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [var made, (All or Part) and var many, .. var without]
            ? new StartNote(made, many == All, [.. Enum.GetValues<StartStep>().Where(s => without.Contains($"{s}"))])
            : null;
    }
}
