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

    [GeneratedRegex(@"Object\(")]
    private static partial Regex AnyControl();

    private static List<string> GamepadControls(string events) =>
    [
        .. JoypadButton().Matches(events).Select(m => "button " + m.Groups[1].Value),
        .. JoypadMotion().Matches(events).Select(m => "axis " + m.Groups[1].Value + (m.Groups[2].Value.StartsWith('-') ? " -" : " +")),
    ];

    // The D-pad's left is the first ability with a tool at work, which has the key 2 (ability_1) on the keyboard. To look round is the mouse's
    // own (MouseHand), and the action is the gamepad's button for it.
    [Fact]
    public void EveryActionHasAKeyOrMouseButton()
    {
        foreach (var (action, events) in ClientProject.InputActions().Where(a => !LookActions.Contains(a.Key) && a.Key is not ("pad_ability_1" or "free_look")))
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
        Assert.Equal(["button 13"], GamepadControls(actions["pad_ability_1"]));
        Assert.Equal(["button 14"], GamepadControls(actions["give"]));
        Assert.Equal(["button 15"], GamepadControls(actions["work"]));
    }

    // Nothing is put on the ground any more, by a key or by a button; the D-pad's left is the first ability while one works, and no more.
    [Fact]
    public void GDoesNothing()
    {
        var actions = ClientProject.InputActions();
        Assert.DoesNotContain("put_down", actions.Keys);
        Assert.Empty(actions.Where(a => a.Value.Contains("\"physical_keycode\":71,", StringComparison.Ordinal)).Select(a => a.Key));
        var code = ClientProject.Code();
        Assert.All(code, f => Assert.DoesNotMatch(@"\bnew PutDown\(|""put_down""", f.Text));

        // The key as such is the free walk's own, which nobody plays in.
        Assert.Equal(["WalkGround.cs"], code.Where(f => f.Text.Contains("Key.G }", StringComparison.Ordinal)).Select(f => f.File));
    }

    // The right mouse button turns the character: an action that it shared would hold the camera beside it.
    [Fact]
    public void LookingRoundIsTheGamepadsRightShoulderAlone()
    {
        var actions = ClientProject.InputActions();
        Assert.Equal(["button 10"], GamepadControls(actions["free_look"]));
        Assert.Single(AnyControl().Matches(actions["free_look"]));
    }

    // Every drag would do it too. The number is the mouse button's own one, and not that of a gamepad's button after it in the list.
    [Fact]
    public void NoActionHasOneOfTheThreeMouseButtons() =>
        Assert.All(ClientProject.InputActions(), a => Assert.DoesNotMatch(@"InputEventMouseButton,(?:(?!Object\().)*""button_index"":[123],", a.Value));

    [Fact]
    public void ThePadsAbilityIsStillThere()
    {
        var actions = ClientProject.InputActions();
        Assert.Equal(["button 13"], GamepadControls(actions["pad_ability_1"]));
        Assert.DoesNotContain("InputEventKey", actions["pad_ability_1"], StringComparison.Ordinal);

        var match = ClientProject.RepoFile("client", "Match.cs");
        Assert.Contains("padAbility1Pressed |= @event.IsActionPressed(actionNames[\"pad_ability_1\"]);", match, StringComparison.Ordinal);
        Assert.DoesNotContain("Tapped(\"pad_ability_1\")", match, StringComparison.Ordinal);
        Assert.Contains("(true, true, _) => 1,", ClientProject.RepoFile("client", "MatchGui.cs"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("pick_up", 69, "button 2")]
    [InlineData("give", 82, "button 14")]
    [InlineData("lamp", 76, "button 9")]
    [InlineData("hand", 72, "button 0")]
    [InlineData("wear", 85, "button 8")]
    [InlineData("work", 70, "button 15")]
    public void TheBackpackActionsAreEAndRWithTheirPadButtons(string action, int key, string button)
    {
        var actions = ClientProject.InputActions();
        Assert.True(actions.ContainsKey(action), $"{action} is missing");
        Assert.Contains($"\"physical_keycode\":{key},", actions[action], StringComparison.Ordinal);
        Assert.Equal([button], GamepadControls(actions[action]));
    }
}
