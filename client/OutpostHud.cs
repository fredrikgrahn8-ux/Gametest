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
    private const ulong ToldShownMs = 4_000;

    private OutpostView view = null!;
    private Label zoneLine = null!;
    private Label toldLine = null!;
    private Label cardLines = null!;
    private Label purseLine = null!;
    private OutpostNow? now;
    private int ore;
    private int playerId;
    private string cardShown = "";
    private ulong toldAtMs;
    private bool there;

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
            OffsetTop = 40,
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

        // What stands at the place in reach, a little below the middle, where the silo's lines never are at once.
        cardLines = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = -450,
            OffsetRight = 450,
            OffsetTop = 40,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        cardLines.AddThemeFontSizeOverride("font_size", 24);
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
        ore = 0;
    }

    /// <summary>What the player has of ore and cells, from the newest backpack; shown in every world where it has any.</summary>
    public void ShowBackpack(BackpackNow backpack)
    {
        ArgumentNullException.ThrowIfNull(backpack);
        ore = backpack.Ore;
        var text = OutpostText.PurseLine(backpack.Ore, backpack.CellsWh);
        if (text == purseLine.Text)
        {
            return;
        }

        purseLine.Text = text;
        purseLine.Visible = text.Length > 0;
        GD.Print($"match: has {(text.Length > 0 ? text : "no ore and no cells")}");
    }

    /// <summary>What the E key asks for where the player stands: null when nothing of the outpost is in reach.</summary>
    /// <param name="xCm">East position of the feet in centimetres.</param>
    /// <param name="zCm">North position of the feet in centimetres.</param>
    /// <returns>The message to send, or null: the key is not the outpost's.</returns>
    public IMessage? Press(int xCm, int zCm)
    {
        var asked = there ? OutpostText.Press(Outpost.Nearest(xCm, zCm), now, playerId) : null;
        if (asked is not null)
        {
            GD.Print($"match: asks {asked.GetType().Name}");
        }

        return asked;
    }

    /// <summary>The own state of the newest turn: the zone, always shown.</summary>
    public void ShowYou(You you)
    {
        ArgumentNullException.ThrowIfNull(you);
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

    /// <summary>Takes a message that is the outpost's.</summary>
    /// <returns>False for any other.</returns>
    public bool Take(IMessage message)
    {
        if (message is OutpostNow newest)
        {
            now = newest;
            GD.Print(FormattableString.Invariant($"match: the buyer gives {newest.PriceWh} Wh, has {newest.TreasuryWh} Wh and {newest.StoreOre} ore; the order's taker {newest.Order?.Taker}, delivered {newest.Order?.Delivered}"));
            return true;
        }

        if (message is not Told told)
        {
            return false;
        }

        toldLine.Text = OutpostText.Line(told);
        toldLine.Visible = toldLine.Text.Length > 0;
        toldAtMs = Time.GetTicksMsec();
        GD.Print($"match: told: {toldLine.Text}");
        return true;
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
            ShowCard(string.Join('\n', OutpostText.Card(Outpost.Nearest(xCm, zCm), now, playerId, ore)));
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
