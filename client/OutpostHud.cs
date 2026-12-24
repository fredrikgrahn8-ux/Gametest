using Gametest.Logic.Outposts;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The outpost in the match: its boxes and its line on the ground, its keys, and what is known of it. The match hands it
/// what comes. What it says on the screen is the quiet screen's (<see cref="Rules.Gui.TownHere"/>); in the log it says the
/// same at more length, in <see cref="OutpostText"/>'s words. It does nothing in a world without the outpost.
/// </summary>
public partial class OutpostHud : Node
{
    private const int RowsWithKeys = 8;

    private OutpostView view = null!;
    private OutpostNow? now;
    private OrderNow? order;
    private int ore;
    private int playerId;
    private LockerNow? locker;
    private OutpostPlace rowsAt;
    private EveningLog evening = new();
    private long cellsWh;
    private ThingSeen[] carried = [];
    private string cardSaid = "";
    private string purseSaid = "";
    private string zoneSaid = "";
    private bool there;
    private byte? zone;

    /// <summary>What is drawn of it in the plain way; hidden in a world that has none.</summary>
    internal OutpostView View => view;

    /// <summary>Whether the player has its locker or the bank's desk open: then the number keys are theirs and nothing else's.</summary>
    public bool RowsOpen { get; private set; }

    /// <summary>The newest that was told of the buyer and the order, or null.</summary>
    internal OutpostNow? Newest => now;

    /// <summary>The order as it was last told, in town or outside it, or null.</summary>
    internal OrderNow? Order => order;

    /// <summary>What lies in the player's locker, and what goes with the player.</summary>
    internal IReadOnlyList<LockerRow> Rows => OutpostText.LockerRows(locker, carried);

    /// <summary>What the evening has given so far, or null.</summary>
    internal Rules.Gui.EveningSum? Evening => evening.Sum;

    /// <summary>The zone the player is in, or null.</summary>
    internal byte? ZoneNow => zone;

    /// <summary>The name that a number key's press is told by (<see cref="KeyTaps"/>).</summary>
    /// <param name="key">The key.</param>
    internal static string RowKeyName(Key key) => "row " + key;

    /// <summary>Closes the locker or the bank, if it is open.</summary>
    /// <returns>Whether it was.</returns>
    public bool CloseRows()
    {
        var was = RowsOpen;
        RowsOpen = false;
        if (was)
        {
            GD.Print($"match: {OutpostText.Name(rowsAt)} closed");
        }

        return was;
    }

    /// <summary>Builds the drawing, hidden.</summary>
    public override void _Ready()
    {
        view = new OutpostView { Name = "OutpostView", Visible = false };
        AddChild(view);
    }

    /// <summary>A new world: shown only when it has the outpost.</summary>
    public void OnWelcome(Welcome welcome)
    {
        ArgumentNullException.ThrowIfNull(welcome);
        there = welcome.Outpost;
        playerId = welcome.PlayerId;
        view.Visible = there;
        (cardSaid, purseSaid, zoneSaid) = ("", "", "");
        now = null;
        zone = null;
        ore = 0;
        locker = null;
        carried = [];
        RowsOpen = false;
        evening = new EveningLog();
        cellsWh = 0;
    }

    /// <summary>What the player has of ore and cells, from the newest backpack.</summary>
    public void TakeBackpack(BackpackNow backpack)
    {
        ArgumentNullException.ThrowIfNull(backpack);
        ore = backpack.Ore;
        cellsWh = backpack.CellsWh;
        carried = backpack.Carried ?? [];
        var text = OutpostText.PurseLine(backpack.Ore, backpack.CellsWh);
        if (text != purseSaid)
        {
            purseSaid = text;
            GD.Print($"match: has {(text.Length > 0 ? text : "no ore and no cells")}");
        }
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
    /// <param name="taps">What was pressed since the last frame.</param>
    public IMessage? RowKeys(KeyTaps taps)
    {
        ArgumentNullException.ThrowIfNull(taps);
        IMessage? asked = null;
        for (var i = 0; i < RowsWithKeys; i++)
        {
            var key = Key.Key1 + i;
            if (taps.Pressed(RowKeyName(key), Input.IsPhysicalKeyPressed(key)) && RowsOpen && asked is null)
            {
                asked = rowsAt == OutpostPlace.Bank ? OutpostText.BankPress(i + 1) : OutpostText.LockerPress(Rows, i + 1);
            }
        }

        if (asked is not null)
        {
            GD.Print($"match: asks {asked}");
        }

        return asked;
    }

    /// <summary>
    /// The own state of the newest turn: the zone, and a buoy that begins to notice the player, kept for the evening's sum.
    /// </summary>
    public void TakeYou(You you, State at, uint dayMs)
    {
        ArgumentNullException.ThrowIfNull(you);
        if (there && evening.Take(you, at, ore, dayMs, (long)Time.GetTicksMsec()) is { } began)
        {
            Say(began);
        }

        zone = you.Zone;
        var text = OutpostText.ZoneLine(you.Zone);
        if (text != zoneSaid)
        {
            zoneSaid = text;
            GD.Print($"match: zone {OutpostText.ZoneName(you.Zone)}");
        }
    }

    /// <summary>Whether town keeps the player from shooting, which is then not asked of the server.</summary>
    /// <param name="marked">Where the marked player stands, or null for none.</param>
    /// <returns>True when nothing is to be sent.</returns>
    public bool RefusesShot(State? marked)
    {
        if (!there || !TownShots.Barred(zone, marked))
        {
            return false;
        }

        Say(OutpostText.Line(new Told((byte)ToldWhat.NoShotsInTown)));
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
            Say(OutpostText.Line(call));
            return true;
        }

        if (message is not Told told)
        {
            return false;
        }

        evening.Take(told);
        Say(OutpostText.Line(told));
        return true;
    }

    private static void Say(string text) => GD.Print($"match: told: {text}");

    /// <summary>Every frame: the drawing on the ground, and whether the place in reach is still the one that was opened.</summary>
    public void Refresh(Func<int, int, Vector3> onGround, bool groundReady, int xCm, int zCm)
    {
        if (there)
        {
            view.Place(onGround, groundReady);
            var place = Outpost.Nearest(xCm, zCm);
            RowsOpen &= place == rowsAt;
            SayCard(string.Join('\n', place switch
            {
                OutpostPlace.Locker => OutpostText.LockerCard(Rows, RowsOpen),
                OutpostPlace.Bank => OutpostText.BankCard(cellsWh, RowsOpen),

                // Between the places in town, once something was sold or delivered: what the evening gave. Outside: the way.
                OutpostPlace.None => Outpost.ZoneAt(xCm, zCm) == Zone.Town ? evening.Lines(ore, cellsWh) : [OutpostText.WayLine(order, playerId, ore, xCm, zCm)],
                _ => OutpostText.Card(place, now, playerId, ore),
            }));
        }
    }

    private void SayCard(string text)
    {
        if (text == cardSaid)
        {
            return;
        }

        cardSaid = text;
        if (text.Length > 0)
        {
            GD.Print($"match: card: {text.Replace("\n", " | ", StringComparison.Ordinal)}");
        }
    }
}
