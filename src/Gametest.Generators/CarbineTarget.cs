using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>What a part of the detailed carbine is made of, as it looks.</summary>
public enum TargetSurface
{
    /// <summary>Bare or blued steel.</summary>
    Steel,

    /// <summary>Metal with a coat of matt paint.</summary>
    Painted,

    /// <summary>Hard plastic.</summary>
    Polymer,

    /// <summary>Soft rubber.</summary>
    Rubber,

    /// <summary>A lens.</summary>
    Glass,
}

/// <summary>One part of the detailed carbine: closed, but possibly of several closed pieces, such as a rail and its teeth.</summary>
public sealed record TargetPart(string Name, Mesh Mesh, TargetSurface Surface);

/// <summary>
/// The detailed carbine: the trial of how far the generators reach. It is built from the same recipe and the same
/// frozen measures as <see cref="CarbineForm"/>, in the same coordinates: the origin is the rear face of the receiver on
/// the bore axis, x runs forward, y up and z to the carbine's right. The parts are not welded; they run into each other
/// where they meet.
/// </summary>
/// <remarks>
/// The form is worked out in doubles and in millimetres, and rounded to metres in floats only when a mesh is made. The
/// parts are in one file for each of the blueprint's slots.
/// </remarks>
public static partial class CarbineTarget
{
    /// <summary>Builds the parts, slot by slot: receiver, mechanism, barrel, stock, grip and magazine, sight.</summary>
    public static IReadOnlyList<TargetPart> Build(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        return
        [
            .. Receiver(m),
            .. Mechanism(m),
            .. Barrel(m),
            .. Stock(m),
            .. GripAndMagazine(m),
            .. Sight(m),
        ];
    }

    /// <summary>The recipe's numbers and the places the slots share, in millimetres.</summary>
    private sealed class Layout(CarbineRecipe r)
    {
        /// <summary>The receiver's length: its front face is here.</summary>
        public double Receiver { get; } = r.ReceiverMm;

        /// <summary>The barrel's length, and the muzzle at the end of it.</summary>
        public double Barrel { get; } = r.BarrelMm;

        public double Muzzle => Receiver + Barrel;

        public double BarrelRadius { get; } = r.BarrelDiameterTenthMm / 20.0;

        public double Height { get; } = r.ReceiverHeightMm;

        /// <summary>The receiver's top; its underside is as far below the bore.</summary>
        public double Top => Height / 2;

        public double Stock { get; } = r.StockMm;

        /// <summary>The front of the butt pad, where what the stock is made of ends.</summary>
        public double Butt => -Stock + 16;

        public double Magazine { get; } = r.MagazineMm;

        /// <summary>The height of the sight's axis: the sight line's.</summary>
        public double SightAxis => Top + r.SightHeightMm;

        /// <summary>The seam between the receiver's halves.</summary>
        public double Seam => -0.2 * Height;

        /// <summary>The receiver's shoulders, over which the spine is raised.</summary>
        public double Shoulder => Top - 11;

        /// <summary>The upper and lower edge of the ejection port, and of the tier of the receiver that it is in.</summary>
        public double PortTop => 0.14 * Height;

        public double PortBottom => -0.11 * Height;

        /// <summary>The top of the rail on the receiver.</summary>
        public double RailTop => Top + 5.5;

        /// <summary>Where the grip's axis meets the receiver's underside, as in the frozen measures.</summary>
        public double GripX => 0.25 * Receiver;

        /// <summary>The grip's lean as the sine and cosine of its angle.</summary>
        public (double Sin, double Cos) Lean { get; } = Math.SinCos(r.GripAngleTenthDeg / 10.0 * Math.PI / 180);

        /// <summary>The middle of the magazine where it leaves the receiver.</summary>
        public double MagazineX => 0.7 * Receiver + 10;

        /// <summary>Half the magazine well's length, fore and aft of the magazine's middle.</summary>
        public const double WellHalfLength = 38.7;

        /// <summary>Half the width of the receiver's lower half.</summary>
        public const double LowerHalf = 18.5;

        /// <summary>The trigger's place: a finger's breadth ahead of the grip.</summary>
        public double TriggerX => GripX + 45;

        /// <summary>The ends of the ejection port, over the magazine.</summary>
        public double PortBack => MagazineX - 30;

        public double PortFront => MagazineX + 28;

        /// <summary>The handguard's ends. It reaches back over the receiver's front, so that no barrel shows between them.</summary>
        public double GuardBack => Receiver - 3;

        public double GuardFront => Receiver + 0.58 * Barrel;

        /// <summary>From the bore to the inside of the handguard, under and over the barrel.</summary>
        public double Slot => BarrelRadius + 3;

        /// <summary>The spine's top at the handguard's front: lower than on the receiver, but thick enough over the barrel.</summary>
        public double SpineFront => Math.Max(Top - 5, Slot + 8);

        /// <summary>
        /// The handguard's underside at x. It passes the support hand's point, and rises to the front just so much that
        /// the handguard is an eighth less high there than at the receiver.
        /// </summary>
        public double GuardUnderside(double x)
        {
            const double narrowing = 7 / 8.0;
            var hold = Receiver + 0.3 * Barrel;
            var deep = BarrelRadius + 20;
            var rise = (SpineFront + deep - narrowing * (Top + deep)) / (GuardFront - hold + narrowing * (hold - GuardBack));
            return rise * (x - hold) - deep;
        }
    }
}
