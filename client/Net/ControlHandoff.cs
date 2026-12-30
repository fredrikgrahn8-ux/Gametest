using System.Net;
using System.Net.Sockets;
using System.Text;
using Gametest.Rules;

namespace Gametest.Client.Net;

/// <summary>
/// The words <c>take</c> and <c>front</c>, and which of the two is heard (<see cref="HeardWindow"/>), between the two test-match processes over loopback UDP, and what they say of coming along
/// (<see cref="ComradeTalk"/>). Slot 1 listens on the first port of a pair and slot 2 on the next (two processes cannot bind
/// the same port, and two test matches have a pair each, <see cref="HandoffPorts"/>); each sends to the other's. Polled, no
/// threads. The server is told nothing by it.
/// </summary>
public sealed class ControlHandoff : IDisposable
{
    private const int MostWaiting = 100;
    private static readonly byte[] Word = Encoding.ASCII.GetBytes("take");
    private static readonly byte[] Front = Encoding.ASCII.GetBytes("front");
    private static readonly byte[] OtherHears = Encoding.ASCII.GetBytes("hears other");
    private static readonly byte[] OwnHears = Encoding.ASCII.GetBytes("hears own");

    private readonly UdpClient socket;
    private readonly IPEndPoint other;
    private readonly Queue<string> heard = new();
    private bool heardFront;
    private bool? heardHears;

    public ControlHandoff(int slot, int pair)
    {
        other = new IPEndPoint(IPAddress.Loopback, HandoffPorts.Of(slot == 1 ? 2 : 1, pair));
        socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, HandoffPorts.Of(slot, pair)));
    }

    /// <summary>Whether a loopback port is free now.</summary>
    public static bool IsFree(int port)
    {
        try
        {
            using var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /// <summary>Sends <c>take</c> to the other window.</summary>
    public void SendTake() => Send(Word);

    /// <summary>Tells the other window that this one is in front (<see cref="BehindDraws"/>).</summary>
    public void SayFront() => Send(Front);

    /// <summary>True when the other has said so since the last call, as <see cref="PollTake"/> read it.</summary>
    public bool TakeFront()
    {
        var was = heardFront;
        heardFront = false;
        return was;
    }

    /// <summary>Tells the other window whether the one without the keys is heard.</summary>
    public void SayHears(bool other) => Send(other ? OtherHears : OwnHears);

    /// <summary>What the other has said of that since the last call, as <see cref="PollTake"/> read it; null for nothing.</summary>
    public bool? TakeHears()
    {
        var was = heardHears;
        heardHears = null;
        return was;
    }

    /// <summary>Sends a line to the other window.</summary>
    public void Say(string line) => Send(Encoding.ASCII.GetBytes(line));

    /// <summary>The next line but those words that <see cref="PollTake"/> read; false when there is none.</summary>
    public bool TryHear(out string line)
    {
        var any = heard.TryDequeue(out var next);
        line = next ?? "";
        return any;
    }

    private void Send(byte[] word)
    {
        try
        {
            socket.Send(word, other);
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
                if (data.AsSpan().SequenceEqual(Word))
                {
                    taken = true;
                }
                else if (data.AsSpan().SequenceEqual(Front))
                {
                    heardFront = true;
                }
                else if (data.AsSpan().SequenceEqual(OtherHears) || data.AsSpan().SequenceEqual(OwnHears))
                {
                    heardHears = data.AsSpan().SequenceEqual(OtherHears);
                }
                else if (heard.Count < MostWaiting)
                {
                    heard.Enqueue(Encoding.ASCII.GetString(data));
                }
            }
        }
        catch (SocketException)
        {
            // Windows reports an earlier send to a closed port here (WSAECONNRESET); the next poll is clean.
        }

        return taken;
    }

    /// <summary>A window that goes is heard no more, and the other has its own sound again.</summary>
    public void Dispose()
    {
        SayHears(false);
        socket.Dispose();
    }
}
