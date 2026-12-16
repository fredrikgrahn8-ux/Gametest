using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Gametest.Client.Net;

/// <summary>
/// The word <c>take</c> between the two test-match processes over loopback UDP. Slot 1 listens on 7779 and
/// slot 2 on 7780 (two processes cannot bind the same port); each sends to the other's. Polled, no threads.
/// It carries nothing about the game.
/// </summary>
public sealed class ControlHandoff : IDisposable
{
    private const int SlotOnePort = 7779;
    private const int SlotTwoPort = 7780;
    private static readonly byte[] Word = Encoding.ASCII.GetBytes("take");

    private readonly UdpClient socket;
    private readonly IPEndPoint other;

    public ControlHandoff(int slot)
    {
        other = new IPEndPoint(IPAddress.Loopback, PortFor(slot == 1 ? 2 : 1));
        socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, PortFor(slot)));
    }

    /// <summary>The loopback port the given slot listens on.</summary>
    public static int PortFor(int slot) => slot == 1 ? SlotOnePort : SlotTwoPort;

    /// <summary>Sends <c>take</c> to the other window.</summary>
    public void SendTake()
    {
        try
        {
            socket.Send(Word, other);
        }
        catch (SocketException)
        {
            // The other window is not listening (yet); nothing to hand over to.
        }
    }

    /// <summary>True when a <c>take</c> arrived since the last call.</summary>
    public bool PollTake()
    {
        var taken = false;
        try
        {
            while (socket.Available > 0)
            {
                IPEndPoint? from = null;
                var data = socket.Receive(ref from);
                taken |= data.AsSpan().SequenceEqual(Word);
            }
        }
        catch (SocketException)
        {
            // Windows reports an earlier send to a closed port here (WSAECONNRESET); the next poll is clean.
        }

        return taken;
    }

    public void Dispose() => socket.Dispose();
}
