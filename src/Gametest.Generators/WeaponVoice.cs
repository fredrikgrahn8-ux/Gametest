using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>What a muzzle does to a shot's sound.</summary>
public enum MuzzleVoice
{
    /// <summary>A brake: it throws the sound to the sides.</summary>
    Brake,

    /// <summary>A slim or closed one: the shot is duller.</summary>
    Slim,
}

/// <summary>What the ear needs to know of a weapon that is seen.</summary>
/// <param name="IsRifle">Whether it is a rifle and not a carbine.</param>
/// <param name="BarrelMm">How long its barrel is, in millimetres.</param>
/// <param name="Muzzle">What sits on it.</param>
public readonly record struct WeaponVoice(bool IsRifle, int BarrelMm, MuzzleVoice Muzzle)
{
    /// <summary>That of a weapon of these parts and measures.</summary>
    /// <param name="mix">What it is made of.</param>
    /// <param name="recipe">Its measures.</param>
    /// <exception cref="ArgumentException">Nobody has told how its muzzle sounds.</exception>
    public static WeaponVoice Of(CarbineMix mix, CarbineRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(mix);
        var muzzle = mix.Parts.All.First(p => p.Slot == CarbineSlot.Muzzle).Key;
        return new WeaponVoice(mix.Frame == RifleFrame.Frame, mix.Frame.Range.As(recipe).BarrelMm, muzzle switch
        {
            "muzzle-rings" or "muzzle-square" or "muzzle-chambers" => MuzzleVoice.Brake,
            "muzzle-flush" or "muzzle-slim" => MuzzleVoice.Slim,
            _ => throw new ArgumentException($"Nobody has told how '{muzzle}' sounds.", nameof(mix)),
        });
    }
}
