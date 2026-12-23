using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class EveningTests
{
    private const double Frame = 1 / 60.0;

    [Fact]
    public void TheEveningGoesThroughEverythingThatItNames()
    {
        var heard = Whole().SelectMany(f => f.Frame.Blows.Concat(f.Frame.Loops)).Select(l => l.Sound).ToHashSet();
        Sound[] named =
        [
            Sound.OutpostHum, Sound.Generator, Sound.FlagLine, Sound.ToolUp, Sound.StepGravel, Sound.StepGrass, Sound.WindLow, Sound.WindHigh,
            Sound.StepRock, Sound.BreathHard, Sound.BuoyCall, Sound.StepMud, Sound.RainHood, Sound.RainMetal, Sound.TorchLight, Sound.TorchBurn, Sound.TorchBind,
            Sound.TorchOut, Sound.Hatch, Sound.BreachTool, Sound.LockTick, Sound.Alarm, Sound.CarbineNear, Sound.TailValley, Sound.Yoke, Sound.Bolt,
            Sound.TankLoose, Sound.LiftStrain, Sound.SetDown, Sound.GearHeavy, Sound.NightAir,
        ];

        Assert.Empty(named.Except(heard));
    }

    [Fact]
    public void ItNeverAsksForMoreVoicesThanThereAre()
    {
        Assert.All(Whole(), f => Assert.True(f.Frame.Loops.Count <= 14, $"{f.Seconds:0.0} s: {f.Frame.Loops.Count} loops"));
    }

    [Fact]
    public void EveryLayerHasAPlaceInTheRangeThatAnEarAndALoudspeakerHave()
    {
        Assert.All(
            Whole().SelectMany(f => f.Frame.Blows.Concat(f.Frame.Loops)),
            l =>
            {
                Assert.InRange(l.Lufs, -75, -12);
                Assert.InRange(l.Pitch, 0.7, 1.4);
                Assert.InRange(l.CutoffHz, Air.DullestHz, Air.OpenHz);
                Assert.InRange(l.DelayMs, 0, 15_000);
            });
    }

    [Fact]
    public void ThePartsAreInOrderAndHaveNames()
    {
        Assert.Equal(Evening.Parts.Select(p => p.FromSeconds).Order(), Evening.Parts.Select(p => p.FromSeconds));
        Assert.Equal(Evening.Parts[0].Name, Evening.PartAt(-1));
        Assert.Equal(Evening.Parts[^1].Name, Evening.PartAt(Evening.Seconds));
    }

    private static IEnumerable<(double Seconds, SoundFrame Frame)> Whole()
    {
        var ear = new Soundscape();
        for (var i = 0; i * Frame < Evening.Seconds; i++)
        {
            yield return (i * Frame, ear.Hear(Evening.At(i * Frame)));
        }
    }
}
