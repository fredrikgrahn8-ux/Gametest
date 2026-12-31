namespace Gametest.Rules.BotCheck.Trades;

/// <summary>Why an expedition of a bot ended.</summary>
public enum EndReason
{
    /// <summary>It came home and was paid.</summary>
    Paid,

    /// <summary>The world did not let it in.</summary>
    NotLetIn,

    /// <summary>It lost its connection.</summary>
    Lost,

    /// <summary>It got nowhere, or no way leads there.</summary>
    NoWay,

    /// <summary>It did not get the tool the work needs.</summary>
    NoTool,

    /// <summary>The order is another's.</summary>
    OrderIsAnothers,

    /// <summary>There is no ore in the silo.</summary>
    SiloIsEmpty,

    /// <summary>The second hand never came to a step that needs two, or left it.</summary>
    NoSecondHand,

    /// <summary>The work at the silo stopped and did not go on.</summary>
    WorkStopped,

    /// <summary>It went down.</summary>
    Down,

    /// <summary>Nobody buys what it brought home.</summary>
    NobodyBuys,

    /// <summary>The evening was over before it was done.</summary>
    OutOfTime,
}

/// <summary>How an expedition of a bot ended.</summary>
/// <param name="Reason">Why.</param>
/// <param name="Leg">The leg it was on.</param>
/// <param name="Detail">What there is to say beside that.</param>
public sealed record Ending(EndReason Reason, Leg Leg, string Detail)
{
    /// <summary>Whether it came home paid.</summary>
    public bool CameHome => Reason == EndReason.Paid;
}
