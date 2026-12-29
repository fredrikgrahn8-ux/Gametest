using System.Globalization;
using Gametest.Rules.Camera;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The mouse in the match. The pointer is free; the left button held turns the camera round the character, and the right one the
/// character with it. On a window of the interface the left button is the window's. What a press is, is <see cref="MouseHand"/>'s to
/// say, and how one turns is <see cref="TurnAbout"/>'s: here they are fed, and what they answer is done.
/// </summary>
public partial class Match
{
    private readonly MouseHand mouseHand = new();
    private readonly PointerPutBack pointerBack = new();

    // Where the pointer was when the button went down: a drag gives it back there.
    private Vector2 wentDownAt;

    // Whether the character is on its way round to where the camera looks.
    private bool comesRound;

    // How much of the camera's turn beside the heading the gamepad's own button for looking round has made, in degrees: that much it gives back.
    private double padsOffset;

    private string mouseSaid = "rests";

    private bool Drags => mouseHand.Does is MouseDoes.Looks or MouseDoes.Turns;

    // Whether the pointer is the open bag's, with its window's button down or without.
    private bool PointsInBag => bagOpen && !Drags;

    // Who works, or lies there, is not turned: the camera alone goes round them, for the buttons and for the stick.
    private bool StaysPut => workHeld || downed || distress.IsDown || LiesInTrial;

    // The stick does as the right button, but while the gamepad's button for looking round is down.
    private bool StickTurns => Plays && Playing && StickLooks && !keys.IsDown("free_look");

    // What of a button or a move is the mouse's; the wheel is not.
    private bool Mouse(InputEvent @event)
    {
        var now = (long)Time.GetTicksMsec();
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } button:
                var side = button.ButtonIndex == MouseButton.Left ? MouseSide.Left : MouseSide.Right;
                var (x, y) = pointerBack.Place(button.Position.X, button.Position.Y);
                if (button.Pressed)
                {
                    GoesDown(side, new Vector2(x, y), now);
                }
                else
                {
                    GoesUp(side, new Vector2(x, y), now);
                }

