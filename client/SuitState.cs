using Godot;

namespace Gametest.Client;

/// <summary>How a suit has fared and what the weather does to it: wear, water and mud from 0 to 1, and the wind in metres a second.</summary>
internal readonly record struct SuitState(float Wear, float Wet, float Mud, Vector3 Wind)
{
    /// <summary>Whether its lamp is lit. Nobody goes out with a lit lamp who does not want to be seen.</summary>
    public bool IsLampLit { get; init; }

    /// <summary>Some seasons old, dry, and with a little of the road on it.</summary>
    public static SuitState Usual { get; } = new(0.4f, 0, 0.3f, new Vector3(0.6f, 0, 0.3f));
}
