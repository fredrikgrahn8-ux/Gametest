using Gametest.Logic.Things;
using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <summary>
/// What is carried by hand and lies on the ground until somebody takes it: the cutting torch, the breaching tool, and the two that hold charge. Each lies in the box that its recipe in the rules gives it
/// (<see cref="GearThings"/>, <see cref="CellThings"/>), reaches its ends and touches the ground. What else there is, is a crate (<see cref="CrateForm"/>).
/// </summary>
/// <remarks>The origin is the middle of the ground under it; x runs along its width, y up and z along its depth. In millimetres here, and in metres in the meshes.</remarks>
public static class GearForm
{
    /// <summary>The most triangles that any of them may have.</summary>
    public const int MostTriangles = 2400;

    private static readonly Vec East = new(1, 0, 0);
    private static readonly Vec North = new(0, 0, 1);

    /// <summary>Builds the bodies of a thing by its recipe: one of the four, or a crate.</summary>
    public static IReadOnlyList<ThingPart> Build(CrateRecipe recipe) => CellThings.KindOf(recipe) switch
    {
        ThingKind.Torch => Torch(),
        ThingKind.Tool => Breacher(),
        ThingKind.Pack => Pack(),
        ThingKind.Cassette => Cassette(),
        _ => CrateForm.Build(recipe),
    };

    /// <summary>Where use and weather wear it.</summary>
    public static IReadOnlyList<WearPlace> WearPlaces(CrateRecipe recipe) => CellThings.KindOf(recipe) switch
    {
        ThingKind.Torch => [ThingWear.Touch("grip", new Vec(-40, 95, 0), new Vec(-190, 70, 0), 40, 0.9), ThingWear.Knock("nozzle", new Vec(200, 60, 0), new Vec(250, 60, 0), 40, 0.8)],
        ThingKind.Tool => [ThingWear.Touch("handle", new Vec(-120, 130, 0), new Vec(60, 130, 0), 34, 0.9), ThingWear.Knock("claws", new Vec(130, 40, -40), new Vec(200, 40, 40), 50, 0.8)],
        ThingKind.Pack => [ThingWear.Touch("handle", new Vec(-60, 140, 0), new Vec(60, 140, 0), 30, 0.9)],
        ThingKind.Cassette => [ThingWear.Touch("handle", new Vec(-90, 190, 0), new Vec(90, 190, 0), 30, 0.9)],
        _ => CrateForm.WearPlaces(recipe),
    };

    /// <summary>A gas torch for steel: a bottle that lies on the ground in its cradle, a grip over it with a guarded lever, and a long neck with a copper nozzle turned down at its end.</summary>
    private static ThingPart[] Torch() =>
    [
        new("bottle", Round(new Vec(-250, 56, 34), East, 14, (0, 22), (14, 44), (40, 54), (234, 54), (260, 42), (270, 20)), ThingTreatment.PaintedCasing),
        new("cradle", CarbineShapes.Join(
            [
                Bar(new Vec(-180, 9, -100), new Vec(-180, 9, 100), Up, 34, 18, 3), Bar(new Vec(-46, 9, -100), new Vec(-46, 9, 100), Up, 34, 18, 3),
                Bar(new Vec(-180, 16, -76), new Vec(-180, 118, -76), East, 26, 14), Bar(new Vec(-46, 16, -76), new Vec(-46, 118, -76), East, 26, 14),
            ]), ThingTreatment.PaintedFrame),
        new("straps", CarbineShapes.Join([Hoop(-180, 34, 56, 53, 60, 18), Hoop(-46, 34, 56, 53, 60, 18)]), ThingTreatment.Galvanised),
        new("grip", Round(new Vec(-206, 118, -76), East, 10, (0, 14), (6, 19), (196, 19), (204, 14)), ThingTreatment.Rubber),
        new("valve body", CarbineShapes.Join(
            [
                Round(new Vec(-4, 118, -76), East, 10, (0, 24), (58, 24), (70, 15)),
                Round(new Vec(26, 118, -76), Up, 8, (0, 12), (22, 12), (24, 19), (32, 17)),
            ]), ThingTreatment.CastMetal),
        new("lever", CarbineShapes.Join([Bar(new Vec(-150, 88, -76), new Vec(10, 97, -76), Up, 14, 7, 2), Bar(new Vec(4, 92, -76), new Vec(4, 108, -76), East, 12, 10)]), ThingTreatment.PaintedForHands),
        new("neck", CarbineShapes.Join(
            [
                Bar(new Vec(60, 122, -76), new Vec(200, 88, -60), Up, 11, 11, 2), Bar(new Vec(60, 111, -76), new Vec(196, 76, -60), Up, 9, 9, 2),
                Bar(new Vec(192, 88, -60), new Vec(228, 46, -54), East, 15, 15, 4),
            ]), ThingTreatment.DarkSteel),
        new("nozzle", Round(new Vec(222, 53, -55), new Vec(0.62, -0.78, 0.1), 10, (0, 11), (6, 14), (24, 13), (36, 8)), ThingTreatment.Ore),
        new("guard", CarbineShapes.Join([Bar(new Vec(150, 4, -98), new Vec(150, 4, 14), Up, 14, 8), Bar(new Vec(150, 4, -60), new Vec(158, 92, -66), East, 12, 8), Bar(new Vec(238, 4, -100), new Vec(238, 4, -10), Up, 24, 8)]), ThingTreatment.Galvanised),
        new("hose", Tube(
            Loop(new Vec(18, 56, 34), East, 9), Loop(new Vec(44, 58, 32), new Vec(1, 0.1, -0.2), 9), Loop(new Vec(74, 74, 4), new Vec(0.2, 0.6, -0.8), 9), Loop(new Vec(66, 100, -36), new Vec(-0.5, 0.6, -0.7), 9),
            Loop(new Vec(46, 116, -62), new Vec(-0.4, 0.1, -0.9), 9), Loop(new Vec(44, 117, -80), new Vec(0, 0, -1), 9)), ThingTreatment.Rubber),
    ];

