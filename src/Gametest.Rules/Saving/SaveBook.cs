namespace Gametest.Rules.Saving;

/// <summary>The saved players, one row each: a row is replaced when the new one is of the same turn or a newer one.</summary>
public sealed class SaveBook
{
    private readonly Dictionary<int, SavedRow> rows = [];

    public int Count => rows.Count;

    public SaveCounts Save(IReadOnlyList<SavedRow> newRows)
    {
        ArgumentNullException.ThrowIfNull(newRows);
        var saved = 0;
        var kept = 0;
        foreach (var row in newRows)
        {
            if (rows.TryGetValue(row.PlayerId, out var stored) && stored.Turn > row.Turn)
            {
                kept++;
            }
            else
            {
                rows[row.PlayerId] = row;
                saved++;
            }
        }

        return new SaveCounts(saved, kept);
    }

    public IReadOnlyList<SavedRow> Load(int server) =>
        [.. rows.Values.Where(r => r.Server == server).OrderBy(r => r.PlayerId)];
}
