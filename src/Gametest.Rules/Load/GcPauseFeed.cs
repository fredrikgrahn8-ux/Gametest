namespace Gametest.Rules.Load;

/// <summary>
/// One read of one kind of garbage collection, as <c>GC.GetGCMemoryInfo(kind)</c> gives it: the index of its last
/// collection and that collection's pauses.
/// </summary>
public readonly record struct GcRead(long Index, IReadOnlyList<TimeSpan> Pauses);

/// <summary>
/// Feeds a <see cref="LoadFigures"/> the garbage collector's pauses from one read per turn, without the engine. A
/// kind whose index has moved since the last read has each of its pauses that is not zero fed. Only the last
/// collection of each kind can be read, so several collections of one kind between two turns are missed but the last.
/// The total pause time is the check: when the pauses fed in a window add up to less than the total moved in it, the
/// largest step of the total between two turns is fed as one pause, so a missed pause is never reported shorter than
/// it was, only as long as the pauses it was merged with. The first read of a kind is only where counting starts. Not
/// thread-safe: read from the cell server's turn loop only, as <see cref="LoadFigures"/> is fed.
/// </summary>
public sealed class GcPauseFeed
{
    private readonly Dictionary<int, long> lastIndex = [];
    private TimeSpan? lastTotal;
    private TimeSpan fedInWindow;
    private TimeSpan totalInWindow;
    private TimeSpan largestStep;

    /// <summary>
    /// Reads the kinds, in the same order on every read, and the process's total pause time so far; feeds what
    /// is new since the last read to <paramref name="figures"/>.
    /// </summary>
    public void Read(LoadFigures figures, IReadOnlyList<GcRead> kinds, TimeSpan totalPause)
    {
        ArgumentNullException.ThrowIfNull(figures);
        ArgumentNullException.ThrowIfNull(kinds);
        for (var kind = 0; kind < kinds.Count; kind++)
        {
            var read = kinds[kind];
            var moved = lastIndex.TryGetValue(kind, out var before) && read.Index != before;
            lastIndex[kind] = read.Index;
            if (!moved)
            {
                continue;
            }

            foreach (var pause in read.Pauses.Where(p => p > TimeSpan.Zero))
            {
                figures.GcPause(pause);
                fedInWindow += pause;
            }
        }

        if (lastTotal is { } previous && totalPause > previous)
        {
            var step = totalPause - previous;
            totalInWindow += step;
            largestStep = step > largestStep ? step : largestStep;
        }

        lastTotal = totalPause;
    }

    /// <summary>
    /// Ends the window: feeds the largest step of the total when what was fed falls short of it. Call it just before
    /// <see cref="LoadFigures.TakeWindow"/>.
    /// </summary>
    public void EndWindow(LoadFigures figures)
    {
        ArgumentNullException.ThrowIfNull(figures);
        if (fedInWindow < totalInWindow)
        {
            figures.GcPause(largestStep);
        }

        fedInWindow = TimeSpan.Zero;
        totalInWindow = TimeSpan.Zero;
        largestStep = TimeSpan.Zero;
    }
}