    /// <summary>What a lock is opened with: a heavy grey body with two claws that go in round a bar, a drum of cable on its back and a small dark window for its counter.</summary>
    private static ThingPart[] Breacher()
    {
        var side = Side.Facing(new Vec(0, 0, 58), North);
        var other = Side.Facing(new Vec(0, 0, -58), North * -1);
        return
        [
            new("body", Stack(Side.Level(new Vec(-40, 0, 0), East), (12, CutRectangle(-128, 108, -50, 50, 12)), (22, CutRectangle(-138, 118, -58, 58, 14)), (84, CutRectangle(-138, 118, -58, 58, 14)), (98, CutRectangle(-126, 104, -48, 48, 12))), ThingTreatment.PaintedCrate),
            new("feet", CarbineShapes.Join(new[] { (-140, -38), (-140, 38), (40, -38), (40, 38) }.Select(p => Plate(Side.Level(new Vec(p.Item1, 0, p.Item2), East), 0, 16, 2, Rectangle(-16, 16, -11, 11)))), ThingTreatment.Rubber),
            new("claws", CarbineShapes.Join(new[] { -30, 30 }.SelectMany(z => new[]
            {
                Bar(new Vec(66, 48, z), new Vec(150, 48, z), Up, 18, 40, 4), Bar(new Vec(144, 52, z), new Vec(196.1, 34, z * 0.8), Up, 16, 22, 3),
            })), ThingTreatment.PolishedSteel),
            new("ram", Round(new Vec(70, 62, 0), East, 12, (0, 19), (62, 19), (66, 13), (96, 13), (100, 9)), ThingTreatment.DarkSteel),
            new("handle", Round(new Vec(-150, 137.64, 0), East, 10, (0, 10), (6, 13), (206, 13), (212, 10)), ThingTreatment.Rubber),
            new("posts", CarbineShapes.Join([Bar(new Vec(-134, 88, 0), new Vec(-134, 137, 0), East, 18, 16, 3), Bar(new Vec(46, 88, 0), new Vec(46, 137, 0), East, 18, 16, 3)]), ThingTreatment.CastMetal),
            new("drum", CarbineShapes.Join(
                [
                    Round(new Vec(-163, 52, -100), North, 14, (0, 37), (10, 37)), Round(new Vec(-163, 52, -91), North, 14, (0, 27), (40, 27)),
                    Round(new Vec(-163, 52, 51), North, 14, (0, 27), (40, 27)), Round(new Vec(-163, 52, 90), North, 14, (0, 37), (10, 37)),
                ]), ThingTreatment.PaintedForHands),
            new("window", Plate(side, -1, 2.5, 1, Rectangle(-20, 44, 44, 76)), ThingTreatment.Shade),
            new("keys", CarbineShapes.Join(new[] { -58, -42, -26 }.Select(u => Plate(side, -1, 4, 1.5, Rectangle(u - 5, u + 5, 52, 66)))), ThingTreatment.PaintedForHands),
            new("ribs", CarbineShapes.Join(new[] { -70, -40, -10, 20 }.Select(u => Plate(other, -1, 5, 2, Rectangle(u - 7, u + 7, 30, 78)))), ThingTreatment.CastMetal),
        ];
    }

