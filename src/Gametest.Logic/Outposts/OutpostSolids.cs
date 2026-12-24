namespace Gametest.Logic.Outposts;

/// <summary>The outpost's solids in the world: the plan's own (<see cref="OutpostPlan.Solids"/>), at the town's middle.</summary>
public static class OutpostSolids
{
    /// <summary>Every one of the plan's, in its order.</summary>
    public static IReadOnlyList<Solid> All { get; } =
    [
        .. OutpostPlan.Solids.Select(s => new Solid(
            new Obstacle(Outpost.XCm + s.On.WestCm, Outpost.ZCm + s.On.SouthCm, Outpost.XCm + s.On.EastCm, Outpost.ZCm + s.On.NorthCm),
            s.HighCm)),
    ];
}
