using Gametest.Logic.Things;
using Gametest.Rules.People;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.People;

public class DoingTextTests
{
    [Theory]
    [InlineData(0, false, 0, HandsHold.Carbine, "")]
    [InlineData(0, false, 0, HandsHold.NotTold, "")]
    [InlineData(1, true, 0, HandsHold.Torch, "works: break the casing, cutting torch in hand")]
    [InlineData(4, false, 0, HandsHold.Nothing, "waits: lift aboard")]
    [InlineData(4, true, 0, HandsHold.Load, "works: lift aboard")]
    [InlineData(0, false, 0, HandsHold.Tool, "breaching tool in hand")]
    [InlineData(9, true, 0, HandsHold.Nothing, "")]
    [InlineData(0, false, 0, HandsHold.Signal, "is down, and has called for help")]
    public void TheWordsSayTheStepAndTheTool(byte step, bool goes, byte job, HandsHold hands, string expected) =>
        Assert.Equal(expected, DoingText.Of(new Other(2, default, WorkStep: step, WorkGoes: goes, WorkJob: job, Hands: (byte)hands)));

    [Fact]
    public void TheRepairsStepsAreTheRepairs()
    {
        var first = Gametest.Logic.Work.LockRepair.Steps[0].Safe.Name;
        Assert.Equal($"works: {first}", DoingText.Of(new Other(2, default, WorkStep: 1, WorkGoes: true, WorkJob: 1)));
    }
}
