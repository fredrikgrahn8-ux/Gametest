using System.Numerics;
using Gametest.Logic;
using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <summary>
/// The sheath that a pistol hangs in at the right thigh, and where the hand, the muzzle and the strap are on the two. It is one stiff trough, open above and behind: behind, the pistol is drawn straight out; above, its sights stand
/// free, so that one sheath holds all of them. Over the barrel its walls are bent in toward each other, and keep what is in it from falling out at a run. A plate lies against the one who wears it, with a strap up to the belt and one round
/// the thigh.
/// </summary>
/// <remarks>
/// All is in the weapon's own coordinates as it lies there: x ahead along the bore, y up and z to the right, which is out from the right thigh, from the receiver's rear. In millimetres here, and in metres in what is given. It is made
/// for the usual size; a pistol of another has no sheath yet.
/// </remarks>
public sealed class SidearmForm
{
    /// <summary>The most triangles that the sheath may have.</summary>
    public const int MostSheathTriangles = 250;

    /// <summary>The body of the sheath that is the strap up to the belt. It is one of its own, so that it can go with the hips, which the thigh swings under, or be left out.</summary>
    public const string BeltStrap = "belt strap";

    // From just ahead of the guard to past the muzzle; where the walls begin to be bent in, and are; and how thick they are.
    private const double Mouth = 131;
    private const double End = 227;
    private const double Bends = 165;
    private const double Bent = 172;
    private const double Thick = 3;

    // From the bore to the inside of the walls and of the floor: the widest that goes in here is 20, a brake's bolts.
    private const double Inside = 20.8;
    private const double InsideAtMouth = 21.8;

    // The plate against the thigh: its inner face, and where the strap round that is fastened to it.
    private const double Inner = -27;
    private const double StrapX = 184;

    private static readonly Vec Ahead = new(1, 0, 0);
    private static readonly Vec Outward = new(0, 0, 1);

    // What is on its right side, whose way to the right is ahead.
    private static readonly Side Right = new(new Vec(0, 0, 0), Ahead, Up);

    // The pistols that are about: whoever has an even number has the first.
    private static readonly string[] Abroad = ["pistol", "pistol mended"];

    private SidearmForm(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        GripAt = Metres(new Vec(m.Measures.GripHand.X, m.Measures.GripHand.Y, 0));
        GripDown = new Vector3((float)-sin, (float)-cos, 0);
        Muzzle = Metres(new Vec(m.Muzzle, 0, 0));
    }

    /// <summary>Where the palm is: in the middle of the grip.</summary>
    public Vector3 GripAt { get; }

    /// <summary>The way down along the grip, of length 1.</summary>
    public Vector3 GripDown { get; }

    /// <summary>The middle of the foremost face, where the shot comes out.</summary>
    public Vector3 Muzzle { get; }

    /// <summary>Where the pistol goes in and out: the middle of the floor's rear edge.</summary>
    public Vector3 SheathMouth { get; } = Metres(new Vec(Mouth, -InsideAtMouth - Thick / 2, 0));

    /// <summary>The middle of what lies against the one who wears it.</summary>
    public Vector3 StrapAt { get; } = Metres(new Vec(StrapX - 6, 0, Inner));

    /// <summary>The sheath's bodies: the same for every pistol. All but <see cref="BeltStrap"/> are stiff on the thigh.</summary>
    public IReadOnlyList<ThingPart> Sheath { get; } =
    [
        new("sheath", CarbineShapes.Join([Trough(), Plate(new Side(new Vec(End - 6, 0, 0), Outward * -1, Up), 0, 3, 0, Rectangle(-Inside - 1, Inside + 1, -Inside - 1, -7)), Plate(Right, Inner, -Inside - 1, 0, Lying)]), ThingTreatment.DarkSteel),
        new("straps", CarbineShapes.Join([RoundTheThigh(1), RoundTheThigh(-1)]), ThingTreatment.Rubber),
        new(BeltStrap, ToTheBelt(), ThingTreatment.Rubber),
        // It is drawn tight on whatever barrel is in it.
        new("sheath screw", Bolt(Right.Moved(0, 0, Inside + Thick), StrapX + 16, -4, 5.5, 2.2, square: false), ThingTreatment.Galvanised),
        new("buckle", Bar(new Vec(StrapX - 22, 47, -32.5), new Vec(StrapX + 22, 47, -32.5), new Vec(0, 0.3, 1), 15, 7), ThingTreatment.DarkSteel),
    ];

