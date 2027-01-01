using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Solids;
using Godot;

namespace Gametest.Client;

/// <summary>Where a round that is taken ends, in the picture: on the thing as it is drawn, or in the ground. What takes it, and how much, is <see cref="Struck"/>'s.</summary>
internal static class CoverSeen
{
    /// <summary>Where a round ends, and whether it strikes a thing there.</summary>
    /// <param name="stood">What takes it (<see cref="Struck.By"/>).</param>
    /// <param name="solids">All that is solid in the world.</param>
    /// <param name="ground">The ground.</param>
    /// <param name="shooter">Where the shooter stands, in centimetres.</param>
    /// <param name="target">Where the target does.</param>
    /// <param name="muzzle">Where the muzzle is drawn.</param>
    /// <param name="chest">Where in the target's chest the round would go.</param>
    public static RoundEnds Ends(Stood stood, SolidWorld solids, GroundView ground, (int XCm, int ZCm) shooter, (int XCm, int ZCm) target, Vector3 muzzle, Vector3 chest)
    {
        // The ground itself, and what the window has not been told of, is not struck: it ends there.
        Solid? thing = stood.Thing >= 0 ? solids.Hiding[stood.Thing] : null;
        var (share, metres) = Struck.At(stood, thing?.On, thing is { } high ? TopOf(high) : 0, shooter, target, Cm(muzzle), Cm(chest));
        var at = muzzle.Lerp(chest, (float)share);
        if (thing is not { } struck)
        {
            return new(at, false);
        }

        var (x, z) = Struck.On(struck.On, ground.WorldCm(at.X), ground.WorldCm(at.Z));
        return new(ground.Drawn((float)(x / 100), (float)metres, (float)(z / 100)), true);

        (double X, double Z, double HeightMetres) Cm(Vector3 there) => (ground.WorldCm(there.X), ground.WorldCm(there.Z), there.Y);

        // Each is drawn standing on the ground under its middle.
        double TopOf(Solid solid) => ground.DrawnHeight((solid.On.MinXCm + solid.On.MaxXCm) / 2, (solid.On.MinZCm + solid.On.MaxZCm) / 2) + (solid.HeightCm / 100.0);
    }
}
