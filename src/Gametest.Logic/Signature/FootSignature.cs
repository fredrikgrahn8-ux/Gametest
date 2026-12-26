using Gametest.Logic.Things;

namespace Gametest.Logic;

/// <summary>The four channels of a person on foot, by pace, ground and what they carry.</summary>
public static class FootSignature
{
    // The AI's first figures (batch 12, 19 December 2026); the owner tunes them by playing. The stroll's are of 24 December 2026, by the owner's
    // word that slower is quieter without exception: its sound is the lowest at which one with a tool and half a silo on the back (26 kg) is heard after sunset in the
    // middle of a gap of the buoys' line (Outposts.BuoyLine), and its vibration stands to that as the walk's does.
    private static readonly ChannelStrengths[] ByPace =
    [
        new(20, 0, 0, 0), // Still
        new(22, 8, 3, 0), // Creep
        new(25, 30, 12, 0), // Walk
        new(35, 90, 40, 0), // Run
        new(24, 25, 10, 0), // Stroll
    ];

    // Percent applied to sound and vibration, in the order of GroundKind: Firm, Soft, Rock, Water.
    private static readonly int[] GroundSoundPercent = [100, 80, 120, 150];
    private static readonly int[] GroundVibrationPercent = [100, 60, 130, 50];

    /// <summary>
    /// The strengths of a person at a pace on a ground, carrying a load. Heat and light do not change with the
    /// ground or the load. Sound and vibration are scaled by the ground's percent and by
    /// (100 + CarriedLoad.SignaturePercentPerKilogram x load) percent, rounded once at the end, half away from zero. A negative load is refused.
    /// </summary>
    /// <param name="pace">The pace.</param>
    /// <param name="ground">The ground underfoot.</param>
    /// <param name="loadKg">The load in kilograms, 0 or more.</param>
    /// <returns>The four strengths.</returns>
    public static ChannelStrengths Of(Pace pace, GroundKind ground, int loadKg)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(loadKg);
        var baseStrengths = ByPace[IndexOf(pace)];
        long loadPercent = 100 + (CarriedLoad.SignaturePercentPerKilogram * (long)loadKg);
        var groundIndex = IndexOf(ground);
        return baseStrengths with
        {
            Sound = Scaled(baseStrengths.Sound, GroundSoundPercent[groundIndex], loadPercent),
            Vibration = Scaled(baseStrengths.Vibration, GroundVibrationPercent[groundIndex], loadPercent),
        };
    }

    private static int IndexOf(Pace pace) => pace switch
    {
        Pace.Still => 0,
        Pace.Creep => 1,
        Pace.Walk => 2,
        Pace.Run => 3,
        Pace.Stroll => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(pace)),
    };

    private static int IndexOf(GroundKind ground) => ground switch
    {
        GroundKind.Firm => 0,
        GroundKind.Soft => 1,
        GroundKind.Rock => 2,
        GroundKind.Water => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(ground)),
    };

    private static int Scaled(int strength, int groundPercent, long loadPercent)
    {
        const long divisor = 10_000;
        var product = strength * groundPercent * loadPercent;
        return (int)((product + (divisor / 2)) / divisor);
    }
}
