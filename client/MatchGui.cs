using Gametest.Client.Gui;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Camera;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The quiet screen in the match, and its few keys: E does what the card says and is held to work, the wheel chooses the
/// way while a card has ways and the thing in an open bag, where the mouse points and drags, B is the bag, 1 and 2 are the
/// abilities, and Alt brings the words. The keys from before go on working beside them. F3 takes back the old screen whole,
/// with its keys alone, and beside it only what it never had lines for, the outpost and the comrade; a drawn timeline has it
/// from the start and nothing beside it, since the approved frames do. What the client knows is gathered here and given to
/// <see cref="GuiMatch"/>, and what the keys do is asked of <see cref="GuiKeys"/>; nothing is decided here.
/// </summary>
public partial class Match
{
    private const ulong ScreenEveryMs = 50;
    private const float ChestMetres = 1.2f;

    private readonly EKey eKey = new();
    private readonly NumberKeys numberKeys = new();
    private readonly FigureSide figureSide = new();
    private readonly PlacesTold placesTold = new();
    private readonly GameSays says = new();
    private readonly LineAhead lineAhead = new();
    private readonly SuitLine ownSuit = new();
    private readonly AimWarnings aimWarnings = new();
    private Control oldLines = null!;
    private MatchScreen? screen;
    private bool oldScreen;
    private bool bagOpen;
    private readonly BagSlots bagSlots = new();
    private readonly BagHand bagHand = new();
    private readonly PointerRests pointerRests = new();
    private readonly BesideOpen besideOpen = new();

    // What goes over between the two, one press after the other: every press goes through it.
    private readonly CrossingLine crossing = new();

    // A part of a stack: how many is asked for, and then hangs at the pointer.
    private readonly StackHand stackHand = new();
    private int chosenSlot;
    private bool faulty;
    private ulong screenAtMs;
    private ulong lastWorldAtMs;
    private long shotAtMs = long.MinValue / 2;
    private long inHandChangedAtMs = long.MinValue / 2;
    private IReadOnlyList<Other> seenOthers = [];
    private List<ThingCarried> thingsCarried = [];
    private int shotsAsked;
    private readonly ShotWaits shotWaits = new();
    private int oreCarried;
    private long cellsOwnedWh;
    private ClientSees sees = new() { WorldAtMs = null, E = EHeld.No };
    private GuiState screenState = new();

    // What the quiet screen shows, or null while the old one is up and the keys are its own.
    // The way back in is the new screen's also beside the old one, which has no key for it.
    private IReadOnlyList<GuiItem>? Items => screen is null || (oldScreen && screenState.Out is null) ? null : screen.Items;

    // What is under the pointer, by Spots, or null for nothing, and for a pointer that has not moved since the squares did: what the button is on.
    private int? SlotUnderPointer => pointerRests.At is var (x, y) ? screen?.SlotAt(new Vector2(x, y)) : null;

    // The same for what is chosen, and so for E and the wheel: there a pointer that has not moved says nothing against the chosen one.
    private int? SlotPointedAt => pointerRests.At is null ? chosenSlot : SlotUnderPointer;

    private int OwnId => welcome?.PlayerId ?? 0;

    // Whether the work key is down: F, unless Esc or a question has spent it (Match.Leaving.cs), or E on the card of the work.
    private bool WorkKeyDown => (keys.IsDown("work") && !workKeyIsSpent) || eKey.Works;

