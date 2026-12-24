using Godot;

namespace Gametest.Client.Gui;

/// <summary>The places of the screen that stands before the match while it is made ready.</summary>
internal sealed partial class GuiLayout
{
    /// <summary>The marks of that screen: what is done, the line that fills with the light that goes along it, and why it takes its time.</summary>
    /// <param name="window">The view's size.</param>
    /// <param name="start">How far it has come.</param>
    public static IReadOnlyList<GuiMark> OfStart(Vector2 window, StartNow start)
    {
        const GuiPart Part = GuiPart.Start;
        var layout = new GuiLayout(window, default, false);
        var sizes = layout.sizes;
        var x = MathF.Round((window.X - sizes.CardWidth) / 2);
        var foot = MathF.Round(window.Y / 2);
        var line = foot + (2 * sizes.PartGap);
        LineMark Along(string name, float from, float to, GuiTone tone) => new(Part, name, new Rect2(x + from, line, Math.Max(to - from, 0), sizes.Line), tone);

        layout.Words(Part, "says", start.Says, x, foot - (sizes.Of(GuiText.Title) * GuiStyle.CapShare / 2), GuiText.Title, shadow: 0);
        layout.marks.Add(Along("line", 0, sizes.CardWidth, GuiTone.Unreached));
        layout.marks.Add(Along("reached", 0, MathF.Round(sizes.CardWidth * start.Reached), GuiTone.White));

        // It comes in at the line's one end and goes out at the other, also when nothing more is reached for a while.
        var light = GuiStyle.StartLightShare * sizes.CardWidth;
        var from = (start.Light * (sizes.CardWidth + light)) - light;
        layout.marks.Add(Along("light", Math.Max(from, 0), Math.Min(from + light, sizes.CardWidth), GuiTone.Light));
        layout.Words(Part, "also", start.AlsoSays, x, line + sizes.PartGap + sizes.LineOf(GuiText.Small) - (sizes.Of(GuiText.Small) * GuiStyle.CapShare / 2), GuiText.Small, shadow: 0);
        return layout.marks;
    }
}

/// <summary>How far the start has come, for the screen that stands before it.</summary>
/// <param name="Says">What is done.</param>
/// <param name="AlsoSays">Why it takes its time.</param>
/// <param name="Reached">The share of it that is done, 0 to 1.</param>
/// <param name="Light">How far along the line the light is, 0 to 1.</param>
/// <param name="Strength">How much of the screen is there, 0 to 1: it goes as a whole.</param>
internal readonly record struct StartNow(string Says, string AlsoSays, float Reached, float Light, float Strength);
