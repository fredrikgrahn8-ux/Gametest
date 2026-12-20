namespace Gametest.Logic;

/// <summary>A fixed, always-working source in the world, strong enough to be sensed from far away.</summary>
/// <param name="Id">The site's id.</param>
/// <param name="XCm">The x position in centimetres.</param>
/// <param name="ZCm">The z position in centimetres.</param>
/// <param name="Strengths">What the site gives off.</param>
public sealed record WorkSite(int Id, int XCm, int ZCm, ChannelStrengths Strengths)
{
    /// <summary>
    /// The ridge work site: id 1, 1450 m east of the origin and beyond the ridge. The strengths are the AI's first
    /// figures, to be judged by play: heat 600, sound 1000, vibration 1500, light 0.
    /// </summary>
    public static WorkSite Ridge { get; } = new(1, 145_000, 0, new ChannelStrengths(600, 1000, 1500, 0));

    /// <summary>The work sites in the world: the ridge site.</summary>
    public static IReadOnlyList<WorkSite> InWorld { get; } = [Ridge];
}
