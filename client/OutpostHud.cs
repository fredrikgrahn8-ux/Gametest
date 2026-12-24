using Gametest.Logic.Outposts;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// All of the outpost in the match, in the plain way of the old panels: its boxes and its line on the ground, and its
/// lines of words. The match hands it what comes and asks nothing back but whether a key was its own; every word is
/// <see cref="OutpostText"/>'s. It shows nothing in a world without the outpost.
/// </summary>
public partial class OutpostHud : Node
{
    private const ulong ToldShownMs = 5_000;

    private OutpostView view = null!;
    private Label zoneLine = null!;
    private Label toldLine = null!;
    private Label cardLines = null!;
    private Label purseLine = null!;
    private OutpostNow? now;
    private OrderNow? order;
    private int ore;
    private int playerId;
    private LockerNow? locker;
    private OutpostPlace rowsAt;
    private EveningLog evening = new();
    private long cellsWh;
    private ThingSeen[] carried = [];
    private readonly bool[] numberWasDown = new bool[8];
    private string cardShown = "";
    private ulong toldAtMs;
    private bool there;
    private byte? zone;

    /// <summary>Whether the player has its locker or the bank's desk open: then the number keys are theirs and nothing else's.</summary>
    public bool RowsOpen { get; private set; }

    /// <summary>Builds the drawing and the lines, hidden.</summary>
    /// <param name="hud">Where the lines go.</param>
    public void Build(Node hud)
    {
        ArgumentNullException.ThrowIfNull(hud);
        view = new OutpostView { Name = "OutpostView", Visible = false };
        AddChild(view);
        zoneLine = new Label
        {
            Visible = false,
            AnchorLeft = 1,
            AnchorRight = 1,
            OffsetLeft = -416,
            OffsetRight = -16,
            OffsetTop = 72,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        zoneLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(zoneLine);
        toldLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -400,
            OffsetRight = 400,
            OffsetTop = 264,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        toldLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(toldLine);

        // What stands at the place in reach: on the left, clear of the figure in the middle of a window half a screen wide.
        cardLines = new Label
        {
            Visible = false,
            OffsetLeft = 16,
            OffsetRight = 366,
            OffsetTop = 170,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        cardLines.AddThemeConstantOverride("outline_size", 6);
        cardLines.AddThemeColorOverride("font_outline_color", Colors.Black);
        cardLines.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(cardLines);
        purseLine = new Label
        {
            Visible = false,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 16,
            OffsetRight = 516,
            OffsetTop = -300,
            OffsetBottom = -264,
        };
        purseLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(purseLine);
    }

    /// <summary>A new world: shown only when it has the outpost.</summary>
    public void OnWelcome(Welcome welcome)
    {
        ArgumentNullException.ThrowIfNull(welcome);
        there = welcome.Outpost;
        playerId = welcome.PlayerId;
        view.Visible = there;
        zoneLine.Text = "";
        zoneLine.Visible = false;
        toldLine.Visible = false;
        cardLines.Visible = false;
        cardShown = "";
        purseLine.Visible = false;
        now = null;
        zone = null;
        ore = 0;
        locker = null;
        carried = [];
        RowsOpen = false;
        evening = new EveningLog();
        cellsWh = 0;
    }

    /// <summary>What the player has of ore and cells, from the newest backpack; shown in every world where it has any.</summary>
    public void ShowBackpack(BackpackNow backpack)
    {
        ArgumentNullException.ThrowIfNull(backpack);
        ore = backpack.Ore;
        cellsWh = backpack.CellsWh;
        carried = backpack.Carried ?? [];
        var text = OutpostText.PurseLine(backpack.Ore, backpack.CellsWh);
        if (text == purseLine.Text)
        {
            return;
        }

        purseLine.Text = text;
        purseLine.Visible = text.Length > 0;
        GD.Print($"match: has {(text.Length > 0 ? text : "no ore and no cells")}");
    }

    /// <summary>
    /// The E key where the player stands: whether the outpost took it, and what is to be sent for it, if anything. At the
    /// locker and at the bank it opens or closes the rows, and nothing is sent.
    /// </summary>
    /// <param name="xCm">East position of the feet in centimetres.</param>
    /// <param name="zCm">North position of the feet in centimetres.</param>
    /// <param name="asked">The message to send, or null.</param>
    /// <returns>False when nothing of the outpost is in reach: the key is not the outpost's.</returns>
    public bool Press(int xCm, int zCm, out IMessage? asked)
    {
        asked = null;
        if (there && Outpost.Nearest(xCm, zCm) is var rows && rows is OutpostPlace.Locker or OutpostPlace.Bank)
        {
            RowsOpen = !RowsOpen;
            rowsAt = rows;
            GD.Print($"match: {OutpostText.Name(rows)} {(RowsOpen ? "open" : "closed")}");
            return true;
        }

        asked = there ? OutpostText.Press(Outpost.Nearest(xCm, zCm), now, playerId) : null;
        if (asked is not null)
        {
            GD.Print($"match: asks {asked.GetType().Name}");
        }

        return asked is not null;
    }

    /// <summary>The number keys while the locker or the bank is open: the first newly pressed one's message, or null.</summary>
    public IMessage? RowKeys()
    {
        IMessage? asked = null;
        for (var i = 0; i < numberWasDown.Length; i++)
        {
            var down = Input.IsPhysicalKeyPressed(Key.Key1 + i);
            if (RowsOpen && down && !numberWasDown[i] && asked is null)
            {
                asked = rowsAt == OutpostPlace.Bank
                    ? OutpostText.BankPress(i + 1)
                    : OutpostText.LockerPress(OutpostText.LockerRows(locker, carried), i + 1);
            }

            numberWasDown[i] = down;
        }

        if (asked is not null)
        {
            GD.Print($"match: asks {asked}");
        }

        return asked;
    }

    /// <summary>
    /// The own state of the newest turn: the zone, always shown, and a buoy that begins to notice the player, shown for a
    /// while and kept for the evening's lines.
    /// </summary>
    public void ShowYou(You you, State at, uint dayMs)
    {
        ArgumentNullException.ThrowIfNull(you);
        if (there && evening.Take(you, at, ore, dayMs, (long)Time.GetTicksMsec()) is { } began)
        {
            Tell(began);
        }

        zone = you.Zone;
        var text = OutpostText.ZoneLine(you.Zone);
        if (text == zoneLine.Text)
        {
            return;
        }

        zoneLine.Text = text;
        zoneLine.Visible = text.Length > 0;
        zoneLine.Modulate = you.Zone == (byte)Zone.Town ? Colors.LightGreen : Colors.White;
        GD.Print($"match: zone {OutpostText.ZoneName(you.Zone)}");
    }

    /// <summary>Whether town keeps the player from shooting, which is then told here and not asked of the server.</summary>
    /// <param name="marked">Where the marked player stands, or null for none.</param>
    /// <returns>True when nothing is to be sent.</returns>
    public bool RefusesShot(State? marked)
    {
        if (!there || !TownShots.Barred(zone, marked))
        {
            return false;
        }

        Tell(OutpostText.Line(new Told((byte)ToldWhat.NoShotsInTown)));
        return true;
    }

    /// <summary>Takes a message that is the outpost's.</summary>
    /// <returns>False for any other.</returns>
    public bool Take(IMessage message)
    {
        if (message is OutpostNow newest)
        {
            now = newest;
            order = newest.Order;
            GD.Print(FormattableString.Invariant($"match: the buyer gives {newest.PriceWh} Wh, has {newest.TreasuryWh} Wh and {newest.StoreOre} ore; the order's taker {newest.Order?.Taker}, delivered {newest.Order?.Delivered}"));
            return true;
        }

        if (message is OrderNow read)
        {
            order = read;
            GD.Print(FormattableString.Invariant($"match: the order's taker is {read.Taker}, delivered {read.Delivered}"));
            return true;
        }

        if (message is LockerNow inside)
        {
            locker = inside;
            GD.Print($"match: the locker holds {inside.Things.Length}");
            return true;
        }

        if (message is BuoyCalls call)
        {
            Tell(OutpostText.Line(call));
            return true;
        }

        if (message is not Told told)
        {
            return false;
        }

        evening.Take(told);
        Tell(OutpostText.Line(told));
        return true;
    }

    private void Tell(string text)
    {
        toldLine.Text = text;
        toldLine.Visible = text.Length > 0;
        toldAtMs = Time.GetTicksMsec();
        GD.Print($"match: told: {text}");
    }

    /// <summary>Every frame: the drawing on the ground, the card of the place in reach, and the words that have been shown long enough.</summary>
    public void Refresh(Func<int, int, Vector3> onGround, bool groundReady, int xCm, int zCm)
    {
        if (toldLine.Visible && Time.GetTicksMsec() - toldAtMs >= ToldShownMs)
        {
            toldLine.Visible = false;
        }

        if (there)
        {
            view.Place(onGround, groundReady);
            var place = Outpost.Nearest(xCm, zCm);
            RowsOpen &= place == rowsAt;
            ShowCard(string.Join('\n', place switch
            {
                OutpostPlace.Locker => OutpostText.LockerCard(OutpostText.LockerRows(locker, carried), RowsOpen),
                OutpostPlace.Bank => OutpostText.BankCard(cellsWh, RowsOpen),

                // Between the places in town, once something was sold or delivered: what the evening gave. Outside: the way.
                OutpostPlace.None => Outpost.ZoneAt(xCm, zCm) == Zone.Town ? evening.Lines(ore, cellsWh) : [OutpostText.WayLine(order, playerId, ore, xCm, zCm)],
                _ => OutpostText.Card(place, now, playerId, ore),
            }));
        }
    }

    private void ShowCard(string text)
    {
        if (text == cardShown)
        {
            return;
        }

        cardShown = text;
        cardLines.Text = text;
        cardLines.Visible = text.Length > 0;
        if (text.Length > 0)
        {
            GD.Print($"match: card: {text.Replace("\n", " | ", StringComparison.Ordinal)}");
        }
    }
}
