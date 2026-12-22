using System.Globalization;
using Godot;

namespace Gametest.Client;

/// <summary>How used the target is: a slider for the condition with its marks under it, its number, and the button for another copy.</summary>
internal sealed partial class WearRow : HBoxContainer
{
    private readonly HSlider condition;
    private readonly Label conditionShown = new() { CustomMinimumSize = new Vector2(44, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
    private readonly Button another = new() { Text = "another one", SizeFlagsVertical = SizeFlags.ShrinkBegin };
    private readonly Label copyShown = new() { SizeFlagsVertical = SizeFlags.ShrinkBegin };
    private readonly List<Button> marks = [];
    private Wear wear;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public WearRow()
        : this(Wear.None)
    {
    }

    public WearRow(Wear wear)
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 12);
        AddChild(new Label { Text = "condition", SizeFlagsVertical = SizeFlags.ShrinkBegin });
        condition = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, Value = wear.Condition, CustomMinimumSize = new Vector2(300, 0) };
        condition.ValueChanged += value => Used?.Invoke(this.wear with { Condition = (float)value });
        var under = new Control { CustomMinimumSize = new Vector2(0, 30) };
        foreach (var (word, at) in Wear.Marks)
        {
            var mark = new Button { Text = word, Flat = true };
            mark.Pressed += () => condition.Value = at;
            under.AddChild(mark);
            marks.Add(mark);
        }

        // Each word is under its place on the slider, as far as it goes without passing the slider's ends.
        under.Resized += () =>
        {
            foreach (var (mark, (_, at)) in marks.Zip(Wear.Marks))
            {
                var width = mark.GetCombinedMinimumSize().X;
                mark.Position = new Vector2(Math.Clamp(at * under.Size.X - width / 2, 0, Math.Max(under.Size.X - width, 0)), 0);
            }
        };
        var scale = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scale.AddThemeConstantOverride("separation", 0);
        scale.AddChild(condition);
        scale.AddChild(under);
        AddChild(scale);
        AddChild(conditionShown);
        another.Pressed += () => Used?.Invoke(this.wear with { Seed = (this.wear.Seed + 1) & 0xffff });
        AddChild(another);
        AddChild(copyShown);
        Show(wear);
    }

    /// <summary>Another condition or another copy was asked for.</summary>
    public event Action<Wear>? Used;

    /// <summary>Says how used it is, and which copy.</summary>
    public void Show(Wear shown)
    {
        wear = shown;
        conditionShown.Text = wear.Condition.ToString("F2", CultureInfo.InvariantCulture);
        copyShown.Text = $"copy {wear.Seed}";
    }

    /// <summary>Whether it can be changed, and if not, the reason that is told where it is pointed at.</summary>
    public void Offer(bool offered, string reason)
    {
        condition.Editable = offered;
        condition.TooltipText = reason;
        foreach (var button in marks.Append(another))
        {
            button.Disabled = !offered;
            button.TooltipText = reason;
        }
    }
}
