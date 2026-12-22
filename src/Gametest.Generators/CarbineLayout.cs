using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>
/// How a frame's front is shared out, as parts of the barrel's length ahead of the receiver.
/// </summary>
/// <param name="Hold">Where the support hand holds.</param>
/// <param name="Guard">How long a handguard of usual length is.</param>
/// <param name="Narrows">How much smaller the barrel's radius is at the muzzle than where the handguard ends, in millimetres.</param>
public readonly record struct WeaponReach(double Hold, double Guard, double Narrows)
{
    /// <summary>The carbine's.</summary>
    public static WeaponReach Carbine { get; } = new(0.3, 0.58, 0);
}

/// <summary>
/// A weapon's numbers and the places that the parts share, in millimetres, in the coordinates of <see cref="CarbineTarget"/>.
/// It is all that a part is built from. What a part must fit is in <see cref="CarbineJoint"/>. It is made for a carbine's recipe, or by any
/// other <see cref="WeaponFrame"/> for a size.
/// </summary>
public sealed class CarbineLayout(WeaponSize r, CarbineMeasures measures, WeaponReach reach)
{
    /// <summary>The carbine's layout for a recipe.</summary>
    public CarbineLayout(CarbineRecipe recipe)
        : this(WeaponSize.Of(recipe), CarbineMeasures.Of(recipe), WeaponReach.Carbine)
    {
    }

    /// <summary>Half the receiver's width at its widest, the upper half's sides.</summary>
    public const double ReceiverHalf = 21;

    /// <summary>How far the bands that hold the carbine's halves together stand out from them.</summary>
    public const double BandProud = 2.4;

    /// <summary>Half the magazine well's length, fore and aft of the magazine's middle.</summary>
    public const double WellHalfLength = 38.7;

    /// <summary>Half the width of the receiver's lower half.</summary>
    public const double LowerHalf = 18.5;

    /// <summary>Where the hands, the butt and the sight line are; for the carbine these are its frozen measures.</summary>
    public CarbineMeasures Measures { get; } = measures;

    /// <summary>The receiver's length: its front face is here.</summary>
    public double Receiver { get; } = r.ReceiverMm;

    /// <summary>The barrel's length.</summary>
    public double Barrel { get; } = r.BarrelMm;

    /// <summary>The muzzle, the carbine's foremost point: the end of the device on the barrel, not of the barrel itself.</summary>
    public double Muzzle => Receiver + Barrel;

    /// <summary>The barrel's outer radius where it comes out of the handguard.</summary>
    public double BarrelRadius { get; } = r.BarrelDiameterTenthMm / 20.0;

    /// <summary>Its outer radius where the muzzle's part goes round it: the same, unless it narrows to the front.</summary>
    public double MuzzleRadius => BarrelRadius - reach.Narrows;

    /// <summary>Its outer radius at x, from the handguard's end on. It narrows evenly between the longest handguard and the longest muzzle.</summary>
    public double BarrelRadiusAt(double x) => BarrelRadius - reach.Narrows * Math.Clamp((x - NarrowsFrom) / (NarrowsTo - NarrowsFrom), 0, 1);

    /// <summary>Where the barrel begins to narrow, if it does.</summary>
    public double NarrowsFrom => GuardFront + 45;

    /// <summary>Where it has narrowed.</summary>
    public double NarrowsTo => Muzzle - 64;

    /// <summary>The receiver's height.</summary>
    public double Height { get; } = r.ReceiverHeightMm;

    /// <summary>The receiver's top; its underside is as far below the bore.</summary>
    public double Top => Height / 2;

    /// <summary>The stock's length: the butt is so far behind the receiver.</summary>
    public double Stock { get; } = r.StockMm;

    /// <summary>Where the cheek lies: so far behind the receiver, on top of the stock.</summary>
    public double CheekX => -0.7 * Stock;

    /// <summary>The front of a butt pad of usual thickness.</summary>
    public double Butt => -Stock + 16;

