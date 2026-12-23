using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// The weapon's own grip with a strap round the knuckles, from the trigger's guard down to a cap on the grip's foot: it takes the knocks, and the weapon does not fall from a hand that has let go. There is
/// room in it for the thickest glove.
/// </summary>
internal static class CarbineGuardedGrip
{
    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Grip("grip-guarded", "guarded grip", Build, Wears);

    private static (double X, double Y) On(CarbineLayout m, double down, double ahead = 0)
    {
        var (sin, cos) = m.Lean;
        return (m.Places.GripX - down * sin + ahead * cos, -m.Top - down * cos - ahead * sin);
    }

    /// <summary>How far down the frame's own grip goes, and how long and wide it is there: the cap goes round that.</summary>
    private static (double Down, double Long, double Wide) Foot(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        var points = m.Places.Grip.Build(m).SelectMany(b => b.Mesh.Positions.Chunk(3)).Select(p => (X: 1000.0 * p[0] - m.Places.GripX, Y: 1000.0 * p[1] + m.Top, Z: 1000.0 * p[2]))
            .Select(p => (Down: -p.X * sin - p.Y * cos, Ahead: p.X * cos - p.Y * sin, p.Z)).ToArray();
        var down = points.Max(p => p.Down);
        var last = points.Where(p => p.Down > down - 7).ToArray();
        return (down, 2 * last.Max(p => Math.Abs(p.Ahead)), 2 * last.Max(p => Math.Abs(p.Z)));
    }

    /// <summary>The strap's way, seen from the side: from the trigger's guard out ahead of the knuckles and back under them, bent softly.</summary>
    private static (double X, double Y)[] Strap(CarbineLayout m)
    {
        // As far ahead as a feed that is bulky leaves room for.
        var (ahead, under, down) = (m.Places.FeedX - 57, -m.Top - m.Places.Guard.Under, Foot(m).Down + 13);
        var foot = On(m, down, 19);
        (double X, double Y)[] way = [(ahead - 12, under - 4.6), (ahead - 1, under - 4.6), (ahead + 1, under - 40), (ahead - 22, foot.Y - 3), foot, On(m, down, -13)];
        // Every corner is cut off twice, and what is left of it is round.
        for (var times = 0; times < 2; times++)
        {
            (double X, double Y) Toward(int i, int to) => (way[i].X + 0.3 * (way[to].X - way[i].X), way[i].Y + 0.3 * (way[to].Y - way[i].Y));
            way = [way[0], .. Enumerable.Range(1, way.Length - 2).SelectMany(i => new[] { Toward(i, i - 1), Toward(i, i + 1) }), way[^1]];
        }

        return way;
    }

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        foreach (var body in m.Places.Grip.Build(m))
        {
            yield return body;
        }

        var ((sin, cos), foot) = (m.Lean, Foot(m));
        yield return new("knuckle strap", Sweep.Along(
            [.. Strap(m).Select(p => At(p.X, p.Y))], Profiles.RoundedRectangle(M(4.6), M(21), M(1.6), 1), CoarseCrease, Vector3.UnitZ), Treatment.Moulded) { Finished = FinishedAs.Bands };
        yield return new("grip cap", Boxed(new Vec(cos, -sin, 0), new Vec(0, 0, 1), 3, [.. new (double Down, double Less)[] { (foot.Down - 2.4, 1), (foot.Down - 1.4, 0), (foot.Down + 10, 0), (foot.Down + 12, 2) }.Select(p =>
            new Ring(new Vec(On(m, p.Down).X, On(m, p.Down).Y, 0), foot.Long + 2.4 - 2 * p.Less, foot.Wide + 2.4 - 2 * p.Less, 0.42 * foot.Wide - p.Less))]), Treatment.CastSteel);

        // Riveted to the guard, and with the cap on a long screw up into the grip.
        var (first, second) = (Strap(m)[0], Strap(m)[^1]);
        yield return new("knuckle strap screws", Join([
            Round(Axis.Y, (first.X + 2.5, first.Y, -5.5), 8, (-4, 2.4), (-3, 3.4), (5.6, 3.4), (6.6, 2.4)), Round(Axis.Y, (first.X + 2.5, first.Y, 5.5), 8, (-4, 2.4), (-3, 3.4), (5.6, 3.4), (6.6, 2.4)),
            Rod((second.X + 8 * cos - 4 * sin, second.Y - 8 * sin - 4 * cos, 0), (second.X + 8 * cos + 26 * sin, second.Y - 8 * sin + 26 * cos, 0), 4.5),
        ]), Treatment.PlatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (strap, ahead) = (Strap(m), m.Places.FeedX - 57);
        var (low, under) = (strap.Min(p => p.Y), -m.Top - m.Places.Guard.Under);
        return
        [
            // What the frame says of its own grip, but for the foot, which is under the cap.
            .. m.Places.Grip.Wears(m).Where(w => w.Cause == WearCause.Hands),
            CarbineWear.Knock("knuckle strap", At(ahead, under - 20), At(ahead - 8, low + 20), 18, 1),
            CarbineWear.Knock("grip cap", At(strap[^1].X, strap[^1].Y), At(strap[^2].X, strap[^2].Y), 24, 1),
            CarbineWear.Touch("knuckle strap", At(ahead - 3, under - 28), At(ahead - 7, under - 42), 12, 0.5),
            CarbineWear.Rub("knuckle strap", At(ahead, under - 24, -10), At(ahead - 24, low + 4, -10), 15, 0.8),
            CarbineWear.Dirt("knuckle strap", At(strap[0].X + 3, strap[0].Y), At(strap[0].X + 3, strap[0].Y), 14, 0.8),
            CarbineWear.Dirt("grip cap", At(On(m, 101, -20).X, On(m, 101, -20).Y), At(On(m, 101, 20).X, On(m, 101, 20).Y), 16, 0.7),
        ];
    }
}
