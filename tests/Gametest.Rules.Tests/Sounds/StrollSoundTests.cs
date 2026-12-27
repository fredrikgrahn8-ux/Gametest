using Gametest.Logic;
using Gametest.Rules.Bodies;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

/// <summary>What the ear has of the calm walk: steps at its own rhythm, as strong as the rules' own row for it.</summary>
public class StrollSoundTests
{
    private const double Creep = 1.5;
    private const double Stroll = 1.7;

    [Fact]
    public void TheStepsAreAsManyAsTheFigureTakes()
    {
        var pick = Gait.AsSaid(Gait.Pick(Stroll), true, Stroll);

        Assert.Equal(2 * pick.PlayRate / 1.3333, StepSounds.PerSecond(Stroll, strolls: true), 1e-9);
        Assert.InRange(StepSounds.PerSecond(Stroll, strolls: true), 1.9, 2.3);
        Assert.True(StepSounds.PerSecond(Stroll) > StepSounds.PerSecond(Stroll, strolls: true));
        Assert.Equal(StepSounds.PerSecond(5), StepSounds.PerSecond(5, strolls: true));
        Assert.Equal(0, StepSounds.PerSecond(0, strolls: true));
    }

    // The jog and the run are the two people's own: with a load one takes some 170 steps a minute at 5 m/s, and more of them in a run.
    [Fact]
    public void AJogIsHeardAsOftenAsTheFigureSetsAFootDown()
    {
        Assert.Equal(2 * Gait.OfPeople(Gait.Pick(5), 5).PlayRate / 0.73, StepSounds.PerSecond(5), 1e-9);
        Assert.Equal(2 * Gait.OfPeople(Gait.Pick(8), 8).PlayRate / 0.625, StepSounds.PerSecond(8), 1e-9);
        Assert.InRange(60 * StepSounds.PerSecond(5), 160, 180);
        Assert.InRange(60 * StepSounds.PerSecond(8), 185, 210);
    }

    // In the old look all are the plain figure, which has its own jog and run and no calm walk.
    [Fact]
    public void ThePlainFigureIsHeardAsOftenAsItSetsAFootDown()
    {
        Assert.Equal(2 * Gait.Pick(5).PlayRate / 0.9333, StepSounds.PerSecond(5, isPlain: true), 1e-9);
        Assert.Equal(2 * Gait.Pick(8).PlayRate / 0.6667, StepSounds.PerSecond(8, isPlain: true), 1e-9);
        Assert.Equal(StepSounds.PerSecond(Stroll), StepSounds.PerSecond(Stroll, strolls: true, isPlain: true));

        var (people, plain) = (Heard(false), Heard(true));
        Assert.InRange(people, 27, 30);
        Assert.InRange(plain, 17, 19);

        static int Heard(bool isPlain)
        {
            var walker = new WalkerSeen(2, new SoundPlace(0, 5), 5, GroundKind.Firm, Underfoot.Gravel);
            var steps = new StepSounds();
            return Enumerable.Range(0, 600).Sum(_ => steps.Of(walker, new SoundSeen { ArePlain = isPlain }, 1 / 60.0).Count());
        }
    }

    [Fact]
    public void TheOwnStepsAreLouderThanACreepsAndQuieterThanAJogs()
    {
        var (creep, stroll, jog) = (OwnDb(Creep, false), OwnDb(Stroll, true), OwnDb(5, false));

        Assert.True(creep < stroll && stroll < jog);
        Assert.True(jog - stroll < stroll - creep);
    }

    // The rules hear a creep on firm ground at 24 m, a stroll at 75 and a jog at 90. A creeper whose states come unevenly is seen to
    // go up to twice as fast for a moment, and is a creeper all the same.
    [Theory]
    [InlineData(1.7, false, 40, false)]
    [InlineData(2.4, false, 40, false)]
    [InlineData(1.7, true, 40, true)]
    [InlineData(1.7, true, 80, false)]
    [InlineData(5, true, 80, true)]
    public void AnotherIsHeardAsFarAsTheRulesSay(double speed, bool strolls, double metres, bool heard)
    {
        var walker = new WalkerSeen(2, new SoundPlace(0, metres), speed, GroundKind.Firm, Underfoot.Gravel, Strolls: strolls);
        var steps = new StepSounds();

        Assert.Equal(heard, Enumerable.Range(0, 60).SelectMany(_ => steps.Of(walker, new SoundSeen(), 1 / 30.0).ToList()).Any());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(25)]
    [InlineData(40)]
    public void TheBreathIsBetweenTheCreepsAndTheJogsAndNearerTheJogs(int loadKg)
    {
        var (creep, stroll, jog) = (SpentAfter(Creep, false, loadKg), SpentAfter(Stroll, true, loadKg), SpentAfter(5, false, loadKg));

        Assert.True(creep < stroll && stroll < jog, $"{creep} {stroll} {jog}");
        Assert.True(jog - stroll < stroll - creep);
    }

    private static double OwnDb(double speed, bool strolls)
    {
        var steps = new StepSounds();
        var seen = new SoundSeen { SpeedMetresPerSecond = speed, Strolls = strolls, Ground = GroundKind.Firm, Surface = Underfoot.Gravel };
        return Enumerable.Range(0, 60).SelectMany(_ => steps.Own(seen, 1 / 30.0).ToList()).First(l => l.Sound == Sound.StepGravel).Lufs;
    }

    // From half spent, five seconds on.
    private static double SpentAfter(double speed, bool strolls, int loadKg)
    {
        var breath = new BreathSounds();
        _ = breath.Take(new SoundSeen { SpeedMetresPerSecond = 8 }, 0.5 / 0.09).ToList();
        _ = breath.Take(new SoundSeen { SpeedMetresPerSecond = speed, Strolls = strolls, LoadKg = loadKg }, 5).ToList();
        return breath.Spent;
    }
}
