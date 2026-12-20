namespace Gametest.Rules.BotCheck;

/// <summary>One booking or save a bot sent with a fence number: the cell server it names, the number, and when.</summary>
public sealed record FencedRow(int Server, long Fence, DateTimeOffset At);

/// <summary>
/// Measurement 5: a cell server was frozen and then woken after the registry replaced it. Of what it sent then,
/// <paramref name="Sent"/> bookings were put to the ledger, <paramref name="Booked"/> of them were booked (none should be),
/// and <paramref name="SavesTaken"/> saves were taken from it (none should be).
/// </summary>
public sealed record MeasurementFive(int Server, int Sent, int Booked, int SavesTaken)
{
    /// <summary>
    /// Counts the rows of the woken server: its <see cref="FencedRow.Server"/> is <paramref name="server"/>, its fence is
    /// below <paramref name="registeredNow"/> (the number now registered), and it came at or after
    /// <paramref name="frozenAt"/> plus <see cref="Registry.ReplaceAfter"/>.
    /// </summary>
    public static MeasurementFive Of(
        int server, DateTimeOffset frozenAt, long registeredNow,
        IReadOnlyList<FencedRow> booked, IReadOnlyList<FencedRow> refused, IReadOnlyList<FencedRow> saves)
    {
        ArgumentNullException.ThrowIfNull(booked);
        ArgumentNullException.ThrowIfNull(refused);
        ArgumentNullException.ThrowIfNull(saves);
        var from = frozenAt + Registry.ReplaceAfter;
        int Count(IReadOnlyList<FencedRow> rows) => rows.Count(r => r.Server == server && r.Fence < registeredNow && r.At >= from);
        var bookedCount = Count(booked);
        return new MeasurementFive(server, bookedCount + Count(refused), bookedCount, Count(saves));
    }
}
