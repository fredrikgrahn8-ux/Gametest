using Gametest.Logic.Places;

namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// What one who keeps watch knows of his place, as anybody who has been there does: the spots he can get behind, and what stands there. What a spot is
/// worth against somebody is what the rules say of it (<see cref="CoverRule"/>), and no more.
/// </summary>
/// <param name="Spots">The spots. Of two as near he takes the first.</param>
/// <param name="Things">What stands there. What is handed in is copied.</param>
/// <param name="Ground">The ground, or null for level ground.</param>
/// <param name="Reach">How close one stands to have cover.</param>
public sealed record WatchCover(IReadOnlyList<CoverSpot> Spots, IReadOnlyList<Solid> Things, Ground? Ground, CoverReach Reach)
{
    private readonly Solid[] things = [.. Things];

    /// <summary>What stands there.</summary>
    public IReadOnlyList<Solid> Things
    {
        get => things;
        init => things = [.. value];
    }

    /// <summary>For tests: what is done each time that the rule is asked.</summary>
    internal Action? Asked { get; init; }

    /// <summary>What covers one who is at a place against one who is at another.</summary>
    /// <param name="fromXCm">The x of the one who would shoot, in the world's centimetres.</param>
    /// <param name="fromZCm">His z.</param>
    /// <param name="atXCm">The x of the one who would be shot at.</param>
    /// <param name="atZCm">His z.</param>
    public Covered Of(int fromXCm, int fromZCm, int atXCm, int atZCm)
    {
        Asked?.Invoke();
        return CoverRule.Between(Ground, fromXCm, fromZCm, atXCm, atZCm, things, Reach).By;
    }
}
