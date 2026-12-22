using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// A frame that only the tests know of, made with what anyone outside the library has: boxes that fill the joints' sockets, a barrel that narrows,
/// and a size of its own. It proves that a frame is a choice, and that nothing in the parts or the rules believes in one frame.
/// </summary>
internal static class PlainFrame
{
    public static readonly WeaponFrame Frame = new("frame-test", "test frame")
    {
        Range = new(new(420, 190, 230, 52, 230, 120, 60, 36), new(500, 220, 250, 58, 260, 150, 80, 44), new(560, 250, 280, 64, 300, 200, 100, 60)),
        Layout = size =>
        {
            var hand = new Logic.Point2(size.ReceiverMm + size.BarrelMm / 4, -size.BarrelDiameterTenthMm / 20 - 20);
            var sight = new Logic.Point2(size.ReceiverMm / 2, size.ReceiverHeightMm / 2 + size.SightHeightMm);
            return new CarbineLayout(
                size, new(size.StockMm + size.ReceiverMm + size.BarrelMm, 4000, new(-size.StockMm, 0), new(50, -80), hand, sight), new WeaponReach(0.25, 0.5, 1.5));
        },
        Build = Bodies,
        Wears = m => [CarbinePlainParts.Place("test receiver", WearCause.Handling, (40, 0, -20), (m.Receiver - 40, 0, -20), 30)],
        KeptFree = m => [new("the test hand", new(-20, 90, -m.Top - 90, -m.Top - 1, 40))],
        MostOwnTriangles = 400,
        MostTriangles = 2940,
    };

    private static IEnumerable<TargetPart> Bodies(CarbineLayout m, CarbineParts parts, CarbineFinish finish)
    {
        CarbineBox Socket(CarbineSlot slot) => CarbineJoint.Of(slot, m).Socket;
        SpineSection[] own = [new(-8, m.Top - 25, m.Top), new(m.Receiver, m.BarrelClear, m.Top)];
        yield return new("spine", CarbinePlainParts.Bar(
            [.. own.Concat(parts.All.SelectMany(p => p.Spine(m))).OrderBy(s => s.X).Select(s => (s.X, s.Bottom, s.Top, 14.0))]), Treatment.PaintedDark);
        yield return new("test receiver", CarbinePlainParts.Box(new(-1, m.Receiver + 1, -m.Top, m.Top - 6, 20)), Treatment.Painted);
        yield return new("rail", CarbinePlainParts.Box(Socket(CarbineSlot.Sight)), Treatment.PhosphatedSteel);
        yield return new("stock band", CarbinePlainParts.Box(Socket(CarbineSlot.Stock)), finish.Bands);
        yield return new("handguard band", CarbinePlainParts.Box(Socket(CarbineSlot.Handguard)), finish.Bands);
        var end = m.Muzzle - parts[CarbineSlot.Muzzle].BarrelBehindMuzzle;
        yield return new("barrel", Loft.Between(
            [.. new[] { m.Receiver - 6, m.NarrowsFrom, m.NarrowsTo, end }.Select(x =>
            {
                var across = (float)(m.BarrelRadiusAt(x) / 500);
                return new Frame(new Vector3((float)(x / 1000), 0, 0), Vector3.UnitZ, Vector3.UnitY, Profiles.Ellipse(across, across, 16));
            })],
            30f), Treatment.BluedSteel);
    }
}
