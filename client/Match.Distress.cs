using Gametest.Rules;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The distress signal in the match: E held while the player lies there is the call, and the log says how it is and where the
/// backpack lies. What is known is <see cref="DistressFacts"/>' and every word is <see cref="DistressText"/>'s.
/// </summary>
public partial class Match
{
    // Nobody is put back this far for a step: it is a waking.
    private const float FarMetres = 50;

    private readonly DistressFacts distress = new();
    private string distressLogged = "";

    // Put back far away, or to where one stands up in a trial (Match.Trial.cs), and not set down there yet. Far away the steps that were
    // on their way then are put back too, from nearby.
    private bool fetched;

    private void LookAtDistress()
    {
        var now = (long)Time.GetTicksMsec();
        if (distress.Key(Plays && keys.IsDown("pick_up"), now) is { } call)
        {
            connection?.SendReliable(call);
            GD.Print("match: calls for help");
        }

        distress.LookAtBag(GuiMatch.WhyNoMoreOre(thingsCarried, crossing.ComesOver, oreCarried));
        ShowDistress(DistressText.Line(distress, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f), now));
    }

    private void ShowDistress(string text)
    {
        // Only in the log: on the screen it is the quiet screen that says it, through GuiNow, and beside the old one too.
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
        StandsBehind();
        PlaceBody();
        GD.Print(trial.IsTold ? "match: set down in another place" : "match: woken in another place");
    }
}
