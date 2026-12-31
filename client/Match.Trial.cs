using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What follows a fall where one practises, in the match: whoever stands up is in its new place at once, however near that is, the own
/// player and the others; and whoever lies there has nothing to press. What is known is <see cref="TrialFacts"/>' and <see cref="RisenOthers"/>'. In any other world nothing is told
/// of it, and nothing here does anything.
/// </summary>
public partial class Match
{
    private readonly TrialFacts trial = new();
    private readonly RisenOthers risen = new();

    // The server answers nobody who lies there, whatever is pressed: so nothing is asked of it meanwhile.
    private bool LiesInTrial => trial.IsTold && downed;

    // The own body follows at once, and does not wait for the next word of how it is.
    private void TakeTrial(TrialNow told)
    {
        var wasWhole = trial.State == TrialState.Whole;
        says.Take(told, trial, (long)Time.GetTicksMsec());
        downed = trial.Lies(lastYou?.Body == (byte)Gametest.Logic.BodyState.Downed);
        if (!wasWhole && trial.State == TrialState.Whole)
        {
            fight?.MadeWhole();
        }

        GD.Print($"match: trial: {trial.State}, {told.TurnsLeft} turns left");
        screenAtMs = 0;
    }

    // Asked once for each put-back that is taken: the answer is used up by it. Who stands up looks the way it is put there, and not the way
    // it lay; a step taken back turns nobody. The server is to hear from that place itself: a few steps on may be where it lay.
    private bool StandsUpBy(PutBack back, long now)
    {
        if (!trial.TakesNewPlace(now))
        {
            return false;
        }

        headingDegrees = back.State.HeadingCentiDegrees / 100.0;
        StandsBehind();
        clientTurns?.SendNext();
        GD.Print("match: trial: stands up in its new place");
        return true;
    }

    // Before an other's newest state is added. Its legs are told nothing of the way between either.
    private void StandsAnew(Other other, bool hasMoved, long now)
    {
        if (!trial.IsTold || !risen.IsNewPlace(other, hasMoved, now) || !others.TryGetValue(other.PlayerId, out var entry))
        {
            return;
        }

        entry.Interpolator.StartAnew();
        others[other.PlayerId] = entry with { Gait = new GaitTracker() };
        GD.Print($"match: trial: player {other.PlayerId} stands up in its new place");
    }
}
