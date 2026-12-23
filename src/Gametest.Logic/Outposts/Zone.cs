namespace Gametest.Logic.Outposts;

/// <summary>The kind of protection a place has (concept 3.3). The values are fixed: they travel as a byte.</summary>
public enum Zone : byte
{
    /// <summary>No one comes. Everything outside the town.</summary>
    FreeLand = 0,

    /// <summary>No open violence: no shot is fired by, or at, anyone in it.</summary>
    Town = 1,
}

/// <summary>What stands at the outpost. The values are fixed.</summary>
public enum OutpostPlace : byte
{
    /// <summary>None of them.</summary>
    None = 0,

    /// <summary>The board with the foundry's order.</summary>
    Board = 1,

    /// <summary>The buyer's counter.</summary>
    Counter = 2,

    /// <summary>The lockers.</summary>
    Locker = 3,

    /// <summary>The gate towards the valley: a mark on the line, nothing to act on.</summary>
    Gate = 4,

    /// <summary>The bank's desk.</summary>
    Bank = 5,
}

/// <summary>Where one of the outpost's places stands, in centimetres.</summary>
public readonly record struct OutpostSpot(OutpostPlace Place, int XCm, int ZCm);
