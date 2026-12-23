using System.Globalization;
using Godot;

namespace Gametest.Client;

/// <summary>
/// How used what is shown on the bench is, the detailed carbine or a thing: the slider for the condition with its marks under it, its number, and
/// the button for another copy.
/// </summary>
public partial class WearSlider : HBoxContainer
{
    private readonly List<Button> marks = [];
    private readonly HSlider condition;
    private readonly Label conditionShown;
    private readonly Label copyShown;
    private readonly Button another;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public WearSlider()
        : this(Wear.None)
    {
    }

    /// <summary>A slider that stands at this.</summary>
    internal WearSlider(Wear worn)
    {
        Worn = worn;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 12);
        AddChild(new Label { Text = "condition", SizeFlagsVertical = SizeFlags.ShrinkBegin });
        condition = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, Value = worn.Condition, CustomMinimumSize = new Vector2(300, 0) };
        condition.ValueChanged += value => Use(Worn with { Condition = (float)value });
        var under = new Control { CustomMinimumSize = new Vector2(0, 30) };
        foreach (var (word, at) in Wear.Marks)
        {
            var mark = new Button { Text = word, Flat = true };
            mark.Pressed += () => condition.Value = at;
            under.AddChild(mark);
            marks.Add(mark);
        }

        // Each word is under its place on the slider, as far as it goes without passing the slider's ends.
        void PlaceMarks()
        {
            foreach (var (mark, (_, at)) in marks.Zip(Wear.Marks))
            {
                var width = mark.GetCombinedMinimumSize().X;
                mark.Position = new Vector2(Math.Clamp(at * under.Size.X - width / 2, 0, Math.Max(under.Size.X - width, 0)), 0);
            }
        }

        under.Resized += PlaceMarks;
        var scale = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scale.AddThemeConstantOverride("separation", 0);
        scale.AddChild(condition);
        scale.AddChild(under);
        AddChild(scale);
        conditionShown = new Label { CustomMinimumSize = new Vector2(44, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
        AddChild(conditionShown);
        another = new Button { Text = "another one", SizeFlagsVertical = SizeFlags.ShrinkBegin };
        another.Pressed += () => Use(Worn with { Seed = (Worn.Seed + 1) & 0xffff });
        AddChild(another);
        copyShown = new Label { SizeFlagsVertical = SizeFlags.ShrinkBegin };
        AddChild(copyShown);
        Show(worn);
    }

    /// <summary>The slider was moved, or another copy was asked for.</summary>
    internal event Action<Wear>? Changed;

    /// <summary>How used it is, and which copy.</summary>
    internal Wear Worn { get; private set; }

    /// <summary>Whether it can be moved; where not, why.</summary>
    internal void Offer(bool offered, string reason)
    {
        var shown = offered ? "" : reason;
        condition.Editable = offered;
        condition.TooltipText = shown;
        foreach (var button in marks.Append(another))
        {
            button.Disabled = !offered;
            button.TooltipText = shown;
        }
    }

    /// <summary>Stands on this without telling anybody.</summary>
    internal void Show(Wear shown)
    {
        Worn = shown;
        condition.SetValueNoSignal(shown.Condition);
        conditionShown.Text = shown.Condition.ToString("F2", CultureInfo.InvariantCulture);
        copyShown.Text = $"copy {shown.Seed}";
    }

    private void Use(Wear asked)
    {
        Show(asked);
        Changed?.Invoke(asked);
    }
}
