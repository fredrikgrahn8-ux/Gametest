using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // The counter's hole in the front: its middle from the house's west end, how high up, how wide and how high.
    private const float CounterAt = 8.5f;
    private const float CounterUp = 1.02f;
    private const float CounterWide = 3.9f;
    private const float CounterHigh = 1.55f;

    /// <summary>The weigh house: concrete up to its gables' tops, a steep roof between them, and before its front the deep one that people and sacks stand under.</summary>
    private void WeighHouse() => Piece("weigh", s =>
    {
        var plot = OutpostPlan.Plot("weigh");
        const float eaves = 3.7f;
        const float ridge = 9.0f;
        const float thick = 0.36f;
        var house = new OutpostHouse(s, plot, eaves, thick);
        var door = OutpostPlan.Doors.First(d => d.Of == "weigh");
        var doorAt = (door.XCm - plot.On.WestCm) / 100f;
        house.Hole(OutpostSide.South, CounterAt, CounterUp, CounterWide, CounterHigh);
        house.Hole(OutpostSide.South, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        house.Hole(OutpostSide.South, 3.1f, 1.25f, 0.7f, 0.95f);
        house.Hole(OutpostSide.East, 2.4f, 1.25f, 0.7f, 0.95f);
        house.Hole(OutpostSide.East, 5.9f, 1.25f, 0.7f, 0.95f);
        house.Hole(OutpostSide.North, 4.0f, 1.45f, 0.7f, 0.7f);
        house.Walls(OutpostStuff.Cast, OutpostStuff.Indoors, 0.35f, 0.06f);
        house.Gable(OutpostSide.East, ridge, OutpostStuff.Cast, hole: (4.2f, 4.4f, 0.8f, 0.9f));
        house.Gable(OutpostSide.West, ridge, OutpostStuff.Cast);
        In(OutpostSide.South, 3.1f, () => OutpostKit.Window(s, 1.25f, 0.7f, 0.95f, 0.26f, 0, true));
        In(OutpostSide.East, 2.4f, () => OutpostKit.Window(s, 1.25f, 0.7f, 0.95f, 0.26f, 3));
        In(OutpostSide.East, 5.9f, () => OutpostKit.Window(s, 1.25f, 0.7f, 0.95f, 0.26f, 3, true));
        In(OutpostSide.East, 4.2f, () => OutpostKit.Window(s, 4.4f, 0.8f, 0.9f, 0.26f, 0));
        In(OutpostSide.North, 4.0f, () => OutpostKit.Window(s, 1.45f, 0.7f, 0.7f, 0.26f, 0));
        In(OutpostSide.South, doorAt, () => OutpostKit.Door(s, door.WideCm / 100f, door.HighCm / 100f, thick, 100));

        // The steep roof; its south side goes down to the wall and there breaks into the deep one.
        var (w, d) = (house.Wide, house.Deep);
        const float over = 0.75f;
        var middle = d / 2;
        var rise = (ridge + 0.16f - eaves - 0.12f) / middle;
        s.Roof(V(w, eaves + 0.16f, 0), V(0, eaves + 0.16f, 0), V(0, ridge + 0.2f, middle), V(w, ridge + 0.2f, middle), 0.13f, OutpostStuff.Timber);
        s.Roof(V(0, eaves + 0.16f - (over * rise), d + over), V(w, eaves + 0.16f - (over * rise), d + over), V(w, ridge + 0.2f, middle), V(0, ridge + 0.2f, middle), 0.13f, OutpostStuff.Timber);
        s.Beam(V(0.2f, ridge + 0.22f, middle), V(w - 0.2f, ridge + 0.22f, middle), 0.3f, 0.05f, OutpostStuff.Zinc, 0.01f);
        OutpostKit.Gutter(s, V(0.2f, eaves - 0.02f - (over * rise), d + over + 0.07f), V(w - 0.2f, eaves - 0.02f - (over * rise), d + over + 0.07f));
        foreach (var x in new[] { 0.16f, w - 0.16f })
        {
            OutpostKit.Coping(s, [V(x, eaves + 0.16f, 0.02f), V(x, ridge + 0.2f, middle), V(x, eaves + 0.16f - (over * rise), d + over)], 0.42f, 0.46f);
        }
        // The front goes on up to where the two roofs meet.
        s.Box(V(0.1f, eaves - 0.02f, 0.03f), V(w - 0.1f, eaves + 0.32f, 0.28f), OutpostStuff.Cast, 0, 0);
        DeepRoof(s, house, eaves);
        WeighRoom(s, house);
        Counter(s);
        // Under the deep roof stands what has been weighed and not yet fetched.
        StandOut(s, "truck", V(15.35f, 0f, -0.42f), 180, -12);
        StandOut(s, "crate", V(14.6f, 0f, -0.36f), 3);
        StandOut(s, "crate", V(14.58f, 0.3f, -0.34f), -5);
        StandOut(s, "crate", V(0.8f, 0f, -0.42f), 6);
        StandOut(s, "crate", V(1.42f, 0f, -0.4f), -3);
        StandOut(s, "crate", V(1.08f, 0.31f, -0.41f), 12);
        foreach (var x in new[] { -0.02f, w - 0.5f })
        {
            In(OutpostSide.North, x + 0.26f, () => OutpostKit.DownPipe(s, eaves - 0.4f, -0.3f));
        }

        void In(OutpostSide side, float at, Action build) => OutpostKit.In(s, house.On(side, at), build);
    });

    /// <summary>The deep roof before the front: posts with steel shoes, a beam along them, rafters, and the lamps that hang there.</summary>
    private void DeepRoof(OutpostShell s, OutpostHouse house, float eaves)
    {
        var over = OutpostPlan.Roofs.Last(r => r.Of == "weigh");
        var (west, east) = ((over.Over.WestCm / 100f) - house.Corner.X, (over.Over.EastCm / 100f) - house.Corner.X);
        var front = (over.Over.SouthCm / 100f) - house.Corner.Z;
        var (low, high) = (over.EavesCm / 100f, eaves + 0.14f + 0.02f);
        float Under(float z) => low + ((high - low) * (z - front) / -front) - 0.11f;
        s.Roof(V(east, low, front), V(west, low, front), V(west, high, 0.02f), V(east, high, 0.02f), 0.09f, OutpostStuff.Timber);
        s.Beam(V(west + 0.02f, high + 0.02f, -0.02f), V(east - 0.02f, high + 0.02f, -0.02f), 0.22f, 0.03f, OutpostStuff.Zinc, 0.006f);
        var post = -4.7f;
        var beam = Under(post) - 0.14f;
        s.Beam(V(west + 0.6f, beam - 0.13f, post), V(east - 0.6f, beam - 0.13f, post), 0.18f, 0.26f, OutpostStuff.Beam, 0.015f);
        for (var x = west + 0.35f; x < east && s.Level < 2; x += 0.98f)
        {
            s.Beam(V(x, Under(front + 0.05f) - 0.07f, front + 0.05f), V(x, Under(0) - 0.07f, 0), 0.075f, 0.15f, OutpostStuff.Beam, 0.008f);
        }

        OutpostKit.Gutter(s, V(east, low - 0.1f, front - 0.07f), V(west, low - 0.1f, front - 0.07f));
        foreach (var at in OutpostPlan.WeighPosts)
        {
            var x = (at / 100f) - house.Corner.X;
            var foot = s.GroundAt(at / 100.0, house.Corner.Z + post) - house.Floor;
            s.Box(V(x - 0.14f, foot - 0.4f, post - 0.14f), V(x + 0.14f, foot + 0.16f, post + 0.14f), OutpostStuff.Moulded, 0.02f);
            s.Box(V(x - 0.105f, foot + 0.16f, post - 0.105f), V(x + 0.105f, foot + 0.42f, post + 0.105f), OutpostStuff.Zinc, 0.008f, 1);
            s.Box(V(x - 0.095f, foot + 0.17f, post - 0.095f), V(x + 0.095f, beam - 0.26f, post + 0.095f), OutpostStuff.Beam, 0.018f, 1);
            foreach (var side in new[] { -1, 1 })
            {
                s.Beam(V(x + (side * 0.05f), beam - 0.9f, post), V(x + (side * 0.58f), beam - 0.27f, post), 0.09f, 0.11f, OutpostStuff.Beam, 0.012f);
            }
        }

        foreach (var (number, x) in new (byte, float)[] { (1, CounterAt - 0.4f), (2, 13.4f) })
        {
            var hook = V(x, Under(-1.9f) - 0.1f, -1.9f);
            s.Rod(hook, hook - V(0, 0.42f, 0), 0.008f, OutpostStuff.Black, 5, true);
            var at = OutpostKit.Dish(s, hook - V(0, 0.45f, 0), number);
            Light(number, OutpostLampSort.Hanging, at, -Vector3.UnitY, number == 1 ? 11 : 9, number == 1 ? 1.25f : 0.8f, number == 1);
        }
    }

    /// <summary>What is seen of the room through the door and over the counter: a floor, a ceiling, shelves with sacks and boxes, a desk, and a lamp over it.</summary>
    private void WeighRoom(OutpostShell s, OutpostHouse house)
    {
        const float t = 0.37f;
        var (w, d) = (house.Wide, house.Deep);
        s.Flat([V(w - t, 0.01f, t), V(t, 0.01f, t), V(t, 0.01f, d - t), V(w - t, 0.01f, d - t)], OutpostStuff.Moulded);
        s.Flat([V(t, 3.2f, t), V(w - t, 3.2f, t), V(w - t, 3.2f, d - t), V(t, 3.2f, d - t)], OutpostStuff.Indoors);
        // A wall across: the room is the eastern part.
        s.Box(V(5.4f, 0, t), V(5.52f, 3.2f, d - t), OutpostStuff.Indoors, 0, 1);
        var lamp = V(9.6f, 2.35f, 3.2f);
        s.Rod(lamp + V(0, 0.85f, 0), lamp, 0.008f, OutpostStuff.Black, 5, true);
        Light(3, OutpostLampSort.Room, OutpostKit.Globe(s, lamp, 3), -Vector3.UnitY, 10, 1.15f);
        if (s.Level > 1)
        {
            return;
        }

        Shelves(s, d - t);
        // The buyer's desk behind the counter, with the book, a cell charging, and the weights.
        s.Box(V(7.1f, 0.72f, 2.0f), V(9.3f, 0.77f, 2.75f), OutpostStuff.Beam, 0.012f, 0);
        foreach (var (x, z) in new[] { (7.15f, 2.05f), (9.2f, 2.05f), (7.15f, 2.68f), (9.2f, 2.68f) })
        {
            s.Box(V(x, 0, z), V(x + 0.06f, 0.72f, z + 0.06f), OutpostStuff.Beam, 0.006f, 1);
        }

        s.Box(V(7.9f, 0.77f, 2.2f), V(8.35f, 0.81f, 2.55f), OutpostStuff.Paper, 0.008f);
        s.Box(V(8.8f, 0.77f, 2.25f), V(9.05f, 1.02f, 2.5f), OutpostStuff.Painted, 0.02f);
        // Sacks that have been weighed, a rack with small things, and the voice of the valley on the desk.
        foreach (var (x, y, z, turn) in new[] { (12.35f, 0f, 6.3f, 8f), (12.9f, 0f, 6.25f, -6f), (12.6f, 0.17f, 6.28f, 3f), (13.4f, 0f, 5.2f, 88f), (13.4f, 0.17f, 5.24f, 95f), (13.4f, 0.34f, 5.2f, 84f) })
        {
            Stand(s, "sack", V(x, y, z), turn);
        }

        Stand(s, "rack", V(14.6f, 0, 7.6f), 180);
        Stand(s, "rack", V(5.9f, 0, 4.0f), 90);
        Stand(s, "radio", V(7.45f, 0.77f, 2.42f), 150);
        Stand(s, "toolbox", V(9.8f, 1.05f, -0.2f), 24);
        Stand(s, "crate", V(11.0f, 0.02f, 6.2f), 80);
    }

    /// <summary>Shelves along the back wall, and what stands on them.</summary>
    private static void Shelves(OutpostShell s, float back)
    {
        for (var y = 0.45f; y < 2.6f; y += 0.62f)
        {
            s.Box(V(5.9f, y, back - 0.5f), V(13.6f, y + 0.035f, back - 0.02f), OutpostStuff.Beam, 0.004f, 0);
            for (var x = 6.0f; x < 13.2f;)
            {
                x += OnShelf(s, V(x, y + 0.035f, back)) + 0.07f;
            }
        }

        foreach (var x in new[] { 5.9f, 8.45f, 11.0f, 13.55f })
        {
            s.Box(V(x, 0, back - 0.5f), V(x + 0.05f, 2.7f, back - 0.45f), OutpostStuff.Beam, 0.006f, 1);
        }
    }

    /// <summary>One thing on a shelf, or next to nothing.</summary>
    /// <returns>How wide its place is.</returns>
    private static float OnShelf(OutpostShell s, Vector3 at)
    {
        var (wide, high) = (0.22f + (0.45f * s.Chance(6)), 0.16f + (0.32f * s.Chance(7)));
        if (s.Chance(8) <= 0.24f)
        {
            s.Box(at + V(0, 0, -0.3f), at + V(0.05f, 0.055f, -0.2f), OutpostStuff.Black, 0.01f);
            return wide;
        }

        var stuff = s.Chance(9) switch { < 0.3f => OutpostStuff.Cloth, < 0.55f => OutpostStuff.Beam, < 0.8f => OutpostStuff.Painted, _ => OutpostStuff.Zinc };
        s.Box(at + V(0, 0, -0.42f), at + V(wide, high, -0.08f), stuff, stuff == OutpostStuff.Cloth ? 0.07f : 0.012f);
        return wide;
    }

    /// <summary>The counter that people lean on, worn bright where sacks are drawn over it; and beside it the scale with its plate.</summary>
    private static void Counter(OutpostShell s)
    {
        const float half = CounterWide / 2;
        // In the hole, and out over the front: from inside to where the ore is put.
        s.Box(V(CounterAt - half - 0.04f, 0.98f, -0.62f), V(CounterAt + half + 0.04f, 1.05f, 0.62f), OutpostStuff.Bright, 0.012f, 0);
        s.Box(V(CounterAt - 1.9f, -0.6f, -0.52f), V(CounterAt + 1.9f, 0.98f, -0.02f), OutpostStuff.Cast, 0.03f, 0);
        s.Box(V(CounterAt - half - 0.1f, CounterUp + CounterHigh - 0.02f, -0.05f), V(CounterAt + half + 0.1f, CounterUp + CounterHigh + 0.14f, 0.1f), OutpostStuff.Steel, 0.012f, 0);
        // The steel blind that is let down at night, rolled up over the hole.
        s.Rod(V(CounterAt - half, CounterUp + CounterHigh - 0.1f, 0.22f), V(CounterAt + half, CounterUp + CounterHigh - 0.1f, 0.22f), 0.09f, OutpostStuff.Zinc, 14);
        // A pan scale on the counter.
        s.Box(V(CounterAt + 0.75f, 1.05f, -0.28f), V(CounterAt + 1.2f, 1.13f, 0.1f), OutpostStuff.Painted, 0.02f);
        s.Rod(V(CounterAt + 0.975f, 1.13f, -0.09f), V(CounterAt + 0.975f, 1.2f, -0.09f), 0.03f, OutpostStuff.Steel, 8);
        s.Lathed([V(CounterAt + 0.975f, 1.2f, -0.09f), V(CounterAt + 0.975f, 1.21f, -0.09f), V(CounterAt + 0.975f, 1.25f, -0.09f)], [0.1f, 0.2f, 0.24f], OutpostStuff.Bright, 18, true);
        s.Lathed([V(CounterAt + 0.975f, 1.25f, -0.09f), V(CounterAt + 0.975f, 1.215f, -0.09f), V(CounterAt + 0.975f, 1.21f, -0.09f)], [0.235f, 0.19f, 0.01f], OutpostStuff.Bright, 18, true, true);
        s.Rod(V(CounterAt + 0.975f, 1.28f, 0.12f), V(CounterAt + 0.975f, 1.28f, 0.17f), 0.15f, OutpostStuff.Painted, 18);
        s.Rod(V(CounterAt + 0.975f, 1.28f, 0.112f), V(CounterAt + 0.975f, 1.28f, 0.12f), 0.13f, OutpostStuff.Paper, 18);
        s.Box(V(CounterAt + 0.95f, 1.05f, 0.12f), V(CounterAt + 1.0f, 1.2f, 0.17f), OutpostStuff.Painted, 0.008f);
        // The great scale: a plate at the foot of a column with a dial.
        const float x = 10.8f;
        const float z = -0.6f;
        s.Box(V(x, -0.12f, z - 0.4f), V(x + 0.8f, 0.05f, z + 0.4f), OutpostStuff.Painted, 0.02f);
        s.Box(V(x + 0.03f, 0.05f, z - 0.37f), V(x + 0.77f, 0.075f, z + 0.37f), OutpostStuff.Bright, 0.008f);
        s.Box(V(x + 0.3f, 0.05f, z + 0.38f), V(x + 0.5f, 1.1f, z + 0.5f), OutpostStuff.Painted, 0.02f, 1);
        s.Rod(V(x + 0.4f, 1.22f, z + 0.38f), V(x + 0.4f, 1.22f, z + 0.5f), 0.2f, OutpostStuff.Painted, 20);
        s.Rod(V(x + 0.4f, 1.22f, z + 0.372f), V(x + 0.4f, 1.22f, z + 0.382f), 0.175f, OutpostStuff.Paper, 20);
        s.Beam(V(x + 0.4f, 1.22f, z + 0.366f), V(x + 0.33f, 1.34f, z + 0.366f), 0.004f, 0.014f, OutpostStuff.Black, 0);
    }
}
