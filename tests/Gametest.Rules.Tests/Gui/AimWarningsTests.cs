using Gametest.Logic;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// That somebody aims is said for eight seconds from when an aim begins, however long it lasts.
public class AimWarningsTests
{
    private readonly AimWarnings warnings = new();

    // The match asks once each time the screen is made anew. Gives the last answer.
    private bool Aim(long fromMs, long toMs, params int[] who)
    {
        var stands = false;
        for (var ms = fromMs; ms < toMs; ms += 50)
        {
            stands = warnings.Look(who, ms);
        }

        return stands;
    }

    [Fact]
    public void AWarningStandsForEightSecondsAndGoes()
    {
        Assert.True(warnings.Look([7], 0));
        Assert.True(Aim(50, 7_999, 7));
        Assert.True(warnings.Look([7], 7_999));
        Assert.False(warnings.Look([7], 8_000));
        Assert.False(Aim(8_050, 60_000, 7));
        Assert.False(warnings.Look([7], 60_000));
    }

    [Fact]
    public void WhoStepsBehindSomethingIsNotNew()
    {
        Aim(0, 10_000, 7);
        Assert.False(Aim(10_000, 12_999));
        Assert.False(warnings.Look([7], 12_999)); // gone for 2 999 ms

        Assert.False(Aim(13_000, 16_000));
        Assert.True(warnings.Look([7], 16_000)); // gone for 3 000 ms
        Assert.True(warnings.Look([7], 23_999));
        Assert.False(warnings.Look([7], 24_000));

        // Behind something while it still stands, and out again: it is said for what is left of the eight seconds, and not meanwhile.
        Assert.False(warnings.Look([], 25_000));
        Assert.True(warnings.Look([7], 30_000));
        Assert.False(warnings.Look([], 30_050));
        Assert.True(warnings.Look([7], 32_999));
        Assert.True(warnings.Look([7], 37_999));
        Assert.False(warnings.Look([7], 38_000));
    }

    [Fact]
    public void ASecondOneWhoAimsIsNew()
    {
        Assert.True(warnings.Look([7], 0));
        Assert.False(Aim(50, 10_000, 7));
        Assert.True(warnings.Look([7, 8], 10_000));
        Assert.True(Aim(10_050, 18_000, 7, 8));
        Assert.True(warnings.Look([7, 8], 17_999));
        Assert.False(warnings.Look([7, 8], 18_000));

        // Nor does it begin anew that one of them stops.
        Assert.False(warnings.Look([8], 18_050));
        Assert.False(warnings.Look([7, 8], 18_100));
    }

    [Fact]
    public void NobodyAimsAndNothingStands()
    {
        Assert.False(warnings.Look([], 0));
        Assert.True(warnings.Look([7], 1_000));
        Assert.False(warnings.Look([], 1_050));
        Assert.False(warnings.Look([], 60_000));
    }

    private static ClientSees Sees(long nowMs, params OtherSeen[] others) => new() { NowMs = nowMs, WorldAtMs = nowMs, E = EHeld.No, Others = others, Suit = new(100, BodyState.Healthy) };

    private static OtherSeen At(int id, int metres, int aims) => new(id, 2, metres * 100, 0, AimPercent: aims);

    // The ones that the screen says aim: who only stands there does not, nor who is too far off.
    [Fact]
    public void ItCountsThoseThatTheScreenCounts()
    {
        foreach (var (other, aims) in new[] { (At(7, 20, 50), true), (At(7, 20, 0), false), (At(7, 100, 1), true), (At(7, 101, 50), false) })
        {
            Assert.Equal(aims, new AimWarnings().Look(Sees(0, other)));
            Assert.Equal(aims, GuiMatch.StateOf(Sees(0, other)).AimedAt is not null);
        }

        // One who comes nearer than that begins to aim then.
        Assert.False(warnings.Look(Sees(0, At(7, 101, 50))));
        Assert.True(warnings.Look(Sees(9_000, At(7, 99, 50))));
        Assert.True(warnings.Look(Sees(16_999, At(7, 99, 50))));
        Assert.False(warnings.Look(Sees(17_000, At(7, 99, 50))));
    }

    // Nobody can read it behind the start screen: whoever aims when the land comes into sight begins to then.
    [Fact]
    public void TheEightSecondsDoNotRunBehindTheStartScreen()
    {
        for (var ms = 0; ms < 24_000; ms += 50)
        {
            Assert.False(warnings.Look(Sees(ms, At(7, 20, 50)), isCovered: true));
        }

        Assert.True(warnings.Look(Sees(24_000, At(7, 20, 50))));
        Assert.True(warnings.Look(Sees(31_999, At(7, 20, 50))));
        Assert.False(warnings.Look(Sees(32_000, At(7, 20, 50))));

        // Nobody aims when it goes, and somebody does so soon after that he would not have been new.
        Assert.False(warnings.Look(Sees(34_000, At(8, 20, 50)), isCovered: true));
        Assert.False(warnings.Look(Sees(34_050)));
        Assert.True(warnings.Look(Sees(35_000, At(8, 20, 50))));
        Assert.True(warnings.Look(Sees(42_999, At(8, 20, 50))));
        Assert.False(warnings.Look(Sees(43_000, At(8, 20, 50))));

        // Covered again with somebody who has aimed for long: he is new when it goes.
        Assert.False(warnings.Look(Sees(43_050, At(8, 20, 50)), isCovered: true));
        Assert.True(warnings.Look(Sees(43_100, At(8, 20, 50))));
    }

