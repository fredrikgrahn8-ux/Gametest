namespace Gametest.Rules.Sounds;

/// <summary>
/// Who gets one of the voices. There are only <see cref="Most"/>: when all are taken, the quietest of the loops and of the
/// blows gives way, and what is quieter than all that sounds is not played. What lands on this player comes before all that, however faint: a graze
/// is quieter than each of the shots in a crowd. So does what warns of it (<see cref="SoundLayer.ComesFirst"/>).
/// </summary>
public sealed class VoiceTable
{
    /// <summary>At most this many sounds at once.</summary>
    public const int Most = 24;

    private readonly (string Key, double Weight, double UntilSeconds)[] _voices = new (string, double, double)[Most];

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
        var weight = WeightOf(layer);
        var free = Array.FindIndex(_voices, v => v.UntilSeconds <= seconds);
        if (free < 0)
        {
            free = Enumerable.Range(0, Most).MinBy(i => _voices[i].Weight);
            if (_voices[free].Weight >= weight)
            {
                return -1;
            }
        }

        _voices[free] = (layer.Key, weight, layer.Key.Length > 0 ? double.PositiveInfinity : seconds + lengthSeconds);
        return free;
    }

    /// <summary>A loop is now this loud.</summary>
    /// <param name="voice">Its voice.</param>
    /// <param name="loop">The loop as it is now.</param>
    public void Louder(int voice, SoundLayer loop) => _voices[voice].Weight = WeightOf(loop);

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

    private static double WeightOf(SoundLayer layer) => layer.ComesFirst || layer is { Place: null, Sound: Sound.SuitHit or Sound.SetDown } ? double.MaxValue : layer.Lufs;
}
