namespace Gametest.Rules.Services;

/// <summary>One request received on a subject, and the way to answer it.</summary>
public sealed record BusRequest(byte[] Data, Func<byte[], CancellationToken, ValueTask> ReplyAsync);

/// <summary>A listening subject. Disposing it stops the listening.</summary>
public interface IBusSubscription : IAsyncDisposable
{
    IAsyncEnumerable<BusRequest> ReadAllAsync(CancellationToken cancellation);
}

/// <summary>The narrow seam to the message bus: only bytes cross it, so a module cannot share anything but them.</summary>
public interface IMessageBus
{
    /// <summary>Returns once the subscription is in place.</summary>
    Task<IBusSubscription> SubscribeAsync(string subject, CancellationToken cancellation);

    /// <summary>The reply, or null when none came in time or no one listens.</summary>
    Task<byte[]?> AskAsync(string subject, byte[] request, TimeSpan timeout, CancellationToken cancellation);
}
