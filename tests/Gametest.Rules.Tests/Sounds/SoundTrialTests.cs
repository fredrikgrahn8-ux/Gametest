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
    public void FarAwayOnlyWhatTheRulesLetOneHearIsHeard()
    {
        Assert.Null(SoundTrial.Of(Sound.StepGravel, 91, Weather.Clear));
        Assert.NotNull(SoundTrial.Of(Sound.StepGravel, 91, Weather.Clear, night: true));
        Assert.Null(SoundTrial.Of(Sound.TorchBurn, 181, Weather.Clear));
        Assert.NotNull(SoundTrial.Of(Sound.Alarm, 1000, Weather.Rain));
    }
}
