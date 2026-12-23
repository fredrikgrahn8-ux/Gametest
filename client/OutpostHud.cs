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
    }

    /// <summary>A new world: shown only when it has the outpost.</summary>
    public void OnWelcome(Welcome welcome)
    {
        ArgumentNullException.ThrowIfNull(welcome);
        there = welcome.Outpost;
        view.Visible = there;
        zoneLine.Text = "";
        zoneLine.Visible = false;
        toldLine.Visible = false;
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
        zoneLine.Modulate = you.Zone == (byte)Gametest.Logic.Outposts.Zone.Town ? Colors.LightGreen : Colors.White;
        GD.Print($"match: zone {OutpostText.ZoneName(you.Zone)}");
    }

    /// <summary>Takes a message that is the outpost's.</summary>
    /// <returns>False for any other.</returns>
    public bool Take(IMessage message)
    {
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

    /// <summary>Every frame: the drawing on the ground, and the words that have been shown long enough.</summary>
    public void Refresh(Func<int, int, Vector3> onGround, bool groundReady, ulong now)
    {
        if (toldLine.Visible && now - toldAtMs >= ToldShownMs)
        {
            toldLine.Visible = false;
        }

        if (there)
        {
            view.Place(onGround, groundReady);
        }
    }
}