    /// <summary>One cell of a kilowatt hour: a block between two end plates that hold it off the ground, a handle, and its two poles under a cap each.</summary>
    private static ThingPart[] Pack() =>
    [
        new("block", Plate(Side.Level(new Vec(0, 0, 0), East), 10, 112, 5, CutRectangle(-88, 88, -80, 80, 14)), ThingTreatment.PaintedCasing),
        new("end plates", CarbineShapes.Join(new[] { -1, 1 }.Select(x => Plate(Side.Facing(new Vec(x * 84, 0, 0), East * x), 0, 16, 3, CutRectangle(-100, 100, 0, 122, 16)))), ThingTreatment.PaintedFrame),
        new("ribs", CarbineShapes.Join(new[] { -1, 1 }.SelectMany(z => Enumerable.Range(-2, 5).Select(i => Bar(new Vec(i * 28, 22, z * 79), new Vec(i * 28, 100, z * 79), North, 9, 8)))), ThingTreatment.PaintedCasing),
        new("handle", CarbineShapes.Join([Bar(new Vec(-60, 104, 0), new Vec(-60, 143, 0), East, 20, 10, 2), Bar(new Vec(60, 104, 0), new Vec(60, 143, 0), East, 20, 10, 2), Bar(new Vec(-68, 141, 0), new Vec(68, 141, 0), Up, 24, 18, 5)]), ThingTreatment.PaintedForHands),
        new("poles", CarbineShapes.Join(new[] { -48, 48 }.Select(z => Round(new Vec(0, 108, z), Up, 10, (0, 17), (12, 17), (16, 12)))), ThingTreatment.CastMetal),
    ];

    /// <summary>Ten cells side by side in a frame, to be put in a machine whole: their round ends are seen, and there are rails under it.</summary>
    private static ThingPart[] Cassette() =>
    [
        new("rails", CarbineShapes.Join(new[] { -88, 88 }.Select(z => Bar(new Vec(-200, 9, z), new Vec(200, 9, z), Up, 30, 18, 3))), ThingTreatment.PolishedSteel),
        new("frame", CarbineShapes.Join(
            [
                .. new[] { -1, 1 }.Select(x => Plate(Side.Facing(new Vec(x * 180, 0, 0), East * x), 0, 18, 3, CutRectangle(-150, 150, 14, 172, 20))),
                Bar(new Vec(-182, 164, -138), new Vec(182, 164, -138), Up, 20, 16, 2), Bar(new Vec(-182, 164, 138), new Vec(182, 164, 138), Up, 20, 16, 2),
                Bar(new Vec(-182, 26, -138), new Vec(182, 26, -138), Up, 20, 16, 2), Bar(new Vec(-182, 26, 138), new Vec(182, 26, 138), Up, 20, 16, 2),
            ]), ThingTreatment.PaintedFrame),
        new("cells", CarbineShapes.Join(from i in Enumerable.Range(-2, 5) from k in new[] { -1, 1 } select Round(new Vec(i * 70, 14, k * 66), Up, 12, (0, 24), (6, 32), (138, 32), (146, 22), (150, 22), (152, 12), (158, 12))), ThingTreatment.PaintedCasing),
        new("caps", CarbineShapes.Join(from i in Enumerable.Range(-2, 5) from k in new[] { -1, 1 } select Bar(new Vec(i * 70, 171, k * 66 - 14), new Vec(i * 70, 171, k * 66 + 14), Up, 16, 4)), ThingTreatment.CastMetal),
        new("handle", CarbineShapes.Join([Bar(new Vec(-182, 160, 0), new Vec(-90, 188, 0), Up, 22, 12, 2), Bar(new Vec(182, 160, 0), new Vec(90, 188, 0), Up, 22, 12, 2), Bar(new Vec(-98, 189, 0), new Vec(98, 189, 0), Up, 28, 22, 6)]), ThingTreatment.PaintedForHands),
    ];

    /// <summary>A flat ring round a bottle that lies along x.</summary>
    private static Mesh Hoop(double x, double z, double y, double inner, double outer, double wide)
    {
        const int sides = 14;
        Vec[] Ring(double at, double r) => [.. Enumerable.Range(0, sides).Select(i => Math.SinCos(2 * Math.PI * i / sides)).Select(a => new Vec(at, Math.Max(y + (r * a.Sin), 0.5), z + (r * a.Cos)))];
        return Band(Ring(x - (wide / 2), inner), Ring(x - (wide / 2), outer), Ring(x + (wide / 2), outer), Ring(x + (wide / 2), inner));
    }

    /// <summary>Six points round a place, square to a way.</summary>
    private static Vec[] Loop(Vec at, Vec way, double radius)
    {
        var along = way.Unit();
        var right = (Math.Abs(along.Y) > 0.9 ? East : Up).Cross(along).Unit();
        var up = along.Cross(right);
        return [.. Enumerable.Range(0, 6).Select(i => Math.SinCos(Math.PI * i / 3)).Select(a => at + (right * (radius * a.Cos)) + (up * (radius * a.Sin)))];
    }
}
