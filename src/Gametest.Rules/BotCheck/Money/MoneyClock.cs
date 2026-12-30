namespace Gametest.Rules.BotCheck.Money;

/// <summary>The time as the page shows it: the owner's, wherever the page is made.</summary>
public static class MoneyClock
{
    /// <summary>A time in Sweden, or in UTC on a machine without the data of the time zones.</summary>
    /// <param name="now">The time.</param>
    /// <param name="zone">The zone's name.</param>
    /// <returns>The time, and whether it is UTC.</returns>
    public static (DateTimeOffset At, bool IsUtc) Of(DateTimeOffset now, string zone = "Europe/Stockholm")
    {
        try
        {
            return (TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(zone)), false);
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return (now.ToUniversalTime(), true);
        }
    }
}
