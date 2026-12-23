using Gametest.Logic.Work;

namespace Gametest.Rules.Sounds;

/// <summary>The lock's alarm: the loudest there is, and it rolls between the sides of the valley.</summary>
public static class AlarmSounds
{
    private const int EchoesInValley = 3;

    // The sides of the valley, as the sound comes back from them: how much later, how much weaker, how dull, and from which side.
    private static readonly (double DelayMs, double Db, double CutoffHz, double Turn)[] Echoes =
    [
        (840, -8, 1300, 0.9),
        (1730, -12, 850, -1.1),
        (2900, -17, 550, 2.6),
    ];

    /// <summary>The alarm and what comes back of it.</summary>
    /// <param name="seen">What the client knows.</param>
    /// <returns>The loops.</returns>
    public static IEnumerable<SoundLayer> Loops(SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        if (seen.Work is not { Alarm: true } work)
        {
            yield break;
        }

        var metres = work.Place.Metres;
        if (Loudness.At(Loudness.ReachMetres(Disturbances.AlarmSound, seen.Conditions), metres) is not { } heard)
        {
            yield break;
        }

        var cutoff = Air.CutoffHz(metres, seen.Weather);
        yield return new SoundLayer(Sound.Alarm, heard, work.Place, CutoffHz: cutoff, DelayMs: Air.DelayMs(metres), Key: "alarm");

        // Close by the echo is a small part of it; far away, where the way there is hardly longer, it is nearly as loud.
        var valley = seen.Terrain == Terrain.Valley;
        var near = Math.Clamp(metres / 400, 0, 1);
        for (var i = 0; i < (valley ? EchoesInValley : 1); i++)
        {
            var (delay, db, hz, turn) = Echoes[i];
            yield return new SoundLayer(
                Sound.Alarm,
                heard + (db * (1 - (0.45 * near))) - (valley ? 0 : 7),
                Turned(work.Place, turn),
                0.995,
                Math.Min(hz, cutoff),
                Air.DelayMs(metres) + delay,
                $"alarm-echo-{i}");
        }
    }

    private static SoundPlace Turned(SoundPlace place, double by) => new(
        (place.X * Math.Cos(by)) - (place.Z * Math.Sin(by)),
        (place.X * Math.Sin(by)) + (place.Z * Math.Cos(by)));
}
