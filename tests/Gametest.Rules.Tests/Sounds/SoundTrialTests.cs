using Gametest.Logic;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class SoundTrialTests
{
    [Fact]
    public void EverySoundCanBeTriedCloseBy()
    {
        Assert.All(Enum.GetValues<Sound>(), s => Assert.InRange(SoundTrial.Of(s, 1, Weather.Clear)!.Value.Lufs, -60, -12));
        Assert.All(Enum.GetValues<Sound>(), s => Assert.Equal(SoundBank.Of(s).Loops, SoundTrial.Of(s, 1, Weather.Clear)!.Value.Key.Length > 0));
    }

    [Fact]
    public void EverySoundIsHeardWhereItUsuallyIs()
    {
        Assert.All(Enum.GetValues<Sound>(), s => Assert.NotNull(SoundTrial.Of(s, SoundTrial.UsualMetres(s), Weather.Clear)));
        Assert.InRange(SoundTrial.UsualMetres(Sound.StepRock), 0, 0);
        Assert.InRange(SoundTrial.UsualMetres(Sound.Alarm), 2, 2);
    }

    [Fact]
    public void TheOwnFeetAreAsQuietAsInTheMatch()
    {
        var own = new StepSounds();
        var seen = new SoundSeen { SpeedMetresPerSecond = 5, Ground = GroundKind.Firm, Surface = Underfoot.Gravel };
        var match = own.Own(seen, 0.5).First(l => l.Sound == Sound.StepGravel).Lufs;

        Assert.InRange(SoundTrial.Of(Sound.StepGravel, 0, Weather.Clear)!.Value.Lufs, match - 0.01, match + 0.01);
    }

    [Fact]
    public void FarAwayOnlyWhatTheRulesLetOneHearIsHeard()
    {
        Assert.Null(SoundTrial.Of(Sound.StepGravel, 91, Weather.Clear));
        Assert.NotNull(SoundTrial.Of(Sound.StepGravel, 91, Weather.Clear, night: true));
        Assert.Null(SoundTrial.Of(Sound.TorchBurn, 181, Weather.Clear));
        Assert.NotNull(SoundTrial.Of(Sound.Alarm, 1000, Weather.Rain));
    }
}
