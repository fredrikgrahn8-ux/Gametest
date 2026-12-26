namespace Gametest.Rules.Gui;

/// <summary>
/// What one player's quiet screen shows from moment to moment, and what the player learns by it. The client draws what this says
/// and keeps <see cref="Learned"/>; the tests run the same. Not thread-safe.
/// </summary>
public sealed class ScreenShown
{
    private Showings showings = Showings.None;

    private ScreenShown(Learned learned) => Learned = learned;

    /// <summary>What is learned so far.</summary>
    public Learned Learned { get; private set; }

    /// <summary>What is on the screen now.</summary>
    public IReadOnlyList<GuiItem> Items { get; private set; } = [];

    /// <summary>An empty screen.</summary>
    /// <param name="learned">What the player had learned before.</param>
    public static ScreenShown For(Learned learned) => new(learned);

    /// <summary>The screen shows a state from now on.</summary>
    /// <param name="state">The state.</param>
    /// <param name="more">Whether Alt is held.</param>
    /// <param name="nowMs">The time in milliseconds.</param>
    /// <returns>Whether something was learned, and is to be kept.</returns>
    public bool Look(GuiState state, bool more, long nowMs)
    {
        var before = Learned;
        Items = showings.Rested(GuiNow.Of(state, before, more));
        (showings, Learned) = showings.Next(Items, nowMs, before, more);
        return !ReferenceEquals(before, Learned);
    }
}
