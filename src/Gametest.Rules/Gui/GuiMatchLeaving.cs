namespace Gametest.Rules.Gui;

/// <summary>What the client knows of a line that is gone, made into what the screen needs.</summary>
public static partial class GuiMatch
{
    // The player is not in the world, and nothing there can be done. A window that was in it and has no connection offers the way
    // back, unless a newer one of the same player's has the body: two windows would take it from each other.
    private static GuiState Outside(ClientSees sees, Word waits)
    {
        if (waits.Kind != WordKind.Lost || waits.Number == GuiWords.NeverAnswered || sees.LostBecause is not { } reason)
        {
            return new GuiState { Word = waits };
        }

        return reason == AgainText.OlderWindow
            ? new GuiState { Word = waits with { Number = GuiWords.InAnotherWindow } }
            : new GuiState { Word = waits, Out = reason == AgainText.LoggedOut ? GuiOut.LoggedOut : GuiOut.Lost, E = sees.E, KeysElsewhere = sees.KeysElsewhere, CanHandOver = sees.CanHandOver };
    }
}
