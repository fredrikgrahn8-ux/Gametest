using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>Constants both sides of the wire agree on.</summary>
public static class Protocol
{
    public const int Version = 1;
    public const int Port = 7777;
    public const string DiscoveryMagic = "gametest-discover";

    /// <summary>
    /// How many turns a client counts in a second: <see cref="PlayerState.Turn"/> goes up by this many each second, so
    /// the cell can take a speed from two states. The client sends one state a turn; a bot sends less often and sets
    /// the turn from the time since its welcome.
    /// </summary>
    public const int ClientTurnsPerSecond = 15;
}

/// <summary>A character's place: centimetres on the ground plane, heading in hundredths of a degree.</summary>
[MessagePackObject]
public readonly record struct State(
    [property: Key(0)] int XCm,
    [property: Key(1)] int ZCm,
    [property: Key(2)] short HeadingCentiDegrees);

[MessagePackObject]
[UnionTag(typeof(PlayerState), 0)]
[UnionTag(typeof(Welcome), 1)]
[UnionTag(typeof(WorldState), 2)]
[UnionTag(typeof(PlayerLeft), 3)]
[UnionTag(typeof(TestInfo), 4)]
[UnionTag(typeof(Mark), 5)]
[UnionTag(typeof(ClearMark), 6)]
public interface IMessage
{
}

/// <summary>Client to server, unreliable: the client's own state.</summary>
[MessagePackObject]
public sealed record PlayerState(
    [property: Key(0)] uint Turn,
    [property: Key(1)] State State) : IMessage;

/// <summary>
/// Server to client, reliable: the answer to a login. <paramref name="Helmet"/> is the player's own helmet, a
/// <c>Gametest.Logic.HelmetKind</c> as a byte: 0 simple, 1 sensor.
/// </summary>
[MessagePackObject]
public sealed record Welcome(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] uint Turn,
    [property: Key(2)] State Place,
    [property: Key(3)] string ServerCommit,
    [property: Key(4)] byte Helmet = 0) : IMessage;

/// <summary>
/// One other player's state in a <see cref="WorldState"/>: <paramref name="NoticesYou"/> is how this other takes in
/// the receiver (a <c>Gametest.Logic.Perception</c> as a byte, 0 not noticed), and <paramref name="Place"/> the
/// other's preset place number, counted from 1, or 0 when it is not known. Between the servers, in
/// <see cref="ShadowCopies"/>, NoticesYou is 0: each receiver's own cell works it out. <paramref name="YourLock"/> is
/// the receiver's lock on this other in whole percent, rounded down, 0 to 100; 0 when the receiver has not marked it,
/// and always 0 between the servers. <paramref name="Marked"/> is whether the receiver holds a mark on this other, a
/// lock still at 0 % too; always false between the servers. <paramref name="WarnPercent"/> is this other's lock on the
/// receiver in whole percent, rounded down, once it has reached the receiver's helmet's threshold
/// (<c>Gametest.Logic.Helmet.WarnsAt</c>); 0 below it, when this other has no lock on the receiver, and always 0
/// between the servers.
/// <para>
/// The last three keys are for the servers only, and always 0 to a client: <paramref name="Helmet"/> is this other's
/// helmet (a <c>Gametest.Logic.HelmetKind</c> as a byte, 0 simple, 1 sensor), so a lock on it climbs at its rate;
/// <paramref name="LockTarget"/> is the player this other holds a lock on, 0 for none, and
/// <paramref name="LockQuality"/> that lock in tenths of a percent, 0 to 1000, so the target's own cell can warn it.
/// </para>
/// </summary>
[MessagePackObject]
public sealed record Other(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] State State,
    [property: Key(2)] byte NoticesYou = 0,
    [property: Key(3)] byte Place = 0,
    [property: Key(4)] byte YourLock = 0,
    [property: Key(5)] bool Marked = false,
    [property: Key(6)] byte WarnPercent = 0,
    [property: Key(7)] byte Helmet = 0,
    [property: Key(8)] int LockTarget = 0,
    [property: Key(9)] int LockQuality = 0);

/// <summary>Server to client, unreliable: where the other players are.</summary>
[MessagePackObject]
public sealed record WorldState(
    [property: Key(0)] uint Turn,
    [property: Key(1)] Other[] Others) : IMessage;

/// <summary>Server to client, reliable: a player is gone.</summary>
[MessagePackObject]
public sealed record PlayerLeft(
    [property: Key(0)] int PlayerId) : IMessage;

/// <summary>
/// Server to client, reliable, only when the preset shows the border: the cell server the player is on, and
/// where the borders are.
/// </summary>
[MessagePackObject]
public sealed record TestInfo(
    [property: Key(0)] int CellServer,
    [property: Key(1)] BorderSegment[] Borders) : IMessage;

/// <summary>
/// Client to server, reliable: mark the nearest other player within range and start a lock on it. A client that
/// already has a lock, or has no one within range, changes nothing.
/// </summary>
[MessagePackObject]
public sealed record Mark : IMessage;

/// <summary>Client to server, reliable: let go of the mark; the lock falls to 0 at once. Without a mark it changes nothing.</summary>
[MessagePackObject]
public sealed record ClearMark : IMessage;

/// <summary>The gateway's answer to LAN discovery.</summary>
[MessagePackObject]
public sealed record DiscoveryReply(
    [property: Key(0)] int ProtocolVersion,
    [property: Key(1)] string Commit,
    [property: Key(2)] int? PullRequest);
