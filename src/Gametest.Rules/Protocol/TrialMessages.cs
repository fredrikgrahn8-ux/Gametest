using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Server to client, reliable, to the player itself and never to another: how it stands with a fall where one practises (the
/// preset's "trial"). It comes when a player enters such a world, and then when anything but the turns changes: to one who falls
/// in the turn it falls in, and to one who stands up before the <see cref="PutBack"/> to where it stands. It comes also when another fall
/// puts off what is waited for.
/// </summary>
/// <param name="State">A <see cref="TrialState"/> as a byte.</param>
/// <param name="TurnsLeft">Server turns until that is over: until one stands up, or until all are whole; 0 when nothing goes on.</param>
/// <param name="What">What it fell by, a <see cref="TrialHit"/> as a byte; 0 when it does not lie there, or this server does not know.</param>
/// <param name="By">The preset place number of who shot it, counted from 1; 0 when it was not aware of them, or this server does not know.</param>
[MessagePackObject]
public sealed record TrialNow(
    [property: Key(0)] byte State,
    [property: Key(1)] int TurnsLeft,
    [property: Key(2)] byte What = 0,
    [property: Key(3)] byte By = 0) : IMessage;

/// <summary>How it stands with a fall. The values are fixed.</summary>
public enum TrialState : byte
{
    /// <summary>Nothing goes on: nobody has fallen since all were last whole.</summary>
    Whole = 0,

    /// <summary>It lies there.</summary>
    Down = 1,

    /// <summary>It is up, somebody has fallen, and not all are whole yet.</summary>
    Waits = 2,
}

/// <summary>What somebody fell by. The values are fixed.</summary>
public enum TrialHit : byte
{
    /// <summary>It is not known.</summary>
    Unknown = 0,

    /// <summary>An aimed shot.</summary>
    AimedShot = 1,

    /// <summary><i>Controlled Burst</i>, in a world with a fight.</summary>
    ControlledBurst = 2,

    /// <summary><i>Covering Fire</i>, in a world with a fight.</summary>
    CoveringFire = 3,
}
