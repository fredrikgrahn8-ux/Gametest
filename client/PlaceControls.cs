using Godot;

namespace Gametest.Client;

/// <summary>Rows and buttons for the highland place's view, in rows as wide as the window lets them be: the game starts in one of 1152 x 648.</summary>
internal static class PlaceControls
{
    /// <summary>A row that breaks where the window ends.</summary>
    public static HFlowContainer Row(Container lines)
    {
        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 20);
        row.AddThemeConstantOverride("v_separation", 6);
        lines.AddChild(row);
        return row;
    }

    /// <summary>What belongs together stays together in a row.</summary>
    public static HBoxContainer Group(Container row)
    {
        var group = new HBoxContainer();
        group.AddThemeConstantOverride("separation", 8);
        row.AddChild(group);
        return group;
    }

    /// <summary>Buttons of which one is down, each kept under its word.</summary>
    public static void AddChoices(Container row, Dictionary<string, Button> kept, IEnumerable<string> words, Action<int> chosen)
    {
        var group = new ButtonGroup();
        foreach (var (word, i) in words.Select((w, i) => (w, i)))
        {
            var button = new Button { Text = word.Replace('-', ' '), ToggleMode = true, ButtonGroup = group };
            button.Toggled += on =>
            {
                if (on)
                {
                    chosen(i);
                }
            };
            row.AddChild(button);
            kept[word] = button;
        }
    }

    /// <summary>A wheel's step in notches; a fine wheel gives parts of one.</summary>
    public static float Notches(InputEventMouseButton wheel) => wheel.Factor > 0 ? wheel.Factor : 1f;
}
