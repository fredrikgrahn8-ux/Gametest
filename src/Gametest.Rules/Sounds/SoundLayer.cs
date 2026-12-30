namespace Gametest.Rules.Sounds;

/// <summary>A place on the ground plane, in metres from the own feet: x to the east as the world has it, z as the world has it.</summary>
/// <param name="X">The x offset.</param>
/// <param name="Z">The z offset.</param>
public readonly record struct SoundPlace(double X, double Z)
{
    /// <summary>How far away it is, in metres.</summary>
    public double Metres => Math.Sqrt((X * X) + (Z * Z));
}

/// <summary>One sound to be played: how loud, how high, how dull, how late and where from.</summary>
/// <param name="Sound">The sound.</param>
/// <param name="Lufs">The loudness at the ear.</param>
/// <param name="Place">Where from; null is in the own head, from the middle.</param>
/// <param name="Pitch">The speed it is played at; 1 is as it is.</param>
/// <param name="CutoffHz">Over this the air has taken it.</param>
/// <param name="DelayMs">How long after it happened it is heard.</param>
/// <param name="Key">Which of the running loops this is; a loop with the same key goes on. Empty for a blow.</param>
/// <param name="ComesFirst">Whether it is for this player, and gives its voice up to no other sound, however faint it is (<see cref="VoiceTable"/>).</param>
public readonly record struct SoundLayer(
    Sound Sound,
    double Lufs,
    SoundPlace? Place = null,
    double Pitch = 1,
    double CutoffHz = Air.OpenHz,
    double DelayMs = 0,
    string Key = "",
    bool ComesFirst = false)
{
    /// <summary>How much the file is turned up, in dB.</summary>
    public double GainDb => Lufs - SoundBank.Of(Sound).Lufs;
}

/// <summary>What is to be heard now: the loops that run, all of them, and the blows that begin.</summary>
/// <param name="Loops">Every loop that runs now; one that is missing falls silent.</param>
/// <param name="Blows">The sounds that begin now.</param>
public sealed record SoundFrame(IReadOnlyList<SoundLayer> Loops, IReadOnlyList<SoundLayer> Blows)
{
    /// <summary>Nothing at all.</summary>
    public static SoundFrame Silence { get; } = new([], []);
}
