using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// Plain irons: a notch behind and a post in front, each let straight down into the body's top, with nothing between them and nothing under them but the body. Whoever has them has nothing on top.
/// </summary>
/// <remarks>
/// The sights on a rail stand high, since the eye is behind a helmet's visor and cannot come down to a weapon that has its stock at the shoulder. That does not hold for what is held out at arm's length: it is lifted until the
/// line is before the eye. So these have a line of their own (<see cref="CarbinePart.LowLine"/>), and go on any frame that has no stock and leaves its top free for them.
/// </remarks>
internal static class PlainIrons
{
    // How high over the body's top the line goes: no more than a post needs, to be seen over the notch's floor.
    private const double Line = 6;

    // How far down in the body they go.
    private const double Sunk = 1.3;

    // Half the notch's width and half the post's: the light on each side of the post is what one aims by.
    private const double Notch = 2.6;
    private const double Post = 1.6;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Sight("sight-irons", "plain irons", Build, Wears, bareRail: 0, lowLine: Line) with { IsOnlyWhereNamed = true };

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        const double low = Line - 3.4;
        // Both slope away to the front, and the post to the rear too, so that nothing catches in the sheath.
        (double X, double Over)[] cheek = [(14.4, Line - 1.2), (15.6, Line), (20, Line), (30, 1)];
        yield return new("rear sight", Join(
        [
            Ridge(m, Notch, 9, cheek), Ridge(m, -9, -Notch, cheek),
            // The notch's floor, whose sides are inside the cheeks; and a screw across, so that another can be put there.
            Ridge(m, -4, 4, [(15.2, low), (24, low)]),
            Bolt((21, m.Top + 0.8), 1.7, -9.7, 9.7),
        ]), Treatment.PhosphatedSteel);
        var end = m.Receiver;
        yield return new("front sight", Ridge(m, -6, 6, [(end - 30, 0.4), (end - 27, 1.6), (end - 12, 1.6), (end - 9.4, 0.5)]), Treatment.PhosphatedSteel);
        yield return new("sight post", Ridge(m, -Post, Post, [(end - 27, 1), (end - 15, Line), (end - 11.5, Line), (end - 10, Line - 1.6)]), Treatment.HardenedSteel);
    }

    /// <summary>A ridge along the body's top, between two distances to the right, that is so high over it at each place. What is outermost leans in as it rises; what is near the middle is upright.</summary>
    private static Mesh Ridge(CarbineLayout m, double left, double right, (double X, double Over)[] ridge)
    {
        static double Leans(double side, double rises) => Math.Abs(side) > 5 ? side - Math.Sign(side) * 0.16 * rises : side;
        var foot = m.Top - Sunk;
        return Bar([.. ridge.Select(r => (r.X, new[]
        {
            (right, foot), (Leans(right, r.Over + Sunk), m.Top + r.Over), (Leans(left, r.Over + Sunk), m.Top + r.Over), (left, foot),
        }))]);
    }

    private static WearPlace[] Wears(CarbineLayout m)
    {
        var (top, line, end) = (m.Top, m.Top + Line, m.Receiver);
        return
        [
            .. CarbineWear.BothSides(CarbineWear.Knock("rear sight", At(16, line - 0.5, 6), At(20, line - 0.5, 6), 8, 0.8)),
            CarbineWear.Knock("sight post", At(end - 15, line - 0.5), At(end - 11.5, line - 0.5), 8, 1),
            CarbineWear.Dirt("sight foot", At(end - 26, top + 1.6), At(end - 13, top + 1.6), 10, 0.7),
        ];
    }
}

/// <summary>
/// A grip of steel with a scale on each side, held by two screws: when the one is worn or broken another is screwed on, of whatever there is, and so the scales are in the finish's own material.
/// </summary>
internal static class PistolScaleGrip
{
    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Grip("grip-scales", "scaled grip", Build, m => m.Places.Grip.Wears(m).Concat(Wears(m))) with { IsOnlyWhereNamed = true };

    // Half as thick as the steel between the scales is.
    private const double Half = 13;

    // Down the axis from the receiver's underside: the length fore and aft, and half the thickness with the scales on. Round the palm it is the carbine's.
    // They begin under the magazine's catch, which is in the steel.
    private static readonly (double Down, double Length, double Out)[] Rings = [(18, 45.5, 15.4), (30, 46, 16), (58, 47.4, 17.4), (84, 48.6, 17.6), (97, 48, 16.4)];

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        var (fore, side, along) = (new Vec(cos, -sin, 0), new Vec(0, 0, 1), new Vector3((float)-sin, (float)-cos, 0));
        Vec On(double down, double ahead = 0) => new(m.OnGrip(down, ahead).X, m.OnGrip(down, ahead).Y, 0);
        yield return new("grip", Boxed(fore, side, 2,
            [new(On(-8), 45, 2 * Half, 6), .. Rings.Skip(1).Select(r => new Ring(On(r.Down), r.Length, 2 * Half, 7)), new(On(102), 45, 2 * Half - 2, 7)]), Treatment.PaintedDark);

