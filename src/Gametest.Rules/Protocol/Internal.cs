using MessagePack;

namespace Gametest.Rules.Protocol;

// Messages between the servers over NATS. None of them ever reaches a client, so they are not in IMessage.
// Player ids and server ids start at 1, so 0 or less is never valid.

/// <summary>A message between the servers, which can say whether its decoded values make sense.</summary>
public interface IInternalMessage
{
    bool IsValid();
}

/// <summary>Gateway to world module, request: where does this new player start?</summary>
[MessagePackObject]
public sealed record JoinRequest(
    [property: Key(0)] int PlayerId) : IInternalMessage
{
    public bool IsValid() => PlayerId > 0;
}

/// <summary>World module to gateway: the cell server that owns the player's place, and the place.</summary>
[MessagePackObject]
public sealed record JoinReply(
    [property: Key(0)] int Server,
    [property: Key(1)] State Place) : IInternalMessage
{
    public bool IsValid() => Server > 0;
}

/// <summary>Cell server to world module, request: which preset is the world running?</summary>
[MessagePackObject]
public sealed record AssignmentRequest : IInternalMessage
{
    public bool IsValid() => true;
}

/// <summary>World module to cell server: the preset as JSON, so every server parses the same one.</summary>
[MessagePackObject]
public sealed record AssignmentReply(
    [property: Key(0)] string PresetJson) : IInternalMessage
{
    public bool IsValid() => PresetJson is not null;
}

/// <summary>Old owner to new owner: a player's whole state, including the last turn taken from its client.</summary>
[MessagePackObject]
public sealed record HandOver(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] State State,
    [property: Key(2)] uint? LastTurn) : IInternalMessage
{
    public bool IsValid() => PlayerId > 0;
}

/// <summary>Cell server to gateway: from now on, this player's messages go to this cell server.</summary>
[MessagePackObject]
public sealed record Route(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] int Server) : IInternalMessage
{
    public bool IsValid() => PlayerId > 0 && Server > 0;
}

/// <summary>Cell server to its neighbour: read copies of its players near the border. Not named Shadows, a reserved word in Visual Basic (CA1716).</summary>
[MessagePackObject]
public sealed record ShadowCopies(
    [property: Key(0)] int FromServer,
    [property: Key(1)] Other[] Players) : IInternalMessage
{
    public bool IsValid() => FromServer > 0 && Players is not null && Players.All(p => p is { PlayerId: > 0 });
}
