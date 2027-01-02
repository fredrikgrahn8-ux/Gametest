using Gametest.Rules;
using Gametest.Rules.Camera;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The way out of the match and the way back in: Esc shows the card, E held on it asks to log out, and in a window without a
/// connection E goes in again. What is known is <see cref="LeavingFacts"/>' and what is shown is <see cref="GuiNow"/>'s; here are
/// only the keys, the messages and the new match.
/// </summary>
public partial class Match
{
    private readonly LeavingFacts leaving = new();

    // The server's turn as it was last told: like the work, nothing of it counts on in a server that is silent.
    private uint serverTurn;
    private string? lostBecause;
    private bool workKeyIsSpent;
    private bool walked;
    private bool hadBag;

    /// <summary>Whether this window was in the world before this match, and comes back to it; set before the node enters the tree.</summary>
    public bool WasIn { get; set; }

    // Nobody walks about in a world that they have left.
    private bool HasLoggedOut => lostBecause == AgainText.LoggedOut;

    private void TakeLeaving(LeavingNow told)
    {
        says.Take(told, serverTurn);
        leaving.Take(told);
        screenAtMs = 0;
        GD.Print($"match: leaving: {told.SecondsHere} s here, goes in turn {told.LeavesAt}, ready in turn {told.ReadyAt}, now turn {serverTurn}");
    }

    // Esc, or Start: one press closes one thing, and with none left it lets go of who and what is marked. Which is asked before the mouse and the gamepad
    // let go of what they hold, since that answers a question too. What is marked is let go as Tab does it, also for a mark that the server has
    // not answered yet: Holds is true for it. A Tab of the same picture that came before it is heard before it.
    private void Escape()
    {
        var now = (long)Time.GetTicksMsec();
        if (Plays && taps.Takes("mark"))
        {
            PressMark(now);
        }

        var isBesideOpen = bagOpen && besideOpen.Told is not null && GuiMatch.IsBesideOpen(sees);
        var does = GuiKeys.Esc(leaving.TakesEscape, Drags || bagHand.Held is not null || stackHand.Hangs is not null, bagHand.Asked is not null, isBesideOpen, outpost.RowsOpen, bagOpen, markHeld.Holds(now) || thingMark.Held.Kind != PointedKind.Nothing, splits: stackHand.Asks is not null);
        if ((bagHand.Asked is not null && does != EscDoes.Declines) || (stackHand.Spot is not null && does == EscDoes.WayOut))
        {
            DragIsLetGo();
        }
        else
        {
            MouseIsLetGo();
        }

        stickGuard.Release();
        if (!Plays || timeline is not null || lostBecause is not null)
        {
            return;
        }

        screenAtMs = 0;
        switch (does)
        {
            case EscDoes.ShutsSplit:
                GD.Print("match: Esc shuts the window that asks how many");
                break;
            case EscDoes.LetsGo:
                GD.Print("match: Esc lets go");
                break;
            case EscDoes.Declines:
                pointerRests.Shifted(now);
                GD.Print("match: Esc declines");
                break;
            case EscDoes.ShutsBeside when besideOpen.Shuts() is { } press:
                connection?.SendReliable(press);
                GD.Print("match: Esc shuts what is beside the bag");
                break;
            case EscDoes.ShutsRows:
                outpost.CloseRows();
                GD.Print("match: Esc shuts the rows");
                break;
            case EscDoes.ShutsBag:
                bagOpen = false;
                GD.Print("match: the bag is closed");
                break;
            case EscDoes.Unmarks:
                LetsGoOfWhatIsMarked(now);
                break;
            case EscDoes.WayOut:
                LeavingEscape();
                break;
        }
    }

    // The person and the thing in the same press. Of the thing no server knows.
    private void LetsGoOfWhatIsMarked(long now)
    {
        thingMark.LetGo();
        if (markHeld.LetGo(now) is { } clear)
        {
            shotWaits.MarkChanges();
            connection?.SendReliable(clear);
        }

        GD.Print("match: Esc lets go of what is marked");
    }

    // The way out's own part of it, asked for by Escape alone. With the card up the work stops too, and F as well as E takes a new press.
    private void LeavingEscape()
    {
        // Where a lock or a casing counts the card has no place, and then Esc leaves the work alone too, by F as by E.
        leaving.Escape(hasPlace: !GuiNow.Counts(screenState));
        screenAtMs = 0;
        if (!leaving.IsUp)
        {
            return;
        }

        workKeyIsSpent = true;
        bagOpen = false;
        outpost.CloseRows();
        GD.Print("match: the way out is shown");
    }

    // The one place where a press means that one stays; what else it does it does as always. Which do is the rules' to say. A key
    // that is held on is no press, and a button of the mouse is one only where something comes of it (PressOnWindow, PressThatMarks): to turn the view is not to stay.
    private void LeavingPress(InputEvent @event)
    {
        var button = @event switch
        {
            InputEventKey { Pressed: true, Echo: false } key => (key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode).ToString(),
            InputEventJoypadButton { Pressed: true } pad => "Pad" + pad.ButtonIndex,
            _ => null,
        };
        if (button is not null)
        {
            leaving.Press(button);
        }
    }

    private void PressOnWindow() => leaving.Press(MouseDoes.OnWindow);

    private void PressThatMarks() => leaving.Press("Left");

    private void CloseWayOut()
    {
        if (leaving.IsUp)
        {
            leaving.Close();
            screenAtMs = 0;
        }
    }

    // Once a frame, before the screen and the work are looked at.
    private void LookAtLeaving(long now)
    {
        // Work would shut the bag, and the question with it: pressed while that stands F does nothing, and takes a new press after it.
        workKeyIsSpent = keys.IsDown("work") && (workKeyIsSpent || !bagHand.Hears("work"));

        // A step is one that begins with the card up: who runs when they press Esc is shown it. Where something counts down on the
        // screen the card has no place, and what cannot be seen must not be pressed. The other window's keys are not for this one.
        var walks = wish != Vector2.Zero;
        if ((walks && !walked) || !hasControls || GuiNow.Counts(screenState))
        {
            CloseWayOut();
        }

        walked = walks;

        if (bagOpen && !hadBag)
        {
            CloseWayOut();
        }

        hadBag = bagOpen;
        var does = leaving.Key(Plays && keys.IsDown("pick_up"), now);
        if (does != LeavingDoes.Nothing)
        {
            AskToLogOut(does == LeavingDoes.Ask);
        }
    }

    private void AskToLogOut(bool on)
    {
        connection?.SendReliable(new LogOutAsk(on));
        if (on)
        {
            fight?.Falls();
        }

        GD.Print(on ? "match: asks to log out" : "match: stays");
    }

    // The old connection is closed first, so that the gateway sees one window at a time, and so is the way to the other window,
    // whose port the new match opens again.
    private void ComeBack()
    {
        GD.Print("match: comes back");
        connection?.Dispose();
        connection = null;
        handoff?.Dispose();
        handoff = null;
        finished = true;
        StartMenu.ComeBack(this, address, slot, childPid is { } pid ? (pid, childLog, childJoined) : null);
    }
}
