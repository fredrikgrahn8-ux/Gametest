using Godot;

namespace Gametest.Client;

/// <summary>
/// The start option <c>--terrain3d-check</c>: makes a <c>Terrain3D</c> node through <c>ClassDB</c>, prints
/// <c>terrain3d: &lt;version&gt;</c> (or <c>loaded</c> when the class has no <c>get_version</c>) and quits. It proves the
/// GDExtension in <c>addons/terrain_3d</c> loads in this Godot, in the editor build and in the Windows export alike.
/// </summary>
public partial class Terrain3DCheck : Node
{
    private const string Option = "--terrain3d-check";

    /// <summary>Whether the command line asks for the check.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Contains(Option);

    public override void _Ready()
    {
        if (!ClassDB.ClassExists("Terrain3D"))
        {
            GD.PrintErr("terrain3d: the Terrain3D class is not registered, the extension did not load");
            GetTree().Quit(1);
            return;
        }

        var instance = ClassDB.Instantiate("Terrain3D").AsGodotObject();
        var version = instance.HasMethod("get_version") ? instance.Call("get_version").ToString() : "loaded";
        GD.Print($"terrain3d: {version}");
        if (instance is Node node)
        {
            node.Free();
        }

        GetTree().Quit();
    }
}
