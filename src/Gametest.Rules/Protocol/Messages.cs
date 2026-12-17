using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>Constants both sides of the wire agree on.</summary>
public static class Protocol
{
    public const int Version = 1;
    public const int Port = 7777;
    public const string DiscoveryMagic = "gametest-discover";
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
public interface IMessage
{
}

/// <summary>Client to server, unreliable: the client's own state.</summary>
[MessagePackObject]
public sealed record PlayerState(
    [property: Key(0)] uint Turn,
    [property: Key(1)] State State) : IMessage;

/// <summary>Server to client, reliable: the answer to a login.</summary>
[MessagePackObject]
public sealed record Welcome(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] uint Turn,
    [property: Key(2)] State Place,
    [property: Key(3)] string ServerCommit) : IMessage;

/// <summary>One other player's state in a <see cref="WorldState"/>.</summary>
[MessagePackObject]
public sealed record Other(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] State State);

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

/// <summary>The gateway's answer to LAN discovery.</summary>
[MessagePackObject]
public sealed record DiscoveryReply(
    [property: Key(0)] int ProtocolVersion,
    [property: Key(1)] string Commit,
    [property: Key(2)] int? PullRequest);
