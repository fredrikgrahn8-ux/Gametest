namespace Gametest.Rules.Tests;

public class SecondWindowTests
{
    [Fact]
    public void TheEngineArgumentsAreKeptAndTheLogSlotAndAddressAdded() =>
        Assert.Equal(
            ["--path", "client", "--log-file", "/home/a/logs/test-match-slot-2.log", "--", "--test-match-slot=2", "--address=192.168.50.55"],
            SecondWindow.Arguments(["--path", "client", "--", "--smoke"], "/home/a/logs/test-match-slot-2.log", "192.168.50.55"));

    [Fact]
    public void TheFirstWindowsOwnLogFileIsNotCarriedOver() =>
        Assert.Equal(
            ["--verbose", "--log-file", @"C:\Users\A B\logs\test-match-slot-2.log", "--", "--test-match-slot=2", "--address=10.0.0.2"],
            SecondWindow.Arguments(["--log-file", "first.log", "--verbose"], @"C:\Users\A B\logs\test-match-slot-2.log", "10.0.0.2"));

    [Fact]
    public void NoEngineArgumentsGiveOnlyTheLogSlotAndAddress() =>
        Assert.Equal(
            ["--log-file", "x.log", "--", "--test-match-slot=2", "--address=10.0.0.2"],
            SecondWindow.Arguments([], "x.log", "10.0.0.2"));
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
    public void OnceTheOtherPlayerIsThereTheLineIsCleared() =>
        Assert.Null(SecondWindow.Watch(4242, Log, joined: true, running: true, exitCode: -1, elapsedMs: 25_000));
}
