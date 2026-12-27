namespace Gametest.Rules.Sounds;

/// <summary>The two volumes that the player sets.</summary>
/// <param name="AllDb">The whole, in dB.</param>
/// <param name="WindDb">Wind and rain, in dB on top of the whole.</param>
public readonly record struct Volumes(double AllDb, double WindDb)
{
    /// <summary>The whole, in dB, within its slider.</summary>
    public double AllDb { get; } = VolumeSlider.Kept(AllDb);

    /// <summary>Wind and rain, in dB on top of the whole, within its slider.</summary>
    public double WindDb { get; } = VolumeSlider.Kept(WindDb);
}
