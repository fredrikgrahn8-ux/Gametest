using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>A place at the outpost that is within reach of a hand, and what the server has told that bears on it.</summary>
/// <param name="At">The place.</param>
public sealed record TownHere(OutpostPlace At)
{
    /// <summary>The buyer, the order and the silo's ore as last told, or null before the first.</summary>
    public OutpostNow? Now { get; init; }

    /// <summary>Whose the order is.</summary>
    public OrderIs Order { get; init; }

    /// <summary>The place of the player who has it, as in "Player 2"; 0 when it is not known who that is.</summary>
    public byte TakerPlace { get; init; }

    /// <summary>What lies in the player's locker and what goes with the player.</summary>
    public IReadOnlyList<LockerRow> Rows { get; init; } = [];

    /// <summary>Whether the player has the locker or the bank open: then the number keys are its rows'.</summary>
    public bool Open { get; init; }
}

/// <summary>How the foundry's order stands, for one player.</summary>
public enum OrderIs
{
    /// <summary>The server has not told.</summary>
    Unknown,

    /// <summary>No one has it.</summary>
    Free,

    /// <summary>The player has it.</summary>
    Yours,

    /// <summary>Another has it.</summary>
    Anothers,

    /// <summary>It is filled.</summary>
    Filled,
}

/// <summary>What there is to do next on an evening out from the outpost.</summary>
public enum GoalIs
{
    /// <summary>Take the order at the board.</summary>
    TakeOrder,

    /// <summary>Take the tools out of the locker.</summary>
    Pack,

    /// <summary>Fetch the ore at the silo.</summary>
    Fetch,

    /// <summary>Deliver on the order at the board.</summary>
    Deliver,

    /// <summary>Sell at the counter.</summary>
    Sell,
}

/// <summary>What there is to do next, and where: only what follows from what the server has told.</summary>
/// <param name="What">What.</param>
/// <param name="Side">From which side it is, as the player looks.</param>
/// <param name="Metres">How far off.</param>
public sealed record Goal(GoalIs What, GuiSide Side, int Metres);

/// <summary>What the evening has given so far, as the player's own window was told it (<see cref="EveningLog"/>).</summary>
/// <param name="Ore">The ore delivered and sold.</param>
/// <param name="Wh">The cells that came for it, in watt-hours.</param>
/// <param name="Noticed">How many times a buoy began to notice the player.</param>
/// <param name="LastNoticed">The line of the latest, or null.</param>
public sealed record EveningSum(int Ore, int Wh, int Noticed, string? LastNoticed)
{
    /// <summary>The ore delivered to an order that another has, who was paid for it.</summary>
    public int GivenOre { get; init; }
}
