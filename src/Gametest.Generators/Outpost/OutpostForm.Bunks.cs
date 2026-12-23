using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // Where the houses' windows are, from the plot's south or west end.
    private static readonly float[] BackWindows = [4, 8];
    private static readonly (float At, byte Lamp)[] SouthWindows = [(1.6f, 0), (3.9f, 12), (5.6f, 12), (10.3f, 0)];
    private static readonly float[] MouthRibs = [-2.9f, -1.9f, -0.95f, 0.95f, 1.9f, 2.7f];
    private static readonly float[] MouthBeams = [2.35f, 3.6f];
    private const float SouthTop = 3.24f;

    // The half of a nose cone that is the loft: its middle line, how wide it is, and from where to where round that it goes, in degrees from the north and up.
    private const float ShellRadius = 3.85f;
    private const float ShellFrom = 200;
    private const float ShellTo = 35;
    private const int ShellParts = 11;
    private const float ShellMouth = -0.5f;
    private const float ShellNarrows = 7.2f;
    private const float ShellNose = 5.2f;
    private static readonly Vector2 ShellMiddle = new(3.3f, 4.65f);
    private static readonly float[] ShellSections = [ShellMouth, 0.9f, 2.5f, 4.1f, 5.7f, ShellNarrows, 8.4f, 9.5f, 10.5f, 11.3f, 11.85f, 12.2f, 12.36f];

    /// <summary>
    /// The house in the south: below what the machine laid, and over it one half of the nose that a load was sent up in, lifted here and leaned on its side, so that its long edge hangs out over the door and the snow goes off its back. Its
    /// mouth looks west, and there the stair goes up; under the edge toward the yard it was closed with plate, and in that are windows.
    /// </summary>
    private void BunkSouth() => Piece("bunk-south", s =>
    {
        var plot = OutpostPlan.Plot("bunk-south");
        var house = new OutpostHouse(s, plot, SouthTop, 0.42f, 0.55f);
        var door = OutpostPlan.Doors.First(o => o.Of == "bunk-south");
        var doorAt = (door.XCm - plot.On.WestCm) / 100f;
        house.Hole(OutpostSide.North, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        foreach (var (at, _) in SouthWindows)
        {
            house.Hole(OutpostSide.North, at, 1.35f, 0.7f, 0.62f);
        }

        house.Hole(OutpostSide.East, 3.5f, 1.35f, 0.7f, 0.62f);
        foreach (var at in BackWindows)
        {
            house.Hole(OutpostSide.South, at, 1.45f, 0.62f, 0.55f);
        }

        house.Printed(0.18f);
        Deck(s, house, SouthTop, 0.55f, [(OutpostSide.North, 0.75f), (OutpostSide.North, 9.2f), (OutpostSide.East, 0.8f), (OutpostSide.East, 6.1f), (OutpostSide.South, 2.0f), (OutpostSide.South, 10.6f)]);
        NoseShell(s);
        NoseMouth(s, house);
        OutpostKit.In(s, house.On(OutpostSide.North, 0), () => NoseFront(s));
        foreach (var (at, lamp) in SouthWindows)
        {
            OutpostKit.In(s, house.On(OutpostSide.North, at), () => OutpostKit.Pane(s, 1.35f, 0.7f, 0.62f, -0.28f, lamp));
        }

        OutpostKit.In(s, house.On(OutpostSide.East, 3.5f), () => OutpostKit.Pane(s, 1.35f, 0.7f, 0.62f, -0.28f, 12));
        foreach (var at in BackWindows)
        {
            OutpostKit.In(s, house.On(OutpostSide.South, at), () => OutpostKit.Pane(s, 1.45f, 0.62f, 0.55f, -0.28f, 0));
        }

        OutpostKit.In(s, house.On(OutpostSide.North, doorAt), () => SouthEntry(s, door.WideCm / 100f, door.HighCm / 100f));
        OutpostKit.In(s, house.On(OutpostSide.North, 0), () => SouthFront(s));
        OutpostKit.In(s, house.On(OutpostSide.East, 0), () => SouthEnd(s));
        // The stair begins south of the house, and its landing is before the loft's door.
        OutpostKit.In(s, house.On(OutpostSide.West, -0.55f), () => OutpostKit.Stair(s, SouthTop, 3.3f, 1.05f, 1.45f));
        // On the ledges by the nose: what the loft is kept warm by, and the water.
        var smoke = Vector3.Zero;
        OutpostKit.In(s, Matrix4x4.CreateTranslation(9.2f, SouthTop + 0.12f, 6.05f) * s.Frame, () => smoke = OutpostKit.Exchanger(s, 2.2f, 1.15f, 0.7f));
        smokes.Add(new OutpostSmoke(smoke, 0.26f, 0.6f));
        OutpostKit.Duct(s, [V(9.7f, SouthTop + 0.8f, 6.2f), V(9.7f, SouthTop + 1.5f, 5.9f), V(9.5f, SouthTop + 1.75f, 5.3f), V(9.3f, SouthTop + 1.75f, 4.6f)], 0.17f, 0.3f);
        OutpostKit.Tank(s, V(8.9f, SouthTop + 0.72f, 0.75f), 2.7f, 0.42f, OutpostStuff.Composite, 0.7f);
    });

    /// <summary>A point of the nose's shell: how far along it, and how far round.</summary>
    private static Vector3 OnShell(float x, float degrees, float over = 0)
    {
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
        return Drawn(x, ShellMiddle + ((ShellRadius + over) * new Vector2(cos, sin)));
    }

    /// <summary>A point of its greatest section, drawn in as far as it is there.</summary>
    private static Vector3 Drawn(float x, Vector2 p)
    {
        var gone = Math.Clamp((x - ShellNarrows) / ShellNose, 0, 1);
        var left = MathF.Pow(Math.Max(1 - (gone * gone), 0), 0.62f);
        return V(x, SouthTop + 0.06f + (left * (p.Y - SouthTop - 0.06f)), ShellMiddle.X + (left * (p.X - ShellMiddle.X)));
    }

    private static float ShellDegrees(int part) => float.Lerp(ShellFrom, ShellTo, part / (float)ShellParts);

    /// <summary>The shell: pale over most of it, its tip of what does not burn, a broad dark band that it was known by; the flange along its edge that the other half was bolted to, and what was set into it since.</summary>
    private static void NoseShell(OutpostShell s)
    {
        s.Worn = 0;
        List<Vector3[]> sections = [.. ShellSections.Select(x => Enumerable.Range(0, ShellParts + 1).Select(k => OnShell(x, ShellDegrees(k))).ToArray())];
        for (var i = 0; i + 1 < sections.Count; i++)
        {
            var isTip = i > 8;
            s.Worn = isTip ? 1 : 0;
            s.Skin([sections[i], sections[i + 1]], V(0, SouthTop + 0.4f, ShellMiddle.X), (_, _) => isTip ? OutpostStuff.Composite : OutpostStuff.Hull, i switch { 1 => 0.95f, 4 => 0.55f, > 8 => 0.05f, _ => 0.22f });
        }

        s.Worn = 0;
        // Its lip toward the west has an inner side too.
        for (var k = 0; k < ShellParts; k++)
        {
            Vector3[] lip = [OnShell(ShellMouth, ShellDegrees(k), -0.09f), OnShell(0.1f, ShellDegrees(k), -0.09f), OnShell(0.1f, ShellDegrees(k + 1), -0.09f), OnShell(ShellMouth, ShellDegrees(k + 1), -0.09f)];
            var middle = (lip[0] + lip[2]) / 2;
            s.Facet(lip, [new(0, 0), new(0.6f, 0), new(0.6f, 1), new(0, 1)], middle + (middle - V(middle.X, ShellMiddle.Y, ShellMiddle.X)), Vector3.UnitX, OutpostStuff.Composite, 0.2f);
            Rib(s, ShellMouth, k, new Vector2(0.16f, 0.2f), 0.62f);
            foreach (var x in s.Level < 2 ? new[] { 2.5f, 5.7f, 8.4f } : [])
            {
                Rib(s, x, k, new Vector2(0.09f, 0.05f), 0.62f);
            }
        }

        Flange(s);
        NoseMarks(s);
    }

    /// <summary>The shell's flange: a heavy edge from the mouth to the tip, with its bolts.</summary>
    private static void Flange(OutpostShell s)
    {
        for (var i = 0; i + 1 < ShellSections.Length - 1; i++)
        {
            var (a, b) = (OnShell(ShellSections[i], ShellTo, 0.02f), OnShell(ShellSections[i + 1], ShellTo, 0.02f));
            s.Beam(a, b, 0.32f, 0.17f, OutpostStuff.Hull, 0.02f, V(0, 0.82f, -0.57f));
            var steps = (int)(Vector3.Distance(a, b) / 0.32f);
            for (var j = 0; j < steps && s.IsFine; j++)
            {
                var at = Vector3.Lerp(a, b, (j + 0.5f) / steps);
                s.Rod(at + V(0, -0.02f, 0.13f), at + V(0, 0.01f, 0.21f), 0.032f, OutpostStuff.Steel, 6);
            }
        }
    }

    /// <summary>A piece of a hoop on the shell.</summary>
    private static void Rib(OutpostShell s, float x, int part, Vector2 size, float chance)
    {
        var (a, b) = (OnShell(x, ShellDegrees(part), size.Y / 2), OnShell(x, ShellDegrees(part + 1), size.Y / 2));
        var middle = (a + b) / 2;
        s.Beam(a, b, size.X, size.Y, OutpostStuff.Hull, 0.012f, Vector3.Normalize(middle - V(middle.X, ShellMiddle.Y, ShellMiddle.X)));
    }

    /// <summary>What is on the shell's back toward the yard: what it was called, the lids that one reached the load by, plates over a tear, an antenna, and the lug that the line to the lander is tied in.</summary>
    private static void NoseMarks(OutpostShell s)
    {
        void On(float x, int part, Action build)
        {
            // As one sees it from the yard: x to the right is toward the east.
            var degrees = (ShellDegrees(part) + ShellDegrees(part + 1)) / 2;
            var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
            var at = V(x, ShellMiddle.Y, ShellMiddle.X) + (ShellRadius * MathF.Cos(MathF.PI * (ShellFrom - ShellTo) / 360 / ShellParts) * V(0, sin, cos));
            OutpostKit.In(s, new Matrix4x4(1, 0, 0, 0, 0, cos, -sin, 0, 0, sin, cos, 0, at.X, at.Y, at.Z, 1) * s.Frame, build);
        }

        On(4.4f, 9, () => s.Stencil("LV-7", 0, -0.36f, 0.72f, 0.1f, 0.008f));
        On(3.3f, 8, () =>
        {
            s.Worn = 1;
            s.Rounded(V(-0.65f, -0.42f, -0.01f), V(0.65f, 0.42f, 0.03f), 0.18f, OutpostStuff.Hull, 0.01f, 0.3f);
            OutpostKit.Bolts(s, V(-0.5f, 0.34f, 0.03f), V(0.5f, 0.34f, 0.03f), 7, 0.018f);
            OutpostKit.Bolts(s, V(-0.5f, -0.34f, 0.03f), V(0.5f, -0.34f, 0.03f), 7, 0.018f);
            s.Worn = 0;
            OutpostKit.Hold(s, V(-0.18f, 0, 0.03f), V(0.18f, 0, 0.03f));
        });
        On(6.5f, 7, () => OutpostKit.Patch(s, V(-0.8f, -0.42f, 0), V(0.7f, 0.4f, 0), 0.76f, 0.05f));
        On(7.3f, 8, () => OutpostKit.Patch(s, V(-0.4f, -0.4f, 0), V(0.45f, 0.42f, 0), 0.92f, -0.08f));
        On(1.8f, 6, () => OutpostKit.RoundLid(s, V(0, 0, 0.02f), 0.36f, 0.75f));
        var top = ShellMiddle.Y + ShellRadius;
        s.Box(V(0.2f, top - 0.1f, ShellMiddle.X - 0.12f), V(0.7f, top + 0.12f, ShellMiddle.X + 0.12f), OutpostStuff.Steel, 0.02f);
        s.Box(V(0.36f, top + 0.05f, ShellMiddle.X - 0.04f), V(0.54f, top + 0.34f, ShellMiddle.X + 0.04f), OutpostStuff.Painted, 0.02f);
        OutpostKit.Whip(s, V(1.5f, top - 0.05f, ShellMiddle.X), 2.6f);
        OutpostKit.Whip(s, V(1.85f, top - 0.05f, ShellMiddle.X), 1.4f);
        // What the loft breathes through, along the back.
        OutpostKit.Duct(s, [V(4.6f, top - 0.2f, ShellMiddle.X - 0.8f), V(4.6f, top + 0.32f, ShellMiddle.X - 0.8f), V(4.9f, top + 0.5f, ShellMiddle.X - 0.8f), V(6.6f, top + 0.5f, ShellMiddle.X - 0.8f), V(6.9f, top + 0.32f, ShellMiddle.X - 0.8f), V(6.9f, top - 0.2f, ShellMiddle.X - 0.8f)], 0.2f, 0.62f);
    }

    /// <summary>The wall that closes the mouth, in a little from its lip: a plate that was stiffened by ribs, and the loft's door in it.</summary>
    private static void NoseMouth(OutpostShell s, OutpostHouse house)
    {
        List<Vector3> wall = [.. Enumerable.Range(0, ShellParts + 1).Select(k => OnShell(0.05f, ShellDegrees(k), -0.02f)), V(0.05f, SouthTop + 0.05f, 6.92f)];
        s.Facet([.. wall], [.. wall.Select(p => new Vector2(p.Z, p.Y))], V(3, 5, ShellMiddle.X), Vector3.UnitZ, OutpostStuff.Hull, 0.62f);
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, SouthTop + 0.12f, -0.05f) * house.On(OutpostSide.West, 3.5f), () =>
        {
            OutpostKit.Hatch(s, 1.0f, 2.0f, 0.0f, 0);
            OutpostKit.Hold(s, V(0.72f, 0.8f, 0), V(0.72f, 1.5f, 0));
            foreach (var x in MouthRibs)
            {
                var high = ShellMiddle.Y - SouthTop - 0.25f + MathF.Sqrt(Math.Max((ShellRadius * ShellRadius) - ((x + 0.2f) * (x + 0.2f)), 0));
                s.Box(V(x - 0.035f, 0, -0.01f), V(x + 0.035f, Math.Min(high, x > 1.5f ? 3.6f : 9), 0.08f), OutpostStuff.Hull, 0.01f, 1, 0.62f);
            }

            foreach (var y in MouthBeams)
            {
                s.Box(V(-3.1f, y - 0.035f, -0.01f), V(y > 3 ? 2.8f : 3.1f, y + 0.035f, 0.07f), OutpostStuff.Hull, 0.01f, 0, 0.62f);
            }

            OutpostKit.Breather(s, V(-1.42f, 2.6f, 0), 0.62f, 0.62f);
            OutpostKit.Case(s, V(1.2f, 0.95f, 0), V(1.7f, 1.6f, 0.2f), 0.3f);
            OutpostKit.Feed(s, [V(1.45f, 1.6f, 0.1f), V(1.45f, 3.4f, 0.1f)], 0.03f);
            OutpostKit.Patch(s, V(-2.75f, 0.7f, 0), V(-2.05f, 1.5f, 0), 0.76f, 0.03f);
        });
    }

    /// <summary>The wall under the shell's edge, toward the yard: plate by plate between ribs, leaning in; and three windows, each in a snout of its own.</summary>
    private static void NoseFront(OutpostShell s)
    {
        s.Worn = 1;
        for (var i = 0; i + 2 < ShellSections.Length - 1; i++)
        {
            var (from, to) = (Math.Max(ShellSections[i], 0.05f), ShellSections[i + 1]);
            Vector3[] plate = [Front(from, false), Front(to, false), Front(to, true), Front(from, true)];
            var chance = (float)HighlandStone.Chance(i, 751);
            s.Facet(plate, [new(from, 0), new(to, 0), new(to, 3), new(from, 3)], V((from + to) / 2, SouthTop + 1, -3), Vector3.UnitX, i == 3 ? OutpostStuff.Tile : OutpostStuff.Hull, chance);
            s.Beam(Front(to, false), Front(to, true), 0.09f, 0.1f, OutpostStuff.Hull, 0.012f, Vector3.UnitZ);
            var (low, high) = (0.12f, 0.88f);
            foreach (var share in new[] { low, high })
            {
                var (a, b) = (Vector3.Lerp(plate[0], plate[3], share), Vector3.Lerp(plate[1], plate[2], share));
                OutpostKit.Bolts(s, a + V(0.12f, 0, 0.005f), b + V(-0.12f, 0, 0.005f), Math.Max(2, (int)((to - from) / 0.3f)), 0.016f);
            }
        }

        foreach (var (x, lamp) in new (float, byte)[] { (3.3f, 12), (6.45f, 0) })
        {
            OutpostKit.In(s, Matrix4x4.CreateTranslation(x, SouthTop + 1.35f, -0.42f) * s.Frame, () => OutpostKit.Pane(s, 0, 0.78f, 0.66f, 0.2f, lamp, 0.62f));
        }

        s.Worn = 0;
        OutpostKit.Breather(s, V(4.95f, SouthTop + 1.5f, -0.2f), 0.7f, 0.6f);
        OutpostKit.Pipe(s, [V(0.5f, SouthTop + 0.5f, 0.0f), V(7.0f, SouthTop + 0.5f, 0.0f)], 0.05f, OutpostStuff.Zinc, 1.3f);
        OutpostKit.Pipe(s, [V(0.5f, SouthTop + 0.64f, -0.02f), V(7.0f, SouthTop + 0.64f, -0.02f)], 0.026f, OutpostStuff.Black, 1.3f);

        // A point of this wall's foot or of its upper edge.
        static Vector3 Front(float x, bool isUp)
        {
            var p = isUp ? OnShell(x, ShellTo, -0.05f) : Drawn(x, new(6.92f, SouthTop + 0.06f));
            return V(x, p.Y, p.Z - 7);
        }
    }

    /// <summary>The way in: the hatch, over it a piece of the same nose on two struts with its lamp, a bench under the wall, and what stands there.</summary>
    private void SouthEntry(OutpostShell s, float wide, float high)
    {
        OutpostKit.Hatch(s, wide, high, 0.36f, 0);
        s.Bent([new(1.12f, 2.42f), new(0.92f, 2.6f), new(0.62f, 2.73f), new(0.3f, 2.79f), new(-0.02f, 2.8f)], -1.15f, 1.15f, 0.06f, OutpostStuff.Hull, OutpostStuff.Composite, 0.2f);
        foreach (var x in new[] { -1.06f, 1.06f })
        {
            s.Rod(V(x, 1.98f, 0.03f), V(x, 2.52f, 0.92f), 0.032f, OutpostStuff.Steel, 9);
            s.Box(V(x - 0.07f, 1.9f, -0.01f), V(x + 0.07f, 2.06f, 0.05f), OutpostStuff.Painted, 0.012f);
            OutpostKit.Hold(s, V(0.74f * x, 0.75f, 0), V(0.74f * x, 1.5f, 0), 0.09f);
        }

        var face = OutpostKit.Bar(s, V(0, 2.6f, 0.42f), 9, 0.8f);
        Light(9, OutpostLampSort.Hanging, face, -Vector3.UnitY + (0.25f * Vector3.TransformNormal(Vector3.UnitZ, s.Frame)), 7, 0.7f);
        // The step is a block that was printed with the wall, since the ground falls away from it, and a grating on that.
        s.Box(V(-0.62f, -1.1f, 0.02f), V(0.62f, -0.1f, 0.47f), OutpostStuff.Printed, 0.03f);
        s.Box(V(-0.6f, -0.1f, 0.02f), V(0.6f, 0.02f, 0.48f), OutpostStuff.Steel, 0.01f, 0);
        for (var z = 0.05f; z < 0.46f && s.IsFine; z += 0.055f)
        {
            s.Box(V(-0.56f, 0.015f, z), V(0.56f, 0.045f, z + 0.012f), OutpostStuff.Bright, 0, 0);
        }

        // A bench: a plank of hull on two blocks, worn where one sits to take off a boot.
        s.Box(V(1.35f, 0.36f, 0.04f), V(2.6f, 0.43f, 0.42f), OutpostStuff.Hull, 0.02f, 0, 0.75f);
        foreach (var x in new[] { 1.5f, 2.3f })
        {
            s.Box(V(x, -0.2f, 0.06f), V(x + 0.16f, 0.36f, 0.4f), OutpostStuff.Printed, 0.02f);
        }
    }

    /// <summary>The ground floor toward the yard. x goes with the plot's.</summary>
    private static void SouthFront(OutpostShell s)
    {
        OutpostKit.Case(s, V(8.55f, 1.2f, -0.02f), V(9.15f, 2.0f, 0.2f), 0.9f, true);
        OutpostKit.Feed(s, [V(8.75f, 2.0f, 0.09f), V(8.75f, SouthTop + 0.3f, 0.09f)], 0.035f);
        OutpostKit.Feed(s, [V(8.93f, 2.0f, 0.09f), V(8.93f, SouthTop + 0.3f, 0.09f)], 0.035f);
        OutpostKit.Bottles(s, V(2.25f, -0.1f, 0), 3, 1.45f);
        OutpostKit.HoseCoil(s, V(0.75f, 2.0f, 0), 0.21f, 4);
        OutpostKit.Pipe(s, [V(0.6f, 2.55f, 0.09f), V(6.2f, 2.55f, 0.09f)], 0.05f, OutpostStuff.Zinc, 1.2f);
        OutpostKit.Pipe(s, [V(4.75f, 2.42f, 0.07f), V(4.75f, 0.6f, 0.07f)], 0.028f, OutpostStuff.Painted);
        OutpostKit.Valve(s, V(2.6f, 2.55f, 0.09f), 0.05f);
        OutpostKit.Valve(s, V(4.75f, 1.15f, 0.07f), 0.032f, true);
        OutpostKit.Coupling(s, V(4.75f, 0.55f, 0), 0.045f);
        OutpostKit.Breather(s, V(11.2f, 2.35f, 0), 0.6f, 0.4f);
        OutpostKit.Patch(s, V(5.95f, 0.5f, 0), V(6.5f, 1.15f, 0), 0.75f, 0.04f);
        OutpostKit.TieDown(s, V(11.5f, 0.65f, 0));
        OutpostKit.TieDown(s, V(0.65f, 0.65f, 0));
        s.Stencil("4", 6.25f, 1.55f, 0.42f, 0.95f, 0.006f);
    }

    /// <summary>The short wall toward the gate, under the nose's tip. x goes from its south end toward lower values.</summary>
    private static void SouthEnd(OutpostShell s)
    {
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-1.35f, 0, 0) * s.Frame, () => OutpostKit.Ladder(s, 0.35f, SouthTop + 1.0f, 2.7f));
        OutpostKit.Pipe(s, [V(-5.9f, SouthTop, 0.09f), V(-5.9f, 1.0f, 0.09f)], 0.055f);
        OutpostKit.Valve(s, V(-5.9f, 1.6f, 0.09f), 0.045f, true);
        OutpostKit.Coupling(s, V(-5.9f, 0.95f, 0), 0.055f);
        OutpostKit.Case(s, V(-5.2f, 1.1f, -0.02f), V(-4.6f, 1.85f, 0.2f), 0.62f);
        OutpostKit.Breather(s, V(-2.4f, 0.4f, 0), 0.5f, 0.5f);
        OutpostKit.Patch(s, V(-2.5f, 2.2f, 0), V(-1.7f, 2.75f, 0), 0.92f, -0.03f);
    }
}
