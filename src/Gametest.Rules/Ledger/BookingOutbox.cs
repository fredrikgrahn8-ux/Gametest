using Gametest.Logic.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Ledger;

/// <summary>
/// The bookings a cell server has sent and not had answered. Each is sent again with the same key every
/// <see cref="RetryMs"/> until a reply settles it, so the economy service books it once however often it arrives.
/// Pure: the caller gives the time.
/// </summary>
public sealed class BookingOutbox
{
    /// <summary>Milliseconds before an unanswered booking is sent again.</summary>
    public const long RetryMs = 1000;

    /// <summary>The most bookings waiting at once; a new one beyond is dropped.</summary>
    public const int MaxWaiting = 10_000;

    private readonly Dictionary<string, (BookRequest Request, long NextAt, bool Twice, int Sends)> waiting = [];

    /// <summary>Bookings answered Booked.</summary>
    public long Booked { get; private set; }

    /// <summary>Bookings answered Duplicate.</summary>
    public long Duplicates { get; private set; }

    /// <summary>Bookings answered with any refusal (Invalid, UnknownAccount, Lacking).</summary>
    public long Refused { get; private set; }

    /// <summary>Bookings dropped because too many were waiting.</summary>
    public long Dropped { get; private set; }

    /// <summary>How many are waiting for an answer.</summary>
    public int Waiting => waiting.Count;

    /// <summary>Adds a booking, due at once. One whose key already waits is ignored.</summary>
    /// <param name="request">The booking.</param>
    /// <param name="nowMs">The time, in milliseconds on any monotonic clock the caller keeps.</param>
    /// <param name="sendTwice">True to send it twice with its key the first time, so a refused duplicate is seen live.</param>
    public void Add(BookRequest request, long nowMs, bool sendTwice = false)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (waiting.ContainsKey(request.Key))
        {
            return;
        }

        if (waiting.Count >= MaxWaiting)
        {
            Dropped++;
            return;
        }

        waiting[request.Key] = (request, nowMs, sendTwice, 0);
    }

    /// <summary>
    /// The bookings to send now; each is next due <see cref="RetryMs"/> later. A send-twice booking is returned twice the
    /// first time it is sent, once on a resend.
    /// </summary>
    /// <param name="nowMs">The time, on the clock given to <see cref="Add"/>.</param>
    /// <param name="max">The most requests to return; the rest stay due.</param>
    /// <returns>The bookings to send.</returns>
    public IReadOnlyList<BookRequest> Due(long nowMs, int max = int.MaxValue)
    {
        List<BookRequest> due = [];
        foreach (var key in waiting.Keys.ToList())
        {
            if (due.Count >= max)
            {
                break;
            }

            var (request, nextAt, twice, sends) = waiting[key];
            if (nextAt > nowMs)
            {
                continue;
            }

            due.Add(request);
            sends++;
            if (twice && due.Count < max)
            {
                due.Add(request);
                sends++;
            }

            waiting[key] = (request, nowMs + RetryMs, false, sends);
        }

        return due;
    }

    /// <summary>
    /// How many times the booking waiting with <paramref name="key"/> has been handed out to send; 0 for a key that is not
    /// waiting. Read it before <see cref="Settle"/>: a Duplicate for a key sent more than once is most likely its own
    /// first send, booked, whose reply was lost.
    /// </summary>
    public int Sends(string key) => key is not null && waiting.TryGetValue(key, out var w) ? w.Sends : 0;

    /// <summary>Settles a booking by its key; a key that is not waiting is ignored.</summary>
    /// <param name="key">The key the reply carries.</param>
    /// <param name="outcome">What the economy service answered.</param>
    public void Settle(string key, BookOutcome outcome)
    {
        if (key is null || !waiting.Remove(key))
        {
            return;
        }

        switch (outcome)
        {
            case BookOutcome.Booked:
                Booked++;
                break;
            case BookOutcome.Duplicate:
                Duplicates++;
                break;
            default:
                Refused++;
                break;
        }
    }
}
