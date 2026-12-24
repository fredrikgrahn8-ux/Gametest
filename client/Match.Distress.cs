using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The distress signal in the match: E held while the player lies there is the call, and one line says how it is and where the
/// backpack lies. What is known is <see cref="DistressFacts"/>' and every word is <see cref="DistressText"/>'s.
/// </summary>
public partial class Match
{
    // Nobody is put back this far for a step: it is a waking.
    private const float FarMetres = 50;

    private readonly DistressFacts distress = new();
    private Label? distressLine;
    private string distressLogged = "";

    // Put back far away, and not set down there yet. The steps that were on their way then are put back too, from nearby.
    private bool fetched;

    private void LookAtDistress()
    {
        var now = (long)Time.GetTicksMsec();
        if (distress.Key(!smoke && hasControls && Input.IsActionPressed("pick_up"), now) is { } call)
        {
            connection?.SendReliable(call);
            GD.Print("match: calls for help");
        }

        ShowDistress(DistressText.Line(distress, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f), now));
    }

    private void ShowDistress(string text)
    {
        if (distressLine is null)
        {
            distressLine = new Label
            {
                AnchorLeft = 0.5f,
                AnchorRight = 0.5f,
                OffsetLeft = -400,
                OffsetRight = 400,
                OffsetTop = 340,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            distressLine.AddThemeFontSizeOverride("font_size", 24);
            refusalLine.GetParent().AddChild(distressLine);
        }

        distressLine.Text = text;

        // The seconds and the metres change all the time: the log has the words up to them.
        var words = text.Split(':')[0];
        if (words != distressLogged)
        {
            distressLogged = words;
            GD.Print($"match: distress: {(text.Length > 0 ? text : "nothing said")}");
        }
    }

    private bool IsFar(State to) => new Vector2((to.XCm / 100f) - x, (to.ZCm / 100f) - z).Length() > FarMetres;

    // Far from where it lay there is no ground made to stand on yet: the body is held over it until there is, as at the start.
    private void SetDownIfFetched()
    {
        if (!fetched)
        {
            return;
        }

        fetched = false;
        PlaceBody();
        GD.Print("match: woken in another place");
    }
}
