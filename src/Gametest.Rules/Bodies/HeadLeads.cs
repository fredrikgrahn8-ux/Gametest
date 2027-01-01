namespace Gametest.Rules.Bodies;

/// <summary>How somebody who turns on the spot is drawn just now, in degrees; to the right is more than nought, as headings go.</summary>
/// <param name="BodyBehind">So far the body has still to turn to where he is told to face.</param>
/// <param name="HeadAhead">And so far the head is turned from the body, the same way.</param>
public readonly record struct HeadTurn(double BodyBehind, double HeadAhead);

/// <summary>
/// The head that turns first, for one other person: whoever stands and is told to face another way looks there at once, and the body waits a moment and comes after. In a small turn the head goes with the body, a moment late and softly.
/// Whoever goes or has the weapon up is drawn where he is told to face.
/// <para>
/// Which way he faces is told ten times a second (<see cref="TurnClock.TurnMilliseconds"/>) and drawn between, so a turn comes in small pieces, and it is their sum that says whether it is a small one: how far he has come to face from where he last stood still.
/// So the body stands from the first piece of any turn. Did it go along until the turn was no longer small, it would start, stop and start again.
/// </para>
/// </summary>
/// <remarks>It is only what is drawn: which way one faces is the rules'.</remarks>
public sealed class HeadLeads
{
    /// <summary>The head is turned no farther than this from the body.</summary>
    public const double MostAhead = 70;

    /// <summary>
    /// Nor farther than this from the chest, which is about as far as a neck goes: whoever has the weapon let down has the chest turned to the right already (<see cref="ChestTurned"/>), and looks less far to the left. How he stands turns it some ten degrees more as drawn, and that is not counted here.
    /// </summary>
    public const double MostFromChest = 85;

    /// <summary>In a turn that takes him no farther than this from where he stood the head does not go first.</summary>
    public const double SmallTurn = 15;

    /// <summary>The body waits so long, and is then there in so long; in a small turn sooner.</summary>
    public const double WaitsSeconds = 0.25;
    public const double ComesSeconds = 0.5;
    public const double SmallComesSeconds = 0.2;

    /// <summary>So long it takes until all of him is where he is told to face, when he raises the weapon or walks off in the middle of a turn.</summary>
    public const double LetsGoSeconds = 0.2;

    /// <summary>The body is never farther behind than this, however fast he spins: it is then drawn along.</summary>
    public const double MostBehind = 180;

    // How soon the head is there: 57 of 60 degrees in a fifth of a second.
    private const double HeadPullASecond = 26;

    // So far before the most the head no longer goes as far as it would, and comes to it softly.
    private const double SoftOver = 20;

    // While he goes on turning the body has at least so long left once it has begun, and longer the farther it is behind: so it goes with him, and comes to rest after he has.
    private const double LeastLeftSeconds = 0.3;
    private const double MostASecond = 360;

    // How soon a pace that is no longer there is forgotten.
    private const double PaceSeconds = 0.012;

    private double? told;
    private double sinceStood;
    private bool turns;
    private bool isSmall;

    // Whether he has not gone on in this picture, while it is too soon to say that he stands.
    private bool mayStand;

    private double waits;
    private double comes;
    private double pace;
    private double letsGo = LetsGoSeconds;
    private (double At, double Rate) body;
    private (double At, double Rate) head;

    /// <summary>How far to the right of where the body faces the chest is turned by the way he holds the weapon.</summary>
    public double ChestTurned { get; set; }

    /// <summary>
    /// Whether another stands on his feet in this picture. A pace is shown for a fifth of a second after he has stopped (<see cref="GaitTracker.StallMs"/>), and whoever hears somebody stops and turns in the same moment: by the pace alone the turn would be over before he stood. So he stands also
    /// when he has as good as not moved from where he was drawn, for a hundredth of a second and not in one picture alone: his place is told in whole centimetres, and from one picture to the next there may be none.
    /// </summary>
    /// <param name="speedMetresPerSecond">The pace that he is shown at.</param>
    /// <param name="movedMetres">How far he has moved since the last picture.</param>
    /// <param name="seconds">The time since the last picture.</param>
    public bool Stands(double speedMetresPerSecond, double movedMetres, double seconds)
    {
        pace = Math.Max(movedMetres / Math.Max(seconds, 1e-6), pace * Math.Exp(-seconds / PaceSeconds));
        var stands = speedMetresPerSecond < Gait.IdleBelow || pace < speedMetresPerSecond / 2;
        mayStand = !stands && movedMetres / Math.Max(seconds, 1e-6) < speedMetresPerSecond / 2;
        return stands;
    }

