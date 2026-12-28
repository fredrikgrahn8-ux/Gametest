namespace Gametest.Rules;

/// <summary>What a window says when its player was here a moment ago, or has come again in another window.</summary>
public static class AgainText
{
    /// <summary>What the older window is told when it is let go.</summary>
    public const string OlderWindow = "you have come in again in another window";

    /// <summary>What a window is told when the player's body has gone and the window is let go.</summary>
    public const string LoggedOut = "you have logged out";

    /// <summary>"You were here a moment ago. Waiting to let you in again: 3 seconds."</summary>
    /// <param name="ms">How long the gateway waits, in milliseconds.</param>
    public static string Waiting(int ms)
    {
        var seconds = Math.Max(1, (ms + 999) / 1000);
        return $"You were here a moment ago. Waiting to let you in again: {seconds} second{(seconds == 1 ? "" : "s")}.";
    }
}
