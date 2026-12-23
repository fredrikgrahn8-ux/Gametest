using Godot;

namespace Gametest.Client;

/// <summary>
/// Who stands in the picture, chosen in its upper left corner: there it takes no room from the picture, which is as large as it was before there was a choice.
/// </summary>
internal static class FigureChoice
{
    private const int Margin = 10;

    /// <summary>Puts the buttons there, the one that is shown down.</summary>
    public static void Write(SubViewportContainer view, Figure shown, Action<Figure> chosen)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        var group = new ButtonGroup();
        foreach (var figure in Figure.All)
        {
            var button = new Button { Text = figure.IsPerson ? figure.Word : "today's figure", ToggleMode = true, ButtonGroup = group };
            button.SetPressedNoSignal(figure == shown);
            button.Toggled += on =>
            {
                if (on)
                {
                    chosen(figure);
                }
            };
            row.AddChild(button);
        }

        view.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft, Control.LayoutPresetMode.Minsize, Margin);
    }
}
