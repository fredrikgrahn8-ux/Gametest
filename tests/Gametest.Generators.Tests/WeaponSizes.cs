namespace Gametest.Generators.Tests;

/// <summary>In which sizes the tests ask the rules of a frame.</summary>
internal static class WeaponSizes
{
    /// <summary>Every number at one end of the frame's range or the other, in every combination: 256 sizes.</summary>
    public static WeaponSize[] Ends(WeaponFrame frame)
    {
        var (least, most) = (frame.Range.Least.Numbers(), frame.Range.Most.Numbers());
        return [.. Enumerable.Range(0, 1 << least.Count).Select(bits => WeaponSize.Of([.. least.Select((low, i) => (bits >> i & 1) == 0 ? low : most[i])]))];
    }

    /// <summary>The usual size, and those that the recipes from inside the carbine's ranges ask of the frame.</summary>
    public static WeaponSize[] Inner(WeaponFrame frame) => [frame.Range.Usual, .. CarbineMixes.Inner.Select(frame.Range.As)];

    /// <summary>Few sizes with much between them: sixteen of the ends, in which every two of the numbers come together in all four ways, and a few of those inside.</summary>
    public static WeaponSize[] Some(WeaponFrame frame)
    {
        // Eight of the fifteen sums, without carry, of four bits: any two of them differ, and so take all four pairs of values as often.
        int[] sums = [1, 2, 4, 8, 7, 11, 13, 14];
        var ends = Ends(frame);
        return [.. Enumerable.Range(0, 16).Select(four => ends[sums.Select((sum, i) => (int.PopCount(four & sum) & 1) << i).Sum()]), .. Inner(frame).Take(9)];
    }

    /// <summary>All of these.</summary>
    public static WeaponSize[] All(WeaponFrame frame) => [.. Ends(frame), .. Inner(frame)];
}
