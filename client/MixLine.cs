using Godot;

namespace Gametest.Client;

/// <summary>The line of text that says what a carbine is made of, to be marked and copied, with a button that copies it.</summary>
internal sealed partial class MixLine : HBoxContainer
{
    private const float Dimmed = 0.45f;

    private readonly LineEdit line = new() { Editable = false, SelectAllOnFocus = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Button copy = new() { Text = "copy line" };

    public MixLine()
    {
        AddThemeConstantOverride("separation", 12);
        line.AddThemeColorOverride("font_uneditable_color", new Color(1, 1, 1, 0.9f));
        AddChild(line);
        copy.Pressed += () => DisplayServer.ClipboardSet(line.Text);
        AddChild(copy);
    }

    /// <summary>What it says.</summary>
    public string Text
    {
        get => line.Text;
        set => line.Text = value;
    }

    /// <summary>Whether it is of what is shown, and if not, the reason that is told where it is pointed at.</summary>
    public void Offer(bool offered, string reason)
    {
        line.Modulate = new Color(1, 1, 1, offered ? 1f : Dimmed);
        copy.Disabled = !offered;
        copy.TooltipText = reason;
    }
}
