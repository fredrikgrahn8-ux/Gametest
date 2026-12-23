using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class BuoyCallTests
{
    private static readonly Sensor Seventh = BuoyLine.Buoys[6];

    private static State Beside(int metresEast) => new(Seventh.XCm + (metresEast * 100), Seventh.ZCm, 0);

    private static Cell WithLine() => new() { Outpost = true, BuoyLine = true };

    // Runs a player past its place so that the buoy hears it at the next verdict.
    private static void Run(Cell cell, int player, uint clientTurn)
    {
        var at = cell.Members.Single(m => m.PlayerId == player).State;
        cell.Update(player, new PlayerState(clientTurn, at));
        cell.Update(player, new PlayerState(clientTurn + 15, at with { XCm = at.XCm + 700 }));
    }

    [Fact]
    public void ThoseNearHearTheCallOnceAndTheOneNoticedDoesNot()
    {
        var cell = WithLine();
        cell.Join(1, Beside(10), "abc");
        cell.Join(2, Beside(14), "abc");
        cell.Join(3, Beside(-400), "abc");
        cell.Tick(4);
        Assert.Empty(cell.CallsToTell());

        Run(cell, 1, 15);
        cell.Tick(5);

        Assert.Equal([(2, new BuoyCalls(17, 1))], cell.CallsToTell());
        cell.Tick(6);
        Assert.Empty(cell.CallsToTell());
    }

    [Fact]
    public void TheCallGoesOverTheBorderWithTheShadow()
    {
        var east = WithLine();
        var west = WithLine();
        east.Join(1, Beside(10), "abc");
        west.Join(2, Beside(-10), "abc");
        Run(east, 1, 15);
        east.Tick(5);

        west.SetShadows(2, [.. east.CopiesFor(1)], 5);
        west.Tick(5);

        Assert.Equal([(2, new BuoyCalls(17, 1))], west.CallsToTell());
        Assert.Equal(0, west.Tick(6).Single().Message.Others.Single().HeardBy);
    }

    [Fact]
    public void OnlyAWorldWithTheLineHasIt()
    {
        var cell = new Cell { Outpost = true };
        Assert.False(cell.Join(1, Beside(1), "abc").BuoyLine);
        Assert.Equal([1, 2], cell.Tick(5).Single().Message.You!.Sensors!.Select(s => (int)s.SensorId));

        var with = WithLine();
        Assert.True(with.Join(1, Beside(1), "abc").BuoyLine);
        Assert.Equal(16, with.Tick(5).Single().Message.You!.Sensors!.Length);
        Assert.Empty(new Cell().CallsToTell());
    }

    [Fact]
    public void TheCallHasItsWordsAndGoesAndComesBack()
    {
        var call = new BuoyCalls(17, 2);

        Assert.Equal("line buoy 7 calls: it notices player 2", OutpostText.Line(call));
        Assert.Equal(call, Codec.Decode(Codec.Encode(call)));
        Assert.Equal("Line buoy 7 hears you", SensorText.Line([new SensorNotice(17, 2)], Seventh.XCm, Seventh.ZCm, BuoyLine.WithWorld));
        Assert.Throws<InvalidDataException>(() => Preset.Parse("""{ "buoyLine": true, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }"""));
        Assert.True(OutpostPresetTests.Load("expedition").BuoyLine);
        Assert.False(OutpostPresetTests.Load("outpost-sell").BuoyLine);
    }
}
