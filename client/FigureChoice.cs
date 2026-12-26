using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Who stands in the picture and in what, chosen in its upper left corner: there it takes no room from the picture, which is as large as it was before there was a choice.
/// The clothes are there for the two people, whom the suits are cut for: which suit, how worn, wet and muddy it is, and every slot on or off for itself.
/// </summary>
internal static class FigureChoice
{
    private const int Margin = 10;
    private const int SliderWidth = 110;

    /// <summary>Puts the buttons there, those that are shown down.</summary>
    public static void Write(SubViewportContainer view, Figure shown, Outfit worn, Action<Figure> chosen, Action<Outfit> dressed)
    {
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        var wardrobe = Wardrobe(worn, dressed);
        wardrobe.Visible = shown.IsPerson;
        Choices(column, Figure.All, figure => figure.IsPerson ? figure.Word : "today's figure", shown, figure =>
        {
            wardrobe.Visible = figure.IsPerson;
            chosen(figure);
        });
        column.AddChild(wardrobe);
        view.AddChild(column);
        column.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft, Control.LayoutPresetMode.Minsize, Margin);
    }

    private static VBoxContainer Wardrobe(Outfit worn, Action<Outfit> dressed)
    {
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 4);
        var now = worn;
        void Change(Outfit asked)
        {
            now = asked;
            dressed(asked);
        }

        var more = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = worn.Suit is not null };
        Choices(column, [null, .. Suit.All], suit => suit?.Shown ?? "undersuit", worn.Suit, suit =>
        {
            more.Visible = suit is not null;
            Change(now with { Suit = suit });
        });
        column.AddChild(more);
        Slider(more, "wear", worn.State.Wear, v => Change(now with { State = now.State with { Wear = v } }));
        Slider(more, "wet", worn.State.Wet, v => Change(now with { State = now.State with { Wet = v } }));
        Slider(more, "mud", worn.State.Mud, v => Change(now with { State = now.State with { Mud = v } }));
        Slider(more, "wind", worn.State.Wind.Length() / 12, v => Change(now with { State = now.State with { Wind = new Vector3(0.9f, 0, 0.44f) * v * 12 } }));
        var lamp = new CheckBox { Text = "lamp", FocusMode = Control.FocusModeEnum.None };
        lamp.SetPressedNoSignal(worn.State.IsLampLit);
        lamp.Toggled += on => Change(now with { State = now.State with { IsLampLit = on } });
        more.AddChild(lamp);
        var slots = new GridContainer { Columns = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        more.AddChild(slots);
        foreach (var slot in Suit.Slots)
        {
            var box = new CheckBox { Text = Named(slot), FocusMode = Control.FocusModeEnum.None };
            box.SetPressedNoSignal(!worn.Without.Contains(slot));
            box.Toggled += on => Change(now with { Without = on ? [.. now.Without.Where(s => s != slot)] : [.. now.Without, slot] });
            slots.AddChild(box);
        }

        return column;
    }

    /// <summary>A slot's name as one reads it.</summary>
    private static string Named(GearSlot slot) => string.Concat(slot.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? " " + char.ToLowerInvariant(c) : c.ToString()));

    private static void Slider(VBoxContainer lines, string word, float value, Action<float> moved)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddChild(new Label { Text = word, CustomMinimumSize = new Vector2(44, 0) });
        var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, Value = value, CustomMinimumSize = new Vector2(SliderWidth, 0), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        slider.ValueChanged += v => moved((float)v);
        row.AddChild(slider);
        lines.AddChild(row);
    }

    private static void Choices<T>(VBoxContainer lines, IReadOnlyList<T> all, Func<T, string> named, T shown, Action<T> chosen)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        var group = new ButtonGroup();
        foreach (var one in all)
        {
            var button = new Button { Text = named(one), ToggleMode = true, ButtonGroup = group };
            button.SetPressedNoSignal(Equals(one, shown));
            button.Toggled += on =>
            {
                if (on)
                {
                    chosen(one);
                }
            };
            row.AddChild(button);
        }

        lines.AddChild(row);
    }
}
