namespace Gametest.Rules.Tests;

/// <summary>Two windows that say to each other which of them is heard, as the match lets them.</summary>
public class HeardWindowTests
{
    [Fact]
    public void ThePressMakesTheOneWithoutTheKeysTheOneThatIsHeardAndTheNextTurnsItOff()
    {
        var (one, two) = Pair();
        Assert.Equal("--", Is(one) + Is(two));

        one.Press();
        Assert.Equal("silent heard", $"{Is(one)} {Is(two)}");
        one.Press();
        Assert.Equal("--", Is(one) + Is(two));
        Assert.True(one.Heard.HasKeys && !two.Heard.HasKeys);
    }

    // F1 changes who has the keys and not that the other is the one that is heard. Which of the two is told of it first is up to the system.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhenTheKeysGoOverTheOtherIsHeardStill(bool losesFirst)
    {
        var (one, two) = Pair();
        one.Press();
        Hand(one, two, losesFirst);
        Assert.Equal("heard silent", $"{Is(one)} {Is(two)}");
        Hand(two, one, losesFirst);
        Assert.Equal("silent heard", $"{Is(one)} {Is(two)}");

        // Turned off from the window that did not turn it on.
        Hand(one, two, losesFirst);
        two.Press();
        Assert.Equal("--", Is(one) + Is(two));
    }

    // Neither has the keys while a page beside the game is read: then it is as it was, and not two that are heard at once.
    [Fact]
    public void WhileAnotherProgramHasTheKeysTheSameOneIsHeard()
    {
        var (one, two) = Pair();
        one.Press();
        one.Keys(false);
        Assert.Equal("silent heard", $"{Is(one)} {Is(two)}");
        one.Keys(true);
        Assert.Equal("silent heard", $"{Is(one)} {Is(two)}");

        // And it comes back in the other.
        one.Keys(false);
        two.Keys(true);
        Assert.Equal("heard silent", $"{Is(one)} {Is(two)}");

        // Without N none has them, as ever.
        two.Press();
        two.Keys(false);
        Assert.False(one.Heard.HasKeys || two.Heard.HasKeys);
    }

    // Else there would be nothing to hear at all.
    [Fact]
    public void WhereTheOtherWindowDoesNotAnswerThePressDoesNothing()
    {
        var one = new Window();
        one.Keys(true);
        foreach (var _ in new[] { 1, 2, 3 })
        {
            one.Press();
            Assert.Equal("-", Is(one));
        }
    }

    // It is not kept to the next start, and a window that goes says so as it goes (ControlHandoff).
    [Fact]
    public void AWindowThatIsNewTurnsItOff()
    {
        var (one, two) = Pair();
        one.Press();
        var again = new Window { Other = one };
        one.Other = again;
        one.Keys(false);
        again.Keys(true);
        Assert.Equal("--", Is(one) + Is(again));
    }

    // A window that has said nothing new is not answered for ever.
    [Fact]
    public void NoWordGoesRoundBetweenTwoWithoutTheKeys()
    {
        var one = new HeardWindow();
        Assert.True(one.Hear(true));
        Assert.False(one.Hear(true));
        Assert.False(one.Hear(false));
    }

    // Wiring: the words go beside "take" and "front", at the press, when a window gets the keys, and when it goes; and a window that is told to answers in the same step.
    [Fact]
    public void TheWindowsSayItToEachOther()
    {
        var handoff = ClientProject.RepoFile("client", "Net", "ControlHandoff.cs");
        Assert.Contains("public void SayHears(bool other) => Send(other ? OtherHears : OwnHears);", handoff, StringComparison.Ordinal);
        var goes = handoff[handoff.IndexOf("public void Dispose()", StringComparison.Ordinal)..];
        Assert.InRange(goes.IndexOf("SayHears(false);", StringComparison.Ordinal), 0, goes.IndexOf("socket.Dispose();", StringComparison.Ordinal));

        var controls = ClientProject.RepoFile("client", "Match.cs");
        controls = controls[controls.IndexOf("private void SetControls(bool value)", StringComparison.Ordinal)..];
        var steps = ClientProject.RepoFile("client", "Match.cs");
        steps = steps[steps.IndexOf("if (handoff?.PollTake() == true)", StringComparison.Ordinal)..];
        Assert.InRange(steps.IndexOf("\n        LookAtHeard();\n", StringComparison.Ordinal), 0, steps.IndexOf("AskOtherToTake(", StringComparison.Ordinal));
        Assert.Contains("if (handoff?.TakeHears() is { } other && heardWindow.Hear(other))\n        {\n            handoff.SayHears(other);\n        }\n", ClientProject.RepoFile("client", "Match.Sound.cs").ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("heardWindow.Keys(value) is { } other", controls[..controls.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    private static (Window One, Window Two) Pair()
    {
        var (one, two) = (new Window(), new Window());
        (one.Other, two.Other) = (two, one);
        one.Keys(true);
        return (one, two);
    }

    private static void Hand(Window from, Window to, bool losesFirst)
    {
        if (losesFirst)
        {
            from.Keys(false);
        }

        to.Keys(true);
        from.Keys(false);
    }

    private static string Is(Window window) => window.Heard.IsSilent ? "silent" : window.Heard.IsHeard ? "heard" : "-";

    // What the match does with it.
    private sealed class Window
    {
        public HeardWindow Heard { get; } = new();

        public Window? Other { get; set; }

        public void Press() => Say(Heard.Press());

        public void Keys(bool has)
        {
            if (Heard.Keys(has) is { } other)
            {
                Say(other);
            }
        }

        private void Say(bool other)
        {
            if (Other?.Heard.Hear(other) == true)
            {
                Other.Say(other);
            }
        }
    }
}
