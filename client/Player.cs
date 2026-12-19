using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>A player on the ground: a capsule with its player id above it.</summary>
public partial class Player : Node3D
{
    public void ShowId(int playerId) => GetNode<Label3D>("Id").Text = $"player {playerId}";

    /// <summary>Puts the capsule at a ground position (metres) facing a heading in degrees.</summary>
    public void Place(float xMetres, float zMetres, double headingDegrees) =>
        Place(new Vector3(xMetres, 0, zMetres), headingDegrees);

    /// <summary>Puts the capsule's feet at a drawn point (metres) facing a heading in degrees.</summary>
    public void Place(Vector3 feet, double headingDegrees)
    {
        Position = feet;
        // Heading h faces (sin h, -cos h); Godot's forward for rotation.y = θ is (-sin θ, -cos θ), so θ = -h.
        Rotation = new Vector3(0, (float)-Mathf.DegToRad(headingDegrees), 0);
    }

    public void Place(State state) => Place(state.XCm / 100f, state.ZCm / 100f, state.HeadingCentiDegrees / 100.0);
}
