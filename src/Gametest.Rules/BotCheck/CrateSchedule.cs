namespace Gametest.Rules.BotCheck;

/// <summary>
/// When a bot of the bot check acts on crates, counted from its first <c>Welcome</c> (<see cref="BotTally.Actions"/>):
/// an even bot picks up the nearest crate at <see cref="PickUpAt"/>; at <see cref="GiveAt"/> a bot carrying one hands it
/// to the next bot; at <see cref="PutDownAt"/> a bot still carrying one puts it down. A crate bot stands still at its
/// <c>Welcome</c> place until <see cref="WalkFrom"/>, so the crate at that place is within reach when it picks up.
/// </summary>
public static class CrateSchedule
{
    /// <summary>When an even bot picks up the nearest crate in reach.</summary>
    public static readonly TimeSpan PickUpAt = TimeSpan.FromSeconds(2);

    /// <summary>When a bot carrying a crate gives it to the next bot, if it does not see that bot further away than <see cref="Cell.GiveReachCm"/>.</summary>
    public static readonly TimeSpan GiveAt = TimeSpan.FromSeconds(6);

    /// <summary>When a bot still carrying a crate puts it down.</summary>
    public static readonly TimeSpan PutDownAt = TimeSpan.FromSeconds(45);

    /// <summary>How long without a world state a bot carrying a crate waits before it tries to put the crate down (the AI's first figure of 20 December 2026).</summary>
    public static readonly TimeSpan FallPutDownAfter = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How near a cell must lie to a bot's <c>Welcome</c> place for the bot to take it for its lamp. The places are 100 cm
    /// apart, so only the bot standing on the cell's own place takes it.
    /// </summary>
    public const int CellAtPlaceCm = 50;

    /// <summary>When a crate bot starts its walk; before, it stands at its <c>Welcome</c> place.</summary>
    public static readonly TimeSpan WalkFrom = TimeSpan.FromSeconds(3);

    /// <summary>When a lamp bot turns its lamp on (the AI's first figure of 20 December 2026).</summary>
    public static readonly TimeSpan LampFrom = TimeSpan.FromSeconds(3);

    /// <summary>Whether bot <paramref name="index"/> picks up the nearest crate when it sees no cell at its place: the even ones. A bot that sees a pack or cassette in reach of its place picks that up instead, whatever its number, and keeps its lamp on.</summary>
    public static bool PicksUp(int index) => index % 2 == 0;
}
