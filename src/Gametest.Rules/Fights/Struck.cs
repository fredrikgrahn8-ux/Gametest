using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Fights;

/// <summary>
/// The rounds of a shot that what stands between takes, as they are shown: how many and which of them, by what, and where they strike it. How much was
/// taken is what the server told (<see cref="ShotSeenNow.By"/>); a window finds for itself what took it, since only the degree is told. It decides nothing of the fight.
/// </summary>
public static class Struck
{
    // So far under a thing's top a round strikes it at most, in metres: what goes over the top strikes nothing.
    private const double UnderTopMetres = 0.05;

    // A thing that is lower than a chest hides nobody (Sightline).
    private const int ChestCm = 150;

    /// <summary>
    /// Whether a round is taken: so many of them as the cover holds back of the harm, rounded, and evenly over the shot. The last gets there if any does, for with it comes
    /// what the shot did.
    /// </summary>
    /// <param name="round">Which round, from 0.</param>
    /// <param name="rounds">How many the shot is.</param>
    /// <param name="by">How the one shot at is covered.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static bool Takes(int round, int rounds, Covered by, FightFigures figures)
    {
        ArgumentNullException.ThrowIfNull(figures);
        if (by == Covered.Hidden)
        {
            return true;
        }

        var before = rounds - 1;
        var taken = Math.Min(before, ((rounds * (1000 - figures.Lets(by))) + 500) / 1000);
        return round < before && (round + 1) * taken / before > round * taken / before;
    }

    /// <summary>The first round that is taken, of those that are fired no earlier than this; null for none.</summary>
    /// <param name="rounds">How many the shot is.</param>
    /// <param name="by">How the one shot at is covered.</param>
    /// <param name="figures">The figures of the fight.</param>
    /// <param name="fromMs">From when, in milliseconds after the first round.</param>
    public static int? First(int rounds, Covered by, FightFigures figures, double fromMs = 0)
    {
        for (var round = 0; round < rounds; round++)
        {
            if (round * ShotsShown.RoundMs >= fromMs && Takes(round, rounds, by, figures))
            {
                return round;
            }
        }

        return null;
    }

    /// <summary>
    /// What takes the rounds of a shot, for a window. The degree is what the server told, also where the window would say otherwise: the places it shows are a little old. Then it
    /// is the thing of that degree that is nearest to being between the two. Of an own shot that has only been pressed nothing is told yet, and the window's own answer holds, by
    /// the same rule as the word on the screen. Of all else that nobody has said it of, no part is taken: it only ends where something hides the one from the other.
    /// </summary>
    /// <param name="solids">All that is solid in the world.</param>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="shooter">Where the one who fires is shown, in centimetres.</param>
    /// <param name="target">Where the one he fires at is.</param>
    /// <param name="told">What the server told; null when it has told nothing.</param>
    /// <param name="isOwnPress">Whether it is this player's own light shot (<see cref="ShotsShown.IsOwnPress"/>).</param>
    /// <param name="reach">How close one stands to have cover.</param>
    /// <returns>The degree, what does it, and where on the line. With <see cref="Stood.None"/> no round strikes anything, and those that are taken end where it says.</returns>
    public static Stood By(SolidWorld solids, Ground? ground, (int XCm, int ZCm) shooter, (int XCm, int ZCm) target, Covered? told, bool isOwnPress, CoverReach reach)
    {
        ArgumentNullException.ThrowIfNull(solids);
        if (told is null && !isOwnPress)
        {
            var known = CoarseMap.Reaches(shooter.XCm, shooter.ZCm) && CoarseMap.Reaches(target.XCm, target.ZCm) ? ground : null;
            return solids.StopsAt(known, shooter.XCm, shooter.ZCm, target.XCm, target.ZCm) is { } stops ? new(Covered.Hidden, Stood.None, stops) : Stood.Nothing;
        }

        var stood = solids.Stands(ground, shooter, target, reach);
        return told is not { } by || by == stood.By ? stood : Nearest(solids, shooter, target, by, reach);
    }

