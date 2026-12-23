namespace Gametest.Rules;

/// <summary>
/// The world's clock: a day is four hours, the time of day is a number of milliseconds into it, and every
/// cell server works it out from one origin. An instance is a client's local copy of it, set and gently corrected
/// from the server's samples.
/// </summary>
public sealed class DayClock
{
    /// <summary>A day, in milliseconds. The AI's first figure; the owner changes it by playing.</summary>
    public const uint DayLengthMs = 14_400_000;

    /// <summary>Sunrise: a quarter of the day.</summary>
    public const uint SunriseMs = DayLengthMs / 4;

    /// <summary>Noon: half of the day.</summary>
    public const uint NoonMs = DayLengthMs / 2;

    /// <summary>Sunset: three quarters of the day.</summary>
    public const uint SunsetMs = DayLengthMs / 4 * 3;

    /// <summary>The time a preset without a "clock" starts at: 10:00 on the 24-hour face.</summary>
    public const uint DefaultStartAtMs = DayLengthMs / 24 * 10;

    /// <summary>A correction this large or larger is taken at once; a smaller one is slewed.</summary>
    public const double SnapMs = 2_000;

    /// <summary>The most a slew speeds up or slows down the clock: a tenth.</summary>
    public const double MaxSlew = 0.1;

    private const int MinutesPerDay = 24 * 60;
    private const int FaceLength = 5;

    private double _timeMs;
    private double _pendingMs;
    private long _localMs;
    private bool _fixed;

    /// <summary>Whether a sample has been taken yet; before that <see cref="Now"/> is 0 and means nothing.</summary>
    public bool HasTime { get; private set; }

    /// <summary>The time of day at <paramref name="nowUnixMs"/> for a clock that began at <paramref name="originUnixMs"/>.</summary>
    public static uint TimeOfDay(long nowUnixMs, long originUnixMs)
    {
        var sinceOrigin = (nowUnixMs - originUnixMs) % DayLengthMs;
        return (uint)(sinceOrigin < 0 ? sinceOrigin + DayLengthMs : sinceOrigin);
    }

    /// <summary>Whether the time of day is night: before sunrise (06:00) or from sunset (18:00) on.</summary>
    public static bool IsNight(uint dayMs) => dayMs < SunriseMs || dayMs >= SunsetMs;

    /// <summary>
    /// A time of day written "HH:MM" on a 24-hour face, mapped onto the four-hour day: "18:00" is the sunset.
    /// Anything else is refused.
    /// </summary>
    public static uint Parse(string face)
    {
        if (face is not { Length: FaceLength } || face[2] != ':'
            || !char.IsAsciiDigit(face[0]) || !char.IsAsciiDigit(face[1])
            || !char.IsAsciiDigit(face[3]) || !char.IsAsciiDigit(face[4]))
        {
            throw Refused(face);
        }

        var hours = ((face[0] - '0') * 10) + (face[1] - '0');
        var minutes = ((face[3] - '0') * 10) + (face[4] - '0');
        return hours > 23 || minutes > 59 ? throw Refused(face) : (uint)(((hours * 60) + minutes) * (DayLengthMs / MinutesPerDay));
    }

    /// <summary>A time of day on the 24-hour face, "HH:MM", the minute that has begun: what <see cref="Parse"/> reads.</summary>
    /// <param name="dayMs">The time of day in milliseconds; whole days are left out.</param>
    /// <returns>The face.</returns>
    public static string Face(uint dayMs)
    {
        var minutes = dayMs % DayLengthMs / (DayLengthMs / MinutesPerDay);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{minutes / 60:00}:{minutes % 60:00}");
    }

    /// <summary>
    /// Takes the server's time of day, as of local time <paramref name="localMs"/> (a monotonic clock). A pinned clock
    /// takes it at once, and so does a jump of two seconds or more; a smaller correction is slewed by <see cref="Now"/>.
    /// </summary>
    public void Sample(uint serverDayMs, bool fixedDay, long localMs)
    {
        var server = serverDayMs % DayLengthMs;
        if (!HasTime)
        {
            _localMs = localMs;
            HasTime = true;
            Take(server, fixedDay);
            return;
        }

        Advance(localMs);
        var error = Wrap(server - _timeMs);
        if (fixedDay || Math.Abs(error) >= SnapMs)
        {
            Take(server, fixedDay);
        }
        else
        {
            _fixed = false;
            _pendingMs = error;
        }
    }

    /// <summary>The time of day at local time <paramref name="localMs"/>: the newest sample advanced by local time.</summary>
    public uint Now(long localMs)
    {
        if (!HasTime)
        {
            return 0;
        }

        Advance(localMs);
        return (uint)((long)Math.Round(_timeMs) % DayLengthMs);
    }

    private static InvalidDataException Refused(string? face) =>
        new($"The clock time \"{face}\" is not HH:MM, from 00:00 to 23:59.");

    // The error of one clock against another, the short way round the day: (-half a day, half a day].
    private static double Wrap(double differenceMs)
    {
        var d = differenceMs % DayLengthMs;
        if (d > DayLengthMs / 2.0)
        {
            return d - DayLengthMs;
        }
        else if (d <= -DayLengthMs / 2.0)
        {
            return d + DayLengthMs;
        }

        return d;
    }

    private void Take(uint server, bool fixedDay)
    {
        _timeMs = server;
        _pendingMs = 0;
        _fixed = fixedDay;
    }

    private void Advance(long localMs)
    {
        var elapsed = localMs - _localMs;
        if (elapsed <= 0)
        {
            return;
        }

        _localMs = localMs;
        if (_fixed)
        {
            return;
        }

        var slew = Math.Clamp(_pendingMs, -MaxSlew * elapsed, MaxSlew * elapsed);
        _pendingMs -= slew;
        var advanced = (_timeMs + elapsed + slew) % DayLengthMs;
        _timeMs = advanced < 0 ? advanced + DayLengthMs : advanced;
    }
}
