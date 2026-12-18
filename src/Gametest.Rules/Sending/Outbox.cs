using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules.Sending;

/// <summary>
/// Turns one receiver's full <see cref="WorldState"/> of a turn into the messages that go on the wire: a
/// <see cref="Rarely"/> and an <see cref="Effect"/> for each other whose values changed since they were last sent
/// (reliable), then the turn's positions in <see cref="Positions"/> chunks of at most <see cref="MaxPacketBytes"/>
/// encoded (unreliable). An other that was sent and is missing from a turn's full state is sent an
/// <see cref="OutOfRange"/> (reliable), so the receiver stops showing it. One outbox is kept per receiver.
/// </summary>
public sealed class Outbox(int receiverId)
{
    /// <summary>The most bytes one unreliable message to a client may encode to.</summary>
    public const int MaxPacketBytes = 1000;

    private Dictionary<int, Rarely> _rarely = [];
    private Dictionary<int, Effect> _effect = [];

    /// <summary>
    /// Everything to send to the receiver after this turn's full state, reliable ones first. An other missing from
    /// <paramref name="full"/> is sent an <see cref="OutOfRange"/> and forgotten, so it gets its <see cref="Rarely"/>
    /// and <see cref="Effect"/> again if it comes back. <paramref name="receiver"/> is the receiver's own state.
    /// </summary>
    public IReadOnlyList<(bool Reliable, IMessage Message)> Next(WorldState full, State receiver)
    {
        ArgumentNullException.ThrowIfNull(full);
        var others = full.Others.Where(o => o.PlayerId != receiverId).ToList();
        var sent = new List<(bool Reliable, IMessage Message)>();
        var rarely = new Dictionary<int, Rarely>(others.Count);
        var effect = new Dictionary<int, Effect>(others.Count);
        foreach (var other in others)
        {
            var r = new Rarely(other.PlayerId, other.Place, other.NoticesYou, other.Suit, other.Body);
            if (!_rarely.TryGetValue(other.PlayerId, out var lastRarely) || lastRarely != r)
            {
                sent.Add((true, r));
            }

            var e = new Effect(other.PlayerId, other.YourLock, other.Marked, other.WarnPercent);
            if (!_effect.TryGetValue(other.PlayerId, out var lastEffect) || lastEffect != e)
            {
                sent.Add((true, e));
            }

            rarely[other.PlayerId] = r;
            effect[other.PlayerId] = e;
        }

        foreach (var gone in _rarely.Keys.Where(id => !rarely.ContainsKey(id)))
        {
            sent.Add((true, new OutOfRange(gone)));
        }

        _rarely = rarely;
        _effect = effect;
        foreach (var chunk in Chunks(full.Turn, others.Select(o => new Moved(o.PlayerId, o.State)).ToList(), full.You))
        {
            sent.Add((false, chunk));
        }

        return sent;
    }

    /// <summary>
    /// Splits the turn's positions into chunks that each encode to at most <see cref="MaxPacketBytes"/>; the first
    /// carries <paramref name="you"/>. Each entry's size is measured on its own, and each chunk is measured whole and
    /// shortened if it still does not fit (the array header grows with the count).
    /// </summary>
    private static IEnumerable<Positions> Chunks(uint turn, List<Moved> moved, You? you)
    {
        var next = 0;
        var first = true;
        do
        {
            var carried = first ? you : null;
            var size = Encoded(new Positions(turn, [], carried));
            var count = 0;
            // Room for the array header to grow from one byte to three once it holds more than 15 entries.
            const int HeaderGrowth = 2;
            while (next + count < moved.Count)
            {
                var entry = MessagePackSerializer.Serialize(moved[next + count]).Length;
                if (size + entry + HeaderGrowth > MaxPacketBytes && count > 0)
                {
                    break;
                }

                size += entry;
                count++;
            }

            var chunk = new Positions(turn, moved.GetRange(next, count).ToArray(), carried);
            while (count > 1 && Encoded(chunk) > MaxPacketBytes)
            {
                count--;
                chunk = new Positions(turn, moved.GetRange(next, count).ToArray(), carried);
            }

            yield return chunk;
            next += count;
            first = false;
        }
        while (next < moved.Count);
    }

    private static int Encoded(Positions chunk) => Codec.Encode(chunk).Length;
}
