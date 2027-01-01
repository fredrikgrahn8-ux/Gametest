using Godot;

namespace Gametest.Client;

/// <summary>
/// What is read on the page that measures twelve people near by (<see cref="PeopleTest"/>): a line at the top while it goes on, and then the answer in large letters, why, and the table, with a button that copies all of it.
/// </summary>
internal sealed partial class PeopleTestPage : CanvasLayer
{
    private const int Margin = 48;
    private const int AnswerPoints = 64;
    private const int WhyPoints = 24;
    private const int TablePoints = 20;
    private const int LinePoints = 24;

    private readonly Label line = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Action leaves;
    private ColorRect? over;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public PeopleTestPage()
        : this(() => { })
    {
    }

    /// <param name="leaves">What is done when one goes back to the menu by the button.</param>
    public PeopleTestPage(Action leaves)
    {
        this.leaves = leaves;
        line.AddThemeFontSizeOverride("font_size", LinePoints);
        line.AddThemeColorOverride("font_outline_color", Colors.Black);
        line.AddThemeConstantOverride("outline_size", 8);
        AddChild(line);
        line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide, Control.LayoutPresetMode.Minsize, Margin / 2);
    }

    /// <summary>What goes on, while nothing is answered yet.</summary>
    public string Line
    {
        set => line.Text = value;
    }

    /// <summary>Whether an answer is what is seen.</summary>
    public bool IsAnswered => over is not null;

    /// <summary>The answer over the whole window. The first line of the words is the answer itself.</summary>
    /// <param name="words">The answer, and on the lines after it why.</param>
    /// <param name="table">What was measured.</param>
    /// <param name="copied">What the button copies.</param>
    public void Answer(string words, string table, string copied)
    {
        line.Visible = false;
        over = new ColorRect { Color = new Color(0.06f, 0.07f, 0.08f) };
        AddChild(over);
        over.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 20);
        over.AddChild(lines);
        lines.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.Minsize, Margin);
        var parts = words.Split('\n', 2);
        lines.AddChild(Text(parts[0], AnswerPoints));
        lines.AddChild(Text(parts.ElementAtOrDefault(1) ?? "", WhyPoints));
        var measured = Text(table, TablePoints);
        measured.AutowrapMode = TextServer.AutowrapMode.Off;
        measured.AddThemeFontOverride("font", new SystemFont { FontNames = ["Consolas", "DejaVu Sans Mono", "monospace"] });
        // In a window that is not as wide as the table it is the table that is moved aside, and not the words.
        var aside = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        aside.AddChild(measured);
        lines.AddChild(aside);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 24);
        lines.AddChild(buttons);
        var copy = new Button { Text = "Copy" };
        copy.Pressed += () =>
        {
            DisplayServer.ClipboardSet(copied);
            // Another program can hold the clipboard, and then nothing came into it.
            copy.Text = DisplayServer.ClipboardGet().StartsWith(copied.Split('\n')[0], StringComparison.Ordinal)
                ? "Copied. Paste it into the pull request or the chat"
                : "It could not be copied. Press once more, or photograph the screen";
        };
        var back = new Button { Text = "Back to the start menu (Esc)" };
        back.Pressed += leaves;
        foreach (var button in new[] { copy, back })
        {
            button.AddThemeFontSizeOverride("font_size", LinePoints);
            buttons.AddChild(button);
        }
    }

    private static Label Text(string text, int points)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", points);
        return label;
    }
}