    // Whoever aims at one who stands up begins to, however short a while one lay there; and nobody is told who lies there.
    [Fact]
    public void ANewLifeRemembersNobodyWhoAimed()
    {
        ClientSees Of(long nowMs, BodyState body) => Sees(nowMs, At(7, 20, 50)) with { Suit = new(body == BodyState.Healthy ? 100 : 0, body) };
        Assert.True(warnings.Look(Of(0, BodyState.Healthy)));
        Assert.False(warnings.Look(Of(9_000, BodyState.Damaged)));
        warnings.Look(Of(9_050, BodyState.Downed));
        Assert.True(warnings.Look(Of(9_100, BodyState.Healthy)));
        Assert.True(warnings.Look(Of(17_049, BodyState.Healthy)));
        Assert.False(warnings.Look(Of(17_100, BodyState.Healthy)));

        // So it is where the trial says it, whatever the condition was last.
        var trial = new TrialFacts();
        trial.Take(new TrialNow((byte)TrialState.Down, 60), 20_000);
        warnings.Look(Of(20_000, BodyState.Downed) with { Trial = trial });
        warnings.Look(Of(30_000, BodyState.Downed) with { Trial = trial });
        trial.Take(new TrialNow((byte)TrialState.Waits, 40), 30_050);
        Assert.True(warnings.Look(Of(30_100, BodyState.Healthy) with { Trial = trial }));
        Assert.False(warnings.Look(Of(38_100, BodyState.Healthy) with { Trial = trial }));
    }

    private static OtherSeen TakesAim(int id, double seconds, int aims = 50) => At(id, 20, aims) with { TakesAimSeconds = seconds };

    // Whoever is named as he takes aim is not told of again as somebody when he has fired, or let go: that he aims has been read. As long as he goes on aiming, and
    // also when the helmet warned of no lock of his before.
    [Theory]
    [InlineData(50)]
    [InlineData(0)]
    public void WhoWasNamedAsHeTookAimIsRead(int aims)
    {
        Assert.Equal(aims > 0, warnings.Look(Sees(0, At(7, 20, aims))));
        for (var ms = 50; ms < 1_250; ms += 50)
        {
            warnings.Look(Sees(ms, TakesAim(7, (1_250 - ms) / 1_000.0, aims)));
        }

        for (var ms = 1_250; ms < 20_000; ms += 50)
        {
            Assert.False(warnings.Look(Sees(ms, At(7, 20, 50))));
        }

        // When he has been gone for so long that it is a new aim, it is said as ever.
        Assert.False(warnings.Look(Sees(20_000)));
        Assert.False(warnings.Look(Sees(23_000)));
        Assert.True(warnings.Look(Sees(23_050, At(7, 20, 50))));
        Assert.False(warnings.Look(Sees(31_050, At(7, 20, 50))));
    }

    // It is read of him alone: another who begins to aim while he is named is told of when he is done, for what is left of the eight seconds.
    [Fact]
    public void AnotherWhoBeginsToAimMeanwhileIsStillToldOf()
    {
        Assert.True(warnings.Look(Sees(0, At(7, 20, 50))));
        for (var ms = 50; ms < 1_250; ms += 50)
        {
            Assert.True(warnings.Look(Sees(ms, TakesAim(7, (1_250 - ms) / 1_000.0), At(8, 20, 50))));
        }

        Assert.True(warnings.Look(Sees(1_250, At(7, 20, 50), At(8, 20, 50))));
        Assert.True(warnings.Look(Sees(8_049, At(7, 20, 50), At(8, 20, 50))));
        Assert.False(warnings.Look(Sees(8_050, At(7, 20, 50), At(8, 20, 50))));
    }

    // Of two who take aim one is named at a time, and only who has been is read.
    [Fact]
    public void OfTwoWhoTakeAimOnlyTheNamedOneIsRead()
    {
        Assert.Equal(1.0, GuiMatch.StateOf(Sees(0, TakesAim(7, 1.0), TakesAim(8, 1.2))).AimedAt!.TakesAim!.Value.SecondsLeft);
        Assert.True(warnings.Look(Sees(0, TakesAim(7, 1.0), TakesAim(8, 1.2))));
        Assert.True(warnings.Look(Sees(1_000, At(7, 20, 50), At(8, 20, 50))));

        // He is named for the time that he has left alone.
        Assert.False(warnings.Look(Sees(1_050, At(7, 20, 50), TakesAim(8, 0.1))));
        Assert.False(warnings.Look(Sees(1_250, At(7, 20, 50), At(8, 20, 50))));
    }

    // Nobody has read what was behind the start screen, nor what was said to one who lay there.
    [Fact]
    public void WhatCouldNotBeReadIsNotRead()
    {
        Assert.False(warnings.Look(Sees(0, TakesAim(7, 0.1)), isCovered: true));
        Assert.True(warnings.Look(Sees(100, At(7, 20, 50))));
        warnings.Look(Sees(200, TakesAim(7, 0.1)) with { Suit = new(0, BodyState.Downed) });
        Assert.True(warnings.Look(Sees(300, At(7, 20, 50))));
    }
}
