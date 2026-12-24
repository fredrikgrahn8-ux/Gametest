using System.Diagnostics;
using System.Globalization;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Says in the log when the picture has stood still, how long and what the engine had begun to compile meanwhile. It goes by a clock of its own, for the time that the engine tells in a frame is never more than eight steps of the
/// physics, however long the frame was.
/// </summary>
internal sealed partial class StopWatcher : Node
{
    /// <summary>What is longer than this is told of.</summary>
    public const double ToldMs = 500;

    private static readonly (RenderingServer.RenderingInfo Of, string Word)[] Compiled =
    [
        (RenderingServer.RenderingInfo.PipelineCompilationsCanvas, "flat"), (RenderingServer.RenderingInfo.PipelineCompilationsMesh, "by form"), (RenderingServer.RenderingInfo.PipelineCompilationsSurface, "by surface"),
        (RenderingServer.RenderingInfo.PipelineCompilationsDraw, "at drawing"), (RenderingServer.RenderingInfo.PipelineCompilationsSpecialization, "for speed"),
    ];

    // For so long from when the land is seen it is looked at how long the picture stands still at the most.
    private const double WatchedSeconds = 12;

    private readonly ulong[] begun = new ulong[Compiled.Length];
    private long last;
    private long drawsFrom;
    private double drawMs;
    private long seenFrom;
    private bool isTold;

    /// <summary>How long the longest frame has been, in milliseconds, since <see cref="Forget"/>.</summary>
    public double LongestMs { get; private set; }

    /// <summary>What says that the land is seen and nothing stands before it.</summary>
    public Func<bool>? IsSeen { get; init; }

    /// <summary>What has been until now is not counted.</summary>
    public void Forget() => LongestMs = 0;

    public override void _Ready()
    {
        RenderingServer.FramePreDraw += DrawBegins;
        RenderingServer.FramePostDraw += DrawEnds;
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= DrawBegins;
        RenderingServer.FramePostDraw -= DrawEnds;
    }

    /// <summary>Says once how long the picture stood still at the most in the first seconds that the land was seen.</summary>
    private void TellOfFirst(long now)
    {
        if (isTold || IsSeen?.Invoke() != true)
        {
            return;
        }

        if (seenFrom == 0)
        {
            seenFrom = now;
            Forget();
        }
        else if (Stopwatch.GetElapsedTime(seenFrom, now).TotalSeconds >= WatchedSeconds)
        {
            isTold = true;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the highland has been there for some seconds; the longest frame was {LongestMs:0} ms"));
        }
    }

    private void DrawBegins() => drawsFrom = Stopwatch.GetTimestamp();

    private void DrawEnds() => drawMs = drawsFrom == 0 ? 0 : Stopwatch.GetElapsedTime(drawsFrom).TotalMilliseconds;

    public override void _Process(double delta)
    {
        var now = Stopwatch.GetTimestamp();
        var ms = last == 0 ? 0 : Stopwatch.GetElapsedTime(last, now).TotalMilliseconds;
        last = now;
        LongestMs = Math.Max(LongestMs, ms);
        TellOfFirst(now);
        var words = new List<string>();
        for (var i = 0; i < Compiled.Length; i++)
        {
            var count = RenderingServer.GetRenderingInfo(Compiled[i].Of);
            if (count > begun[i])
            {
                words.Add($"{count - begun[i]} {Compiled[i].Word}");
            }

            begun[i] = count;
        }

        if (ms > ToldMs)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the picture stood still for {ms / 1000:0.00} s, {drawMs / 1000:0.00} s of it in drawing, until {Time.GetTicksMsec() / 1000.0:0.0} s after the start; compiling begun meanwhile: {(words.Count == 0 ? "none" : string.Join(", ", words))}"));
        }
    }
}
