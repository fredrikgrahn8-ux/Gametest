using Gametest.Generators;
using Gametest.Logic;
using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client;

/// <summary>
/// How a step sounds on the drawn ground: as what is seen under the foot, where the highland is what is seen, and else as the rules' kind of ground. How far off it is heard is the rules' own and is not touched here.
/// </summary>
internal static class LandSteps
{
    /// <summary>What a foot comes down on.</summary>
    /// <param name="land">The highland; null where there is none.</param>
    /// <param name="drawn">Where, as it is drawn.</param>
    /// <param name="kind">The rules' ground there.</param>
    /// <param name="weather">The rules' weather: rain makes mud of bare earth.</param>
    public static Underfoot On(LandView? land, Vector3 drawn, GroundKind kind, Weather weather)
    {
        // Whoever wades does it by the rules, whatever is drawn.
        var tread = kind == GroundKind.Water ? null : land?.TreadAt(drawn);
        return tread switch
        {
            LandTread.Grass => Underfoot.Grass,
            LandTread.Gravel => Underfoot.Gravel,
            LandTread.Rock => Underfoot.Rock,
            LandTread.Water => Underfoot.Water,
            LandTread.Earth => weather == Weather.Rain ? Underfoot.Mud : Underfoot.Gravel,
            _ => StepSounds.SurfaceOf(kind, weather),
        };
    }
}
