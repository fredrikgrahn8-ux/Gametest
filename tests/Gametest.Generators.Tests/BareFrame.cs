using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// A frame of four slots that only the tests know of, made of boxes as <see cref="PlainFrame"/> is: held in one hand, with no stock and no handguard, and its magazine up through the grip. It takes the parts of the library that are
/// small enough, as they are.
/// </summary>
internal static class BareFrame
{
    // From the receiver's rear face to the grip's axis, and from that to the trigger.
    private const double GripX = 36;
    private const double TriggerX = GripX + 43;

    /// <summary>The magazine in the grip: a box as far as the grip goes, and a foot under it.</summary>
    public static readonly CarbinePart Magazine = Box("feed-test-grip", "test grip magazine", 20);

    /// <summary>One as thick as a grip is thick, and more: it stands out of both its sides.</summary>
    public static readonly CarbinePart Wide = Box("feed-test-grip-wide", "wide magazine", 34);

    public static readonly WeaponFrame Frame = new("frame-bare", "bare frame")
    {
        Slots = [CarbineSlot.Grip, CarbineSlot.Feed, CarbineSlot.Sight, CarbineSlot.Muzzle],
        First = new Dictionary<CarbineSlot, string>
        {
            [CarbineSlot.Sight] = "sight-trestle", [CarbineSlot.Muzzle] = "muzzle-flush", [CarbineSlot.Feed] = "feed-test-grip", [CarbineSlot.Grip] = "grip-plain",
        },
        Takes = new HashSet<string> { "sight-trestle", "sight-guarded", "sight-tube", "muzzle-rings", "muzzle-square", "muzzle-flush", "muzzle-slim", "feed-test-grip", "grip-plain" },
        Range = new(new(62, 170, 140, 36, 0, 120, 106, 30), new(70, 190, 150, 40, 0, 150, 108, 34), new(90, 210, 165, 44, 0, 180, 130, 44)),
        Layout = size =>
        {
            var (sin, cos) = Math.SinCos(size.GripAngleTenthDeg / 1800.0 * Math.PI);
            var grip = new Logic.Point2((int)Math.Round(GripX - 60 * sin), (int)Math.Round(-size.ReceiverHeightMm / 2.0 - 60 * cos));
            // Where a butt and another hand would be: it has neither, and is not asked.
            var (butt, hand) = (new Logic.Point2(-500, 7), new Logic.Point2(500, 7));
            return new CarbineLayout(size, new(size.ReceiverMm + size.BarrelMm, 900, butt, grip, hand, new(size.ReceiverMm / 2, size.ReceiverHeightMm / 2 + size.SightHeightMm)), null, Places);
        },
        Build = Bodies,
        Wears = (m, _) => [CarbinePlainParts.Place("bare receiver", WearCause.Handling, (30, 0, -17), (m.Receiver - 30, 0, -17), 25)],
        KeptFree = (m, _) =>
        [
            new("the trigger hand", new(GripX - 105 * m.Lean.Sin - 50, TriggerX + 30, -m.Top - 105, -m.Top - 1, 45)) { For = CarbineSlot.Grip },
            new("the finger in the guard", new(TriggerX + 9, TriggerX + 38, -m.Top - 26, -m.Top - 1, 9)),
            new("the sight line", new(0, m.Muzzle, m.SightAxis + 0.5, m.SightAxis + 8, 4), IsLookedThrough: true),
        ],
        FeedSitsIn = ["bare receiver"],
        MostOwnTriangles = 400,
        MostTriangles = 4140,
        Handling = WeaponHandling.OneHanded,
    };

    /// <summary>What it is as an example, once it is a draft.</summary>
    public static CarbineExample Example => new("bare", CarbineParts.StoredOn(Frame, "sight-tube", "muzzle-slim"), CarbineLibrary.AllFinishes[1]) { Frame = Frame };