    /// <summary>The magazine's length.</summary>
    public double Magazine { get; } = r.MagazineMm;

    /// <summary>The height of the sight's axis: the sight line's.</summary>
    public double SightAxis => Top + r.SightHeightMm;

    /// <summary>The seam between the receiver's halves.</summary>
    public double Seam => -0.2 * Height;

    /// <summary>The receiver's shoulders, over which the spine is raised.</summary>
    public double Shoulder => Top - 11;

    /// <summary>The upper edge of the ejection port, and of the tier of the receiver that it is in.</summary>
    public double PortTop => 0.14 * Height;

    /// <summary>The lower edge of the same.</summary>
    public double PortBottom => -0.11 * Height;

    /// <summary>The top of the rail on the receiver.</summary>
    public double RailTop => Top + 5.5;

    /// <summary>Where the grip's axis meets the receiver's underside, as in the frozen measures.</summary>
    public double GripX => 0.25 * Receiver;

    /// <summary>The grip's lean as the sine and cosine of its angle.</summary>
    public (double Sin, double Cos) Lean { get; } = Math.SinCos(r.GripAngleTenthDeg / 10.0 * Math.PI / 180);

    /// <summary>The middle of the magazine where it leaves the receiver.</summary>
    public double MagazineX => 0.7 * Receiver + 10;

    /// <summary>The trigger's place: a finger's breadth ahead of the grip.</summary>
    public double TriggerX => GripX + 45;

    /// <summary>The rear end of the ejection port, over the magazine.</summary>
    public double PortBack => MagazineX - 30;

    /// <summary>Its front end.</summary>
    public double PortFront => MagazineX + 28;

    /// <summary>The rear of the band on the receiver's front. It reaches back over the receiver, so that no barrel shows between them.</summary>
    public double GuardBack => Receiver - 3;

    /// <summary>The front of a handguard of usual length.</summary>
    public double GuardFront => Receiver + reach.Guard * Barrel;

    /// <summary>From the bore to the inside of what is under and over the barrel.</summary>
    public double BarrelClear => BarrelRadius + 3;

    /// <summary>The spine's top at the handguard's front: lower than on the receiver, but thick enough over the barrel.</summary>
    public double SpineFront => Math.Max(Top - 5, BarrelClear + 8);

    /// <summary>
    /// The usual underside of a handguard at x. It passes the support hand's point, and rises to the front just so much
    /// that the handguard is an eighth less high there than at the receiver.
    /// </summary>
    public double GuardUnderside(double x)
    {
        const double narrowing = 7 / 8.0;
        var hold = Receiver + reach.Hold * Barrel;
        var deep = BarrelRadius + 20;
        var rise = (SpineFront + deep - narrowing * (Top + deep)) / (GuardFront - hold + narrowing * (hold - GuardBack));
        return rise * (x - hold) - deep;
    }

    /// <summary>Half the usual width of a handguard at x, narrower to the front.</summary>
    public double GuardHalf(double x) => 23.5 - 3 * (x - GuardBack) / (GuardFront - GuardBack);

    /// <summary>The spine's top at x over the barrel, where a handguard lengthens it all the way.</summary>
    public double SpineTop(double x) => Top + (SpineFront - Top) * (x - GuardBack) / (GuardFront - GuardBack);

    /// <summary>
    /// The middle of the magazine so far down from the receiver, and its lean there as the sine and cosine: the middle line
    /// is an arc, whose lean grows evenly with the way down.
    /// </summary>
    public (double X, double Y, double Sin, double Cos) MagazineMiddle(double down)
    {
        // The lean at the receiver, and how much more it leans at its foot, whatever its length.
        const double lean = 3 * Math.PI / 180;
        const double more = 5 * Math.PI / 180;
        var bend = more / Magazine;
        var (sin, cos) = Math.SinCos(lean + bend * down);
        var (sin0, cos0) = Math.SinCos(lean);
        return (MagazineX + (cos0 - cos) / bend, -Top - (sin - sin0) / bend, sin, cos);
    }
}
