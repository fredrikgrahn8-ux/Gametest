namespace Gametest.Rules.BotCheck;

/// <summary>One booking or save a bot sent with a fence number: the cell server it names, the number, and when.</summary>
public sealed record FencedRow(int Server, long Fence, DateTimeOffset At);

/// <summary>
/// Measurement 5: a cell server was frozen and then woken after the registry replaced it. Of what it sent then,
/// <paramref name="Sent"/> bookings were put to the ledger, <paramref name="Booked"/> of them were booked (none should be),
/// and <paramref name="SavesTaken"/> saves were taken from it (none should be). <see cref="StoppedFirst"/> is whether it
/// stopped on the world module's verdict before it sent any booking.
/// </summary>
public sealed record MeasurementFive(int Server, int Sent, int Booked, int SavesTaken)
{
    /// <summary>
    /// Whether the woken server stopped on the world module's verdict and sent nothing: in a turn its report goes out
    /// before its bookings, so the <c>Replaced</c> verdict can stop it before it books anything.
    /// </summary>
    public bool StoppedFirst { get; init; }

    /// <summary>
    /// Counts the rows of the woken server: its <see cref="FencedRow.Server"/> is <paramref name="server"/>, its fence is
    /// below <paramref name="registeredNow"/> (the number now registered), and it came at or after
    /// <paramref name="frozenAt"/> plus <see cref="Registry.ReplaceAfter"/>. <paramref name="stopped"/> is whether the
    /// server's log showed <c>it stops</c> after it was woken; it stopped first when it did and sent nothing.
    /// </summary>
    public static MeasurementFive Of(
        int server, DateTimeOffset frozenAt, long registeredNow,
        IReadOnlyList<FencedRow> booked, IReadOnlyList<FencedRow> refused, IReadOnlyList<FencedRow> saves, bool stopped = false)
    {
        ArgumentNullException.ThrowIfNull(booked);
        ArgumentNullException.ThrowIfNull(refused);
        ArgumentNullException.ThrowIfNull(saves);
        var from = frozenAt + Registry.ReplaceAfter;
        int Count(IReadOnlyList<FencedRow> rows) => rows.Count(r => r.Server == server && r.Fence < registeredNow && r.At >= from);
        var bookedCount = Count(booked);
        var sent = bookedCount + Count(refused);
        return new MeasurementFive(server, sent, bookedCount, Count(saves)) { StoppedFirst = stopped && sent == 0 };
    }
}
