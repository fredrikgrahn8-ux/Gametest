using Gametest.Client.Gui;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The quiet screen in the match, and its few keys: E does what the card says and is held to work, the wheel chooses the
/// way while a card has ways and the thing in an open bag, B is the bag, 1 and 2 are the abilities, and Alt brings the
/// words. The keys from before go on working beside them. F3 takes back the old screen whole, with its keys alone, and
/// a drawn timeline has it from the start, since the approved frames do. What the client knows is gathered here and
/// given to <see cref="GuiMatch"/>; nothing is decided here.
/// </summary>
public partial class Match
{
    private const ulong ScreenEveryMs = 50;
    private const ulong SilentFromMs = 2_000;
    private const float TargetHeightMetres = 1.9f;
    private const float TargetAir = 0.12f;
    private const float TargetWidth = 0.75f;
    private const float LeastTargetPixels = 24f;

    private readonly EKey eKey = new();
    private readonly WordNow saying = new();
    private Control oldLines = null!;
    private MatchScreen? screen;
    private bool oldScreen;
    private bool oldScreenWasDown;
    private bool bagOpen;
    private bool bagWasDown;
    private int chosenId;
    private bool faulty;
    private ulong screenAtMs;
    private ulong lastWorldAtMs;
    private long shotAtMs = long.MinValue / 2;
    private long inHandChangedAtMs = long.MinValue / 2;
    private IReadOnlyList<Other> seenOthers = [];
    private List<ThingCarried> thingsCarried = [];
    private ClientSees sees = new();
    private GuiState screenState = new();

    // Whether the work key is down: F, or E on the card of the work.
    private bool WorkKeyDown => Input.IsActionPressed("work") || eKey.Works;

    // The old lines have a parent of their own, so that they come and go together, and each is as it was.
    private Control MakeScreen(Node hud)
    {
        oldLines = new Control { Name = "OldLines", MouseFilter = Control.MouseFilterEnum.Ignore };
        oldLines.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        hud.AddChild(oldLines);
        status.Reparent(oldLines, false);
        oldScreen = smoke || timeline is not null;
        oldLines.Visible = oldScreen;
        if (!smoke)
        {
            screen = MatchScreen.For(slot);
            screen.Visible = !oldScreen;
            hud.AddChild(screen);
        }

        return oldLines;
    }

    // Once a frame, before the keys that act on it: what is known, what is shown, and what the few keys do with it.
    private void LookAtScreen(ulong now)
    {
        if (screen is null)
        {
            return;
        }

        ScreenKeys();
        LastingWords(now);
        if (own is not null)
        {
            own.ShowsName = oldScreen;
        }

        if (!oldScreen && now - screenAtMs >= ScreenEveryMs)
        {
            screenAtMs = now;
            sees = SeesNow(now);
            screenState = GuiMatch.StateOf(sees);
            screen.Show(screenState, hasControls && Input.IsActionPressed("words"), TargetAt(), (long)now);
        }
        else if (!oldScreen && screenState.Target is not null)
        {
            screen.Follow(TargetAt());
        }

        var does = eKey.Look(!oldScreen && hasControls && welcome is not null && Input.IsActionPressed("pick_up"), screen.EDoes);
        if (does != GuiDo.None)
        {
            Do(does);
            screenAtMs = 0;
        }
        else if (eKey.Pressed && !eKey.Works && !bagOpen)
        {
            // Nothing on the screen is for E: the server says why, as it always has.
            PickUpNearest();
        }
    }

    private void ScreenKeys()
    {
        var oldDown = hasControls && Input.IsActionPressed("old_screen");
        if (oldDown && !oldScreenWasDown)
        {
            oldScreen = !oldScreen;
            oldLines.Visible = oldScreen;
            screen!.Visible = !oldScreen;
            bagOpen = false;
            GD.Print(oldScreen ? "match: the old screen" : "match: the quiet screen");
        }

        oldScreenWasDown = oldDown;
        var bagDown = hasControls && !oldScreen && Input.IsActionPressed("bag");
        if (bagDown && !bagWasDown)
        {
            bagOpen = !bagOpen;
            screenAtMs = 0;
            GD.Print(bagOpen ? "match: the bag is open" : "match: the bag is closed");
        }

        bagWasDown = bagDown;
        bagOpen &= !workHeld;
    }

