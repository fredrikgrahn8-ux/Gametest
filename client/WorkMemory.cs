using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using Godot;

namespace Gametest.Client;

/// <summary>The memory that the highland's making took. What it worked with is three times as large as what is kept of it, and .NET holds on to all of it for as long as nobody asks: two windows on one machine have no room for that.</summary>
internal static class WorkMemory
{
    // Nobody waits longer than this for what the engine is told of that is let go of.
    private const int MostMs = 1_000;

    /// <summary>Gives back what nobody holds any more, as much of it as can be found beside the frames while one plays on.</summary>
    public static void GiveBackBeside() => GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: false);

    /// <summary>
    /// Gives back what nobody holds any more. The program stands still for it, for some tenths of a second: only for when nobody sees it.
    /// </summary>
    public static void GiveBack()
    {
        var clock = Stopwatch.StartNew();
        var before = GC.GetGCMemoryInfo(GCKind.Any).TotalCommittedBytes;
        // The large arrays are most of it, and those are not moved together unless it is asked for.
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        // A resource of the engine's that was let go of here and is loaded again before that is over is an empty handle (godotengine/godot 112067), so it is waited for.
        var isOver = Task.Run(GC.WaitForPendingFinalizers).Wait(MostMs);
        var after = GC.GetGCMemoryInfo(GCKind.Any).TotalCommittedBytes;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: memory given back, {before / 1e6:0} MB held and now {after / 1e6:0}, in {clock.ElapsedMilliseconds} ms{(isOver ? "" : ", and the engine was not waited for any longer")}"));
    }
}
