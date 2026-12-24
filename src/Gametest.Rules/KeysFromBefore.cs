namespace Gametest.Rules;

/// <summary>
/// The keys, buttons and sticks that were down already when the screen that a match begins with went away. They were pressed by somebody who saw nothing of the match, and do nothing in it until they have been let go of and are pressed anew.
/// </summary>
/// <param name="actions">The actions of the game.</param>
/// <param name="isDown">Whether an action is down, as the engine has it.</param>
public sealed class KeysFromBefore(IReadOnlyList<string> actions, Func<string, bool> isDown)
{
    private readonly HashSet<string> held = [];
    private bool isCovered;

    /// <summary>One frame more, before any key is read in it.</summary>
    /// <param name="covered">Whether the screen is there.</param>
    public void Look(bool covered)
    {
        isCovered = covered;
        if (covered)
        {
            held.UnionWith(actions.Where(isDown));
        }

        held.RemoveWhere(a => !isDown(a));
    }

    /// <summary>Whether an action is down and may do something.</summary>
    public bool IsDown(string action) => !isCovered && isDown(action) && !held.Contains(action);
}
