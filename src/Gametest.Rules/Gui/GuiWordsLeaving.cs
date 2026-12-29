namespace Gametest.Rules.Gui;

/// <summary>The words of the way out and of the way back in: the plan's of 26 December 2026.</summary>
public static partial class GuiWords
{
    /// <summary>What the key does on the card of the way out.</summary>
    public const string LogOut = "Log out";

    /// <summary>What Esc does while the card is up, and while it counts.</summary>
    public const string Stay = "stay";

    /// <summary>What it takes on free land, <see cref="Gametest.Logic.Outposts.LogOut.Seconds"/>, and what it comes to.</summary>
    public const string LogOutWhy = "Stand still for thirty seconds. You come back here.";

    /// <summary>While it counts.</summary>
    public const string LoggingOut = "Logging out";

    /// <summary>The other way to stay.</summary>
    public const string AStepAndYouStay = "A step, and you stay";

    /// <summary>The window has no connection any more, as was asked.</summary>
    public const string LoggedOut = "You have logged out";

    /// <summary>What the key does in a window without a connection.</summary>
    public const string ComeBack = "Come back";

    /// <summary>One who left outside a town stands where they stood.</summary>
    public const string BackHere = "You are back where you were";

    /// <summary>Under the name of another whose window has gone, or who logs out.</summary>
    public const string IsLeaving = "is leaving";

    /// <summary>The number of a <see cref="WordKind.Lost"/> when a newer window of the same player's has the body.</summary>
    public const int InAnotherWindow = 2;

    /// <summary>How long it takes: "now", "30 s", and whole minutes as minutes, "5 min".</summary>
    /// <param name="seconds">The seconds.</param>
    public static string LogOutTakes(int seconds) =>
        seconds <= 0 ? "now" : seconds % 60 == 0 ? Text($"{seconds / 60} min") : Seconds(seconds);
}
