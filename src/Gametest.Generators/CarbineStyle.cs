namespace Gametest.Generators;

/// <summary>The receiver's outline seen from the side.</summary>
public enum ReceiverProfile
{
    /// <summary>A plain rectangle.</summary>
    Box,

    /// <summary>The two top corners cut 12 mm.</summary>
    Chamfered,

    /// <summary>All four corners cut 6 mm.</summary>
    Bevelled,
}

/// <summary>The stock's outline seen from the side.</summary>
public enum StockShape
{
    /// <summary>Dropping 50 mm at the butt.</summary>
    Wedge,

    /// <summary>As deep as the receiver all along.</summary>
    Straight,

    /// <summary>Dropping 50 mm at the butt and rising 10 mm at the comb.</summary>
    Tapered,
}

/// <summary>
/// A shape option for the carbine: it changes outlines only, never measures or attachments.
/// </summary>
/// <param name="Name">The candidate's name, such as <c>c1</c>.</param>
/// <param name="Receiver">The receiver's profile.</param>
/// <param name="Stock">The stock's shape.</param>
/// <param name="MagazineRake">The fraction of the magazine's length that its bottom moves forward.</param>
public sealed record CarbineStyle(string Name, ReceiverProfile Receiver, StockShape Stock, float MagazineRake)
{
    /// <summary>Today's form.</summary>
    public static CarbineStyle Plain { get; } = new("c1", ReceiverProfile.Box, StockShape.Wedge, 0f);

    /// <summary>The six candidates, in order.</summary>
    public static IReadOnlyList<CarbineStyle> Candidates { get; } =
    [
        Plain,
        new("c2", ReceiverProfile.Chamfered, StockShape.Wedge, 0.15f),
        new("c3", ReceiverProfile.Box, StockShape.Straight, 0.15f),
        new("c4", ReceiverProfile.Chamfered, StockShape.Tapered, 0f),
        new("c5", ReceiverProfile.Bevelled, StockShape.Tapered, 0.15f),
        new("c6", ReceiverProfile.Bevelled, StockShape.Straight, 0f),
    ];

    /// <summary>The candidate of that name, or null.</summary>
    public static CarbineStyle? Named(string name) => Candidates.FirstOrDefault(c => c.Name == name);
}
