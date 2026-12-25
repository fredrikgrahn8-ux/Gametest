using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Bodies;

/// <summary>
/// How one who is down is drawn lying. It is drawing alone: where the player is, where the backpack is left and all that the rules say stay as they are. A body falls on its back, away from the way it faced, and so into whatever it had its back to; there it is turned while it still stands, and
/// lies as far from its feet as it must. All that it goes by is known to everybody (<see cref="Of"/>), so that all see it lie alike.
/// </summary>
/// <param name="HeadingDegrees">The heading that it falls backwards from.</param>
/// <param name="XMetres">How far from where the player is it lies, along x.</param>
/// <param name="ZMetres">The same along z.</param>
/// <param name="WeaponRight">How far to its right the dropped weapon lies; less than nought to its left, and then the other way round.</param>
/// <param name="WeaponBack">How far behind its feet, towards the head.</param>
public readonly record struct FallenBody(double HeadingDegrees, double XMetres, double ZMetres, double WeaponRight, double WeaponBack)
{
    /// <summary>The farthest that a body is moved, in metres.</summary>
    public const double MostMetres = 0.6;

    /// <summary>Where the weapon falls on free ground, in metres.</summary>
    public const double WeaponRightMetres = 0.62;

    /// <summary>See <see cref="WeaponRightMetres"/>.</summary>
    public const double WeaponBackMetres = 0.25;

    // So much farther a body is moved rather than turned by a right angle.
    private const double RightAngleMetres = 0.15;

    private const int TurnDegrees = 10;
    private const int WaysRound = 16;
    private const double StepMetres = 0.04;

    // Between what lies and what is solid, in centimetres: for what a sleeve and a slope add.
    private const double ClearCm = 2;

    // No body reaches farther than this from where the player is, in centimetres.
    private const double ReachesCm = 260;

    // The ground under the two, as "Death01" leaves them with all that they have on: to the right of the feet and behind them, in centimetres, seen from where the player is. Measured on the forms that are drawn, 25 December 2026.
    private static readonly Ground[] Man = [new(-38, 37, -50, 60), new(-34, 26, 60, 90), new(-52, 56, 90, 160), new(43, 61, 160, 176)];
    private static readonly Ground[] Woman = [new(-38, 41, -50, 30), new(-49, 29, 30, 80), new(-77, 15, 80, 140), new(2, 21, 140, 176)];

    // And the weapon's, from its own place at the right.
    private static readonly Ground Weapon = new(-16, 26, -59, 24);

    // Everything that can be done with a body, the least first.
    private static readonly (double Turn, double X, double Z)[] Ways = [.. All().OrderBy(w => Math.Sqrt((w.X * w.X) + (w.Z * w.Z)) + (Math.Abs(w.Turn) / 90 * RightAngleMetres))];

    /// <summary>The body's middle, from where the player is, in metres: as far behind the feet as this.</summary>
    /// <param name="behindMetres">How far that is.</param>
    public (double X, double Z) Middle(double behindMetres)
    {
        var (sin, cos) = Math.SinCos(HeadingDegrees * Math.PI / 180);
        return (XMetres - (behindMetres * sin), ZMetres + (behindMetres * cos));
    }

    /// <summary>How one who went down here lies. On free ground straight back from the way he faced; where something is in the way, turned and moved as little as gets all of the body beside it; and where that cannot be, as little into it as can be.</summary>
    /// <param name="stood">Where the server has the player, and the heading that he went down with.</param>
    /// <param name="number">The player's number, which says who of the two it is.</param>
    /// <param name="solids">All that is solid in the world.</param>
    public static FallenBody Of(State stood, int number, IReadOnlyList<Obstacle> solids)
    {
        ArgumentNullException.ThrowIfNull(solids);
        var heading = stood.HeadingCentiDegrees / 100.0;
        var near = solids.Where(s => new Obstacle(s.MinXCm - (int)ReachesCm, s.MinZCm - (int)ReachesCm, s.MaxXCm + (int)ReachesCm, s.MaxZCm + (int)ReachesCm).Contains(stood.XCm, stood.ZCm)).ToArray();
        var shape = number % 2 == 1 ? Man : Woman;
        var way = near.Length == 0 ? Ways[0] : Least(Ways, w => Into(new Frame(stood, heading + w.Turn, w.X, w.Z), shape, near));
        var lies = new Frame(stood, heading + way.Turn, way.X, way.Z);
        var weapon = Least(WeaponsPlaces, p => lies.Into(p.Right > 0 ? Weapon.By(p.Right, p.Back) : Weapon.Mirrored.By(p.Right, p.Back), near));
        return new FallenBody(heading + way.Turn, way.X, way.Z, weapon.Right, weapon.Back);
    }

    private static (double Right, double Back)[] WeaponsPlaces { get; } =
        [.. from more in new[] { 0, 0.1, 0.2, 0.3 } from side in new[] { WeaponRightMetres, -WeaponRightMetres } select (side, WeaponBackMetres + more)];

    private static IEnumerable<(double Turn, double X, double Z)> All() =>
        from turn in Enumerable.Range(0, 360 / TurnDegrees)
        from away in Enumerable.Range(0, 1 + (int)Math.Round(MostMetres / StepMetres))
        from round in Enumerable.Range(0, away == 0 ? 1 : WaysRound)
        let way = 2 * Math.PI * round / WaysRound
        select (Math.IEEERemainder(turn * TurnDegrees, 360), away * StepMetres * Math.Round(Math.Sin(way), 9), away * StepMetres * Math.Round(Math.Cos(way), 9));

    // The first that is not in anything, or the one that is the least so.
    private static T Least<T>(IReadOnlyList<T> ways, Func<T, double> into)
    {
        var (best, least) = (ways[0], double.PositiveInfinity);
        foreach (var way in ways)
        {
            if (into(way) is var deep && deep < least)
            {
                (best, least) = (way, deep);
            }

            if (least <= 0)
            {
                break;
            }
        }

        return best;
    }

    private static double Into(in Frame frame, Ground[] shape, Obstacle[] near)
    {
        // It is not moved through something to its other side.
        var deep = frame.IsBeyond(near) ? ReachesCm : 0;
        foreach (var part in shape)
        {
            deep += frame.Into(part, near);
        }

        return deep;
    }

    /// <summary>A rectangle under a body, in centimetres to the right of its feet and behind them.</summary>
    private readonly record struct Ground(double Left, double Right, double Front, double Back)
    {
        public Ground Mirrored => new(-Right, -Left, Front, Back);

        public Ground By(double rightMetres, double backMetres) =>
            new(Left + (100 * rightMetres), Right + (100 * rightMetres), Front + (100 * backMetres), Back + (100 * backMetres));
    }

    /// <summary>A body that lies somewhere: its feet, in centimetres, and which way is its right and its back.</summary>
    private readonly struct Frame
    {
        private readonly State stood;
        private readonly double x;
        private readonly double z;
        private readonly double sin;
        private readonly double cos;

        public Frame(State stood, double headingDegrees, double xMetres, double zMetres)
        {
            (this.stood, x, z) = (stood, stood.XCm + (100 * xMetres), stood.ZCm + (100 * zMetres));
            (sin, cos) = Math.SinCos(headingDegrees * Math.PI / 180);
        }

        /// <summary>Whether something is between where the player is and the moved body.</summary>
        public bool IsBeyond(Obstacle[] near)
        {
            foreach (var solid in near)
            {
                if (solid.Crossed(stood.XCm, stood.ZCm, x, z) is not null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>How deep a part of it is in what is solid, in centimetres; all of them together.</summary>
        public double Into(in Ground part, Obstacle[] near)
        {
            var (right, back) = ((part.Left + part.Right) / 2, (part.Front + part.Back) / 2);
            var (halfRight, halfBack) = (((part.Right - part.Left) / 2) + ClearCm, ((part.Back - part.Front) / 2) + ClearCm);
            var (atX, atZ) = (x + (right * cos) - (back * sin), z + (right * sin) + (back * cos));
            var deep = 0.0;
            foreach (var solid in near)
            {
                var (halfX, halfZ) = ((solid.MaxXCm - solid.MinXCm) / 2.0, (solid.MaxZCm - solid.MinZCm) / 2.0);
                var (offX, offZ) = (atX - ((solid.MinXCm + solid.MaxXCm) / 2.0), atZ - ((solid.MinZCm + solid.MaxZCm) / 2.0));
                var (absSin, absCos) = (Math.Abs(sin), Math.Abs(cos));
                // They are apart if they are so along one of their four sides; else the least of them is how deep it is in.
                var least = Math.Min(
                    Math.Min(halfX + (halfRight * absCos) + (halfBack * absSin) - Math.Abs(offX), halfZ + (halfRight * absSin) + (halfBack * absCos) - Math.Abs(offZ)),
                    Math.Min(
                        halfRight + (halfX * absCos) + (halfZ * absSin) - Math.Abs((offX * cos) + (offZ * sin)),
                        halfBack + (halfX * absSin) + (halfZ * absCos) - Math.Abs((offZ * cos) - (offX * sin))));
                deep += Math.Max(0, least);
            }

            return deep;
        }
    }
}
