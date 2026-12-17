using System.Net;
using System.Net.Sockets;
using Gametest.Rules;

namespace Gametest.CellServer;

/// <summary>
/// The direct shadow route, chosen by <c>SHADOWS=direct</c> for measurement 7 only: one UDP socket per cell server on
/// 127.0.0.1, port <see cref="ShadowRoutes.PortOf"/>. It carries the same <c>ShadowCopies</c> bytes NATS carries, and
/// hands what it receives to the inbox, so they meet the same fencing check.
/// </summary>
internal sealed class DirectShadows : IAsyncDisposable
{
    private readonly UdpClient socket;
    private readonly Action<byte[]> received;
    private readonly TextWriter log;

    // Each kind of failed send is said once.
    private readonly HashSet<SocketError> failuresSaid = [];

    private DirectShadows(UdpClient socket, Action<byte[]> received, TextWriter log)
    {
        this.socket = socket;
        this.received = received;
        this.log = log;
    }

    /// <summary>
    /// Binds 127.0.0.1 on this server's port; what arrives there goes to <paramref name="received"/>, and failed
    /// sends are said on <paramref name="log"/>, the host's log.
    /// </summary>
    public static DirectShadows Open(int server, Action<byte[]> received, TextWriter log)
    {
        ArgumentNullException.ThrowIfNull(received);
        ArgumentNullException.ThrowIfNull(log);
        return new(new UdpClient(new IPEndPoint(IPAddress.Loopback, ShadowRoutes.PortOf(server))), received, log);
    }

    /// <summary>Sends to a neighbour's port. A send that fails is logged once per kind of failure, and the turn goes on.</summary>
    public void Send(int neighbour, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            socket.Send(data, data.Length, new IPEndPoint(IPAddress.Loopback, ShadowRoutes.PortOf(neighbour)));
        }
        catch (SocketException e)
        {
            if (failuresSaid.Add(e.SocketErrorCode))
            {
                log.WriteLine($"sending shadows direct to cell server {neighbour} failed: {e.Message}");
            }
        }
    }

    /// <summary>A part for the supervisor: the receive loop.</summary>
    public async Task ListenAsync(CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            UdpReceiveResult result;
            try
            {
                result = await socket.ReceiveAsync(cancellation).ConfigureAwait(false);
            }
            catch (SocketException e) when (e.SocketErrorCode is SocketError.ConnectionReset or SocketError.ConnectionRefused)
            {
                // A datagram sent earlier found no listener; on some systems that surfaces on the next receive.
                continue;
            }

            received(result.Buffer);
        }
    }

    public ValueTask DisposeAsync()
    {
        socket.Dispose();
        return ValueTask.CompletedTask;
    }
}
