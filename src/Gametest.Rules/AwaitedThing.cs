using Gametest.Logic.Outposts;
using Gametest.Logic.Things;

namespace Gametest.Rules;

/// <summary>
/// What is seen of a thing on the ground whose form is not worked out yet. For a moment nothing; but what can be picked up is not
/// unseen for long, on a machine that is slow or was struck behind its start screen: then it is the plain box. A backpack is
/// never a box, for it takes the place of one who lay there, and its form is asked for before all others.
/// </summary>
public static class AwaitedThing
{
    /// <summary>How long a thing may lie unseen, in seconds.</summary>
    public const double UnseenSeconds = 1;

    /// <summary>Whether the plain box is shown.</summary>
    /// <param name="recipe">What the thing is.</param>
    /// <param name="seconds">How long it has been waited for where it could be seen.</param>
    /// <param name="isLost">Whether it will never have a form: any thing is better seen as a box than not at all.</param>
    /// <returns>True for the box, false for nothing.</returns>
    public static bool ShowsBox(CrateRecipe recipe, double seconds, bool isLost) =>
        isLost || (seconds >= UnseenSeconds && recipe != Backpacks.Recipe);
}
