namespace Gametest.Generators;

/// <content>The stock: neck, body, comb and butt pad.</content>
public static partial class CarbineTarget
{
    private static IEnumerable<TargetPart> Stock(Layout m)
    {
        var (top, height) = (m.Top, m.Height);
        var pad = -m.Stock + 16;
        var front = -40.0;
        var toe = -top - 46;
        yield return new("stock neck", Along(2, 2,
            new(front - 10, -0.24 * height, 0.32 * height, 13, 6, 6), new(4, -0.3 * height, 0.36 * height, 15.5, 7, 7)), TargetSurface.Steel);

        // The body is an open frame: a beam behind the receiver, a brace from under it down to the toe, and a post
        // before the shoulder that ties them together.
        var (under, over) = (-0.33 * height, top - 7);
        Section Beam(double x, double lower, double less) => new(x, lower + less, over - less, 18 - less, 7, 5);
        Section Brace(double x, double lower, double upper) => new(x, lower, upper, 14.5, 4, 4);
        var post = pad + 24;
        yield return new("stock body", Join([
            Along(3, 2, Beam(pad - 3, -0.12 * height, 0), Beam(front - 30, under, 0), Beam(front - 2, under, 0), Beam(front, under, 2)),
            Along(1, 1, Brace(front - 8, under - 2, under + 14), Brace(pad - 1, toe + 1, toe + 29)),
            Along(1, 1, new(pad - 2, toe, 0, 17, 5, 5), new(post, toe + 3, 0, 16, 5, 5)),
        ]), TargetSurface.Polymer);

        // The comb lies on the beam with a gap along it, and carries on the line of the receiver's roof.
        Section Comb(double x, double lower) => new(x, over - 3, top + 3 - lower, 15.6 - 0.3 * lower, 7 - 0.6 * lower, 1);
        yield return new("comb", Along(3, 0,
            Comb(pad + 14, 4), Comb(pad + 20, 0), Comb(front - 22, 0), Comb(front - 8, 6)), TargetSurface.Polymer);

        Section Pad(double x, double less) => new(x, toe - 3 + less, over + 1 - less, 20 - less, 8, 8);
        yield return new("butt pad", Along(3, 3,
            Pad(-m.Stock, 3.5), Pad(-m.Stock + 4, 0), Pad(pad, 0)), TargetSurface.Rubber);
    }
}
