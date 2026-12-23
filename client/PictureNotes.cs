using Godot;

namespace Gametest.Client;

/// <summary>
/// What a view on the bench only tells, written on its picture and not over it: the picture is then as high as it can be in the window that
/// the game starts in, 1152 x 648.
/// </summary>
internal static class PictureNotes
{
    private const int Margin = 10;

    /// <summary>Writes these lines in the picture's upper right corner, where there mostly is sky, and how the mouse is used in the lower left.</summary>
    public static void Write(SubViewportContainer view, string mouse, params Label[] told)
    {
        var help = new Label { Text = mouse, VerticalAlignment = VerticalAlignment.Bottom };
        var lines = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 0);
        foreach (var label in told.Append(help))
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.6f));
            label.AddThemeConstantOverride("outline_size", 5);
        }

        foreach (var label in told)
        {
            label.HorizontalAlignment = HorizontalAlignment.Right;
            lines.AddChild(label);
        }

        view.AddChild(lines);
        lines.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide, Control.LayoutPresetMode.Minsize, Margin);
        view.AddChild(help);
        help.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.Minsize, Margin);
    }
}
