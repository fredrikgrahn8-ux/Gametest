using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>A player on the ground: a person (<see cref="PlaceholderBody"/>) with its player id above it.</summary>
public partial class Player : Node3D
{
    private PlaceholderBody? body;

    private string id = string.Empty;

    public void ShowId(int playerId) => GetNode<Label3D>("Id").Text = id = $"player {playerId}";

    /// <summary>Shows what the player is seen to do under its id; an empty text shows the id alone.</summary>
    public void ShowDoing(string doing) => GetNode<Label3D>("Id").Text = doing.Length == 0 ? id : $"{id}\n{doing}";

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
