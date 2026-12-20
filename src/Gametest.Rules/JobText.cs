using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words on screen for the silo's steps, their times and hearing, and the work under way.</summary>
public static class JobText
{
    /// <summary>How near the silo's centre, in centimetres, its words are shown.</summary>
    public const int ShowWithinCm = 1000;

    private const int MillisecondsPerSecond = 1000;
    private const int CentimetresPerMetre = 100;

    /// <summary>Whether the silo's words are shown: the player is at a silo and within <see cref="ShowWithinCm"/> of its centre.</summary>
    /// <param name="silo">Whether the world has a silo.</param>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">North position in centimetres.</param>
    /// <returns>True when the words are shown.</returns>
    public static bool Shows(bool silo, int xCm, int zCm)
    {
        if (!silo)
        {
            return false;
        }

        long dx = (long)xCm - Silo.XCm;
        long dz = (long)zCm - Silo.ZCm;
        return (dx * dx) + (dz * dz) <= (long)ShowWithinCm * ShowWithinCm;
    }

    /// <summary>One step's line: number, name, seconds, and how far it is heard and felt.</summary>
    /// <param name="number">The step's number, from 1.</param>
    /// <param name="step">The step.</param>
    /// <returns>The line.</returns>
    public static string StepLine(int number, WorkStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        var heard = Sensing.ReachCm(step.Sound, 100) / CentimetresPerMetre;
        var felt = Sensing.ReachCm(step.Vibration, 100) / CentimetresPerMetre;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{number}. {step.Name} · {step.Seconds} s · heard to {heard} m, felt to {felt} m");
    }

    /// <summary>The silo's heading and the four step lines, the done ones marked and the next one too.</summary>
    /// <param name="stepsDone">How many steps are done, 0 to 4.</param>
    /// <returns>The lines.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="stepsDone"/> is not 0 to 4.</exception>
    public static IReadOnlyList<string> Steps(int stepsDone)
    {
        var steps = Silo.Steps;
        ArgumentOutOfRangeException.ThrowIfNegative(stepsDone);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stepsDone, steps.Count);
        var lines = new List<string>
        {
            string.Create(CultureInfo.InvariantCulture, $"silo: {steps.Count} steps, {Silo.TotalSeconds(WorkWay.Fast)} s in all"),
        };
        for (var i = 0; i < steps.Count; i++)
        {
            var line = StepLine(i + 1, steps[i].In(WorkWay.Fast));
            if (i < stepsDone)
            {
                line += " · done";
            }
            else if (i == stepsDone)
            {
                line += " · next";
            }

            lines.Add(line);
        }

        return lines;
    }

    /// <summary>The whole seconds worked into the current step.</summary>
    /// <param name="turnsIntoStep">Turns counted into the step.</param>
    /// <param name="working">Whether work counted on the last turn.</param>
    /// <param name="msSince">Milliseconds since the last server message.</param>
    /// <param name="stepSeconds">The step's seconds, the most to show.</param>
    /// <returns>Seconds from 0 to <paramref name="stepSeconds"/>.</returns>
    public static int SecondsDone(int turnsIntoStep, bool working, long msSince, int stepSeconds)
    {
        var ms = ((long)turnsIntoStep * TurnClock.TurnMilliseconds) + (working ? msSince : 0);
        var seconds = ms / MillisecondsPerSecond;
        return (int)Math.Clamp(seconds, 0, stepSeconds);
    }

    /// <summary>What the work line says.</summary>
    /// <param name="stepsDone">How many steps are done, 0 to 4.</param>
    /// <param name="secondsDone">Seconds worked into the current step.</param>
    /// <param name="working">Whether work is counting.</param>
    /// <param name="pause">Why held work counts nothing.</param>
    /// <param name="held">Whether the work key is held.</param>
    /// <returns>The line.</returns>
    public static string Work(int stepsDone, int secondsDone, bool working, JobPause pause, bool held)
    {
        var steps = Silo.Steps;
        if (stepsDone >= steps.Count)
        {
            return string.Create(CultureInfo.InvariantCulture, $"the silo is open: all {steps.Count} steps done");
        }

        var step = steps[stepsDone].In(WorkWay.Fast);
        if (held && pause == JobPause.OutOfReach)
        {
            return "too far from the silo to work";
        }

        if (held && pause == JobPause.NotStill)
        {
            return "stand still to work";
        }

        if (working)
        {
            return string.Create(CultureInfo.InvariantCulture, $"working: {step.Name}, {secondsDone} of {step.Seconds} s");
        }

        return secondsDone > 0
            ? string.Create(CultureInfo.InvariantCulture, $"let go: {step.Name} stays at {secondsDone} of {step.Seconds} s")
            : $"hold F to {step.Name}";
    }
}
