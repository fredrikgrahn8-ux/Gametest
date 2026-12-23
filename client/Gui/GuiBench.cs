using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The bench's page for the interface: the moments of <see cref="GuiStates"/>, the twelve and then those that the match brings, over the world, as one who is new
/// sees them and as one who knows them does. Alt is held on the keyboard, or with the button for the mouse. The arrow
/// keys change the moment, and Tab takes the page's own buttons away. The buttons are the bench's and not the
/// interface's.
/// </summary>
public partial class GuiBench : Control
{
    private static readonly IReadOnlyList<GuiScene> Moments = [.. GuiStates.All, .. GuiStates.InTheMatch];

    private readonly GuiBackdrop backdrop = new();
    private readonly GuiView view = new();
    private PanelContainer bar = null!;
    private OptionButton moments = null!;
    private OptionButton behind = null!;
    private CheckButton known = null!;
    private Button holdAlt = null!;
    private bool altIsDown;

    /// <summary>The page is left.</summary>
    [Signal]
    public delegate void LeftEventHandler();

    /// <summary>One who has been shown all of a state enough times.</summary>
    internal static Learned Knows(GuiState state)
    {
        var kinds = GuiNow.Of(state, Learned.Nothing, more: false).Select(i => i.Learns).Where(k => k.Length > 0).Distinct(StringComparer.Ordinal);
        return Enumerable.Repeat(kinds, Learned.FirstTimes).SelectMany(k => k).Aggregate(Learned.Nothing, (l, k) => l.With(k));
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);
        AddChild(view);
        BuildBar();
        backdrop.Resized += ShowMoment;
        ShowMoment();
    }

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Keycode: Key.Alt } alt:
                altIsDown = alt.Pressed;
                ShowMoment();
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Tab, Echo: false, AltPressed: false }:
                bar.Visible = !bar.Visible;
                GetViewport().SetInputAsHandled();
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Left or Key.Right } arrow:
                moments.Selected = Mathf.PosMod(moments.Selected + (arrow.Keycode == Key.Left ? -1 : 1), moments.ItemCount);
                ShowMoment();
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    // Alt+Tab leaves the window with the key down, and its release goes to the other window.
    public override void _Notification(int what)
    {
        if (what is (int)NotificationWMWindowFocusOut or (int)NotificationApplicationFocusOut && altIsDown)
        {
            altIsDown = false;
            ShowMoment();
        }
    }

    private void BuildBar()
    {
        bar = new PanelContainer { Position = new Vector2(8, 8) };
        AddChild(bar);
        var row = new HBoxContainer();
        bar.AddChild(row);

        moments = new OptionButton { FocusMode = FocusModeEnum.None, TooltipText = "Left and right arrow" };
        foreach (var scene in Moments)
        {
            moments.AddItem($"{moments.ItemCount + 1}. {scene.Name}");
        }

        behind = new OptionButton { FocusMode = FocusModeEnum.None };
        foreach (var name in new[] { "its own picture", "sand at noon", "sky", "dusk", "white as the sun" })
        {
            behind.AddItem(name);
        }

        known = new CheckButton { Text = "I know this", FocusMode = FocusModeEnum.None };
        holdAlt = new Button { Text = "Hold Alt", FocusMode = FocusModeEnum.None };
        var back = new Button { Text = "Back", FocusMode = FocusModeEnum.None };
        moments.ItemSelected += _ => ShowMoment();
        behind.ItemSelected += _ => ShowMoment();
        known.Toggled += _ => ShowMoment();
        holdAlt.ButtonDown += ShowMoment;
        holdAlt.ButtonUp += ShowMoment;
        back.Pressed += () => EmitSignal(SignalName.Left);
        foreach (var control in new Control[] { moments, behind, known, holdAlt, back, new Label { Text = "Tab hides this" } })
        {
            row.AddChild(control);
        }
    }

    private void ShowMoment()
    {
        var scene = Moments[moments.Selected];
        backdrop.Show(moments.Selected < GuiStates.All.Count ? moments.Selected : scene.Still, (GuiBehind)behind.Selected);
        view.Show(
            GuiNow.Of(scene.State, known.ButtonPressed ? Knows(scene.State) : Learned.Nothing, scene.More || altIsDown || holdAlt.ButtonPressed),
            backdrop.TargetAt);
    }
}
