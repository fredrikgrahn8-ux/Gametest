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

    /// <summary>When a crate bot starts its walk; before, it stands at its <c>Welcome</c> place.</summary>
    public static readonly TimeSpan WalkFrom = TimeSpan.FromSeconds(3);

    /// <summary>When a lamp bot turns its lamp on (the AI's first figure of 20 December 2026).</summary>
    public static readonly TimeSpan LampFrom = TimeSpan.FromSeconds(3);

    /// <summary>Whether bot <paramref name="index"/> keeps a lamp lit: bots 1 and 3. It never gives its pack away and never puts it down.</summary>
    public static bool LampBot(int index) => index is 1 or 3;

    /// <summary>Whether bot <paramref name="index"/> picks up a crate: the even ones and the lamp bots.</summary>
    public static bool PicksUp(int index) => index % 2 == 0 || LampBot(index);
}