        // Each is flat inside and bowed outside, and shows the steel before and behind it.
        Mesh Scale(int right) => Loft.Between(
            [.. Rings.Select(r =>
            {
                var (at, half) = (On(r.Down), r.Length / 2 - 3.4);
                (double Out, double Ahead)[] bow = [(Half - 1.5, -half), (Half + 0.9, -half), (r.Out, -0.45 * half), (r.Out, 0.45 * half), (Half + 0.9, half), (Half - 1.5, half)];
                return new Frame(At(at.X, at.Y), right * Vector3.UnitZ, fore.ToVector3(), [.. bow.Select(p => (M(p.Out), M(p.Ahead)))]);
            })],
            CoarseCrease);
        yield return new("grip scales", Join([Scale(1), Scale(-1)]), Treatment.MouldedForTheHand) { Finished = FinishedAs.Grip, Along = along };
        Mesh Screw(double down) => Round(Axis.Z, (On(down).X, On(down).Y, 0), 8, (-17.9, 3.6), (17.9, 3.6));
        yield return new("grip screws", Join([Screw(28), Screw(75)]), Treatment.PlatedSteel);
    }

    private static WearPlace[] Wears(CarbineLayout m) => CarbineWear.BothSides(
        CarbineWear.Dirt("grip screw", At(m.OnGrip(75).X, m.OnGrip(75).Y, 17.4), At(m.OnGrip(75).X, m.OnGrip(75).Y, 18), 9, 0.8));
}

/// <summary>
/// A magazine that goes up through the grip. Round the grip's foot is a wide mouth, so that a gloved hand finds the way; behind the guard is the catch, a ribbed button that is pressed from either side; and what the hand takes hold of and
/// strikes home is a thick foot.
/// </summary>
internal static class PistolGripMagazine
{
    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-grip", "grip magazine", Build, Wears, new CarbineFeed(FeedWay.InGrip)
    {
        Well = FeedWell.Feeds,
        // Nothing is thrown out: a port would let in what the seal keeps out.
        HasPort = false,
        Cases = CaseWay.None,
        Moves = ["magazine", "base plate"],
        // Along the grip, until what was highest up is past the mouth.
        Removal = m => new(new((float)m.OnGrip(m.Magazine + 20).X, (float)m.OnGrip(m.Magazine + 20).Y, 0), [new(-Out * m.Lean.Sin, -Out * m.Lean.Cos, 0)]),
    }) with { IsOnlyWhereNamed = true };

    private const double Out = 114;

    // The box: how long it is fore and aft, how thick, and how far down its foot begins from its own end.
    private const double Long = 33;
    private const double Thick = 20;
    private const double Foot = 11;

    // How far the catch's middle is ahead of the grip's axis, where the thumb comes to it.
    private const double CatchAhead = 11;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        var (fore, side) = (new Vec(cos, -sin, 0), new Vec(0, 0, 1));
        Ring On(double down, double along, double wide, double radius, double ahead = 0) => new(new(m.OnGrip(down, ahead).X, m.OnGrip(down, ahead).Y, 0), along, wide, radius);
        // The foot is on its way back to level below, so that it stands on a table.
        var (drop, run) = Math.SinCos(Math.Asin(sin) / 2);
        var level = new Vec(run, -drop, 0);
        yield return new("magazine", Boxed(fore, side, 2, On(-1, Long, Thick, 4), On(m.Magazine - Foot + 2, Long, Thick, 4)), Treatment.MouldedInHalves) { Finished = FinishedAs.Magazine };
        yield return new("base plate", Boxed(at => at < 2 ? (fore, side) : (level, side), 1,
            On(m.Magazine - Foot, 47, 28, 4), On(m.Magazine - 7.6, 53, 33, 6), On(m.Magazine - 2.5, 53, 33, 6), On(m.Magazine, 47, 28, 5)), Treatment.Moulded) { Finished = FinishedAs.MagazineBase };
        // It steps out from either grip at once, so that its edge is one straight line round it.
        yield return new("magazine well", Boxed(fore, side, 2, On(83.4, 44, 28, 8), On(84, 51.6, 36, 10), On(95, 54, 36.6, 10), On(98, 51.5, 33.5, 9)), Treatment.PaintedDark);
        // Flat and oblong, with ribs across it for a glove.
        Mesh Rib(double ahead) => Boxed(fore, side, 1, On(6.8, 2, 33.8, 0, ahead), On(13.2, 2, 33.8, 0, ahead));
        yield return new("magazine catch", Join(
            [Boxed(fore, side, 1, On(6, 16, 32.4, 2, CatchAhead), On(14, 16, 32.4, 2, CatchAhead)), Rib(CatchAhead - 4.5), Rib(CatchAhead), Rib(CatchAhead + 4.5)]), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var ((x, y), (sin, cos)) = (m.OnGrip(m.Magazine - 3), m.Lean);
        var (rim, (catchX, catchY)) = (m.OnGrip(96), m.OnGrip(10, CatchAhead));
        return
        [
            CarbineWear.Touch("magazine foot", At(x - 20 * cos, y + 20 * sin), At(x + 20 * cos, y - 20 * sin), 16, 0.7),
            CarbineWear.Knock("magazine foot", At(x - 24 * cos, y + 24 * sin), At(x + 24 * cos, y - 24 * sin), 18, 1),
            CarbineWear.Slide("magazine well", At(rim.X - 22 * cos, rim.Y + 22 * sin), At(rim.X + 22 * cos, rim.Y - 22 * sin), 18, 0.8, new((float)-sin, (float)-cos, 0)),
            .. CarbineWear.BothSides(CarbineWear.Touch("magazine catch", At(catchX, catchY, 14), At(catchX, catchY, 15), 9, 0.9)),
            CarbineWear.Dirt("magazine well", At(rim.X - 22 * cos, rim.Y + 22 * sin), At(rim.X + 22 * cos, rim.Y - 22 * sin), 20, 0.6),
        ];
    }
}
