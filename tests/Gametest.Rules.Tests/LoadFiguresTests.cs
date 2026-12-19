using Gametest.Rules.Load;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class LoadFiguresTests
{
    private static readonly int[] OnePlayer = [1];
    private static readonly int[] TwoPlayers = [1, 2];

    [Fact]
    public void MedianP99AndLongestOfFiftyTurns()
    {
        var figures = new LoadFigures(3);
        for (var ms = 1; ms <= 50; ms++)
        {
            figures.Turn(TimeSpan.FromMilliseconds(ms), OnePlayer);
        }

        var window = figures.TakeWindow();

        Assert.NotNull(window);
        Assert.Equal(3, window.Server);
        Assert.Equal(50, window.Turns);
        Assert.Equal(25_000, window.MedianTurnMicros);
        Assert.Equal(50_000, window.P99TurnMicros);
        Assert.Equal(50_000, window.LongestTurnMicros);
    }

    [Fact]
    public void LongestGcPauseIsTheLongestOfAllPausesInTheWindow()
    {
        var figures = new LoadFigures(1);
        figures.GcPause(TimeSpan.FromMilliseconds(2));
        figures.GcPause(TimeSpan.FromMilliseconds(9));
        figures.GcPause(TimeSpan.FromMilliseconds(4));
        figures.Turn(TimeSpan.FromMilliseconds(1), OnePlayer);

        Assert.Equal(9_000, figures.TakeWindow()!.LongestGcPauseMicros);
    }

    [Fact]
    public void BytesAreMeanPerClientSecond()
    {
        var figures = new LoadFigures(1);
        for (var turn = 0; turn < LoadFigures.WindowTurns; turn++)
        {
            figures.Sent(1, 1000);
            figures.Sent(2, 3000);
            figures.Received(1, 100);
            figures.Received(2, 100);
            figures.Turn(TimeSpan.FromMilliseconds(1), TwoPlayers);
        }

        var window = figures.TakeWindow()!;

        Assert.Equal(2, window.Clients);
        Assert.Equal(20_000, window.DownBytesPerClientPerSecond);
        Assert.Equal(1000, window.UpBytesPerClientPerSecond);
    }

    [Fact]
    public void APlayerWhoLeftEarlyCountsOnlyTheirTurns()
    {
        var figures = new LoadFigures(1);
        for (var turn = 0; turn < LoadFigures.WindowTurns; turn++)
        {
            figures.Sent(1, 600);
            figures.Turn(TimeSpan.FromMilliseconds(1), turn < 10 ? TwoPlayers : OnePlayer);
        }

        var window = figures.TakeWindow()!;

        Assert.Equal(1, window.Clients);
        Assert.Equal(5000, window.DownBytesPerClientPerSecond);
    }

    [Fact]
    public void EmptyWindowGivesNullAndDoesNotThrow()
    {
        var figures = new LoadFigures(1);
        for (var turn = 0; turn < LoadFigures.WindowTurns; turn++)
        {
            figures.Turn(TimeSpan.FromMilliseconds(1), []);
        }

        Assert.Null(figures.TakeWindow());
    }

    [Fact]
    public void TakeWindowClears()
    {
        var figures = new LoadFigures(1);
        for (var turn = 0; turn < LoadFigures.WindowTurns; turn++)
        {
            figures.Turn(TimeSpan.FromMilliseconds(1), OnePlayer);
        }

        Assert.Equal(LoadFigures.WindowTurns, figures.TurnsInWindow);
        Assert.NotNull(figures.TakeWindow());
        Assert.Equal(0, figures.TurnsInWindow);
        Assert.Null(figures.TakeWindow());
    }

    [Fact]
    public void ServerFiguresRoundTripsThroughTheCodec()
    {
        var figures = new ServerFigures(2, 50, 300, 12_300, 45_600, 78_900, 3_400, 21_000, 3_100);

        var bytes = Codec.Encode(figures);
        var tag = (object[])MessagePack.MessagePackSerializer.Deserialize<object>(bytes)!;

        Assert.Equal(figures, Codec.Decode(bytes));
        Assert.Equal(8, Convert.ToInt32(tag[0], System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ProtocolVersionIsTwo()
    {
        Assert.Equal(2, Gametest.Rules.Protocol.Protocol.Version);
    }
}
