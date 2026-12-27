namespace Gametest.Rules.Bodies;

/// <summary>
/// Which way the legs go, for one body that faces one way and may go another: the movements all go straight ahead, so the hips and the legs are turned to where one goes, the chest goes some of the way after them, and the back turns again above them. Whoever goes more
/// backward than <see cref="BackwardFrom"/> has them turned the other way about and steps backward. Angles are in degrees to the right of where the body faces, as headings are.
/// <para>
/// The legs go over from one way to another by the front, never by the back, as a body can; and slowly at both ends, so that nothing snaps. While they are on their way they cover only as much of the ground as goes their
/// own way (<see cref="Along"/>), so that from ahead to backward they stop and go again, and do not leap.
/// </para>
/// </summary>
/// <remarks>It is only what is drawn: where one is and which way one faces is the rules'.</remarks>
public sealed class LegsTurn
{
    /// <summary>Where one steps backward: at the same way as one no longer runs.</summary>
    public const double BackwardFrom = BackwardWay.From;

    /// <summary>
    /// The same to the left for who has the butt in the right shoulder, half way between slantwise ahead and straight to the side: the chest is then turned to the right already, by as much as 44 degrees, and hips turned to the left under it would
    /// wring the waist past a right angle. With the hips to the right he steps straight to the left as well backward, and between left and right the legs need not go round at all.
    /// </summary>
    public const double ShoulderedBackwardFrom = 67.5;

    /// <summary>How far past that one goes before the legs change, either way: a direction that hovers there does not have them go to and fro.</summary>
    public const double Hold = BackwardWay.Hold;

    /// <summary>So much of the legs' turn the hips take, and so much of it at the most; the rest is in the hips' joints.</summary>
    public const double HipsShare = 2.0 / 3;
    public const double MostHips = 62;

    /// <summary>
    /// So far from the chest, as the weapon and its own share have it turned, the hips are turned at the most. Who carries a weapon has the chest turned to the right already, by as much as 42 degrees in one of the ways to let it down:
    /// with the hips as far to the left as they would go, the waist was wrung by 97 degrees and more. The hips' joints take what is over. As drawn the step and the pose add to it (<see cref="TurnMeasure.MostWrungDrawn"/>).
    /// </summary>
    public const double MostWrung = 45;

    /// <summary>
    /// So far from straight ahead the chest's share takes it at the most, with what the weapon has it turned counted in. The head looks ahead, so the neck turns back again all that the chest is turned. A chest that the weapon alone has turned farther gets no
    /// share that way, and is left as it is.
    /// </summary>
    public const double MostFromAhead = 50;

    /// <summary>How soon they are there: nine tenths of the way in about a quarter of a second, which is less than a step.</summary>
    private const double PullASecond = 16;

    /// <summary>And how soon the chest is, after the hips: nine tenths of the way in a quarter of a second more.</summary>
    private const double ChestPullASecond = 9;

    private double rate;
    private double turnedAlready;

    /// <summary>How far the legs are turned: the way that their steps go, or come from when they go backward.</summary>
    public double Legs { get; private set; }

    /// <summary>
    /// How far the hips are turned: their share of the legs' turn, but no farther from the chest than <see cref="MostWrung"/>. The back turns again above them, up to where the chest is, and the neck the rest.
    /// </summary>
    public double Hips => Math.Clamp(HipsAlone, Math.Min(turnedAlready + Chest - MostWrung, 0), Math.Max(turnedAlready + Chest + MostWrung, 0));

    /// <summary>
    /// How far the chest is turned after the legs by its share (<see cref="ChestShare"/>), beyond what the weapon has it turned. It is not turned past the hips by it, nor farther than <see cref="MostFromAhead"/>: whoever has it turned that way by the weapon already gets less.
    /// </summary>
    public double Chest { get; private set; }

    /// <summary>Whether the steps are backward ones.</summary>
    public bool IsBackward { get; private set; }

    /// <summary>How much of the speed the steps cover, from 1 ahead to -1 backward: the movement is played so much of its pace.</summary>
    public double Along { get; private set; } = 1;

    // Before the waist is asked.
    private double HipsAlone => Math.Sign(Legs) * Math.Min(Math.Abs(Legs) * HipsShare, MostHips);

    /// <summary>One moment more.</summary>
    /// <param name="speedMetresPerSecond">The speed shown.</param>
    /// <param name="way">Which way one goes, in degrees to the right of where one faces; of no account to who stands.</param>
    /// <param name="seconds">The time since the last.</param>
    /// <param name="isShouldered">Whether the weapon's butt is in the right shoulder.</param>
    /// <param name="chestTurned">How far to the right of where the body faces the weapon has the chest turned.</param>
    /// <param name="aims">Whether the weapon is at the eye.</param>
    public void Go(double speedMetresPerSecond, double way, double seconds, bool isShouldered = false, double chestTurned = 0, bool aims = false)
    {
        turnedAlready = chestTurned;
        var goes = speedMetresPerSecond >= Gait.IdleBelow;
        var to = Math.IEEERemainder(way, 360);
        var limit = isShouldered && to < 0 ? ShoulderedBackwardFrom : BackwardFrom;
        IsBackward = goes && BackwardWay.Is(to, IsBackward, limit);
        var wanted = !goes ? 0 : IsBackward ? Math.IEEERemainder(to + 180, 360) : to;
        Pull(wanted, Math.Max(seconds, 0));
        Follow(ChestShare.For(aims, isShouldered), Math.Max(seconds, 0));
        Along = goes ? Math.Cos((to - Legs) * Math.PI / 180) : 1;
    }

    // A spring that comes to rest without going past, worked out whole, so that it is the same whatever the frames are.
    private void Pull(double wanted, double seconds)
    {
        var off = Legs - wanted;
        var push = (rate + (PullASecond * off)) * seconds;
        var left = Math.Exp(-PullASecond * seconds);
        rate = (rate - (PullASecond * push)) * left;
        Legs = wanted + ((off + push) * left);
    }

    // The chest comes after, whatever changes: the way, how the weapon is held, or how far that has the chest turned.
    private void Follow(ChestShare share, double seconds)
    {
        var wanted = Math.Clamp(Legs * share.Of, -share.Most, share.Most);
        var toHips = HipsAlone - turnedAlready;
        wanted = wanted > 0
            ? Math.Min(wanted, Math.Max(Math.Min(toHips, MostFromAhead - turnedAlready), 0))
            : Math.Max(wanted, Math.Min(Math.Max(toHips, -MostFromAhead - turnedAlready), 0));
        Chest += (wanted - Chest) * (1 - Math.Exp(-ChestPullASecond * seconds));
    }
}
