namespace Gametest.Rules.Gui;

/// <summary>What is on the screen of one who logs out, who has no connection any more, and who has just come back.</summary>
public static partial class GuiNow
{
    private const string EscapeKey = "Esc";

    /// <summary>Whether something counts down on the screen, at the lock or at the casing: the card of the way out has no place there.</summary>
    /// <param name="state">What the client knows.</param>
    public static bool Counts(GuiState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return CountdownOf(state) is not null;
    }

    // In place of every other card and of the bag. One who lies there has the call for help.
    private static Draft? OfLeaving(GuiState state) => state switch
    {
        { Out: not null } => Card(DoKey, GuiWords.ComeBack, [], null, GuiDo.ComeBack),
        { Distress: not null } => null,
        { Leaving.SecondsLeft: { } left } => new(Staying(Card(string.Empty, GuiWords.LoggingOut, [GuiWords.Seconds(left)], GuiWords.AStepAndYouStay, GuiDo.Stay)), Always: true),
        { Leaving: { SecondsHere: { } seconds, Held: var held } } => OfWayOut(seconds, held),
        _ => null,
    };

    // The sentence tells of thirty seconds of standing still, and is for where that is so.
    private static Draft OfWayOut(int seconds, double held)
    {
        var why = seconds == Gametest.Logic.Outposts.LogOut.Seconds ? GuiWords.LogOutWhy : null;
        return Held(new(Staying(Card(DoKey, GuiWords.LogOut, [GuiWords.LogOutTakes(seconds)], why, GuiDo.LogOut))), held > 0 ? (float)held : null);
    }

    private static GuiItem Staying(Draft card) => card.Item with { AsideKey = EscapeKey, Aside = GuiWords.Stay };

    // The seconds until one who has just come back works, or null when there is nothing to wait for.
    private static int? ReadyIn(GuiState state) => state.Leaving is { ReadyInSeconds: > 0 and var seconds } ? seconds : null;
}
