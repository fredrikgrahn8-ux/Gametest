namespace Gametest.Rules.Sounds;

/// <summary>
/// Who gets one of the voices. There are only <see cref="Most"/>: when all are taken, the quietest of the loops and of the
/// blows gives way, and what is quieter than all that sounds is not played.
/// </summary>
public sealed class VoiceTable
{
    /// <summary>At most this many sounds at once.</summary>
    public const int Most = 24;

    private readonly (string Key, double Lufs, double UntilSeconds)[] _voices = new (string, double, double)[Most];

    /// <summary>How many voices sound at a time.</summary>
    /// <param name="seconds">The time.</param>
    /// <returns>The count.</returns>
    public int Taken(double seconds) => _voices.Count(v => v.UntilSeconds > seconds);

    /// <summary>The voice that plays a loop.</summary>
    /// <param name="key">The loop's key.</param>
    /// <param name="seconds">The time.</param>
    /// <returns>The voice, or -1.</returns>
    public int Of(string key, double seconds) => Array.FindIndex(_voices, v => v.Key == key && v.UntilSeconds > seconds);

    /// <summary>Takes a voice for a sound.</summary>
    /// <param name="layer">The sound.</param>
    /// <param name="seconds">The time.</param>
    /// <param name="lengthSeconds">How long it sounds, its delay with it; a loop until it is let go.</param>
    /// <returns>The voice, or -1 when it is not to be played.</returns>
    public int Take(SoundLayer layer, double seconds, double lengthSeconds)
    {
        var free = Array.FindIndex(_voices, v => v.UntilSeconds <= seconds);
        if (free < 0)
        {
            free = Enumerable.Range(0, Most).MinBy(i => _voices[i].Lufs);
            if (_voices[free].Lufs >= layer.Lufs)
            {
                return -1;
            }
        }

        _voices[free] = (layer.Key, layer.Lufs, layer.Key.Length > 0 ? double.PositiveInfinity : seconds + lengthSeconds);
        return free;
    }

    /// <summary>A loop is now this loud.</summary>
    /// <param name="voice">Its voice.</param>
    /// <param name="lufs">The loudness.</param>
    public void Louder(int voice, double lufs) => _voices[voice].Lufs = lufs;

    /// <summary>Lets a voice go.</summary>
    /// <param name="voice">The voice.</param>
    public void Free(int voice) => _voices[voice] = default;

    /// <summary>The loops that have a voice and are not among these.</summary>
    /// <param name="keys">The keys that run on.</param>
    /// <param name="seconds">The time.</param>
    /// <returns>The voices to let go.</returns>
    public IReadOnlyList<int> Over(IReadOnlySet<string> keys, double seconds)
    {
        ArgumentNullException.ThrowIfNull(keys);
        return [.. Enumerable.Range(0, Most).Where(i => _voices[i].UntilSeconds > seconds && _voices[i].Key.Length > 0 && !keys.Contains(_voices[i].Key))];
    }
}
