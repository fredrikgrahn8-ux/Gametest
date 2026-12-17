using MessagePack;

namespace Gametest.Rules.Protocol;

// The one call every service module answers. Like the other internal messages, these never reach a client.

/// <summary>Service host to a module, request: who are you, and what are you for?</summary>
[MessagePackObject]
public sealed record HelloRequest(
    [property: Key(0)] string From) : IInternalMessage
{
    public bool IsValid() => !string.IsNullOrEmpty(From);
}

/// <summary>A module to the service host: its name and what it is responsible for.</summary>
[MessagePackObject]
public sealed record HelloReply(
    [property: Key(0)] string Service,
    [property: Key(1)] string Responsibility) : IInternalMessage
{
    public bool IsValid() => !string.IsNullOrEmpty(Service) && !string.IsNullOrEmpty(Responsibility);
}
