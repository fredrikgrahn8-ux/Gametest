using Gametest.Rules.Protocol;

namespace Gametest.Rules.Services;

/// <summary>A service of the service host. It is reached only through messages: bytes in, bytes out.</summary>
public interface IServiceModule
{
    string Name { get; }

    string Responsibility { get; }

    /// <summary>The subject the module answers on, <see cref="Subjects.ServiceHello"/> of its name.</summary>
    string Subject { get; }

    /// <summary>The reply to a request, or null for no reply.</summary>
    byte[]? Answer(byte[] request);
}

/// <summary>A module that answers <c>hello</c> with its name and responsibility, and anything else with silence.</summary>
public abstract class ServiceModule(string name, string responsibility) : IServiceModule
{
    public string Name { get; } = name;

    public string Responsibility { get; } = responsibility;

    public string Subject { get; } = Subjects.ServiceHello(name);

    public virtual byte[]? Answer(byte[] request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var hello = Codec.TryDecodeInternal<HelloRequest>(request);
        return hello is { } && hello.IsValid() ? Codec.EncodeInternal(new HelloReply(Name, Responsibility)) : null;
    }
}