    /// <summary>Where the pistol's going in and out, and what the leg goes by, wear it.</summary>
    public IReadOnlyList<WearPlace> WearPlaces { get; } =
    [
        ThingWear.Slide("sheath", new Vec(Mouth + 2, -InsideAtMouth, -14), new Vec(Mouth + 2, -InsideAtMouth, 14), 16, 1, Ahead),
        ThingWear.Slide("sheath", new Vec(Mouth + 3, -4, Inside + 1), new Vec(Bends, 2, Inside), 12, 0.8, Ahead),
        ThingWear.Knock("sheath", new Vec(Mouth, -12, InsideAtMouth + Thick), new Vec(Mouth, 2, InsideAtMouth + Thick), 12, 0.8),
        ThingWear.Knock("sheath", new Vec(End, -Inside - Thick, -14), new Vec(End, -Inside - Thick, 14), 14, 1),
        ThingWear.Knock("sheath", new Vec(Bent, 20, Inside + Thick), new Vec(End, 20, Inside + Thick), 11, 0.8),
        ThingWear.Scuff("sheath", new Vec(Mouth + 20, -6, Inside + Thick), new Vec(End - 12, -6, Inside + Thick), 20, 0.7),
        ThingWear.Dirt("sheath", new Vec(End - 8, -Inside, -12), new Vec(End - 8, -Inside, 12), 16, 0.8),
        ThingWear.Dirt("straps", new Vec(StrapX, 40, -29), new Vec(StrapX, 58, -44), 20, 0.5),
        ThingWear.Touch("buckle", new Vec(StrapX - 16, 47, -29), new Vec(StrapX + 16, 47, -29), 12, 0.8),
    ];

    // The plate's outline, seen from the right: its upper corners are cut off where they would else dig into the thigh as it is lifted.
    private static (double U, double V)[] Lying => [(144, -33), (218, -33), (218, 24), (209, 33), (153, 33), (144, 24)];

    /// <summary>The sheath and the places of a pistol.</summary>
    /// <param name="mix">What the pistol is made of.</param>
    /// <param name="recipe">Its size, as the bench asks for it.</param>
    /// <exception cref="ArgumentException">It is no weapon that is held in one hand.</exception>
    public static SidearmForm Of(CarbineMix mix, CarbineRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(mix);
        ArgumentNullException.ThrowIfNull(recipe);
        return mix.Frame.Handling.IsOneHanded
            ? new SidearmForm(mix.Frame.Layout(mix.Frame.Range.As(recipe)))
            : throw new ArgumentException($"There is no sheath for the {mix.Frame.Name}, which is held in both hands.", nameof(mix));
    }

    /// <summary>The name of the pistol that somebody has: it follows from the number alone, and is never sent.</summary>
    public static string NameFor(int person) => Abroad[person & 1];

    /// <summary>
    /// Floor and walls in one piece. The outer wall begins low, so that the pistol is seen and the hand finds it, and the inner one higher, so that no cloth comes in; ahead of the sights both go up over the barrel and are bent in, and leave a
    /// gap between them.
    /// </summary>
    private static Mesh Trough()
    {
        const double over = 18.6;
        const double gap = 7.5;
        // From in front and back, each from the left edge down, across and up, and back again on the inside.
        (double Z, double Y)[] Section(double inside, (double Top, double In) left, (double Top, double In) right)
        {
            var outside = inside + Thick;
            return
            [
                (-outside, left.Top), (-outside, 4 - outside), (4 - outside, -outside), (outside - 4, -outside), (outside, 4 - outside), (outside, right.Top),
                (right.In, right.Top + 2.4), (right.In, right.Top - 0.4), (inside, right.Top - 1.4), (inside, -inside), (-inside, -inside), (-inside, left.Top - 1.4), (left.In, left.Top - 0.4), (left.In, left.Top + 2.4),
            ];
        }

        // Where a wall is not bent in, its edge is a little thicker than the rest.
        const double edge = Inside - 1;
        var bent = Section(Inside, (over + 1.4, -gap), (over + 1.4, gap));
        (double X, (double Z, double Y)[] Of)[] sections =
        [
            (End, bent), (Bent, bent), (Bends, Section(Inside, (15, -edge), (12, edge))), (Mouth, Section(InsideAtMouth, (12, -edge - 1), (3, edge + 1))),
        ];
        return Tube(bent, [.. sections.Select(s => s.Of.Select(p => new Vec(s.X, p.Y, p.Z)).ToArray())]);
    }

    /// <summary>A strap up behind the pistol and in toward the belt: so high up that a glove round the grip does not come to it, and so flat that the widest sight goes by.</summary>
    private static Mesh ToTheBelt()
    {
        Vec[] Across(double x, double z, double thick) => [new(x, 15, z), new(x, 39, z), new(x, 39, z + thick), new(x, 15, z + thick)];
        return Tube(Across(152, Inner + 0.4, 2), Across(-10, Inner + 0.4, 2), Across(-62, Inner - 44, 2));
    }

    /// <summary>The end of the strap round the thigh, before it or behind it: in along the leg until the cloth hides it.</summary>
    private static Mesh RoundTheThigh(int before)
    {
        Vec[] Across(double y, double z, double lean)
        {
            var (from, thick) = (new Vec(0, before * y, z), new Vec(0, before * 2.4 * lean, 2.4 * (1 - lean)));
            return [from + Ahead * (StrapX - 17), from + Ahead * (StrapX + 17), from + Ahead * (StrapX + 17) + thick, from + Ahead * (StrapX - 17) + thick];
        }

        return Tube(Across(28, Inner + 0.7, 0), Across(50, Inner - 9, 0.35), Across(72, Inner - 42, 0.8));
    }
}
