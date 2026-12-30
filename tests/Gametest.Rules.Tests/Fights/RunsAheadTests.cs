using Gametest.Logic;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// Which way somebody is told to face, from the two last states he sent: the way he runs when that is backward of him, and else as he says.
public class RunsAheadTests
{
    private const int Jog = FootSpeeds.WalkCmPerSecond;

    // So many degrees from where he faces, to either side, wherever that is, and however many turns the step took.
    [Theory]
    [InlineData(800, 180, true)]
    [InlineData(800, 150, true)]
    [InlineData(800, 125, true)]
    [InlineData(800, 123, true)]
    [InlineData(800, 122, false)]
    [InlineData(800, 120, false)]
    [InlineData(800, 90, false)]
    [InlineData(800, 0, false)]
    [InlineData(500, 180, false)]
    [InlineData(0, 180, false)]
    public void OnlyARunBackwardIsTurned(int cmPerSecond, int fromWhereHeFaces, bool isTurned)
    {
        foreach (var turns in new uint[] { 3, 15, 45 })
        {
            for (var faces = -165; faces <= 180; faces += 15)
            {
                foreach (var way in new[] { faces + fromWhereHeFaces, faces - fromWhereHeFaces })
                {
                    var (sin, cos) = Math.SinCos(way * Math.PI / 180);
                    var cm = cmPerSecond * turns / (double)Rules.Protocol.Protocol.ClientTurnsPerSecond;
                    var from = new State(70_000, -30_000, 0);
                    var to = new State(from.XCm + (int)Math.Round(sin * cm), from.ZCm - (int)Math.Round(cos * cm), Rules.Heading.Normalise(faces * 100));

                    var told = RunsAhead.Heading(from, to, turns);

                    // The places are whole centimetres, so the way between them is a little beside the one that was meant.
                    var beside = Math.Abs(Rules.Heading.Normalise(told - ((isTurned ? way : faces) * 100)));
                    Assert.True(beside <= (isTurned ? 30 : 0), $"he faces {faces}, goes {way} in {turns} turns and is told to face {told}");
                    Assert.InRange(told, -17_999, 18_000);
                }
            }
        }
    }

    // As fast as a jog may be is no run, and a centimetre a second more is.
    [Fact]
    public void TheFastestJogIsNoRun()
    {
        var limit = StepCheck.LimitFor(Jog);
        Assert.Equal(9_000, RunsAhead.Heading(default, new(-limit, 0, 9_000), Rules.Protocol.Protocol.ClientTurnsPerSecond));
        Assert.Equal(-9_000, RunsAhead.Heading(default, new(-limit - 1, 0, 9_000), Rules.Protocol.Protocol.ClientTurnsPerSecond));
    }

    [Fact]
    public void AStepInNoTimeTurnsNobody() => Assert.Equal(9_000, RunsAhead.Heading(default, new(-800, 0, 9_000), 0));
}
