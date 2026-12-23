using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    private const float NorthEaves = 3.32f;
    private const float NorthRidge = 8.35f;
    private const float NorthOver = 0.62f;
    private static readonly float[] LongPanes = [2.8f, 7.6f];

    /// <summary>
    /// The bunk house in the north, built when no more parts came: walls that the machine laid, a frame of timber from the coast to carry the roof, and over that what has been gathered of what falls from orbit, plate and tile as it
    /// was found. Its gable faces the yard, and in it is the window whose light goes out.
    /// </summary>
    private void BunkNorth() => Piece("bunk-north", s =>
    {
        var plot = OutpostPlan.Plot("bunk-north");
        var house = new OutpostHouse(s, plot, NorthEaves, 0.62f, 0.85f);
        var door = OutpostPlan.Doors.First(o => o.Of == "bunk-north");
        var doorAt = (door.XCm - plot.On.WestCm) / 100f;
        house.Hole(OutpostSide.South, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        house.Hole(OutpostSide.South, 1.45f, 1.45f, 0.7f, 0.62f);
        foreach (var at in LongPanes)
        {
            house.Hole(OutpostSide.East, at, 1.45f, 0.7f, 0.62f);
            house.Hole(OutpostSide.West, at, 1.6f, 0.55f, 0.55f);
        }

        house.Printed(0.2f);
        NorthGable(s, house);
        NorthRoof(s, house);
        OutpostKit.In(s, house.On(OutpostSide.South, 1.45f), () => OutpostKit.Pane(s, 1.45f, 0.7f, 0.62f, -0.42f, 10));
        foreach (var at in LongPanes)
        {
            OutpostKit.In(s, house.On(OutpostSide.East, at), () => OutpostKit.Pane(s, 1.45f, 0.7f, 0.62f, -0.42f, (byte)(at < 5 ? 10 : 0)));
            OutpostKit.In(s, house.On(OutpostSide.West, at), () => OutpostKit.Pane(s, 1.6f, 0.55f, 0.55f, -0.42f, 0));
        }

        OutpostKit.In(s, house.On(OutpostSide.South, doorAt), () =>
        {
            OutpostKit.Hatch(s, door.WideCm / 100f, door.HighCm / 100f, 0.5f, 0);
            Lid(s);
            // Boots stand under the hood, and a cell that somebody is to carry over to be charged.
            StandOut(s, "boots", V(0.98f, 0f, 0.2f), 170);
            StandOut(s, "boots", V(1.36f, 0f, 0.22f), 196);
            var at = Vector3.Transform(V(-1.02f, 0, 0.26f), s.Frame);
            OutpostKit.Cassette(s, V(-1.02f, s.GroundAt(at.X, at.Z) + SlabOver - house.Floor, 0.26f), 0.08f, true);
        });
        // The case on the wall by the hatch, and what comes down to it from the line over the roof.
        OutpostKit.In(s, house.On(OutpostSide.South, 5.45f), () =>
        {
            s.Rounded(V(-0.3f, 1.2f, -0.02f), V(0.3f, 2.1f, 0.2f), 0.06f, OutpostStuff.Composite, 0.02f);
            OutpostKit.Display(s, V(0, 1.72f, 0.205f), 0.32f, 0.16f, 0, 0.35f);
            OutpostKit.Feed(s, [V(0.12f, 2.1f, 0.09f), V(0.12f, NorthEaves - 0.1f, 0.09f)], 0.035f);
            OutpostKit.Feed(s, [V(-0.05f, 2.1f, 0.09f), V(-0.05f, NorthEaves - 0.1f, 0.09f)], 0.035f);
        });
    });

    /// <summary>The upper wall toward the yard: plate from orbit in courses between the roof's beams, no two pieces from the same hull; and out of it stands the snout of the window that is lit late.</summary>
    private static void NorthGable(OutpostShell s, OutpostHouse house)
    {
        var w = house.Wide;
        house.Gable(OutpostSide.South, NorthRidge, OutpostStuff.Composite);
        house.Gable(OutpostSide.North, NorthRidge, OutpostStuff.Composite);
        // The walls end in a beam all round, that the roof stands on: the round corners are under it.
        foreach (var z in new[] { 0.06f, house.Deep - 0.06f })
        {
            s.Box(V(-0.06f, NorthEaves - 0.02f, z - 0.17f), V(w + 0.06f, NorthEaves + 0.3f, z + 0.17f), OutpostStuff.Beam, 0.02f, 0);
        }

        foreach (var x in new[] { 0.06f, w - 0.06f })
        {
            s.Box(V(x - 0.15f, NorthEaves - 0.02f, 0), V(x + 0.15f, NorthEaves + 0.12f, house.Deep), OutpostStuff.Beam, 0.02f, 2);
        }

        s.Worn = 1;
        OutpostKit.In(s, house.On(OutpostSide.South, w / 2), () =>
        {
            GablePlates(s, w / 2);
            OutpostKit.Pane(s, 4.35f, 0.75f, 0.72f, 0.1f, 11, 0.42f);
        });
        s.Worn = 0;
    }

    /// <summary>The gable's plates, course on course, two or three pieces in each.</summary>
    /// <param name="s">The shell, turned to the gable's middle.</param>
    /// <param name="half">Half of the house's width.</param>
    private static void GablePlates(OutpostShell s, float half)
    {
        const float low = NorthEaves + 0.3f;
        const float course = 0.93f;
        for (var row = 0; row < 5 && s.Level < 2; row++)
        {
            var (y, top) = (low + (row * course), Math.Min(low + ((row + 1) * course) - 0.012f, NorthRidge - 0.12f));
            var (wide, wideUp) = (HalfAt(y), HalfAt(top));
            var middle = 0.9f * ((float)HighlandStone.Chance(row, 733) - 0.5f);
            float[] cuts = wide > 1.5f ? [-wide, middle - (0.42f * wide), middle + (0.36f * wide), wide] : [-wide, wide];
            for (var i = 0; i + 1 < cuts.Length; i++)
            {
                var (left, right) = (cuts[i] + 0.006f, cuts[i + 1] - 0.006f);
                var (leftUp, rightUp) = (i == 0 ? -wideUp : left, i + 2 == cuts.Length ? wideUp : right);
                var number = (row * 5) + i;
                var out_ = 0.035f + (0.03f * (float)HighlandStone.Chance(number, 734));
                s.Plate([V(left, y, out_), V(right, y, out_), V(rightUp, top, out_), V(leftUp, top, out_)], 0.03f, Found(number, 735), null, (float)HighlandStone.Chance(number, 736));
                OutpostKit.Bolts(s, V(left + 0.07f, y + 0.07f, out_), V(right - 0.07f, y + 0.07f, out_), Math.Max(2, (int)((right - left) / 0.3f)), 0.012f);
            }
        }

        // Half of how wide the gable is, so high up.
        float HalfAt(float y) => half * (NorthRidge - y) / (NorthRidge - NorthEaves);
    }

    /// <summary>What a piece from the fallout is of: most of it is hull, some of it tile, and some is sheet that was beaten out later.</summary>
    private static OutpostStuff Found(int number, int seed) => HighlandStone.Chance(number, seed) switch { < 0.2 => OutpostStuff.Tile, < 0.28 => OutpostStuff.Sheet, _ => OutpostStuff.Hull };

    /// <summary>The steep roof: beams of laminated timber at its ends, a tight lid, and on it plate over plate as on a fish, each as it was when it was found.</summary>
    private void NorthRoof(OutpostShell s, OutpostHouse house)
    {
        var (w, d) = (house.Wide, house.Deep);
        var rise = (NorthRidge - NorthEaves) / (w / 2);
        var low = NorthEaves + 0.2f - (NorthOver * rise);
        var high = NorthRidge + 0.2f;
        foreach (var isEast in new[] { false, true })
        {
            var (eaves, sign) = isEast ? (w + NorthOver, -1) : (-NorthOver, 1);
            // The slope's own frame: x along the eaves as one sees it from outside, y up the slope, z out of it.
            var up = Vector3.Normalize(V((w / 2) - eaves, high - low, 0));
            var along = V(0, 0, sign);
            var out_ = Vector3.Cross(along, up);
            var from = V(eaves, low, isEast ? d + NorthOver : -NorthOver);
            OutpostKit.In(s, new Matrix4x4(along.X, along.Y, along.Z, 0, up.X, up.Y, up.Z, 0, out_.X, out_.Y, out_.Z, 0, from.X, from.Y, from.Z, 1) * s.Frame, () =>
                Scales(s, d + (2 * NorthOver), Vector2.Distance(new(eaves, low), new(w / 2, high)), isEast ? 100 : 0));
            foreach (var z in new[] { -NorthOver + 0.09f, d + NorthOver - 0.09f })
            {
                s.Beam(V(eaves + (sign * 0.32f), low - 0.24f + (0.32f * rise), z), V(w / 2, high - 0.24f, z), 0.16f, 0.36f, OutpostStuff.Beam, 0.02f);
            }
        }

        // The ridge is where the house breathes: a hood of plate over its whole length, and the exchanger under it.
        foreach (var side in new[] { -1, 1 })
        {
            s.Beam(V((w / 2) + (side * 0.24f), high + 0.05f, -NorthOver - 0.04f), V((w / 2) + (side * 0.24f), high + 0.05f, d + NorthOver + 0.04f), 0.52f, 0.05f, OutpostStuff.Hull, 0.01f, Vector3.Normalize(V(side * 0.55f, 1, 0)));
        }

        var at = Vector3.Zero;
        var saddle = new Matrix4x4(0, 0, -1, 0, 0, 1, 0, 0, 1, 0, 0, 0, (w / 2) - 0.36f, high + 0.0f, 8.0f, 1);
        OutpostKit.In(s, saddle * s.Frame, () => at = OutpostKit.Exchanger(s, 2.2f, 0.72f, 0.72f));
        smokes.Add(new OutpostSmoke(at, 0.24f, 0.3f));
    }

    /// <summary>A slope's lid and the plates on it, in courses, each over the one below; so long along the eaves, and so far up to the ridge.</summary>
    private static void Scales(OutpostShell s, float wide, float high, int seed)
    {
        s.Box(V(0, 0, -0.13f), V(wide, high, 0), OutpostStuff.Composite, 0.01f, 0);
        // Each is a piece of its own, with no seams within it.
        s.Worn = 1;
        const int courses = 5;
        var course = high / courses;
        for (var row = 0; row < courses; row++)
        {
            var x = 0f;
            for (var i = 0; x < wide - 0.05f; i++)
            {
                var number = seed + (row * 12) + i;
                var length = 1.5f + (1.5f * (float)HighlandStone.Chance(number, 741));
                length = wide - x - length < 0.9f ? wide - x : length;
                var (y, own) = ((row * course) - 0.05f, (float)HighlandStone.Chance(number, 742));
                // It lies on the one below with its lower edge, and on the lid with its upper.
                OutpostKit.In(s, Matrix4x4.CreateRotationX(-0.045f) * Matrix4x4.CreateRotationZ(0.012f * (own - 0.5f)) * Matrix4x4.CreateTranslation(x, y, 0.075f) * s.Frame, () =>
                {
                    s.Box(V(0.008f, 0, -0.02f), V(length - 0.008f, course + 0.1f, 0.015f), Found(number, 743), 0.008f, 0, own);
                    OutpostKit.Bolts(s, V(0.09f, 0.08f, 0.015f), V(length - 0.09f, 0.08f, 0.015f), (int)(length / 0.36f), 0.013f);
                    if (number is 17 or 128)
                    {
                        // What it was called in orbit; nobody has turned it the right way.
                        OutpostKit.In(s, Matrix4x4.CreateRotationZ(-MathF.PI / 2) * Matrix4x4.CreateTranslation(0.3f, course - 0.15f, 0.018f) * s.Frame, () => s.Stencil("80", 0, 0, 0.62f, 0.1f));
                    }
                });
                x += length;
            }
        }

        s.Worn = 0;
    }

    /// <summary>The roof over the hatch: a lid off something larger, as thick as a hand, with the ribs it was milled with on its underside; it is set on two struts that were somebody's landing gear, and a lamp hangs under it.</summary>
    private void Lid(OutpostShell s)
    {
        OutpostKit.In(s, new Matrix4x4(1, 0, 0, 0, 0, 0.17f, -0.985f, 0, 0, 0.985f, 0.17f, 0, 0, 2.66f, 1.2f, 1) * s.Frame, () =>
        {
            s.Worn = 1;
            s.Rounded(V(-1.3f, 0, 0), V(1.3f, 1.2f, 0.09f), 0.22f, OutpostStuff.Hull, 0.025f, 0.9f, true);
            s.Frames(V(-1.26f, 0.04f, -0.07f), V(1.26f, 1.2f, 0.01f), 0.2f, 0.06f, OutpostStuff.Hull, 0.6f);
            for (var x = -0.84f; x < 1 && s.Level < 2; x += 0.42f)
            {
                s.Box(V(x - 0.014f, 0.06f, -0.06f), V(x + 0.014f, 1.18f, 0.01f), OutpostStuff.Hull, 0.004f, 1, 0.6f);
            }

            s.Box(V(-1.24f, 0.55f, -0.055f), V(1.24f, 0.58f, 0.01f), OutpostStuff.Hull, 0.004f, 0, 0.6f);
            s.Worn = 0;
        });
        foreach (var x in new[] { -1.12f, 1.12f })
        {
            s.Rod(V(x, 2.05f, 0.03f), V(x, 2.36f, 0.5f), 0.05f, OutpostStuff.Composite, 12);
            s.Rod(V(x, 2.34f, 0.47f), V(x, 2.62f, 0.9f), 0.03f, OutpostStuff.Bright, 10);
            s.Box(V(x - 0.09f, 1.96f, -0.01f), V(x + 0.09f, 2.16f, 0.05f), OutpostStuff.Painted, 0.012f);
        }

        var at = OutpostKit.Bar(s, V(0, 2.6f, 0.45f), 10, 0.8f);
        Light(10, OutpostLampSort.Hanging, at, -Vector3.UnitY + (0.25f * Vector3.TransformNormal(Vector3.UnitZ, s.Frame)), 7, 0.7f);
    }
}