    /// <summary>Puts the frame and its magazine among the library's drafts for the test that calls it, and for no other; and then the example, which is made of them.</summary>
    public static void AsDraft()
    {
        CarbineLibrary.Try([Frame], [Magazine], []);
        CarbineLibrary.Try([Frame], [Magazine], [Example]);
    }

    private static WeaponPlaces Places(CarbineLayout m) => new()
    {
        GripX = GripX,
        TriggerX = TriggerX,
        Guard = (40, GripX, TriggerX + 40),
        FeedX = GripX,
        Well = (38, 0),
        Length = m.Magazine / 108,
        UnderHalf = 17,
        SideHalf = 17,
        // None of its own: what is in the grip is a part.
        Box = new(_ => [], _ => []),
        BoxRemoval = _ => new(default, []),
        Grip = new(m => CarbinePlainFeeds.Block.Build(m), m => CarbinePlainFeeds.Block.Wears(m)),
    };

    private static IEnumerable<TargetPart> Bodies(CarbineLayout m, CarbineParts parts, CarbineFinish finish)
    {
        yield return new("spine", CarbinePlainParts.Bar((3, m.Top - 12, m.Top, 14), (m.Receiver - 1, m.BarrelClear, m.Top, 14)), Treatment.PaintedDark);
        yield return new("bare receiver", CarbinePlainParts.Box(new(0, m.Receiver, -m.Top, m.Top - 4, 17)), Treatment.Painted);
        yield return new("rail", CarbinePlainParts.Box(CarbineJoint.Of(CarbineSlot.Sight, m).Socket), Treatment.PhosphatedSteel);
        var across = (float)(m.BarrelRadius / 500);
        yield return new("barrel", Loft.Between(
            [.. new[] { m.Receiver - 6, m.Muzzle - parts[CarbineSlot.Muzzle].BarrelBehindMuzzle }.Select(x =>
                new Frame(new Vector3((float)(x / 1000), 0, 0), Vector3.UnitZ, Vector3.UnitY, Profiles.Ellipse(across, across, 16)))],
            30f), Treatment.BluedSteel);
    }

    private static CarbinePart Box(string key, string name, double thick) => CarbinePart.Feed(
        key,
        name,
        m =>
        [
            new("magazine", Along(m, (-8, thick, 34), (m.Magazine - 6, thick, 34)), Treatment.PhosphatedSteel) { Finished = FinishedAs.Magazine },
            new("base plate", Along(m, (m.Magazine - 8, 26, 44), (m.Magazine, 26, 44)), Treatment.Moulded) { Finished = FinishedAs.MagazineBase },
        ],
        m => [CarbinePlainParts.Place("magazine foot", WearCause.Edges, (m.OnGrip(m.Magazine).X, m.OnGrip(m.Magazine).Y, 0), (m.OnGrip(m.Magazine).X, m.OnGrip(m.Magazine).Y, 0), 30)],
        new CarbineFeed(FeedWay.InGrip)
        {
            Well = FeedWell.Covered, Moves = ["magazine", "base plate"],
            // As far as it goes up, and a little more.
            Removal = m => new(new((float)m.OnGrip(m.Magazine + 20).X, (float)m.OnGrip(m.Magazine + 20).Y, 0), [new(-Out * m.Lean.Sin, -Out * m.Lean.Cos, 0)]),
        });

    private const double Out = 112;

    /// <summary>A bar down along the grip's axis, so thick and so long fore and aft at each place.</summary>
    private static Mesh Along(CarbineLayout m, params (double Down, double Thick, double Long)[] sections) => Loft.Between(
        [.. sections.Select(s =>
        {
            var ((x, y), (thick, along)) = (m.OnGrip(s.Down), ((float)(s.Thick / 2000), (float)(s.Long / 2000)));
            return new Frame(
                new Vector3((float)x, (float)y, 0) / 1000, Vector3.UnitZ, new Vector3((float)m.Lean.Cos, (float)-m.Lean.Sin, 0), [(-thick, -along), (thick, -along), (thick, along), (-thick, along)]);
        })],
        30f);
}
