using Gametest.Rules.Protocol;

namespace Gametest.Rules.Load;

/// <summary>
/// Counts a cell server's load over a window of <see cref="WindowTurns"/> turns, without the engine: the time per
/// turn, the garbage collector's longest pause and the bytes to and from the players. Bytes are the encoded payload
/// length of each message to or from a player at the cell server; transport headers are not counted. Besides the window it keeps
/// figures of the whole run, counted only over turns with a player present (a turn-time histogram of
/// 100 microsecond buckets up to 1000 ms and an overflow bucket, and the run's longest turn and garbage collection
/// pause), which survive <see cref="TakeWindow"/>. Not thread-safe: feed it from the cell server's turn loop only.
/// </summary>
public sealed class LoadFigures
{
    /// <summary>The turns in one window: 50, five seconds at ten turns a second.</summary>
    public const int WindowTurns = 50;

    private const long TurnsPerSecond = 10;

    /// <summary>The width of a bucket of the run's turn-time histogram, 100 microseconds.</summary>
    private const int BucketMicros = 100;

    /// <summary>The longest turn the histogram tells apart, 1000 ms; a turn of this or more is in the overflow bucket.</summary>
    private const int HistogramMicros = 1_000_000;

    private const int Buckets = (HistogramMicros / BucketMicros) + 1;

    private readonly int _server;
    private readonly long[] _runHistogram = new long[Buckets];
    private long _runTurns;
    private int _runLongestTurn;
    private long _runLongestGcTicks;
    private int _sequence;
    private readonly List<int> _turnMicros = [];
    private long _playerTurns;
    private long _down;
    private long _up;
    private long _longestGcTicks;

    /// <summary>Starts a counter for the cell server <paramref name="server"/>.</summary>
    public LoadFigures(int server)
    {
        _server = server;
    }

    /// <summary>The turns counted in the window so far.</summary>
    public int TurnsInWindow => _turnMicros.Count;

    /// <summary>Counts one turn: the time it took and the players present in it. Call once per turn.</summary>
    public void Turn(TimeSpan took, IReadOnlyCollection<int> playersPresent)
    {
        ArgumentNullException.ThrowIfNull(playersPresent);
        var micros = (int)Math.Min(int.MaxValue, took.Ticks / 10);
        _turnMicros.Add(micros);
        _playerTurns += playersPresent.Count;
        if (playersPresent.Count > 0)
        {
            _runHistogram[Math.Min(Buckets - 1, micros / BucketMicros)]++;
            _runTurns++;
            _runLongestTurn = Math.Max(_runLongestTurn, micros);
        }
    }

    /// <summary>Counts one garbage collection pause; the longest in the window is kept.</summary>
    public void GcPause(TimeSpan pause)
    {
        _longestGcTicks = Math.Max(_longestGcTicks, pause.Ticks);
        _runLongestGcTicks = Math.Max(_runLongestGcTicks, pause.Ticks);
    }

    /// <summary>Counts <paramref name="bytes"/> sent to a player, down from the server.</summary>
    public void Sent(int playerId, int bytes)
    {
        _down += bytes;
    }

    /// <summary>Counts <paramref name="bytes"/> received from a player, up to the server.</summary>
    public void Received(int playerId, int bytes)
    {
        _up += bytes;
    }

    /// <summary>
    /// The figures of the window, then clears it (the run's figures stay). Null when no player-turn was counted. Percentiles are nearest rank:
    /// the value at position ceil(p/100 x n) of the sorted turn times.
    /// </summary>
    public ServerFigures? TakeWindow()
    {
        var turns = _turnMicros.Count;
        var playerTurns = _playerTurns;
        ServerFigures? figures = null;
        if (turns > 0 && playerTurns > 0)
        {
            _turnMicros.Sort();
            _sequence++;
            figures = new ServerFigures(
                _server,
                turns,
                (int)RoundedDivide(playerTurns, turns),
                NearestRank(50),
                NearestRank(99),
                _turnMicros[^1],
                (int)Math.Min(int.MaxValue, _longestGcTicks / 10),
                (int)Math.Min(int.MaxValue, RoundedDivide(_down * TurnsPerSecond, playerTurns)),
                (int)Math.Min(int.MaxValue, RoundedDivide(_up * TurnsPerSecond, playerTurns)),
                _sequence,
                (int)Math.Min(int.MaxValue, _runTurns),
                RunNearestRank(50),
                RunNearestRank(99),
                _runLongestTurn,
                (int)Math.Min(int.MaxValue, _runLongestGcTicks / 10));
        }

        _turnMicros.Clear();
        _playerTurns = 0;
        _down = 0;
        _up = 0;
        _longestGcTicks = 0;
        return figures;
    }

    // Nearest rank over the histogram: the lower edge of the bucket holding the turn at position ceil(p/100 x n); the
    // overflow bucket answers with the run's longest turn.
    private int RunNearestRank(int percent)
    {
        var rank = Math.Max(1, ((percent * _runTurns) + 99) / 100);
        long seen = 0;
        for (var bucket = 0; bucket < Buckets; bucket++)
        {
            seen += _runHistogram[bucket];
            if (seen >= rank)
            {
                return bucket == Buckets - 1 ? _runLongestTurn : bucket * BucketMicros;
            }
        }

        return _runLongestTurn;
    }

    private int NearestRank(int percent)
    {
        var rank = (percent * _turnMicros.Count + 99) / 100;
        return _turnMicros[Math.Max(1, rank) - 1];
    }

    private static long RoundedDivide(long numerator, long denominator) => (2 * numerator + denominator) / (2 * denominator);
}
