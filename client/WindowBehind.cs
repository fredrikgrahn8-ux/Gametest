using Gametest.Client.Net;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Lets a window of a test match draw some pictures a second while the other one is played, and as always when it is not (<see cref="BehindDraws"/>). The engine's own drawing is switched off meanwhile and a picture is asked for now and then;
/// the steps of the game, the network and the sound go on. It is first in every step, so that what is drawn is the last step as it was when it was done, and so that a window that has come to the front draws in that very step.
/// </summary>
/// <remarks>
/// The engine draws by itself also then, for two frames after anything has been given back to the card, and shows nothing of it: some six pictures a second for nobody, as one walks. So the window's own viewport is not to be drawn either but when a
/// picture is due.
/// </remarks>
internal sealed partial class WindowBehind : Node
{
    private readonly BehindDraws draws = new();
    private readonly ControlHandoff? other;
    private readonly Func<bool> isAllThere = () => false;
    private readonly Func<bool> bothDraw = () => false;
    private bool isRare;
    private int stepsBefore;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public WindowBehind()
    {
    }

    /// <summary>For a match of two windows.</summary>
    /// <param name="other">The way to the other window.</param>
    /// <param name="isAllThere">Whether all that this one draws is there and seen.</param>
    /// <param name="bothDraw">Whether both are to draw as always.</param>
    public WindowBehind(ControlHandoff other, Func<bool> isAllThere, Func<bool> bothDraw) =>
        (Name, ProcessPriority, this.other, this.isAllThere, this.bothDraw) = ("Behind", int.MinValue, other, isAllThere, bothDraw);

    public override void _Process(double delta)
    {
        var (now, isInFront) = ((long)Time.GetTicksMsec(), DisplayServer.WindowIsFocused());
        if (other?.TakeFront() == true)
        {
            draws.Hear(now);
        }

        if (draws.Says(isInFront, now))
        {
            other?.SayFront();
        }

        var turn = draws.Look(isInFront, isAllThere(), delta, now, bothDraw());
        BeRare(turn != DrawTurn.AsAlways);
        if (turn == DrawTurn.Now && DisplayServer.WindowCanDraw())
        {
            Draws(true);
            RenderingServer.ForceDraw(swapBuffers: true, draws.Since);
            Draws(false);
            draws.Drew();
        }
    }

    public override void _ExitTree() => BeRare(false);

    private void BeRare(bool value)
    {
        if (value == isRare)
        {
            return;
        }

        isRare = value;
        if (value)
        {
            stepsBefore = Engine.MaxFps;
        }

        // What waits for the screen is the drawing: without it the steps would follow each other as fast as they can.
        Engine.MaxFps = value ? BehindDraws.Steps(stepsBefore) : stepsBefore;
        RenderingServer.RenderLoopEnabled = !value;
        Draws(!value);
        GD.Print(value ? "match: the other window is in front, and this one draws less often" : "match: this window draws as always");
    }

    /// <summary>Whether the window's viewport is drawn when the engine draws; when it is visible is what a window has from its beginning.</summary>
    private void Draws(bool value) =>
        RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), value ? RenderingServer.ViewportUpdateMode.WhenVisible : RenderingServer.ViewportUpdateMode.Disabled);
}
