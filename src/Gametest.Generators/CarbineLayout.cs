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

    // The barrel that is bare ahead of a usual handguard, in millimetres: the longest handguard and the longest muzzle both have room on it, and between them the barrel narrows.
    private const double LeastBare = 117;

    /// <summary>Refuses what leaves too little of a barrel bare, or so little steel round the bore that no muzzle holds.</summary>
    /// <exception cref="ArgumentOutOfRangeException">It does; the message tells what is asked.</exception>
    internal WeaponReach Checked(WeaponSize size)
    {
        var bare = (1 - Guard) * size.BarrelMm;
        if (!(Hold > 0 && Hold < Guard && bare >= LeastBare))
        {
            throw new ArgumentOutOfRangeException(
                nameof(size), size, $"A usual handguard leaves at least {LeastBare} mm of the barrel bare, and the hand holds on it: not {bare:F0} mm of {size.BarrelMm}, held at {Hold}.");
        }

        var muzzle = size.BarrelDiameterTenthMm / 20.0 - Narrows;
        return Narrows >= 0 && muzzle >= 8
            ? this
            : throw new ArgumentOutOfRangeException(nameof(size), size, $"A barrel narrows to a radius of at least 8 mm at the muzzle, not {muzzle:F1}.");
    }
}

/// <summary>
/// A weapon's numbers and the places that the parts share, in millimetres, in the coordinates of <see cref="CarbineTarget"/>.
/// It is all that a part is built from. What a part must fit is in <see cref="CarbineJoint"/>. It is made for a carbine's recipe, or by any
/// other <see cref="WeaponFrame"/> for a size.
/// </summary>
public sealed class CarbineLayout
{
    private readonly bool isLong;
    private readonly WeaponReach reach;
    private readonly double sightHeight;

    /// <summary>The layout of a size: where it is held and aimed, how its front is shared out, and where the frame's bodies are that a feed and a grip meet.</summary>
    /// <param name="size">The size.</param>
    /// <param name="measures">Where it is held and aimed.</param>
    /// <param name="reach">How its front is shared out; null for a frame that has no handguard, and so no stock either.</param>
    /// <param name="places">Where the frame's bodies are.</param>
    /// <exception cref="ArgumentOutOfRangeException">The parts and the joints are not made for it: see the remarks on <see cref="WeaponFrame"/>.</exception>
    public CarbineLayout(WeaponSize size, CarbineMeasures measures, WeaponReach? reach, Func<CarbineLayout, WeaponPlaces> places)
    {
        ArgumentNullException.ThrowIfNull(size);
        ArgumentNullException.ThrowIfNull(measures);
        ArgumentNullException.ThrowIfNull(places);
        isLong = reach is not null;
        var r = size.Checked(isLong);
        // Where no hand holds round the barrel no more of it has to be bare than the muzzle's joint takes, and that the size has been asked about.
        this.reach = reach?.Checked(r) ?? default;
        // Without a stock the butt is the receiver's rear, and the other hand, if there is one, goes where the first is.
        Measures = isLong ? measures : measures with { Butt = new Point2(0, 0), SupportHand = measures.GripHand };
        Receiver = r.ReceiverMm;
        Barrel = r.BarrelMm;
        BarrelRadius = r.BarrelDiameterTenthMm / 20.0;
        Height = r.ReceiverHeightMm;
        Stock = r.StockMm;
        Magazine = r.MagazineMm;
        sightHeight = r.SightHeightMm;
        Lean = Math.SinCos(r.GripAngleTenthDeg / 10.0 * Math.PI / 180);
        // Last, for they are told from the rest.
        Places = places(this);
    }

    /// <summary>The carbine's layout for a recipe.</summary>
    public CarbineLayout(CarbineRecipe recipe)
        : this(WeaponSize.Of(recipe), CarbineMeasures.Of(recipe), WeaponReach.Carbine, CarbineTarget.Places)
    {
    }

    /// <summary>Half the receiver's width at its widest, the upper half's sides.</summary>
    public const double ReceiverHalf = 21;

    /// <summary>How far the bands that hold the carbine's halves together stand out from them.</summary>
    public const double BandProud = 2.4;

    /// <summary>Where the hands, the butt and the sight line are; for the carbine these are its frozen measures.</summary>
    public CarbineMeasures Measures { get; }

