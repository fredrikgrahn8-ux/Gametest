namespace Gametest.Logic;

/// <summary>A percent for each channel: how much of its reach a channel keeps; 100 changes nothing.</summary>
/// <param name="Heat">The heat percent.</param>
/// <param name="Sound">The sound percent.</param>
/// <param name="Vibration">The vibration percent.</param>
/// <param name="Light">The light percent.</param>
public readonly record struct ChannelPercents(int Heat, int Sound, int Vibration, int Light)
{
    /// <summary>A clear day: 100 percent for every channel.</summary>
    public static ChannelPercents Neutral => new(100, 100, 100, 100);

    /// <summary>The percent of one channel.</summary>
    /// <param name="channel">Exactly one channel, not <see cref="Channels.None"/> and not a combination.</param>
    /// <returns>The percent of that channel.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The argument is not exactly one channel.</exception>
    public int Of(Channels channel) => channel switch
    {
        Channels.Heat => Heat,
        Channels.Sound => Sound,
        Channels.Vibration => Vibration,
        Channels.Light => Light,
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, "not exactly one channel"),
    };
}

/// <summary>
/// How the night and the weather change how far each channel carries. The figures are the AI's first, to be tuned by
/// play: one table, in percent.
/// </summary>
public static class Conditions
{
    private static readonly ChannelPercents Night = new(130, 150, 100, 300);
    private static readonly ChannelPercents Fog = new(60, 80, 100, 30);
    private static readonly ChannelPercents Rain = new(50, 50, 100, 60);

    /// <summary>
    /// The percent of each channel for a time of day and a weather: the weather's row, times the night row over 100
    /// when it is night, floored.
    /// </summary>
    /// <param name="night">Whether it is night.</param>
    /// <param name="weather">The weather.</param>
    /// <returns>The percents.</returns>
    public static ChannelPercents Of(bool night, Weather weather)
    {
        var row = weather switch
        {
            Weather.Fog => Fog,
            Weather.Rain => Rain,
            _ => ChannelPercents.Neutral,
        };
        if (!night)
        {
            return row;
        }

        return new ChannelPercents(
            row.Heat * Night.Heat / 100,
            row.Sound * Night.Sound / 100,
            row.Vibration * Night.Vibration / 100,
            row.Light * Night.Light / 100);
    }
}
