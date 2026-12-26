using Gametest.Rules.Hearing;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What the server says that the player hears of others: an alarm, a shot. The quiet screen has the words, also beside the old
/// one; the sound takes hold in <see cref="heardSounds"/>.
/// </summary>
public partial class Match
{
    private readonly HeardSounds heardSounds = new();

    private void OnHeard(Heard heard)
    {
        heardSounds.Take(heard, (long)Time.GetTicksMsec());
        if (heardSounds.Text((long)Time.GetTicksMsec()) is { Length: > 0 } text)
        {
            GD.Print($"match: {text.Replace('\n', ' ')}");
        }
    }
}