                break;
            case InputEventMouseMotion motion:
                Moves(motion, now);
                break;
            default:
                return false;
        }

        HoldPointer();
        return true;
    }

    private void GoesDown(MouseSide side, Vector2 at, long now)
    {
        if (gamepadPlays)
        {
            // The pointer was hidden, and nobody saw what it was on.
            pointerRests.Shifted();
        }

        gamepadPlays = false;
        if (Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            wentDownAt = at;
        }

        if (mouseHand.Down(side, screen?.IsOnWindow(at) == true, now) == MouseDoes.OnWindow && side == MouseSide.Left)
        {
            PressOnWindow();
            if (bagOpen)
            {
                HandInBag(true, at);
            }
        }

        HearTurn();
    }

    private void GoesUp(MouseSide side, Vector2 at, long now)
    {
        // Down for long, but in one picture: a drag all the same.
        mouseHand.Look(now);
        HearTurn();
        if (bagOpen && side == MouseSide.Left && mouseHand.Does == MouseDoes.OnWindow)
        {
            HandInBag(false, at);
        }

        mouseHand.Up(side, now);
    }

    private void Moves(InputEventMouseMotion motion, long now)
    {
        // The pointer that the gamepad had hidden is back with the first of them.
        gamepadPlays &= motion.Relative == Vector2.Zero;

        // In a drag the engine puts it back itself at every move, and does not tell of it.
        var by = (motion.Relative.X, motion.Relative.Y);
        var (dx, dy) = Input.MouseMode == Input.MouseModeEnum.Captured ? by : pointerBack.Moved(motion.Position.X, motion.Position.Y, by.X, by.Y);
        mouseHand.Move(dx, dy, now);
        HearTurn();
        if (Drags)
        {
            // It stays where it is put.
            padsOffset = 0;
            Look(mouseHand.TurnsBy.X * CameraSettings.MouseDegreesPerPixel, mouseHand.TurnsBy.Y * CameraSettings.MouseDegreesPerPixel);
        }
        else if (PointsInBag && (dx, dy) != (0, 0))
        {
            // Its own way back after a drag is no move of the hand.
            PointInBag(motion.Position);
        }
    }

    // A drag can begin and end between two pictures, and LookAtMouse would know nothing of it. Who is not to be turned is not, there.
    private void HearTurn() => comesRound = mouseHand.Does == MouseDoes.Turns || (comesRound && mouseHand.Does != MouseDoes.Looks);

    // Once a frame, before the step is reckoned, so that the step, the figure and the camera of a picture have the same heading; and after
    // the work is looked at, so that the picture in which it begins turns nobody.
    private void LookAtMouse(double delta)
    {
        if (Plays)
        {
            mouseHand.Look((long)Time.GetTicksMsec());
            HoldPointer();
        }
        else
        {
            MouseIsLetGo();
        }

        pointerBack.Picture();
        SayMouse();

        // The stick's own comes after its turn, and only once in a picture.
        if (!StickTurns)
        {
            ComeRound(mouseHand.Does, delta);
        }
    }

    // A line where a drag starts and stops, so that a run's log shows what it turned.
    private void SayMouse()
    {
        var says = mouseHand.Does switch { MouseDoes.Looks => "looks round", MouseDoes.Turns => "turns", _ => "rests" };
        if (says != mouseSaid)
        {
            mouseSaid = says;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the mouse {says} at heading {headingDegrees:0.0}°, the camera {cameraYawOffset:0.0}° beside it, pitch {cameraPitch:0.0}°"));
        }
    }

    // After the stick has turned the camera. With the button for looking round held it is the camera alone, and that turn is given back.
    private void StickTurned(double turn, double delta)
    {
        if (StickTurns)
        {
            ComeRound(MouseDoes.Turns, delta);
            return;
        }

        comesRound = false;
        padsOffset = Wrap(padsOffset + turn);
    }

    private void ComeRound(MouseDoes does, double delta)
    {
        comesRound = TurnAbout.IsComingRound(comesRound, does, StaysPut, cameraYawOffset);
        if (comesRound)
        {
            (headingDegrees, cameraYawOffset) = TurnAbout.ComesRound(new Facing(headingDegrees, cameraYawOffset), delta);
            padsOffset = 0;
        }
    }

    // One who comes in, wakes or stands up in a new place has it so.
    private void StandsBehind() => (cameraYawOffset, padsOffset, comesRound) = (0, 0, false);

    // Hidden and held in a drag, so that nothing stops it at the window's edge.
    private void HoldPointer()
    {
        if (Drags)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
            return;
        }

        FreePointer(putBack: true);
    }

    // In this order: a warp while it is held moves nothing, and one while it is shown is seen as a jump. It stays hidden while the gamepad plays.
    private void FreePointer(bool putBack)
    {
        if (putBack && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            Input.MouseMode = Input.MouseModeEnum.Hidden;
            Input.WarpMouse(wentDownAt);
            pointerBack.To(wentDownAt.X, wentDownAt.Y);
        }

        var free = gamepadPlays ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        if (Input.MouseMode != free)
        {
            Input.MouseMode = free;
        }
    }

    // Esc in a drag that turns the view beside a question, or that stops what counts there: the question stands.
    private void DragIsLetGo()
    {
        mouseHand.LetGo();
        gamepadPlays = false;
        FreePointer(putBack: true);
    }

    // The one way out of a drag whose release is not heard. Not put back when the window has lost the focus: the pointer would be pulled out of the other one.
    private void MouseIsLetGo(bool putBack = true)
    {
        mouseHand.LetGo();
        bagHand.LetGo();
        gamepadPlays = false;
        FreePointer(putBack);
    }
}
