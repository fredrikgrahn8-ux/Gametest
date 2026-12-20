using MessagePack;

namespace Gametest.Rules.Protocol;

// The saving service's messages. Like the other internal messages, these never reach a client.

/// <summary>One saved player: the hand-over that carries all of them, and the cell they stood in (level -1 for none). Turn and Fence are filled in a load answer only.</summary>
[MessagePackObject]
public sealed record SavedPlayer(
    [property: Key(0)] HandOver Player,
    [property: Key(1)] int CellLevel,
    [property: Key(2)] int CellX,
    [property: Key(3)] int CellZ,
    [property: Key(4)] uint Turn = 0,
    [property: Key(5)] long Fence = 0) : IInternalMessage
{
    public bool IsValid() => Player is not null && Player.IsValid() && CellLevel is >= -1 and <= CellKey.DeepestLevel;
}

/// <summary>A cell server to the saving service, request: keep these players as of this turn.</summary>
[MessagePackObject]
public sealed record SaveRequest(
    [property: Key(0)] int Server,
    [property: Key(1)] long Fence,
    [property: Key(2)] uint Turn,
    [property: Key(3)] SavedPlayer[] Players) : IInternalMessage
{
    public bool IsValid() =>
        Server >= 1 && Fence >= 0 && Players is not null && Players.All(p => p is not null && p.IsValid())
        && Players.Select(p => p.Player.PlayerId).Distinct().Count() == Players.Length;
}

/// <summary>The saving service's answer to a save: how many rows it wrote and how many it kept because they were newer.</summary>
[MessagePackObject]
public sealed record SaveReply(
    [property: Key(0)] uint Turn,
    [property: Key(1)] int Saved,
    [property: Key(2)] int Kept,
    [property: Key(3)] bool Fenced = false) : IInternalMessage
{
    public bool IsValid() => Saved >= 0 && Kept >= 0;
}

/// <summary>A cell server to the saving service, request: the players this server last saved.</summary>
[MessagePackObject]
public sealed record LoadRequest(
    [property: Key(0)] int Server) : IInternalMessage
{
    public bool IsValid() => Server >= 1;
}

/// <summary>The saving service's answer to a load: the saved players of the server.</summary>
[MessagePackObject]
public sealed record LoadReply(
    [property: Key(0)] int Server,
    [property: Key(1)] SavedPlayer[] Players) : IInternalMessage
{
    public bool IsValid() => Players is not null && Players.All(p => p is not null && p.IsValid());
}
