using Godot;

namespace Gametest.Client;

/// <summary>
/// Looks at everybody in the moment before each picture is drawn, and says so in the log if someone would be seen in it with nothing on, or as the plain body where a person should stand: once for each.
/// Nobody may be drawn so for a single picture, whoever has just come, comes back or stands so far off that he is drawn with less.
/// </summary>
internal sealed partial class ClothesWatcher : Node
{
    private readonly HashSet<int> told = [];

    /// <summary>The numbers of those who would be seen so now.</summary>
    public required Func<IEnumerable<int>> Bare { get; init; }

    /// <summary>How many have been.</summary>
    public int Found => told.Count;

    public override void _Ready() => RenderingServer.FramePreDraw += Look;

    public override void _ExitTree() => RenderingServer.FramePreDraw -= Look;

    private void Look()
    {
        foreach (var number in Bare().Where(told.Add))
        {
            GD.PrintErr($"match: player {number} was drawn without clothes");
        }
    }
}
