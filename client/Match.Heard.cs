using Gametest.Rules.Hearing;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What the server says that the player hears of others: an alarm, a shot. Plain words until there is sound, which takes hold in
/// <see cref="heardSounds"/>.
/// </summary>
public partial class Match
{
    private readonly HeardSounds heardSounds = new();
    private Label? heardLine;

    private void OnHeard(Heard heard)
    {
        heardSounds.Take(heard, (long)Time.GetTicksMsec());
        GD.Print($"match: {heardSounds.Text((long)Time.GetTicksMsec()).Replace('\n', ' ')}");
    }

    private void ShowHeard()
    {
        if (heardLine is null)
        {
            heardLine = new Label
            {
                AnchorLeft = 0.5f,
                AnchorRight = 0.5f,
                OffsetLeft = -400,
                OffsetRight = 400,
                OffsetTop = 236,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            heardLine.AddThemeFontSizeOverride("font_size", 20);
            refusalLine.GetParent().AddChild(heardLine);
        }

        heardLine.Text = heardSounds.Text((long)Time.GetTicksMsec());
    }
}
