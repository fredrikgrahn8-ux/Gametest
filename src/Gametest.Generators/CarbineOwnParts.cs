namespace Gametest.Generators;

/// <summary>
/// The two parts whose form each frame has its own of: the magazine and the grip that a weapon had before these were slots, and that it has when nothing is
/// said of them. The carbine's magazine is long and bent, and the rifle's short and straight.
/// </summary>
internal static class CarbineOwnParts
{
    /// <summary>The box magazine, straight up into the frame's own well.</summary>
    public static CarbinePart Feed { get; } = CarbinePart.Feed(
        "feed-box", "box magazine", m => m.Places.Box.Build(m), m => m.Places.Box.Wears(m),
        new CarbineFeed(FeedWay.Below) { Moves = ["magazine", "base plate"], Removal = m => m.Places.BoxRemoval(m) });

    /// <summary>The plain grip.</summary>
    public static CarbinePart Grip { get; } = CarbinePart.Grip("grip-plain", "plain grip", m => m.Places.Grip.Build(m), m => m.Places.Grip.Wears(m));
}