    /// <summary>The next picture.</summary>
    /// <param name="headingDegrees">Which way he is told to face.</param>
    /// <param name="stands">Whether he stands on his feet and does nothing else.</param>
    /// <param name="weaponUp">Whether he has the weapon in the shoulder: it is to be where it points.</param>
    /// <param name="seconds">The time since the last.</param>
    public HeadTurn Next(double headingDegrees, bool stands, bool weaponUp, double seconds)
    {
        var by = told is { } was ? Math.IEEERemainder(headingDegrees - was, 360) : 0;
        told = headingDegrees;
        // One picture that he has not moved in may be the first that he stands in: nothing is done of what is told in it until the next says which. He whose body still comes, since he has walked off, is not asked.
        if (weaponUp || !(stands || (mayStand && letsGo <= 0)))
        {
            LetGo(seconds);
            return Now;
        }

        if (letsGo is > 0 and < LetsGoSeconds)
        {
            // He stands and has the weapon down again before all of him had come.
            (waits, comes, turns, isSmall) = (0, ComesSeconds, body.At != 0 || head.At != 0, false);
        }

        // If he had not stopped after all, all of him comes at once.
        letsGo = stands ? LetsGoSeconds : 0;
        if (!turns && by != 0)
        {
            (turns, isSmall, waits, comes) = (true, true, WaitsSeconds, SmallComesSeconds);
        }

        if (turns)
        {
            Turn(by, seconds);
        }

        return Now;
    }

    /// <summary>He has been put where he is, or has not been seen: he faces where he is told, with all of him, and has not turned.</summary>
    public void Put()
    {
        LetTheBodyGo();
        (told, head) = (null, default);
    }

    /// <summary>Something else has the body from where it was drawn last, as a fall has: nothing of it is behind any more. The head is as far from it as it was, and comes back by <see cref="Next"/>, as of one who does not stand.</summary>
    public void LetTheBodyGo()
    {
        head = (head.At - body.At, 0);
        (body, turns, sinceStood) = (default, false, 0);
    }

    // Both are kept as how far they are from where he is told to face: the head then goes there whatever the body does, and nothing goes past it.
    private HeadTurn Now => new(body.At, Soft(body.At - head.At));

    private void Turn(double by, double seconds)
    {
        sinceStood += by;
        if (isSmall && Math.Abs(sinceStood) > SmallTurn)
        {
            // If the body has begun it goes on as it does, and does not wait again.
            (isSmall, comes) = (false, waits > 0 ? ComesSeconds : comes);
        }

        body.At += by;
        if (!isSmall)
        {
            head = Spring.Toward((Math.Clamp(head.At + by, -MostBehind, MostBehind), head.Rate), 0, HeadPullASecond, seconds);
        }

        if (by != 0 && waits < seconds)
        {
            comes = Math.Max(comes, Math.Max(LeastLeftSeconds, Math.Abs(body.At) / MostASecond));
        }

        var goes = Math.Max(seconds - waits, 0);
        waits = Math.Max(waits - seconds, 0);
        if (goes < comes - 1e-9)
        {
            body = Course(body, comes, goes);
            body.At = Math.Clamp(body.At, -MostBehind, MostBehind);
            comes -= goes;
            head = isSmall ? body : head;
            return;
        }

        // The head has long been there.
        (body, head, turns, sinceStood) = (default, default, false, 0);
    }

    private void LetGo(double seconds)
    {
        var left = letsGo - seconds > 1e-9 ? (letsGo - seconds) / letsGo : 0;
        letsGo = left > 0 ? letsGo - seconds : 0;
        (body, head) = ((body.At * left, 0), (head.At * left, 0));
        (turns, sinceStood) = (false, 0);
    }

    /// <summary>So far on its way to nought is what is to be there and come to rest in so long: softly at both ends, and the same whatever the pictures are.</summary>
    private static (double At, double Rate) Course((double At, double Rate) from, double whole, double gone)
    {
        var s = gone / whole;
        return (
            (from.At * (1 + (s * s * ((2 * s) - 3)))) + (from.Rate * whole * s * (1 - s) * (1 - s)),
            (from.At * 6 * s * (s - 1) / whole) + (from.Rate * (1 - s) * (1 - (3 * s))));
    }

    /// <summary>So far before the body the head is that would be so far.</summary>
    private double Soft(double degrees)
    {
        var side = Math.Sign(degrees);
        var from = Math.Clamp(MostFromChest + (side * ChestTurned), SoftOver, MostAhead) - SoftOver;
        var over = Math.Abs(degrees) - from;
        return over <= 0 ? degrees : side * (from + (SoftOver * Math.Tanh(over / SoftOver)));
    }
}