    // What the game says for as long as it is so.
    private void LastingWords(ulong now)
    {
        void Say(WordKind kind, bool so, int number = 0)
        {
            if (so)
            {
                saying.Say(new Word(kind, number), (long)now);
            }
            else
            {
                saying.TakeBack(kind);
            }
        }

        var silent = welcome is not null && standing ? now - Math.Min(now, lastWorldAtMs) : 0;
        Say(WordKind.Connecting, welcome is null);
        Say(WordKind.MakingGround, welcome is not null && !groundReady && !faulty);
        Say(WordKind.Silent, silent >= SilentFromMs, (int)(silent / 1_000));
        Say(WordKind.Fault, faulty);
        Say(WordKind.Lost, welcome is not null && !(connection?.IsUp ?? false));
    }

    private void Do(GuiDo does)
    {
        switch (does)
        {
            case GuiDo.PickUp when GuiMatch.ThingNear(sees) is { } thing:
                connection?.SendReliable(new PickUp(thing.Id));
                GD.Print("match: pick up");
                break;
            case GuiDo.TakeOut when GuiMatch.ToolWanted(screenState) is { } wanted && GuiMatch.InBagOf(sees, wanted) is { } tool:
                Place(tool.Id, GearPlace.Tool);
                break;
            case GuiDo.Give when GuiMatch.ToGive(sees) is { } give:
                connection?.SendReliable(new GiveThing(give.Thing.Id, give.To.Id));
                GD.Print($"match: give to {give.To.Id}");
                break;
            case GuiDo.PutOn when GuiMatch.ChosenIn(sees) is { } chosen:
                Place(chosen.Id, GearPlaces.PlacesFor(CellThings.KindOf(chosen.Recipe))[0]);
                break;
            case GuiDo.PutDown when GuiMatch.ChosenIn(sees) is { } chosen:
                connection?.SendReliable(new PutDown(chosen.Id));
                GD.Print("match: put down");
                break;
        }
    }

    private void Place(int thingId, GearPlace place)
    {
        connection?.SendReliable(new PlaceThing(thingId, (byte)place));
        GD.Print(place == GearPlace.Tool ? "match: hand" : "match: wear");
    }

