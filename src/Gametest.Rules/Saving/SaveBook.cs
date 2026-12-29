namespace Gametest.Rules.Saving;

/// <summary>The saved players, one row each: a row is replaced when the new one is of the same turn or a newer one.</summary>
public sealed class SaveBook
{
    private readonly Dictionary<int, SavedRow> rows = [];
    private readonly Dictionary<int, SavedThing> things = [];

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

    /// <summary>The rows of these players whichever server wrote them, by number; of all players when none is given.</summary>
    /// <param name="playerIds">The players' numbers, or none for all.</param>
    public IReadOnlyList<SavedRow> LoadPlayers(IReadOnlyList<int> playerIds) =>
        [.. rows.Values.Where(r => playerIds.Count == 0 || playerIds.Contains(r.PlayerId)).OrderBy(r => r.PlayerId)];

    /// <summary>Keeps a thing's row when its turn is the stored one's or newer.</summary>
    /// <param name="row">The row.</param>
    /// <returns>True when written, false when kept as older.</returns>
    public bool SaveThing(SavedThing row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (things.TryGetValue(row.ThingId, out var stored) && stored.Turn > row.Turn)
        {
            return false;
        }

        things[row.ThingId] = row;
        return true;
    }

    public IReadOnlyList<SavedThing> LoadThings(int server) =>
        [.. things.Values.Where(t => t.Server == server).OrderBy(t => t.ThingId)];

    public SavedThing? LoadThing(int thingId) => things.GetValueOrDefault(thingId);
}
