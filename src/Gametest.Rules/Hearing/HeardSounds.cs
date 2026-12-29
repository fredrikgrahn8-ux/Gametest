using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Hearing;

/// <summary>A shot that was heard: its number, counted from 1, what the server told, and when, by the window's clock.</summary>
public readonly record struct HeardShot(int Id, HeardSound Sound, long AtMs);

/// <summary>
/// What a window has been told that its player hears (<see cref="Heard"/>), kept for whoever shows it or plays it: the alarm
/// that sounds now, and the last shot. This is where the sound takes hold.
/// </summary>
public sealed class HeardSounds
{
    /// <summary>How long an alarm is held to sound after it was last told of: a little longer than between two tellings.</summary>
    public const long AlarmHoldsMs = 2_500;

    /// <summary>How long the words about a shot stay.</summary>
    public const long ShotShowsMs = 4_000;

    /// <summary>The distance that the server tells for all from beside one to 375 m.</summary>
    public const int NearestMetres = 250;

    /// <summary>
    /// How long after the fall a shot can be told of and be the one that felled the player: the two come in messages of their own.
    /// Whoever fires cannot fire again so soon.
    /// </summary>
    public const long OfTheFallMs = 1_000;

    /// <summary>The same in a fight, where the next one fires as soon as it likes: only what is told of within the turn of the fall is of it.</summary>
    public const long OfTheFallInAFightMs = TurnClock.TurnMilliseconds;

    private (HeardSound Sound, long AtMs)? alarm;
    private bool lies;
    private long? fellAtMs;

    /// <summary>Whether this is a world with a fight.</summary>
    public bool IsFight { get; set; }

    /// <summary>The last shot heard; null before the first. A new one has a new <see cref="HeardShot.Id"/>.</summary>
    public HeardShot? LastShot { get; private set; }

    /// <summary>Takes a message.</summary>
    /// <param name="heard">What was told.</param>
    /// <param name="nowMs">The window's clock.</param>
    public void Take(Heard heard, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(heard);
        foreach (var sound in heard.Sounds)
        {
            if ((LoudKind)sound.Kind == LoudKind.Alarm)
            {
                alarm = (sound, nowMs);
            }
            else
            {
                LastShot = new HeardShot((LastShot?.Id ?? 0) + 1, sound, nowMs);
            }
        }
    }

    /// <summary>
    /// Whether the player lies there, once a frame. Nothing more is told of a shot from before the fall, nor of the one that felled
    /// the player: "You are down" says it. It is heard all the same (<see cref="LastShot"/>).
    /// </summary>
    /// <param name="isDown">Whether it does.</param>
    /// <param name="nowMs">The window's clock.</param>
    public void Lies(bool isDown, long nowMs) => (fellAtMs, lies) = (isDown && !lies ? nowMs : fellAtMs, isDown);

    /// <summary>The alarm that sounds now; null for none.</summary>
    /// <param name="nowMs">The window's clock.</param>
    public HeardSound? AlarmNow(long nowMs) => alarm is { } a && nowMs - a.AtMs < AlarmHoldsMs ? a.Sound : null;

    /// <summary>The last shot, for as long as it is told of; null for none.</summary>
    /// <param name="nowMs">The window's clock.</param>
    public HeardSound? ShotNow(long nowMs) => LastShot is { } shot && nowMs - shot.AtMs < ShotShowsMs && !(shot.AtMs - fellAtMs < (IsFight ? OfTheFallInAFightMs : OfTheFallMs)) ? shot.Sound : null;

    /// <summary>The words for it, a line each: "You hear an alarm to the north-east, about 500 m away." Empty for nothing.</summary>
    /// <param name="nowMs">The window's clock.</param>
    public string Text(long nowMs)
    {
        List<string> lines = [];
        if (AlarmNow(nowMs) is { } sounding)
        {
            lines.Add($"You hear an alarm {Where(sounding)}");
        }

        if (ShotNow(nowMs) is { } shot)
        {
            lines.Add($"You hear a shot {Where(shot)}");
        }

        return string.Join('\n', lines);
    }

    // The nearest distance is all from beside one to 375 m.
    private static string Where(HeardSound sound)
    {
        var radians = sound.BearingCentiDegrees * Math.PI / 18_000;
        var compass = Helmet.Compass((int)Math.Round(10_000 * Math.Sin(radians)), (int)Math.Round(-10_000 * Math.Cos(radians)));
        return $"to the {compass}, {(sound.DistanceMetres <= NearestMetres ? "less than 400 m away." : $"about {sound.DistanceMetres} m away.")}";
    }
}