    /// <summary>Where a round strikes, or ends: where the thing begins on its way, and as high as it is there, but always a little under the thing's top.</summary>
    /// <param name="stood">What takes it (<see cref="By"/>).</param>
    /// <param name="on">The ground that the thing takes; null for the ground itself, and for nothing.</param>
    /// <param name="topMetres">How high its top is drawn.</param>
    /// <param name="shooter">Where the shooter stands, in centimetres.</param>
    /// <param name="target">Where the target does.</param>
    /// <param name="muzzle">Where the muzzle is, in centimetres, and how high in metres.</param>
    /// <param name="chest">Where in the target's chest the round would go, in the same.</param>
    /// <returns>The share of the way from the muzzle to the chest, and the height in metres.</returns>
    public static (double Share, double HeightMetres) At(
        Stood stood, Obstacle? on, double topMetres, (double X, double Z) shooter, (double X, double Z) target, (double X, double Z, double HeightMetres) muzzle, (double X, double Z, double HeightMetres) chest)
    {
        var share = on?.Crossed(muzzle.X, muzzle.Z, chest.X, chest.Z)?.Enter ?? ShotWay.Share(stood.At, shooter, target, (muzzle.X, muzzle.Z), (chest.X, chest.Z));
        var line = muzzle.HeightMetres + ((chest.HeightMetres - muzzle.HeightMetres) * share);
        return (share, on is null ? line : Math.Min(line, topMetres - UnderTopMetres));
    }

    /// <summary>The place on a thing that is nearest to a place: that place itself when it is on it. A round from beside the shooter's feet may pass a corner by a hand's breadth that the line between the two meets.</summary>
    /// <param name="on">The ground that the thing takes.</param>
    /// <param name="x">The place's x, in centimetres.</param>
    /// <param name="z">Its z.</param>
    public static (double X, double Z) On(Obstacle on, double x, double z) => (Math.Clamp(x, on.MinXCm, on.MaxXCm), Math.Clamp(z, on.MinZCm, on.MaxZCm));

    // The thing that covers so, and is nearest to standing between the two; of several that do, the one nearest to the target. One that covers by a part is close to him, and one that hides is
    // higher than a chest. Null for none: then the rounds go on, for they are not to strike the air.
    private static Stood Nearest(SolidWorld solids, (int XCm, int ZCm) shooter, (int XCm, int ZCm) target, Covered by, CoverReach reach)
    {
        var nearest = Stood.Nothing;
        var least = (Beside: (double)reach.NearCm, FromTarget: double.MaxValue);
        for (var i = 0; i < solids.Hiding.Count; i++)
        {
            var (on, high, cover) = solids.Hiding[i];
            var fromTarget = Apart(On(on, target.XCm, target.ZCm), target);
            if (by == Covered.Open || (by == Covered.Hidden ? high <= ChestCm : cover != (by == Covered.Thin ? Cover.Thin : Cover.Solid) || fromTarget > 2 * reach.NearCm))
            {
                continue;
            }

            var (beside, at) = on.Crossed(shooter.XCm, shooter.ZCm, target.XCm, target.ZCm) is { } across ? (0, across.Enter) : Beside(on, shooter, target);
            if ((beside, fromTarget).CompareTo(least) < 0)
            {
                (nearest, least) = (new(by, i, at), (beside, fromTarget));
            }
        }

        return nearest;
    }

    // How far beside the line a thing is that it does not meet, and where on the line that is: nearest is one of the thing's corners, or one of the line's ends.
    private static (double Cm, double At) Beside(Obstacle on, (int XCm, int ZCm) from, (int XCm, int ZCm) to)
    {
        var (x, z) = ((double)to.XCm - from.XCm, (double)to.ZCm - from.ZCm);
        var square = (x * x) + (z * z);
        var nearest = new[] { (Apart(On(on, from.XCm, from.ZCm), from), 0.0), (Apart(On(on, to.XCm, to.ZCm), to), 1.0) }.Min();
        foreach (var (cornerX, cornerZ) in new[] { (on.MinXCm, on.MinZCm), (on.MinXCm, on.MaxZCm), (on.MaxXCm, on.MinZCm), (on.MaxXCm, on.MaxZCm) })
        {
            var at = square > 0 ? Math.Clamp((((cornerX - from.XCm) * x) + ((cornerZ - from.ZCm) * z)) / square, 0, 1) : 0;
            nearest = new[] { nearest, (Apart((cornerX, cornerZ), (from.XCm + (x * at), from.ZCm + (z * at))), at) }.Min();
        }

        return nearest;
    }

    private static double Apart((double X, double Z) one, (double X, double Z) other) => Math.Sqrt(((one.X - other.X) * (one.X - other.X)) + ((one.Z - other.Z) * (one.Z - other.Z)));
}
