namespace Gametest.Rules.Tests;

public class SecondWindowTests
{
    [Fact]
    public void AnExportGetsItsRendererItsLogTheSlotAndTheAddress() =>
        Assert.Equal(
            ["--rendering-method", "gl_compatibility", "--rendering-driver", "opengl3", "--log-file", @"C:\Users\A B\logs\test-match-slot-2.log", "--", "--test-match-slot=2", "--address=192.168.50.55"],
            SecondWindow.Arguments(null, "gl_compatibility", "opengl3", @"C:\Users\A B\logs\test-match-slot-2.log", "192.168.50.55"));

    [Fact]
    public void ARunOfTheEditorsBinaryIsToldWhereTheProjectIs() =>
        Assert.Equal(
            ["--path", "/home/a/Gametest/client", "--rendering-method", "forward_plus", "--rendering-driver", "vulkan", "--log-file", "x.log", "--", "--test-match-slot=2", "--address=10.0.0.2"],
            SecondWindow.Arguments("/home/a/Gametest/client", "forward_plus", "vulkan", "x.log", "10.0.0.2"));

    [Fact]
    public void ACheatingSecondWindowIsToldToCheatOnSpeed() =>
        Assert.Equal(
            ["--log-file", "x.log", "--", "--test-match-slot=2", "--address=10.0.0.2", "--cheat-speed"],
            SecondWindow.Arguments(null, "", "", "x.log", "10.0.0.2", cheatSpeed: true));

    [Theory]
    [InlineData("", "")]
    [InlineData("forward_plus", "dummy")]
    public void NoRealRendererLeavesTheChoiceToTheEngine(string method, string driver) =>
        Assert.Equal(
            ["--log-file", "x.log", "--", "--test-match-slot=2", "--address=10.0.0.2"],
            SecondWindow.Arguments(null, method, driver, "x.log", "10.0.0.2"));
}

public class SecondWindowWatchTests
{
    private const string Log = "/home/a/logs/test-match-slot-2.log";

    [Fact]
    public void WhileItStartsTheLineSaysSoWithItsProcessId() =>
        Assert.Equal(
            new WatchLine("Second window starting (process 4242)…", false),
            SecondWindow.Watch(4242, Log, joined: false, running: true, exitCode: -1, elapsedMs: 3_000));

    [Fact]
    public void AnEndedProcessIsAProblemWithItsExitCodeAndLog() =>
        Assert.Equal(
            new WatchLine($"The second window closed before it joined (exit code 3). Its log: {Log}", true),
            SecondWindow.Watch(4242, Log, joined: false, running: false, exitCode: 3, elapsedMs: 1_000));

    [Fact]
    public void AnUnknownExitCodeIsSaidInWords() =>
        Assert.Equal(
            new WatchLine($"The second window closed before it joined (exit code unknown). Its log: {Log}", true),
            SecondWindow.Watch(4242, Log, joined: false, running: false, exitCode: -1, elapsedMs: 1_000));

    [Fact]
    public void TwentySecondsWithoutTheOtherPlayerIsAProblem() =>
        Assert.Equal(
            new WatchLine($"The second window has not joined after 20 seconds. Its log: {Log}", true),
            SecondWindow.Watch(4242, Log, joined: false, running: true, exitCode: -1, elapsedMs: 20_000));

    [Fact]
    public void JustUnderTwentySecondsIsStillStarting() =>
        Assert.False(SecondWindow.Watch(4242, Log, joined: false, running: true, exitCode: -1, elapsedMs: 19_999)!.IsProblem);

    [Fact]
    public void OnceTheSecondWindowHasJoinedTheLineIsCleared() =>
        Assert.Null(SecondWindow.Watch(4242, Log, joined: true, running: true, exitCode: -1, elapsedMs: 25_000));

    [Fact]
    public void AnExitAfterJoiningIsStillAProblemWithItsExitCode() =>
        Assert.Equal(
            new WatchLine($"The second window closed (exit code 0). Its log: {Log}", true),
            SecondWindow.Watch(4242, Log, joined: true, running: false, exitCode: 0, elapsedMs: 90_000));
}

/// <summary>As the first window looks: once a frame from its Welcome on, when nobody else is shown yet.</summary>
public class SecondWindowJoinTests
{
    private const long WelcomeMs = 40_000;

    private const long Later = WelcomeMs + SecondWindowJoin.ThereWithinMs;

    [Fact]
    public void OneShownRightAfterTheWelcomeWasThereAndIsNotTheSecondWindow()
    {
        var join = new SecondWindowJoin(7);

        Assert.False(join.Look([], WelcomeMs));
        Assert.False(join.Look([3], WelcomeMs + 1_100));
        Assert.False(join.Look([3], Later + 5_000));
        Assert.True(join.Look([3, 8], Later + 6_000));
    }

    // As in a world without a name, where the numbers are given out in turn.
    [Fact]
    public void OneWithAHigherNumberHasJoinedWheneverItComes()
    {
        Assert.True(new SecondWindowJoin(1).Look([2], WelcomeMs));

        var join = new SecondWindowJoin(1);
        Assert.False(join.Look([], WelcomeMs));
        Assert.True(join.Look([2], Later + 1));
    }

    // In a world that is kept each window has its number from the evening before, whichever comes first.
    [Fact]
    public void ASecondWindowWithALowerNumberHasJoined()
    {
        var join = new SecondWindowJoin(2);

        Assert.False(join.Look([], WelcomeMs));
        Assert.False(join.Look([], Later));
        Assert.True(join.Look([1], Later + 4_000));
    }

    [Fact]
    public void TheTimeIsReckonedFromTheFirstLook()
    {
        var join = new SecondWindowJoin(2);

        Assert.False(join.Look([1], WelcomeMs + 9_000));
        Assert.False(join.Look([1], WelcomeMs + 60_000));
    }

    // The case that is not told apart: it was in before the first window could know who was there.
    [Fact]
    public void ALowerNumberThatIsInAtOnceIsTakenForOneThatWasThere()
    {
        var join = new SecondWindowJoin(2);

        Assert.False(join.Look([], WelcomeMs));
        Assert.False(join.Look([1], Later - 1));
        Assert.False(join.Look([1], Later + 20_000));
    }
}
