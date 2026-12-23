using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class LoudnessTests
{
    [Fact]
    public void WhatIsHeardFartherIsLouder()
    {
        double[] reaches = [60, 180, 450, 1000];
        foreach (var metres in new[] { 2.0, 20, 50 })
        {
            var heard = reaches.Select(r => Loudness.At(r, metres)).ToList();

            Assert.All(heard, h => Assert.NotNull(h));
            Assert.True(heard.Zip(heard.Skip(1)).All(p => p.Second > p.First + 2), $"at {metres} m: {string.Join(", ", heard)}");
        }
    }

    [Fact]
    public void TheRulesOwnStepsAreHeardAtTheReachesOfTheRules()
    {
        // The casing: quiet, safe and fast, heard by a person at 60, 180 and 450 m.
        var reaches = new[] { WorkWay.Quiet, WorkWay.Safe, WorkWay.Fast }
            .Select(w => Loudness.ReachMetres(Silo.Steps[0].In(w).Sound, ChannelPercents.Neutral));

        Assert.Equal([60, 180, 450], reaches.Select(r => (int)Math.Round(r)));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(60)]
    [InlineData(150)]
    [InlineData(1000)]
    public void NothingIsHeardWhereTheRulesSayThatAPersonHearsNothing(int strength)
    {
        foreach (var weather in Enum.GetValues<Weather>())
        {
            foreach (var night in new[] { false, true })
            {
                foreach (var clear in new[] { false, true })
                {
                    var conditions = Conditions.Of(night, weather);
                    var reach = Loudness.ReachMetres(strength, conditions, clear);
                    foreach (var cm in new[] { (int)(reach * 100) - 1, (int)(reach * 100) + 1 })
                    {
                        var rule = Perceiving.Perceives(new ChannelStrengths(0, strength, 0, 0), cm, clear, conditions) != Channels.None;

                        Assert.Equal(rule, Loudness.At(reach, cm / 100.0) is not null);
                    }
                }
            }
        }
    }

    [Fact]
    public void ItGetsNoLouderNearerThanTheEarAndDiesAwayAtTheEdge()
    {
        Assert.Equal(Loudness.At(180, 0), Loudness.At(180, 1.6));
        Assert.InRange(Loudness.At(180, 179.9)!.Value, -61, -59);
        Assert.Null(Loudness.At(180, 180.1));
        Assert.Null(Loudness.At(0, 0));
    }

    [Fact]
    public void TwiceAsNearIsThreeDecibels()
    {
        Assert.InRange(Loudness.At(1000, 100)!.Value - Loudness.At(1000, 200)!.Value, 3.0, 3.02);
    }

    [Fact]
    public void TheAirIsSlowAndTakesTheTop()
    {
        Assert.InRange(Air.DelayMs(330), 999.9, 1000.1);
        Assert.InRange(Air.DelayMs(0), 0, 0);
        Assert.InRange(Air.CutoffHz(2), 20_000, 21_000);
        Assert.InRange(Air.CutoffHz(100), 5_500, 6_500);
        Assert.InRange(Air.CutoffHz(1000), 600, 1_000);
        Assert.True(Air.CutoffHz(100, Weather.Fog) < Air.CutoffHz(100));
        Assert.True(Air.CutoffHz(100, Weather.Clear, false) < Air.CutoffHz(100));
        Assert.InRange(Air.CutoffHz(50_000), Air.DullestHz, Air.DullestHz);
    }
}