    /// <summary>Whether there is such a slot: what has no handguard has no stock either, and all the others are always there.</summary>
    public bool Has(CarbineSlot slot) => isLong || slot is not (CarbineSlot.Stock or CarbineSlot.Handguard);

    /// <summary>Where the frame's own bodies are, for the feed and the grip that go on them.</summary>
    public WeaponPlaces Places { get; }

    /// <summary>The receiver's length: its front face is here.</summary>
    public double Receiver { get; }

    /// <summary>The barrel's length.</summary>
    public double Barrel { get; }

    /// <summary>The muzzle, the carbine's foremost point: the end of the device on the barrel, not of the barrel itself.</summary>
    public double Muzzle => Receiver + Barrel;

    /// <summary>The barrel's outer radius where it comes out of the handguard.</summary>
    public double BarrelRadius { get; }

    /// <summary>Its outer radius where the muzzle's part goes round it: the same, unless it narrows to the front.</summary>
    public double MuzzleRadius => BarrelRadius - reach.Narrows;

    /// <summary>Its outer radius at x, from the handguard's end on. It narrows evenly between the longest handguard and the longest muzzle.</summary>
    public double BarrelRadiusAt(double x) => reach.Narrows == 0 ? BarrelRadius : BarrelRadius - reach.Narrows * Math.Clamp((x - NarrowsFrom) / (NarrowsTo - NarrowsFrom), 0, 1);

    /// <summary>Where the barrel begins to narrow, if it does.</summary>
    public double NarrowsFrom => GuardFront + 45;

    /// <summary>Where it has narrowed.</summary>
    public double NarrowsTo => Muzzle - 64;

    /// <summary>The receiver's height.</summary>
    public double Height { get; }

    /// <summary>The receiver's top; its underside is as far below the bore.</summary>
    public double Top => Height / 2;

    /// <summary>The stock's length: the butt is so far behind the receiver.</summary>
    public double Stock { get; }

    /// <summary>Where the cheek lies: so far behind the receiver, on top of the stock.</summary>
    public double CheekX => Only(CarbineSlot.Stock, -0.7 * Stock);

    /// <summary>The front of a butt pad of usual thickness.</summary>
    public double Butt => Only(CarbineSlot.Stock, -Stock + 16);

    /// <summary>The magazine's length.</summary>
    public double Magazine { get; }

    /// <summary>The height of the sight's axis: the sight line's.</summary>
    public double SightAxis => Top + sightHeight;

    /// <summary>The seam between the receiver's halves.</summary>
    public double Seam => -0.2 * Height;

    /// <summary>The top of the rail on the receiver.</summary>
    public double RailTop => Top + 5.5;

    /// <summary>The grip's lean as the sine and cosine of its angle.</summary>
    public (double Sin, double Cos) Lean { get; }

    /// <summary>A point on the grip's axis so far down from the receiver's underside, and so far ahead of that axis, square to it.</summary>
    internal (double X, double Y) OnGrip(double down, double ahead = 0) => (Places.GripX - down * Lean.Sin + ahead * Lean.Cos, -Top - down * Lean.Cos - ahead * Lean.Sin);

    /// <summary>The rear of the band on the receiver's front. It reaches back over the receiver, so that no barrel shows between them.</summary>
    public double GuardBack => Only(CarbineSlot.Handguard, Receiver - 3);

    /// <summary>The front of a handguard of usual length.</summary>
    public double GuardFront => Only(CarbineSlot.Handguard, Receiver + reach.Guard * Barrel);

    /// <summary>From the bore to the inside of what is under and over the barrel.</summary>
    public double BarrelClear => BarrelRadius + 3;

    /// <summary>The spine's top at the handguard's front: lower than on the receiver, but thick enough over the barrel.</summary>
    public double SpineFront => Only(CarbineSlot.Handguard, Math.Max(Top - 5, BarrelClear + 8));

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

    /// <summary>A place on a slot's part: whoever asks for it where there is no such slot is told so, and gets no number.</summary>
    /// <exception cref="InvalidOperationException">There is none.</exception>
    private double Only(CarbineSlot slot, double place) => Has(slot) ? place : throw new InvalidOperationException($"There is no {WeaponFrame.Word(slot)} on this weapon, and so nowhere on it.");
}
