using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>How it is with one who is down in a world where one can call for help (<see cref="DistressFacts"/>).</summary>
/// <param name="SecondsLeft">The seconds until one wakes; 0 when it is due and the ledger has not booked it yet.</param>
public sealed record DistressHere(int SecondsLeft)
{
    /// <summary>Whether the server has said that help is on its way.</summary>
    public bool Called { get; init; }

    /// <summary>Whether the call has just been sent, and nobody has answered yet.</summary>
    public bool Calling { get; init; }

    /// <summary>Whether the last call was lost, and it takes a new hold.</summary>
    public bool WasLost { get; init; }

    /// <summary>How far the key has been held, 0 to 1.</summary>
    public float HoldShare { get; init; }

    /// <summary>The seconds that the key must be held still.</summary>
    public int HoldSeconds { get; init; }

    /// <summary>Whether anything is left behind where one fell.</summary>
    public bool LeavesBackpack { get; init; }
}

/// <summary>A backpack that somebody left, within reach of a hand.</summary>
/// <param name="Id">Its thing's id.</param>
/// <param name="Ore">The ore in it.</param>
/// <param name="Things">How many things lie in it.</param>
public sealed record BackpackHere(int Id, int Ore, int Things)
{
    /// <summary>Whether it is the player's own.</summary>
    public bool IsYours { get; init; }

    /// <summary>The place of the player who left it, as in "Player 2"; 0 when it is not known.</summary>
    public byte Place { get; init; }

    /// <summary>Whether the player can carry any of it.</summary>
    public bool Fits { get; init; }

    /// <summary>Why some of it stays.</summary>
    public EmptiedStays Stays { get; init; }
}

/// <summary>Where the player's own backpack lies.</summary>
/// <param name="Side">From which side it is, as the player looks.</param>
/// <param name="Metres">How far off.</param>
public sealed record BackpackLies(GuiSide Side, int Metres);
