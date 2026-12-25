namespace Gametest.Rules.Bodies;

/// <summary>What keeps a skirt and a bag from flying: how fast the air can be, how far out it can lift them, what the ground does to them, and which moves are no movement at all. Angles are in radians, out from straight down along the body.</summary>
public static class LooseCloth
{
    /// <summary>
    /// Farther than this in one frame nobody goes: he has been put somewhere else. The fastest run is 8 m/s, which is 2 m in a frame of a quarter of a second; the rest is for a place that is put right while one runs.
    /// </summary>
    public const double LeapMetres = 3;

    /// <summary>Faster than this no air is felt, in metres a second: a storm against the fastest run.</summary>
    public const double MostAir = 22;

    /// <summary>So far out from where it hangs at rest air and swing take it at the most. A leg may lift it farther.</summary>
    public const double MostSwing = 0.75;

    // How stiff the swing is, and how soon it dies: a coat is heavy.
    private const double Pull = 70;
    private const double Damping = 9;

    // How far a metre a second of air lifts it, and how far at the most; and how much of that comes and goes.
    private const double AirLifts = 0.026;
    private const double AirMost = 0.45;
    private const double Gusts = 0.35;

    // A leg pushes a strip wholly out as far to the side as this much of its thickness; and how far beyond that, below the strip's end, and over where it hangs from it is felt, in metres.
    private const double Whole = 0.8;
    private const double BesideFades = 0.08;
    private const double BelowFades = 0.08;
    private const double AboveFades = 0.06;

    /// <summary>Whether somebody who is so far from where he was a frame ago has been moved there and has not gone: the cloth is then at rest at once.</summary>
    public static bool IsLeap(double metres) => !(metres <= LeapMetres);

    /// <summary>How much of a body's lean the cloth does not follow, from 0 to 1: it hangs on who stands, and lies along who lies.</summary>
    /// <param name="up">How much of the body's own upward way is upward: 1 upright, 0 lying.</param>
    public static double Hangs(double up)
    {
        var t = Math.Clamp((up - 0.25) / 0.35, 0, 1);
        return t * t * (3 - (2 * t));
    }

    /// <summary>How far the air lifts what hangs, at one moment of a gust.</summary>
    /// <param name="along">How much of the air goes outward there, in metres a second; less than nought inward.</param>
    /// <param name="strong">How strong the air is, whichever way it goes.</param>
    /// <param name="gust">Where in its gust it is, from -1 to 1.</param>
    public static double Lift(double along, double strong, double gust) =>
        Math.Clamp(along * AirLifts * (1 + (Gusts * gust)), -AirMost, AirMost) + (0.004 * Math.Min(strong, MostAir) * Gusts * gust);

    /// <summary>What the ground leaves to a strip of cloth: it hangs no nearer than the first and no farther out than the second.</summary>
    /// <param name="above">How high over the ground it hangs from, in metres.</param>
    /// <param name="length">How long it is.</param>
    /// <param name="outUp">How much of the way out from the body is upward.</param>
    /// <param name="downUp">How much of the way down along the body is upward: -1 on who stands.</param>
    public static (double Least, double Most) Ground(double above, double length, double outUp, double downUp)
    {
        var steep = Math.Sqrt((outUp * outUp) + (downUp * downUp));
        if (steep * length <= above || steep < 0.05)
        {
            return (double.NegativeInfinity, double.PositiveInfinity);
        }

        // Straight to the ground is at the first angle, and so much to each side of it the ground is in the way.
        var straight = Math.Atan2(-outUp, -downUp);
        var beside = Math.Acos(Math.Clamp(above / (steep * length), -1, 1));
        // Under who lies it is held in against him, and else it is pushed out.
        return straight > Math.PI / 4 ? (double.NegativeInfinity, straight - beside) : (straight + beside, double.PositiveInfinity);
    }

    /// <summary>
    /// How far out a strip of cloth must hang to go clear of a place on a leg. It changes little by little as the leg goes, and has no edges: cloth is drawn along by a leg that is a little beside it or a little below it, and does not
    /// leap out in the moment that they meet.
    /// </summary>
    /// <param name="place">Where the place is from where the strip hangs, in metres: outward, down, and to the side of the strip's edge, nought where it is behind it.</param>
    /// <param name="radius">How thick the leg is there.</param>
    /// <param name="length">How long the strip is.</param>
    /// <param name="least">What it hangs at when no leg is in its way.</param>
    public static double Clear((double Out, double Down, double Beside) place, double radius, double length, double least)
    {
        var far = Math.Sqrt((place.Out * place.Out) + (place.Down * place.Down));
        if (far < 0.02)
        {
            return least;
        }

        var broad = Math.Sqrt((radius * radius) - Math.Pow(Math.Min(place.Beside, Whole * radius), 2));
        var minds = Fades(place.Beside - (Whole * radius), BesideFades) * Fades(far - broad - length, BelowFades) * Fades(-place.Down, AboveFades);
        var angle = Math.Min(Math.Atan2(place.Out, place.Down) + Math.Asin(Math.Min(broad / far, 0.95)), 1.9);
        return angle <= least ? least : least + ((angle - least) * minds);
    }

    /// <summary>From 1 at nought to 0 at the end, without a corner.</summary>
    private static double Fades(double past, double end)
    {
        var t = Math.Clamp(past / end, 0, 1);
        return 1 - (t * t * (3 - (2 * t)));
    }

    /// <summary>One step of its swing toward where it would hang.</summary>
    /// <param name="angle">Where it is.</param>
    /// <param name="rate">How fast it goes out, in radians a second.</param>
    /// <param name="goal">Where it would hang.</param>
    /// <param name="rest">Where it hangs when all is still.</param>
    /// <param name="least">What the legs and the ground leave it: it is never nearer than this.</param>
    /// <param name="step">The time, in seconds; a thirtieth at the most.</param>
    /// <returns>Where it is then, and how fast it goes.</returns>
    public static (double Angle, double Rate) Swing(double angle, double rate, double goal, double rest, double least, double step)
    {
        // Where a leg has lifted it higher it comes down from there, and no higher.
        var most = Math.Max(rest + MostSwing, angle);
        rate += (((goal - angle) * Pull) - (rate * Damping)) * step;
        angle += rate * step;
        if (angle > most)
        {
            (angle, rate) = (most, 0);
        }

        // The leg takes it along, and lets it go with the speed that it had.
        return angle >= least ? (angle, rate) : (least, step > 0 ? Math.Clamp((least - angle) / step * 0.3, 0, 2.5) : 0);
    }
}
