using Gametest.Rules.Camera;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The player's choice between the usual camera and the one over the shoulder (the action <c>shoulder</c>): what is chosen, the way over from the one to the other, and the choice kept between starts. The usual camera is the
/// first choice, and is where it always was.
/// </summary>
internal sealed class ShoulderCamera
{
    private const string Kept = "user://camera.cfg";
    private const string Section = "camera";
    private const string Name = "shoulder";

    private readonly bool keeps;
    private readonly ShoulderKey key;
    private double over;
    private double side;
    private double distance = CameraSettings.OverShoulder.DistanceMetres;

    /// <summary>With what was chosen last.</summary>
    /// <param name="keeps">Whether the choice is read and written; without, it begins with the usual camera, as a match that is played by a timeline does.</param>
    public ShoulderCamera(bool keeps)
    {
        this.keeps = keeps;
        using var file = new ConfigFile();
        // No file is no choice made yet.
        key = new ShoulderKey(keeps && file.Load(Kept) == Error.Ok ? ShoulderChoice.Of(file.GetValue(Section, Name, "").AsString()) : default);
        (over, side) = (Over, Side);
    }

    /// <summary>Whether the camera over the shoulder is what is chosen.</summary>
    public bool IsOn => key.Choice.IsOn;

    /// <summary>Whether it is over the left shoulder, so that the player's own figure stands in the picture's right half.</summary>
    public bool HasFigureAtTheRight => key.Choice is { IsOn: true, IsLeft: true };

    private double Over => key.Choice.IsOn ? 1 : 0;

    private double Side => key.Choice.IsLeft ? -1 : 1;

    /// <summary>The key as it is in this frame.</summary>
    /// <param name="isDown">Whether it is down, or null when this window does not have the controls.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Look(bool? isDown, double delta)
    {
        if (isDown is not { } down)
        {
            key.Forget();
        }
        else if (key.Look(down, (long)Time.GetTicksMsec()))
        {
            GD.Print($"match: the camera is {(IsOn ? $"over the {(key.Choice.IsLeft ? "left" : "right")} shoulder" : "the usual one")}");
            Keep();
        }

        var step = delta / CameraSettings.ShoulderSeconds;
        over = Mathf.MoveToward(over, Over, step);
        // While the usual camera is what is seen the shoulder changes at once.
        side = over > 0 ? Mathf.MoveToward(side, Side, 2 * step) : Side;
    }

    /// <summary>One step nearer or farther, for the camera over the shoulder.</summary>
    public void Zoom(bool zoomIn) =>
        distance = CameraRig.Clamp(distance + (zoomIn ? -CameraSettings.ShoulderStepMetres : CameraSettings.ShoulderStepMetres), CameraSettings.MinShoulderMetres, CameraSettings.MaxShoulderMetres);

    /// <summary>The usual camera's pose, or as much of the way to the other as is gone.</summary>
    /// <param name="usual">The usual camera's.</param>
    /// <param name="shoulder">The other's, given the side and where it is to be.</param>
    public CameraPose Pose(CameraPose usual, Func<double, ShoulderPlace, CameraPose> shoulder) =>
        over <= 0 ? usual : Shoulder.Between(usual, shoulder((2 * Mathf.SmoothStep(-1.0, 1.0, side)) - 1, CameraSettings.OverShoulder with { DistanceMetres = distance }), Mathf.SmoothStep(0.0, 1.0, over));

    private void Keep()
    {
        if (!keeps)
        {
            return;
        }

        using var file = new ConfigFile();
        _ = file.Load(Kept);
        file.SetValue(Section, Name, key.Choice.Word);
        if (file.Save(Kept) != Error.Ok)
        {
            GD.Print($"match: the camera's place could not be kept in {Kept}");
        }
    }
}