    // Whether the own hands are at work or in something, and fire nothing. The key, the word and the shot ask it here and nowhere else.
    private bool HandsAreBusy => BusyHands.Are(workHeld, job, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f), bagOpen && besideOpen.IsOpen((long)Time.GetTicksMsec()));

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
            screen.Visible = timeline is null;
            screen.SquaresMove += () => pointerRests.Shifted((long)Time.GetTicksMsec());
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

        ScreenKeys(now);
        if (!bagOpen)
        {
            // The next time it opens the pointer is on nothing before it moves, or the squares have stood still.
            bagHand.LetGo();
            pointerRests.Shifted((long)now);
            if (besideOpen.Shuts() is { } press)
            {
                connection?.SendReliable(press);
            }
        }

        if (!bagOpen || LiesThere)
        {
            crossing.LetGo();
            stackHand.LetGo();
        }

        says.Look(new Link(connection?.IsUp ?? false, welcome is not null, groundReady, standing, faulty, (long)(now - Math.Min(now, lastWorldAtMs)), Covered: start?.IsSeen == false, XCm: (int)Math.Round(x * 100f), ZCm: (int)Math.Round(z * 100f)) { WasIn = WasIn }, (long)now);

        heardSounds.Lies(downed || distress.IsDown, (long)now);

        // Struck behind the start screen: it goes in that frame, and what is written is there in the next, for the picture can stand still after it.
        screen.ShowAtOnce(start?.IsSeen == false);
        if (own is not null)
        {
            // So near as the camera over the shoulder is, the own name stands before what one looks at.
            own.ShowsName = oldScreen && !shoulder.IsOn;
        }

        if (screen.Visible && now - screenAtMs >= ScreenEveryMs)
        {
            screenAtMs = now;
            LookAhead(now);
            var was = sees;
            sees = SeesNow(now);
            sees = sees with { AimWarningStands = aimWarnings.Look(sees, isCovered: start?.IsSeen == false) };
            if (Sends(crossing.Look(sees, (long)now)))
            {
                GD.Print("match: over goes what waited");
            }

            thingMark.Look(sees, (long)now);
            bagHand.Look(sees);
            if (stackHand.Spot is { } of)
            {
                stackHand.Look(crossing.AsItLands(sees, of));
            }

            if (besideOpen.HasTurned(sees))
            {
                chosenSlot = GuiMatch.FirstBeside(sees) ?? chosenSlot;
                pointerRests.Shifted((long)now);
            }

            var (before, under) = (chosenSlot, SlotPointedAt);
            if (GuiMatch.CameUnder(was, sees, bagHand.Chooses(under)))
            {
                pointerRests.Shifted((long)now);
                under = chosenSlot;
            }

            Choose(bagHand.Chooses(under));
            if (under == before && chosenSlot != before)
            {
                // What the pointer was on has left the bag, and another is chosen: that is so until the pointer moves or is pressed.
                pointerRests.Shifted((long)now);
            }

            sees = sees with { HeldSpot = bagHand.Held, AskedSpot = bagHand.Asked, Asks = stackHand.Asks, Hangs = stackHand.Hangs, Marked = thingMark.Held };
            screenState = GuiMatch.StateOf(sees);
            var more = hasControls && keys.IsDown("words");
            screen.Show(oldScreen ? GuiMatch.WithoutOldLines(screenState) : screenState, more, TargetAt(), figureSide.Look(FigureAt()), (long)now, MarkedAt());
            screen.Point(bagHand.PointsAt(SlotUnderPointer));
            GuiPointer.Held((bagHand.Held is { } held && held == chosenSlot) || stackHand.Hangs is not null);
            ShowNames();
        }

        KeyE(now);
    }

    // The last of a picture: the frames go where the marked player and the marked thing are seen, by the camera and the players as they then stand,
    // and what is said over one who lies there keeps clear of it. Asked for before them it would trail a picture behind.
    private void FollowTarget()
    {
        if (screen is null)
        {
            return;
        }

        var aims = screen.Visible && screenState.Target is not null;
        if (aims || (screen.Visible && screenState.Marked.Kind != PointedKind.Nothing))
        {
            screen.Follow(TargetAt(), MarkedAt());
        }

        if (oldScreen)
        {
            return;
        }

        foreach (var (id, other) in others)
        {
            other.Node.KeepNameClear(camera, aims && id == markHeld.Target?.PlayerId);
        }
    }

    // The line of buoys, in a world whose server watches with it.
    private void LookAhead(ulong now)
    {
        if (lastYou?.Sensors is { } told && told.Any(b => BuoyLine.NumberOf(b.SensorId) > 0) && lineAhead.Look((int)Math.Round(x * 100f), (int)Math.Round(z * 100f)))
        {
            says.Say(new Word(WordKind.BuoysAhead), (long)now);
        }
    }

    // The names over heads and things: with the quiet screen its own, and only where they tell something.
    private void ShowNames()
    {
        silo.ShowName(!oldScreen, oldScreen || NamesOver.Silo(sees), camera);
        crates.ShowNames(!oldScreen, t => oldScreen || NamesOver.Thing(sees, t.XCm, t.ZCm), camera);
        foreach (var (id, other) in others)
        {
            other.Node.ShowName(oldScreen ? null : NamesOver.Of(sees, id, PlaceOf(id)), oldScreen || NamesOver.Player(sees, id), camera);
        }
    }

    private byte PlaceOf(int playerId) => placesTold.Of(playerId);

    private void KeyE(ulong now)
    {
        // The old screen has the key for itself; it is followed all the same, so that a hold of it is no press here later.
        var does = eKey.Look(hasControls && (welcome is not null || screenState.Out is not null) && taps.IsDown("pick_up", keys.IsDown("pick_up")), Items, screenState, (long)now);
        if (does == GuiDo.ComeBack || (does != GuiDo.None && !LiesInTrial))
        {
            Do(does);
            screenAtMs = 0;
        }
    }

    private void ScreenKeys(ulong now)
    {
        if (Tapped("old_screen") && hasControls)
        {
            oldScreen = !oldScreen;
            oldLines.Visible = oldScreen;
            screenAtMs = 0;
            bagOpen = false;
            GD.Print(oldScreen ? "match: the old screen" : "match: the quiet screen");
        }

        var pressed = Tapped("bag") && hasControls && !oldScreen && lostBecause is null;
        if (pressed && !workHeld && outpost.CloseRows())
        {
            // An open locker or bank stands in the bag's place, and the bag's key closes it.
            screenAtMs = 0;
            return;
        }

        var (open, word) = GuiKeys.Bag(pressed, bagOpen, workHeld, distress.IsDown || LiesInTrial);
        if (word is { } kind)
        {
            says.Say(new Word(kind), (long)now);
        }

        if (open == bagOpen)
        {
            return;
        }

        if (open)
        {
            OpenBag(now);
            return;
        }

        (bagOpen, screenAtMs) = (false, 0);
        GD.Print("match: the bag is closed");
    }

    // With what stands within reach open beside it. However it is shut, LookAtScreen shuts that too.
    private void OpenBag(ulong now)
    {
        bagOpen = true;
        screenAtMs = 0;
        GD.Print("match: the bag is open");
        if (besideOpen.Opens(sees, (long)now) is { } press)
        {
            connection?.SendReliable(press);
        }
    }

    // All that lies in a square, or so much of it, over to the other side of what is open beside the bag: at once, or when its turn comes. What of it is on its way already is not there.
    private void Cross(int spot, int count = 0)
    {
        if (GuiMatch.ToCross(crossing.AsItLands(sees, spot), spot, count) is not { Count: > 0 } presses)
        {
            return;
        }

        if (Sends(crossing.Presses(presses, sees, (long)Time.GetTicksMsec(), spot)))
        {
            GD.Print($"match: over from slot {spot}");
        }
    }

    // All that fits out of what is open beside the bag, the ore's press first (GuiMatch.ToTakeAll). It lands in the bag, and the pointer is on the button.
    private void TakeAll()
    {
        if (GuiMatch.ToTakeAll(sees) is not { Count: > 0 } presses)
        {
            return;
        }

        if (Sends(crossing.Presses(presses, sees, (long)Time.GetTicksMsec())))
        {
            GD.Print($"match: takes all, {presses.Count} presses");
        }
    }

    // What the line says is to go now, which can be nothing. From here on it is on its way, or waits, also for a press that comes before the next picture.
    private bool Sends(IReadOnlyList<BesidePress> presses)
    {
        foreach (var press in presses)
        {
            connection?.SendReliable(press);
        }

        sees = sees with { IsCrossing = crossing.IsBusy, ComesOver = crossing.ComesOver, GoesOut = crossing.GoesOut };
        if (presses.Count == 0)
        {
            return false;
        }

        stoops.Asked((long)Time.GetTicksMsec());
        return true;
    }

    private void Do(GuiDo does)
    {
        switch (does)
        {
            case GuiDo.Town:
                PressTown();
                break;
            case GuiDo.Stay:
                // The press has said so already, as every press does (LeavingPress).
                break;
            case GuiDo.ComeBack:
                ComeBack();
                break;
            case GuiDo.PickUp when Items is { } items && GuiNow.EDoes(items) == GuiDo.PickUp && GuiMatch.ThingNear(sees) is { } thing:
                connection?.SendReliable(new PickUp(thing.Id));
                stoops.Asked((long)Time.GetTicksMsec());
                GD.Print("match: pick up");
                break;
            case GuiDo.Empty when GuiMatch.BackpackOf(sees) is { } backpack:
                AskFor(backpack.Id);
                stoops.Asked((long)Time.GetTicksMsec());
                GD.Print("match: empty the backpack");
                break;
            case GuiDo.OpenBeside when !bagOpen:
                OpenBag(Time.GetTicksMsec());
                break;
            case GuiDo.Cross:
                Cross(sees.ChosenSlot);
                pointerRests.Shifted((long)Time.GetTicksMsec());
                break;
            case GuiDo.PickUp:
                // Nothing on the screen is for E: the outpost or the server says why, as it always has.
                PickUpNearest();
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
        }
    }

    private void Place(int thingId, GearPlace place)
    {
        connection?.SendReliable(new PlaceThing(thingId, (byte)place));
        GD.Print(place == GearPlace.Tool ? "match: hand" : "match: wear");
    }

    // The place of the outpost in reach has the key before any thing on the ground.
    private bool PressTown()
    {
        if (!outpost.Press((int)Math.Round(x * 100f), (int)Math.Round(z * 100f), out var asked))
        {
            return false;
        }

        if (asked is not null)
        {
            connection?.SendReliable(asked);
        }

        (bagOpen, screenAtMs) = (bagOpen && !outpost.RowsOpen, 0);
        return true;
    }

    // A crate, or what lies in a backpack.
    private void AskFor(int id)
    {
        says.Asks(id);
        connection?.SendReliable(ThingPick.Take(id));
    }

    private void PickUpNearest()
    {
        // While the player is down the key is the distress signal's (Match.Distress.cs), and with the card of the way out up it is that one's. In a trial it is nobody's.
        if (LiesInTrial || distress.IsDown || leaving.IsUp || PressTown())
        {
            return;
        }

        AskFor(GuiMatch.MarkedThing(sees) ?? ThingPick.NearestCrate(crates.Seen, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f), PickUpReachCm, [.. carried.Select(c => c.Id)]));
        stoops.Asked((long)Time.GetTicksMsec());
        GD.Print("match: pick up");
    }

    // A filled square under the pointer is the chosen one, else the choice stays; and what is held is it until it is let go.
    private void Choose(int? at)
    {
        chosenSlot = GuiMatch.Choose(sees, at);
        sees = sees with { ChosenSlot = chosenSlot };
    }

    private void PointInBag(Vector2 at)
    {
        if (screen is null)
        {
            return;
        }

        pointerRests.Moved(at.X, at.Y);
        if (stackHand.IsSliding)
        {
            stackHand.Slides(screen.ShareAt(at));
            screenAtMs = 0;
        }

        screen.Point(bagHand.PointsAt(SlotUnderPointer));
        if (GuiMatch.Choose(sees, bagHand.Chooses(SlotPointedAt)) != chosenSlot)
        {
            screenAtMs = 0;
        }
    }

    // While it is asked how many the keyboard is that window's: its digits, Backspace, and Enter for OK, which moves nothing and is no yes to anything that is for good. Esc and F1 have been
    // heard before this. What goes down here is known as down before the window is away, also in the same picture, and so does nothing until it has been let go.
    private bool TypesNumber(InputEvent @event)
    {
        if (stackHand.Asks is null || @event is not (InputEventKey or InputEventJoypadButton))
        {
            return false;
        }

        keys.Look(true);
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return true;
        }

        screenAtMs = 0;
        if (StackHand.DigitOf(key.Unicode, key.Keycode.ToString(), key.PhysicalKeycode.ToString()) is { } digit)
        {
            stackHand.Types(digit);
            return true;
        }

        switch (key.Keycode == Key.None ? key.PhysicalKeycode : key.Keycode)
        {
            case Key.Backspace:
                stackHand.Erases();
                break;
            case Key.Enter or Key.KpEnter:
                AcceptNumber(isButtonDown: mouseHand.Does == MouseDoes.OnWindow);
                break;
        }

        return true;
    }

    // OK, by a click or by Enter: from here on it hangs at the pointer. Nothing is sent.
    private void AcceptNumber(bool isButtonDown = false)
    {
        if (stackHand.Accepts(isButtonDown) && stackHand.Hangs is { } hangs)
        {
            GD.Print($"match: {hangs.Count} of slot {hangs.Spot} at the pointer");
        }
    }

    // The button down on one square and up on another moves what lies there, sends it over to the other side, or asks whether it is to be
    // thrown away; down and up on a button of the question answers it, on Take all takes all, and on a square with Shift sends it over, and with Ctrl asks how many. What hangs at the pointer is laid down by
    // it, and then it does nothing else. Where things lie in the bag is the player's own, so nobody is told.
    private void HandInBag(bool down, Vector2 at, StackKeys with = StackKeys.None)
    {
        screenAtMs = 0;
        pointerRests.Pressed(at.X, at.Y, (long)Time.GetTicksMsec());
        if (down)
        {
            stackHand.Presses(SlotUnderPointer);
            if (stackHand.IsSliding)
            {
                stackHand.Slides(screen?.ShareAt(at) ?? 0);
            }

            if (stackHand.Hangs is null)
            {
                bagHand.Down(SlotUnderPointer, (long)Time.GetTicksMsec(), pointerRests.HasMoved, with);
            }

            return;
        }

        if (stackHand.Hangs is not null)
        {
            var laid = stackHand.Lays(SlotUnderPointer);
            stackHand.Releases();
            bagHand.Up(SlotUnderPointer);
            if (laid is { } part)
            {
                // It may land under a pointer that stands still.
                Cross(part.Spot, part.Count);
                pointerRests.Shifted((long)Time.GetTicksMsec());
            }

            return;
        }

        stackHand.Releases();

        // All three are asked at every release, so that nothing is held with the button up.
        var clicked = bagHand.Clicked(SlotUnderPointer);
        var square = bagHand.ClickedSquare(SlotUnderPointer);
        var dragged = bagHand.Up(SlotUnderPointer);
        if (Spots.AnswerOf(clicked) is { } answer)
        {
            Answer(answer);
            return;
        }

        if (clicked == Spots.TakeAll)
        {
            TakeAll();
            return;
        }

        if (clicked == Spots.Ok)
        {
            AcceptNumber();
            return;
        }

        if (clicked == Spots.Cancel)
        {
            stackHand.LetGo();
            GD.Print("match: the window that asks how many is shut");
            return;
        }

        if (square is { } on && StackPress.Of(crossing.AsItLands(sees, on.Spot), on.Spot, on.With) == StackDo.Crosses)
        {
            Cross(on.Spot);
            return;
        }

        if (square is { } from && StackPress.Of(crossing.AsItLands(sees, from.Spot), from.Spot, from.With) == StackDo.Splits)
        {
            stackHand.Opens(crossing.AsItLands(sees, from.Spot), from.Spot);
            GD.Print($"match: asks how many of slot {from.Spot}");
            return;
        }

        if (dragged is not { } move)
        {
            return;
        }

        switch (BagDrop.Of(crossing.AsItLands(sees, move.From, move.To), move.From, move.To).Does)
        {
            case DropDoes.MovesInBag when bagSlots.Move(move.From, move.To):
                crossing.Moves(move.From, move.To);

                // Still the chosen one, also when the pointer has gone on before the next frame.
                chosenSlot = move.To;
                GD.Print($"match: moved in the bag from slot {move.From} to {move.To}");
                break;
            case DropDoes.Crosses:
                // It may land under a pointer that stands still.
                Cross(move.From);
                pointerRests.Shifted((long)Time.GetTicksMsec());
                break;
            case DropDoes.AsksToThrow:
                bagHand.Asks(move.From, sees, (long)Time.GetTicksMsec());
                pointerRests.Shifted((long)Time.GetTicksMsec());
                GD.Print($"match: asks whether to throw away from slot {move.From}");
                break;
        }
    }

    // The only way to throw anything away: Confirm has been clicked, and what was asked about goes.
    private void Answer(BoxAnswer answer)
    {
        if (bagHand.Asked is not { } asked)
        {
            return;
        }

        var said = "kept in";
        if (answer == BoxAnswer.Confirm)
        {
            var away = crossing.Throws(GuiMatch.ToThrow(sees, asked), sees, (long)Time.GetTicksMsec(), asked);
            foreach (var gone in away)
            {
                connection?.SendReliable(gone);
            }

            said = away.Count > 0 ? "thrown away from" : "nothing is thrown away, on its way over from";
        }

        // The squares are back where the buttons were, and the pointer has not pointed at any.
        bagHand.LetGo();
        pointerRests.Shifted((long)Time.GetTicksMsec());
        screenAtMs = 0;
        GD.Print($"match: {said} slot {asked}");
    }

    // The wheel, when it has something to choose: the thing in the bag, or the way. A question it leaves as it is. Else it zooms, as it did.
    private bool WheelChooses(bool up)
    {
        var does = Items is { } items ? GuiKeys.Wheel(items) : WheelDo.Zoom;
        if (does == WheelDo.Keep)
        {
            return true;
        }

        if (does == WheelDo.Choose && bagHand.Held is not null)
        {
            // Not in the middle of a drag, which would be lost.
            return true;
        }

        if (does == WheelDo.Choose)
        {
            // Else what the pointer stands on would be chosen again.
            Choose(GuiMatch.ChooseNext(sees, up));
            pointerRests.Shifted((long)Time.GetTicksMsec());
            screenAtMs = 0;
            return true;
        }

        if (does == WheelDo.Zoom)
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
    // shot. While the locker or the bank is open they are its rows'. Or 1 by itself, before the picture is made (FireBeforeTheClick).
    private void NumberKeys(ulong now, bool isOneAlone = false)
    {
        var (one, two, three) = isOneAlone ? (true, false, false) : (Tapped("fire"), Tapped("ability_1"), Tapped("ability_2"));
        if (Plays && !outpost.RowsOpen && !LiesInTrial)
        {
            // A question stands until it is answered, and by a click: nothing else is done beneath it, nor while something hangs at the pointer.
            var pressed = bagHand.Asked is not null || stackHand.Hangs is not null ? default : numberKeys.Look(one, two, three, toolInHand != 0, Items, (long)now, screenState.OneIsBurst);
            var slotPressed = pressed.Slot != 0 || toolInHand == 0 ? pressed.Slot : PadSlot;
            if (slotPressed != 0)
            {
                PressAbility((byte)slotPressed);
            }

            if (pressed.Fires)
            {
                Fire(now);
            }

            if (pressed.Covers)
            {
                Cover(now);
            }

            if (pressed.TakesOut)
            {
                Do(GuiDo.TakeOut);
            }
        }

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
        var at = markHeld.ShotTarget((long)now);
        if (outpost.RefusesShot(at?.State))
        {
            says.Say(new Word(WordKind.Deal) { Told = new((byte)ToldWhat.NoShotsInTown) }, (long)now);
            return;
        }

        if (fight is not null)
        {
            PressBurst((long)now);
            return;
        }

        // The server refuses it too, and says nothing of it here. For one who lies there the hands are not why, and nothing is said (WhyNot).
        if (HandsAreBusy)
        {
            if (!downed)
            {
                says.Say(new Word(WordKind.NotFired, (int)FightRefusal.HandsBusy), (long)now);
            }

            GD.Print("match: does not fire, the hands are busy");
            return;
        }

        if (shotWaits.Asks((long)now))
        {
            SendShot((long)now);
        }
    }

    // At the press, or with the state that says that the work is let go (SendTick).
    private void SendShot(long now)
    {
        shotsAsked++;
        connection?.SendReliable(new Fire());
        GD.Print("match: fire");

        // The server does not say that a shot was fired; the rule says when it is, and so for how long the next must wait.
        if (markHeld.ShotTarget(now) is { } target && ShotIsFired(target, now - shotAtMs))
        {
            shotAtMs = now;
        }
    }

    // The heavy shot, in a world with a fight alone. The town refuses it as it does the other.
    private void Cover(ulong now)
    {
        if (outpost.RefusesShot(markHeld.ShotTarget((long)now)?.State))
        {
            says.Say(new Word(WordKind.Deal) { Told = new((byte)ToldWhat.NoShotsInTown) }, (long)now);
            return;
        }

        PressCover((long)now);
    }

    // Whether the server fires at the marked player, by its own rules: asked for the wait after the shot and for its sound alike.
    private bool ShotIsFired(Other target, double msSinceTheLast) =>
        leaving.MayShoot(serverTurn) && AimedShot.CanFire(
            true,
            (int)Math.Round(new Vector2(target.State.XCm - (x * 100f), target.State.ZCm - (z * 100f)).Length()),
            (int)Math.Min(int.MaxValue, msSinceTheLast / TurnClock.TurnMilliseconds),
            downed ? BodyState.Downed : BodyState.Healthy);

    private ClientSees SeesNow(ulong now) => new()
    {
        NowMs = (long)now,
        WorldAtMs = (long)lastWorldAtMs,
        XCm = (int)Math.Round(x * 100f),
        ZCm = (int)Math.Round(z * 100f),
        LooksDegrees = headingDegrees + CameraYawDegrees,
        HasSilo = welcome?.Silo ?? false,
        Job = job,
        JobAtMs = (long)jobAtMs,
        E = eKey.Held,
        WayWanted = wayWanted,
        HoldsOn = workHold.HoldsOn,
        CanHandOver = handoff is not null,
        KeysElsewhere = slot is not null && !hasControls,
        IsHeard = heardWindow.IsHeard,
        Carried = thingsCarried,
        MovingId = movingThingId,
        MovingTo = GearPlaces.IsPlace(movingTo) ? (GearPlace)movingTo : GearPlace.None,
        MovingTurnsLeft = movingTurnsLeft,
        MovingAtMs = (long)movingAtMs,
        InHandChangedAtMs = inHandChangedAtMs,
        PlayerId = OwnId,
        HasOutpost = welcome?.Outpost ?? false,
        Outpost = outpost.Newest,
        Order = outpost.Order,
        LockerRows = outpost.Rows,
        RowsOpen = outpost.RowsOpen,
        Ore = oreCarried,
        CellsWh = cellsOwnedWh,
        Zone = outpost.ZoneNow,
        Evening = outpost.Evening,
        Clock = dayClock.HasTime ? DayClock.Face(dayClock.Now((long)now)) : null,
        ComradeSays = handoff is null ? null : comrade.Says,
        BagOpen = bagOpen && !besideOpen.Waits((long)now),
        Beside = besideOpen.Told,
        BesideAtMs = besideOpen.ToldAtMs,
        BesideSlots = besideOpen.Slots,
        IsCrossing = crossing.IsBusy,
        ComesOver = crossing.ComesOver,
        GoesOut = crossing.GoesOut,
        Slots = bagSlots.Look([.. thingsCarried.Where(t => t.Place == GearPlace.None)], oreCarried),
        ChosenSlot = chosenSlot,
        Things = crates.Seen,
        Others = [.. seenOthers.Where(o => others.ContainsKey(o.PlayerId)).Select(o => new OtherSeen(o.PlayerId, o.Place, o.State.XCm, o.State.ZCm, perceptionShown.Of(o.PlayerId), o.WarnPercent)
        {
            AtStep = o.WorkStep > 0 ? o.WorkStep - 1 : null,
            Hands = (HandsHold)o.Hands,
            LiesDown = o.Body == (byte)BodyState.Downed,
            Leaves = o.Leaves,
            TakesAimSeconds = o.AimsAtYou ? AimSecondsOf(o.PlayerId, (long)now) : null,
        })],
        Places = placesTold,
        Buoys = lastYou?.Sensors,
        OneSpentAtMs = numberKeys.SpentAtMs,
        AlarmHeard = heardSounds.AlarmNow((long)now),
        ShotHeard = heardSounds.ShotNow((long)now),
        TargetId = markHeld.Holds((long)now) && markHeld.Target is { } target && OnScreen(target.PlayerId) ? target.PlayerId : 0,
        AimPercent = markHeld.Target?.YourLock ?? 0,
        ShotAtMs = shotAtMs,
        HandsBusy = HandsAreBusy,
        Fight = fight,
        Night = dayClock.HasTime && DayClock.IsNight(dayClock.Now((long)now)),
        Weather = (Weather)weather,
        Helmet = (HelmetKind)(welcome?.Helmet ?? 0),
        Suit = lastYou is { } you ? new SuitNow(you.Suit, (BodyState)you.Body) { Stood = ownSuit.Stood((long)now), Reaches = ownSuit.Reaches((long)now) } with { OnlyWalks = OnlyWalks } : null,
        LampWanted = lampWanted,
        LampThingId = lampThingId,
        Pace = pace.Shown,
        Distress = distress,
        Trial = trial,
        Leaving = leaving.State(serverTurn),
        LostBecause = lostBecause,
        WakesFrom = says.WakesFrom(downed, (long)now),
        Word = says.Now((long)now),
    };

    // What is carried as the screen needs it, from the newest message.
    private void CarryOnScreen(BackpackNow now)
    {
        (thingsCarried, oreCarried, cellsOwnedWh) = ([], now.Ore, now.CellsWh);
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

    private bool OnScreen(int playerId) => others.TryGetValue(playerId, out var other) && !camera.IsPositionBehind(other.Node.GlobalPosition);

    // Where the player's own figure is in the picture, counted from its left, with the picture's width and height; null where
    // the camera does not see that far. It is asked of the picture, whatever moved the camera: the shoulder, or a wall.
    private (double X, double Width, double Height)? FigureAt()
    {
        if (own is null)
        {
            return null;
        }

        var chest = own.GlobalPosition + new Vector3(0, ChestMetres, 0);
        if (camera.IsPositionBehind(chest))
        {
            return null;
        }

        var window = GetViewport().GetVisibleRect().Size;
        return (camera.UnprojectPosition(chest).X, window.X, window.Y);
    }

    // The box round the marked player as the camera sees them, kept inside the window.
    private Rect2 TargetAt()
    {
        if (markHeld.Target is not { } target || !OnScreen(target.PlayerId))
        {
            return default;
        }

        return AimFrame.Within(AimFrame.Round(camera, others[target.PlayerId].Node.GlobalPosition), GetViewport().GetVisibleRect().Size);
    }
}
