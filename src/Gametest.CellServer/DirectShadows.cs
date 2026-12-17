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
    private bool sendFailedSaid;

    private DirectShadows(UdpClient socket, Action<byte[]> received)
    {
        this.socket = socket;
        this.received = received;
    }

    /// <summary>Binds 127.0.0.1 on this server's port; what arrives there goes to <paramref name="received"/>.</summary>
    public static DirectShadows Open(int server, Action<byte[]> received)
    {
        ArgumentNullException.ThrowIfNull(received);
        return new(new UdpClient(new IPEndPoint(IPAddress.Loopback, ShadowRoutes.PortOf(server))), received);
    }

    /// <summary>Sends to a neighbour's port. A send that fails is logged once, and the turn goes on.</summary>
    public void Send(int neighbour, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            socket.Send(data, data.Length, new IPEndPoint(IPAddress.Loopback, ShadowRoutes.PortOf(neighbour)));
        }
        catch (SocketException e)
        {
            if (!sendFailedSaid)
            {
                sendFailedSaid = true;
                Console.WriteLine($"sending shadows direct to cell server {neighbour} failed: {e.Message}");
            }
        }
    }

    /// <summary>A part for the supervisor: the receive loop.</summary>
    public async Task ListenAsync(CancellationToken cancellation)
    {
        while (true)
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
