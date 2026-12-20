namespace Gametest.Rules;

/// <summary>The look of a footprint, the AI's first, plain one, for the owner to judge by playing.</summary>
public static class TraceLook
{
    /// <summary>The alpha of a footprint that was just laid.</summary>
    public const float FullAlpha = 0.6f;

    /// <summary>The alpha of a footprint: 0.6 times its freshness; a freshness above 100 counts as 100.</summary>
    /// <param name="freshPercent">The freshness as the wire carries it.</param>
    /// <returns>The alpha, 0 to 0.6.</returns>
    public static float Alpha(byte freshPercent) => FullAlpha * Math.Min(freshPercent, (byte)100) / 100f;
}
