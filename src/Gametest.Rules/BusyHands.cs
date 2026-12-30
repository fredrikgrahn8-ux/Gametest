using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Whether the own hands are at work or in something, so that they fire nothing, as the window knows it. The server asks the same of
/// what it knows (<see cref="Cell.HandsAreBusy"/>), and what it says holds; this is for the key, the word and the picture.
/// </summary>
public static class BusyHands
{
    /// <summary>Whether they are.</summary>
    /// <param name="holdsWork">Whether the window holds the work, for the player who went to the other one too.</param>
    /// <param name="job">The newest job the server told, or null: it says whether the silo is run by itself.</param>
    /// <param name="xCm">The own east position in centimetres. Work that is held out of the silo's reach is none.</param>
    /// <param name="zCm">The own south position in centimetres.</param>
    /// <param name="isBesideOpen">Whether something stands open beside the bag.</param>
    /// <returns>True when nothing is fired from them.</returns>
    public static bool Are(bool holdsWork, JobNow? job, int xCm, int zCm, bool isBesideOpen) =>
        (holdsWork && Silo.InReach(xCm, zCm)) || job is { Safely: true } || isBesideOpen;
}
