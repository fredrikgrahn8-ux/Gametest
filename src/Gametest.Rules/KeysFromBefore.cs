namespace Gametest.Rules;

/// <summary>
/// The keys, buttons and sticks that were down already when the screen that a match begins with went away. They were pressed by somebody who saw nothing of the match, and do nothing in it until they have been let go of and are pressed anew.
/// A stick that is worn may never come to rest: for it, and for the keys that share its action, it is enough that the action becomes clearly stronger than it has been since.
/// </summary>
/// <param name="actions">The actions of the game.</param>
/// <param name="isDown">Whether an action is down, as the engine has it.</param>
/// <param name="strength">How far it is down, from 0 to 1: a key is so all the way.</param>
public sealed class KeysFromBefore(IReadOnlyList<string> actions, Func<string, bool> isDown, Func<string, float> strength)
{
    /// <summary>So much stronger is a press of its own, and more than a stick that nobody touches trembles.</summary>
    public const float PressedAnew = 0.25f;

    // Each with the least that it has been down since the screen went.
    private readonly Dictionary<string, float> held = [];
    private bool isCovered;

    /// <summary>One frame more, before any key is read in it.</summary>
    /// <param name="covered">Whether the screen is there.</param>
    public void Look(bool covered)
    {
        isCovered = covered;
        foreach (var action in actions)
        {
            if (covered && isDown(action))
            {
                held[action] = strength(action);
            }
            else if (held.TryGetValue(action, out var least))
            {
                if (!isDown(action) || strength(action) > least + PressedAnew)
                {
                    held.Remove(action);
                }
                else
                {
                    held[action] = Math.Min(least, strength(action));
                }
            }
        }
    }

    /// <summary>Whether an action is down and may do something.</summary>
    public bool IsDown(string action) => !isCovered && isDown(action) && !held.ContainsKey(action);
}
