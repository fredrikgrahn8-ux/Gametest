using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

public partial class InputMapTests
{
    private static readonly string[] LookActions = ["look_left", "look_right", "look_up", "look_down"];
    private static readonly string[] ComboActions = ["way", "ability_1", "ability_2", "safely", "come_along", "shoulder", "stroll"];

    // The quiet screen's own keys: the pad gets them with its whole layout (the quiet screen's design, "Not decided here").
    private static readonly string[] QuietScreenActions = ["bag", "words", "old_screen"];

    [GeneratedRegex("""Object\(InputEventJoypadButton,.*?"button_index":(\d+)""")]
    private static partial Regex JoypadButton();

    [GeneratedRegex("""Object\(InputEventJoypadMotion,.*?"axis":(\d+),"axis_value":(-?[\d.]+)""")]
    private static partial Regex JoypadMotion();

    private static List<string> GamepadControls(string events) =>
    [
        .. JoypadButton().Matches(events).Select(m => "button " + m.Groups[1].Value),
        .. JoypadMotion().Matches(events).Select(m => "axis " + m.Groups[1].Value + (m.Groups[2].Value.StartsWith('-') ? " -" : " +")),
    ];

    [Fact]
    public void EveryActionHasAKeyOrMouseButton()
    {
        foreach (var (action, events) in ClientProject.InputActions().Where(a => !LookActions.Contains(a.Key)))
        {
            Assert.True(
                events.Contains("Object(InputEventKey,", StringComparison.Ordinal) || events.Contains("Object(InputEventMouseButton,", StringComparison.Ordinal),
                $"{action} has no key or mouse button");
        }
    }

    [Fact]
    public void EveryActionHasAGamepadControl()
    {
        foreach (var (action, events) in ClientProject.InputActions().Where(a => !ComboActions.Contains(a.Key) && !QuietScreenActions.Contains(a.Key)))
        {
            Assert.True(GamepadControls(events).Count > 0, $"{action} has no gamepad control");
        }
    }

    [Fact]
    public void TheLookExceptionIsOnlyTheFourLookActions()
    {
        var actions = ClientProject.InputActions();
        foreach (var look in LookActions)
        {
            Assert.True(actions.ContainsKey(look), $"{look} is missing");
        }

        Assert.Equal(["look_down", "look_left", "look_right", "look_up"], actions.Keys.Where(a => a.StartsWith("look_", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
        Assert.All(LookActions, look => Assert.Empty(Regex.Matches(actions[look], "InputEvent(Key|MouseButton)")));
    }

    // X goes over between the jog and the walk. The pad has no button left for it.
    [Fact]
    public void TheStrollIsOnXAloneAndNothingElseIs()
    {
        var actions = ClientProject.InputActions();

        Assert.Equal(["stroll"], actions.Where(a => a.Value.Contains("\"physical_keycode\":88,", StringComparison.Ordinal)).Select(a => a.Key));
        Assert.Empty(GamepadControls(actions["stroll"]));
    }

    [Theory]
    [InlineData("bag", 66)]
    [InlineData("words", 4194328)]
    [InlineData("old_screen", 4194334)]
    public void TheQuietScreensKeysAreBAltAndF3(string action, int key)
    {
        var actions = ClientProject.InputActions();
        Assert.Contains($"\"physical_keycode\":{key},", actions[action], StringComparison.Ordinal);
        Assert.Equal([action], actions.Where(a => a.Value.Contains($"\"physical_keycode\":{key},", StringComparison.Ordinal)).Select(a => a.Key));
    }

    [Fact]
    public void NoTwoActionsShareAGamepadControl()
    {
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (action, events) in ClientProject.InputActions())
        {
            foreach (var control in GamepadControls(events))
            {
                Assert.True(owners.TryAdd(control, action), $"{control} is used by both {owners.GetValueOrDefault(control)} and {action}");
            }
        }
    }

    [Fact]
    public void CreepIsCtrlAndThePadsBButton()
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey("creep"), "creep is missing");
        Assert.Contains("\"physical_keycode\":4194326", actions["creep"], StringComparison.Ordinal);
        Assert.Equal(["button 1"], GamepadControls(actions["creep"]));
    }

    [Fact]
    public void ChannelsIsCAndThePadsYButton()
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey("channels"), "channels is missing");
        Assert.Contains("\"physical_keycode\":67", actions["channels"], StringComparison.Ordinal);
        Assert.Equal(["button 3"], GamepadControls(actions["channels"]));
    }

    [Fact]
    public void TheWayIsQAndHasNoPadControlOfItsOwn()
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey("way"), "way is missing");
        Assert.Contains("\"physical_keycode\":81,", actions["way"], StringComparison.Ordinal);
        Assert.Empty(GamepadControls(actions["way"]));
        Assert.Equal(["button 7"], GamepadControls(actions["run"]));
        Assert.Equal(["button 15"], GamepadControls(actions["work"]));
    }

    [Fact]
    public void TheSafelyKeyIsKAndHasNoPadControlOfItsOwn()
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey("safely"), "safely is missing");
        Assert.Contains("\"physical_keycode\":75,", actions["safely"], StringComparison.Ordinal);
        Assert.Empty(GamepadControls(actions["safely"]));
    }

    [Fact]
    public void ComeAlongIsTAndHasNoPadControl()
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey("come_along"), "come_along is missing");
        Assert.Contains("\"physical_keycode\":84,", actions["come_along"], StringComparison.Ordinal);
        Assert.Empty(GamepadControls(actions["come_along"]));
    }

    [Fact]
    public void TheAbilitiesAreTwoAndThreeWithThePadsDPadWhileWorking()
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey("ability_1"), "ability_1 is missing");
        Assert.True(actions.ContainsKey("ability_2"), "ability_2 is missing");
        Assert.Contains("\"physical_keycode\":50,", actions["ability_1"], StringComparison.Ordinal);
        Assert.Contains("\"physical_keycode\":51,", actions["ability_2"], StringComparison.Ordinal);
        Assert.Empty(GamepadControls(actions["ability_1"]));
        Assert.Empty(GamepadControls(actions["ability_2"]));
        Assert.Equal(["button 13"], GamepadControls(actions["put_down"]));
        Assert.Equal(["button 14"], GamepadControls(actions["give"]));
        Assert.Equal(["button 15"], GamepadControls(actions["work"]));
    }

    [Theory]
    [InlineData("pick_up", 69, "button 2")]
    [InlineData("put_down", 71, "button 13")]
    [InlineData("give", 82, "button 14")]
    [InlineData("lamp", 76, "button 9")]
    [InlineData("hand", 72, "button 0")]
    [InlineData("wear", 85, "button 8")]
    [InlineData("work", 70, "button 15")]
    public void TheBackpackActionsAreEGAndRWithTheirPadButtons(string action, int key, string button)
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey(action), $"{action} is missing");
        Assert.Contains($"\"physical_keycode\":{key},", actions[action], StringComparison.Ordinal);
        Assert.Equal([button], GamepadControls(actions[action]));
    }
}
