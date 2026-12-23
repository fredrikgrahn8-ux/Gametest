using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>A player on the ground: a person (<see cref="PlaceholderBody"/>) with its player id above it.</summary>
public partial class Player : Node3D
{
    private PlaceholderBody? body;

    public void ShowId(int playerId) => GetNode<Label3D>("Id").Text = $"player {playerId}";

    /// <summary>Whether the name stands over the head: the own one says nothing with the quiet screen.</summary>
    public bool ShowsName
    {
        set => GetNode<Label3D>("Id").Visible = value;
    }

    /// <summary>The speed the body is shown at, in metres per second: its movement and pace follow it.</summary>
    public double ShownSpeed
    {
        get => Body.ShownSpeed;
        set => Body.ShownSpeed = value;
    }

    /// <summary>The ground the feet stand on (<see cref="PlaceholderBody.Ground"/>).</summary>
    public GroundView? Ground
    {
        get => Body.Ground;
        set => Body.Ground = value;
    }

    // Found once: it is set every frame.
    private PlaceholderBody Body => body ??= GetNode<PlaceholderBody>("Body");

    /// <summary>Puts the player at a ground position (metres) facing a heading in degrees.</summary>
    public void Place(float xMetres, float zMetres, double headingDegrees) =>
        Place(new Vector3(xMetres, 0, zMetres), headingDegrees);

    /// <summary>Puts the player's feet at a drawn point (metres) facing a heading in degrees.</summary>
    public void Place(Vector3 feet, double headingDegrees)
    {
        Position = feet;
        // Heading h faces (sin h, -cos h); Godot's forward for rotation.y = θ is (-sin θ, -cos θ), so θ = -h.
        Rotation = new Vector3(0, (float)-Mathf.DegToRad(headingDegrees), 0);
    }

    public void Place(State state) => Place(state.XCm / 100f, state.ZCm / 100f, state.HeadingCentiDegrees / 100.0);
}
