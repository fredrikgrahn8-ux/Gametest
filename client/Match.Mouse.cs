using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Camera;
using Gametest.Rules.Gui;
using Gametest.Rules.Solids;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The mouse in the match. The pointer is free; the left button held turns the camera round the character, and the right one the
/// character with it. On a window of the interface the left button is the window's. What a press is, is <see cref="MouseHand"/>'s to
/// say, how one turns is <see cref="TurnAbout"/>'s, and what the pointer is on in the world is <see cref="Pointing"/>'s: here they are fed, and what they answer is done.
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

    // From where the character looks, over its feet, in metres: standing, and lying there.
    private const float EyesMetres = 1.7f;
    private const float LyingEyesMetres = 0.5f;

    // Where the pointer is in this window, in its pixels: null before it has moved there, and when it has gone out of it.
    private Vector2? pointerAt;

    // What it is on in the world, with the words for it, as it was last asked, and when that was; and of that what is on the screen: what has no words, or no
    // room for them, it is not on.
    private Pointed asked;
    private string? pointedSays;
    private Pointed pointed;
    private long pointedAtMs = long.MinValue / 2;

    // Where the pointer was then; null when it is to be asked anew at once.
    private Vector2? askedAt;

    // What was pointed at when the left button went down, by the name that stood there: that is what a click is for, whoever walks on or steps in before it is let go.
    private Pointed pressedOn;

    // What a click has marked that is no person: this window's own.
    private readonly ThingMark thingMark = new();

    private bool Drags => mouseHand.Does is MouseDoes.Looks or MouseDoes.Turns;

    // Whether the pointer is the world's: seen, free, with no button down and beside the windows, for one who has the controls and sees the match.
    private bool PointsAtTheWorld => Plays && start?.IsSeen != false && timeline is null && lostBecause is null && !finished
        && !gamepadPlays && !mouseHand.IsDown && pointerAt is { } at && screen?.IsOnWindow(at) == false;

    // Whether the pointer is the open bag's, with its window's button down or without.
    private bool PointsInBag => bagOpen && !Drags;

    // Who works, or lies there, is not turned: the camera alone goes round them, for the buttons and for the stick.
    private bool StaysPut => workHeld || LiesThere;

    private bool LiesThere => downed || distress.IsDown;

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
        if (Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            wentDownAt = at;
            pointerAt = at;
        }

        pressedOn = side == MouseSide.Left ? PointedNow(now) : default;
        if (gamepadPlays)
        {
            // The pointer was hidden, and nobody saw what it was on.
            pointerRests.Shifted();
        }

        gamepadPlays = false;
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

        if (mouseHand.Up(side, now))
        {
            Clicks(pressedOn, now);
        }
    }

    // A person is marked as Tab does it, and all else in this window alone, beside the person. A click on nothing loses nothing, nor does one on who is marked already.
    // A Tab of the same picture that came before the click is heard before it, as before Esc.
    private void Clicks(Pointed on, long now)
    {
        switch (on.Kind)
        {
            case PointedKind.Nothing:
                return;
            case PointedKind.Player:
                FireBeforeTheClick(now);
                if (Plays && taps.Takes("mark"))
                {
                    PressMark(now);
                }

                if (markHeld.Click(on.Id, now) is not { } mark)
                {
                    return;
                }

                shotWaits.MarkChanges();
                connection?.SendReliable(mark);
                break;
            case var _ when !thingMark.Click(on, now):
                return;
        }

        PressThatMarks();
        screenAtMs = 0;
        GD.Print($"match: a click {(on.Kind == PointedKind.Player ? "asks to mark" : "marks")} {GuiPointed.Says(sees, on)?.Replace('\n', ',')} ({on.Kind} {on.Id})");
    }

    // A 1 of the same picture was pressed at whoever was marked before the click, and goes at that one: the server would else have the click before it.
    private void FireBeforeTheClick(long now)
    {
        if (Plays && taps.Takes("fire"))
        {
            NumberKeys((ulong)now, isOneAlone: true);
        }
    }

    private void Moves(InputEventMouseMotion motion, long now)
    {
        // The pointer that the gamepad had hidden is back with the first of them.
        gamepadPlays &= motion.Relative == Vector2.Zero;

        if (Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            // Until the way back after a drag is seen it is where it is put.
            var (x, y) = pointerBack.Place(motion.Position.X, motion.Position.Y);
            pointerAt = new Vector2(x, y);
        }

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

    // The last of a picture, when the camera and all who are seen have their places in it: what the pointer is on says its name beside it, and that
    // name is then not over the head too. What is on the screen over it with the old screen says more, and stays.
    private void LookAtPointed(long now)
    {
        if (!PointsAtTheWorld)
        {
            (asked, pointedSays, askedAt) = (default, null, null);
        }
        else if (askedAt is null || now - pointedAtMs >= Pointing.EveryMs)
        {
            AskPointed(now);
        }

        ShowPointed();
        foreach (var (id, other) in others)
        {
            other.Node.IsPointedAt = !oldScreen && pointed == new Pointed(PointedKind.Player, id);
        }
    }

    private void AskPointed(long now)
    {
        (pointedAtMs, askedAt) = (now, pointerAt);
        var on = IsUnder(pointerAt!.Value);
        pointedSays = GuiPointed.Says(sees, on);
        asked = pointedSays is null ? default : on;
    }

    private void ShowPointed() => pointed = screen?.Points(pointedSays, pointerAt ?? Vector2.Zero) == true ? asked : default;

    // What the pointer is on for a press of now: what its name says, and where it has moved since that was asked, what its name would say there. Under one that stands still it is
    // not asked anew: another may have stepped in, whose name nobody has seen.
    private Pointed PointedNow(long now)
    {
        if (!PointsAtTheWorld)
        {
            return default;
        }

        if (askedAt != pointerAt)
        {
            AskPointed(now);
            ShowPointed();
        }

        return pointed;
    }

    // Round the marked thing as the camera sees it, how far off it ever is; nothing where it is not seen.
    private Rect2 MarkedAt()
    {
        var boxes = thingMark.Held.Kind switch
        {
            PointedKind.Thing => crates.BoxOf(thingMark.Held.Id),
            PointedKind.Silo => silo.Pointed,
            PointedKind.Place => outpost.View.Pointed(OnGround).Where(b => b.What == thingMark.Held),
            PointedKind.Buoy => buoys.Pointed.Where(b => b.What == thingMark.Held),
            _ => [],
        };
        return AimFrame.Round(camera, boxes, GetViewport().GetVisibleRect().Size);
    }

    private Pointed IsUnder(Vector2 at)
    {
        var (from, way) = (camera.ProjectRayOrigin(at), camera.ProjectRayNormal(at));

        // At the window's edge the way goes farther to the same depth.
        var pixelAtOne = 2 * MathF.Tan(Mathf.DegToRad(camera.Fov) / 2) / GetViewport().GetVisibleRect().Size.Y * way.Dot(-camera.GlobalBasis.Z);
        List<PointedBox> boxes = [.. crates.BoxesNear(from), .. silo.Pointed, .. buoys.Pointed, .. outpost.View.Pointed(OnGround), .. others.Values.Where(o => o.Node.Visible).Select(o => o.Node.Pointed(GroundAt))];
        var walls = CameraPlace.Sight(land);
        return Pointing.At(Plain(from), Plain(way), pixelAtOne, boxes, GroundAt, Free, CharacterSees);

        float Free(System.Numerics.Vector3 one, System.Numerics.Vector3 other) => Math.Min((float)walls(one, other), outpost.View.Free(one, other));

        // The camera is high behind the character, and sees over what hides from it. So in a world with a fight a player is judged as the server judges there, by the one rule and all that is
        // solid to it, and by nothing that is only drawn: at a corner the rule lets him be seen though a wall is drawn between the eyes and him.
        // All else is judged past the ground and the walls as they are drawn, too, and by the server's lines.
        bool CharacterSees(PointedBox box)
        {
            var stands = ((int)Math.Round(x * 100f), (int)Math.Round(z * 100f));
            return Pointing.CharacterSees(box.What, fight?.Figures.Reach, ByTheRule, AsElsewhere);

            // To the server the silo is solid down to the ground. Whoever it tells of all the same is seen between the legs, and there what is drawn alone is asked.
            bool AsElsewhere()
            {
                var solids = SolidWorld.Of((welcome?.Silo ?? false) && !(silo.HasLegs && box.What.Kind == PointedKind.Player), welcome?.Outpost ?? false, welcome?.Car ?? false);
                var eyes = OwnFeet() + ((LiesThere ? LyingEyesMetres : EyesMetres) * Vector3.Up);
                return Pointing.IsInSight(solids, Ground.SmallWorld, stands, Pointing.SeenAt(box.What, (ground.WorldCm(box.Foot.X), ground.WorldCm(box.Foot.Z))))
                    && Pointing.IsSeenFrom(Plain(eyes), box.What, boxes, GroundAt, Free);
            }

            bool ByTheRule(CoverReach reach) => Pointing.IsInSight(
                SolidWorld.Of(welcome?.Silo ?? false, welcome?.Outpost ?? false, welcome?.Car ?? false), Ground.SmallWorld, stands, (ground.WorldCm(box.Foot.X), ground.WorldCm(box.Foot.Z)), reach);
        }
    }

    private float GroundAt(float drawnX, float drawnZ) => OnGround(ground.WorldCm(drawnX), ground.WorldCm(drawnZ)).Y;

    private static System.Numerics.Vector3 Plain(Vector3 at) => new(at.X, at.Y, at.Z);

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