    private void PickUpNearest()
    {
        connection?.SendReliable(new PickUp(ThingPick.NearestCrate(crates.Seen, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f), PickUpReachCm, [.. carried.Select(c => c.Id)])));
        GD.Print("match: pick up");
    }

    // The wheel, when it has something to choose: the thing in the bag, or the way. Else it zooms, as it did.
    private bool WheelChooses(bool up)
    {
        if (oldScreen || screen is null)
        {
            return false;
        }

        if (bagOpen)
        {
            chosenId = GuiMatch.ChooseNext(sees, up);
            screenAtMs = 0;
            return true;
        }

        if (!screen.HasWays || (job?.Safely ?? false))
        {
            return false;
        }

        var way = GuiMatch.WheelTo(wayWanted, up);
        if (way != wayWanted)
        {
            wayWanted = way;
            screenAtMs = 0;
            GD.Print($"match: way {WorkWays.Name(way)}");
        }

        return true;
    }

    // 1, 2 and 3, or on the pad the D-pad left and right while work is held: the abilities of the tool in hand, and the
    // shot. The edges are kept here: a timeline's press comes from a child, processed after this node.
    private void NumberKeys(ulong now)
    {
        var (one, two, three) = (Input.IsActionPressed("fire"), Input.IsActionPressed("ability_1"), Input.IsActionPressed("ability_2"));
        if (!smoke && hasControls)
        {
            var pressed = NumbersPressed.Of(
                one && !fireWasDown, two && !ability1WasDown, three && !ability2WasDown, oldScreen, toolInHand != 0, markHeld.Holds((long)now), screenState.Countdown is not null);
            var slotPressed = pressed.Slot != 0 || toolInHand == 0 ? pressed.Slot : PadSlot;
            if (slotPressed != 0)
            {
                PressAbility((byte)slotPressed);
            }

            if (pressed.Fires)
            {
                Fire(now);
            }
        }

        (fireWasDown, ability1WasDown, ability2WasDown) = (one, two, three);
        (padAbility1Pressed, padAbility2Pressed) = (false, false);
    }

    private int PadSlot => (workHeld, padAbility1Pressed, padAbility2Pressed) switch
    {
        (true, true, _) => 1,
        (true, false, true) => 2,
        _ => 0,
    };

    private void Fire(ulong now)
    {
        connection?.SendReliable(new Fire());
        GD.Print("match: fire");

        // The server does not say that a shot was fired; the rule says when it is, and so for how long the next must wait.
        if (markHeld.Target is { } target
            && AimedShot.CanFire(
                true,
                (int)Math.Round(new Vector2(target.State.XCm - (x * 100f), target.State.ZCm - (z * 100f)).Length()),
                (int)Math.Min(int.MaxValue, ((long)now - shotAtMs) / TurnClock.TurnMilliseconds),
                downed ? BodyState.Downed : BodyState.Healthy))
        {
            shotAtMs = (long)now;
        }
    }

    private ClientSees SeesNow(ulong now) => new()
    {
        NowMs = (long)now,
        XCm = (int)Math.Round(x * 100f),
        ZCm = (int)Math.Round(z * 100f),
        LooksDegrees = headingDegrees + cameraYawOffset,
        HasSilo = welcome?.Silo ?? false,
        Job = job,
        JobAtMs = (long)jobAtMs,
        WayWanted = wayWanted,
        HoldsOn = workHold.HoldsOn,
        KeysElsewhere = slot is not null && !hasControls,
        Carried = thingsCarried,
        MovingId = movingThingId,
        MovingTo = GearPlaces.IsPlace(movingTo) ? (GearPlace)movingTo : GearPlace.None,
        MovingTurnsLeft = movingTurnsLeft,
        MovingAtMs = (long)movingAtMs,
        InHandChangedAtMs = inHandChangedAtMs,
        BagOpen = bagOpen,
        ChosenId = chosenId,
        Things = crates.Seen,
        Others = [.. seenOthers.Where(o => others.ContainsKey(o.PlayerId)).Select(o => new OtherSeen(o.PlayerId, o.Place, o.State.XCm, o.State.ZCm, perceptionShown.Of(o.PlayerId), o.WarnPercent))],
        Buoys = lastYou?.Sensors,
        TargetId = markHeld.Holds((long)now) && markHeld.Target is { } target && OnScreen(target.PlayerId) ? target.PlayerId : 0,
        AimPercent = markHeld.Target?.YourLock ?? 0,
        ShotAtMs = shotAtMs,
        Night = dayClock.HasTime && DayClock.IsNight(dayClock.Now((long)now)),
        Weather = (Weather)weather,
        Helmet = (HelmetKind)(welcome?.Helmet ?? 0),
        Suit = lastYou is { } you ? new SuitNow(you.Suit, (BodyState)you.Body) : null,
        LampWanted = lampWanted,
        LampThingId = lampThingId,
        Word = saying.Now((long)now),
    };

    // What is carried as the screen needs it, from the newest message.
    private void CarryOnScreen(BackpackNow now)
    {
        thingsCarried = [];
        for (var i = 0; i < carried.Length; i++)
        {
            try
            {
                var place = now.Places is { } p && i < p.Length && GearPlaces.IsPlace(p[i]) ? (GearPlace)p[i] : GearPlace.None;
                thingsCarried.Add(new ThingCarried(carried[i].Id, carried[i].Recipe.ToRecipe(), place, now.ChargesWh is { } w && i < w.Length ? w[i] : 0));
            }
            catch (ArgumentOutOfRangeException)
            {
                // A recipe out of range is not drawn or counted.
            }
        }

        screenAtMs = 0;
    }

    // What a new job says for a moment: that a safe run was refused or stopped, and that the ore is the player's.
    private void SayOfJob(JobNow told)
    {
        var now = (long)Time.GetTicksMsec();
        if (told.SafelyWhy != 0 && told.SafelyWhy != (job?.SafelyWhy ?? 0))
        {
            var steps = told.Job == (byte)JobKind.Repair ? LockRepair.Steps : Silo.Steps;
            saying.Say(new Word(WordKind.NotByItself, told.SafelyWhy, steps[Math.Min(JobText.StepOf(told), steps.Count - 1)]), now);
        }

        if (told.Carried is > 0 && told.Carried != job?.Carried)
        {
            saying.Say(new Word(WordKind.OreTaken, told.Carried.Value) { OneAnchor = told.OneAnchor }, now);
        }
    }

    private bool OnScreen(int playerId) => others.TryGetValue(playerId, out var other) && !camera.IsPositionBehind(other.Node.GlobalPosition);

    // The box round the marked player as the camera sees them, kept inside the window.
    private Rect2 TargetAt()
    {
        if (markHeld.Target is not { } target || !OnScreen(target.PlayerId))
        {
            return default;
        }

        var feet = others[target.PlayerId].Node.GlobalPosition;
        var (foot, head) = (camera.UnprojectPosition(feet), camera.UnprojectPosition(feet + new Vector3(0, TargetHeightMetres, 0)));
        var height = Math.Max(LeastTargetPixels, foot.Y - head.Y);
        var box = new Rect2(foot - new Vector2(height * TargetWidth / 2, height), new Vector2(height * TargetWidth, height)).Grow(height * TargetAir);
        var window = GetViewport().GetVisibleRect().Size;
        return box with { Position = box.Position.Clamp(Vector2.Zero, (window - box.Size).Max(Vector2.Zero)) };
    }
}
