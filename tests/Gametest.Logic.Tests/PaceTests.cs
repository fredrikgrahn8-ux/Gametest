namespace Gametest.Logic.Tests;

public class PaceTests
{
    [Theory]
    [InlineData(0, Pace.Still)]
    [InlineData(49, Pace.Still)]
    [InlineData(50, Pace.Creep)]
    [InlineData(250, Pace.Creep)]
    [InlineData(251, Pace.Walk)]
    [InlineData(650, Pace.Walk)]
    [InlineData(651, Pace.Run)]
    [InlineData(2000, Pace.Run)]
    [InlineData(2001, Pace.Still)]
    [InlineData(int.MaxValue, Pace.Still)]
    public void EachEdgeGivesItsPace(int cmPerSecond, Pace expected) =>
        Assert.Equal(expected, Paces.FromSpeed(cmPerSecond));

    [Fact]
    public void ANegativeSpeedIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Paces.FromSpeed(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Paces.Of(-1, true));
    }

    // What is said is believed of what is as slow as a creep; and whoever says nothing is a creep only as slowly as one can creep.
    [Theory]
    [InlineData(0, Pace.Still)]
    [InlineData(49, Pace.Still)]
    [InlineData(50, Pace.Stroll)]
    [InlineData(170, Pace.Stroll)]
    [InlineData(175, Pace.Stroll)]
    [InlineData(176, Pace.Stroll)]
    [InlineData(250, Pace.Stroll)]
    [InlineData(251, Pace.Walk)]
    [InlineData(650, Pace.Walk)]
    [InlineData(651, Pace.Run)]
    [InlineData(2001, Pace.Still)]
    public void TheStrollIsSaidAndOnlyAsSlowAsACreep(int cmPerSecond, Pace said)
    {
        Assert.Equal(said, Paces.Of(cmPerSecond, true));
        Assert.Equal(said == Pace.Stroll && cmPerSecond <= Paces.CreepAtMostCmPerSecond ? Pace.Creep : said, Paces.Of(cmPerSecond, false));
    }

    [Theory]
    [InlineData(150, Pace.Creep)]
    [InlineData(175, Pace.Creep)]
    [InlineData(176, Pace.Stroll)]
    [InlineData(250, Pace.Stroll)]
    [InlineData(251, Pace.Walk)]
    public void NobodyCreepsFasterThanACreepGoes(int cmPerSecond, Pace silent) =>
        Assert.Equal(silent, Paces.Of(cmPerSecond, false));

    [Fact]
    public void NobodyIsQuieterForSayingThatTheyStroll()
    {
        foreach (var cmPerSecond in Enumerable.Range(0, 2_100))
        {
            foreach (var ground in Enum.GetValues<GroundKind>())
            {
                foreach (var loadKg in new[] { 0, 6, 26, 40 })
                {
                    var (silent, said) = (FootSignature.Of(Paces.Of(cmPerSecond, false), ground, loadKg), FootSignature.Of(Paces.Of(cmPerSecond, true), ground, loadKg));
                    Assert.True(said.Heat >= silent.Heat && said.Sound >= silent.Sound && said.Vibration >= silent.Vibration && said.Light >= silent.Light, $"{cmPerSecond} cm/s, {ground}, {loadKg} kg");
                }
            }
        }
    }

    // How fast a lock grows, and how others take one in, go by the movement: there is no step between a creep and a jog.
    [Fact]
    public void AStrollMovesAsAJogDoes() =>
        Assert.Equal(Signature.MovementFromSpeed(FootSpeeds.WalkCmPerSecond), Signature.MovementFromSpeed(FootSpeeds.StrollCmPerSecond));
}
