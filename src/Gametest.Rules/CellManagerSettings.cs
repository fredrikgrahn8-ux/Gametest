namespace Gametest.Rules;

/// <summary>The cell manager's figures; a preset can change any of them in its optional "cellManager" block.</summary>
public sealed record CellManagerSettings
{
    /// <summary>A leaf with more players than this splits in four, unless it is of 250 m.</summary>
    public int SplitAbove { get; init; } = 8;

    /// <summary>Four sibling leaves with one owner and this many players or fewer together become one.</summary>
    public int MergeAtMost { get; init; } = 4;

    /// <summary>A server with more players than this moves leaves at its edge to a neighbour.</summary>
    public int ServerCeiling { get; init; } = 20;

    /// <summary>When every live server has this many players or fewer, leaves drift back to the start's owner.</summary>
    public int ServerFloor { get; init; } = 10;

    /// <summary>The least time between two moves or drifts in the whole world.</summary>
    public TimeSpan Pace { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>How long four quiet siblings must have stayed quiet, in every call, before they merge.</summary>
    public TimeSpan QuietBeforeMerge { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Throws when a figure is negative, a floor is not under its ceiling, or the server floor is over half the server ceiling.</summary>
    public void Check()
    {
        if (SplitAbove < 0 || MergeAtMost < 0 || ServerCeiling < 0 || ServerFloor < 0 || Pace < TimeSpan.Zero)
        {
            throw new InvalidDataException("A figure of the cell manager is negative.");
        }

        if (MergeAtMost >= SplitAbove)
        {
            throw new InvalidDataException($"The cell manager's mergeAtMost ({MergeAtMost}) is not under its splitAbove ({SplitAbove}).");
        }

        // A drift can lift a server at the floor by up to the floor again; at the ceiling or under, no move sends it back.
        if (2 * ServerFloor > ServerCeiling || ServerFloor >= ServerCeiling)
        {
            throw new InvalidDataException(
                $"The cell manager's serverFloor ({ServerFloor}) is not at most half its serverCeiling ({ServerCeiling}), and under it.");
        }
    }
}
