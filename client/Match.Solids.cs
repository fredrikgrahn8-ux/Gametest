using Gametest.Logic;
using Gametest.Rules.Solids;
using Godot;

namespace Gametest.Client;

/// <summary>The own body beside what is solid in the world: it slides along it, by the same solids the server judges by.</summary>
public partial class Match
{
    private IReadOnlyList<Obstacle> Solids => SolidWorld.Of(welcome?.Silo ?? false, welcome?.Outpost ?? false, welcome?.Car ?? false).Obstacles;

    /// <summary>Moves the body from where this step took it to where <see cref="SolidGuard"/> lets it stand; its height is the step's.</summary>
    /// <param name="before">Where it stood before the step.</param>
    private void KeepBesideSolids(Vector3 before)
    {
        var solids = Solids;
        if (solids.Count == 0)
        {
            return;
        }

        var shift = (double)ground.DrawShift;
        var at = body.GlobalPosition;
        var (toX, toZ) = (100 * (at.X + shift), 100 * (at.Z + shift));
        var kept = SolidGuard.Keep(solids, 100 * (before.X + shift), 100 * (before.Z + shift), toX, toZ);
        if (Math.Abs(kept.X - toX) + Math.Abs(kept.Z - toZ) > 0.001)
        {
            body.GlobalPosition = new Vector3((float)((kept.X / 100) - shift), at.Y, (float)((kept.Z / 100) - shift));
        }
    }
}
