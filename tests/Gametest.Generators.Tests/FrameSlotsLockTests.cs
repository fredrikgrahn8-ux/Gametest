using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>
/// The lock on the carbine and the rifle, made before a frame could say which slots it has: whatever is done for a weapon that lacks one, those that have all six are what they were. If it is red, what was
/// changed is wrong, and never the hash. What is asked is written out here by name and by key: a weapon, an example or a part that comes later is not in it, and turns nothing.
/// </summary>
public class FrameSlotsLockTests
{
    // Written out, and not asked of the enums: what is added to those is nothing of the long weapons'.
    private static readonly CarbineSlot[] Six = [CarbineSlot.Stock, CarbineSlot.Handguard, CarbineSlot.Sight, CarbineSlot.Muzzle, CarbineSlot.Feed, CarbineSlot.Grip];

    private static readonly FeedWay[] Ways = [FeedWay.Below, FeedWay.Left, FeedWay.Through, FeedWay.Top, FeedWay.BehindGrip, FeedWay.Forward, FeedWay.Socket];

    private static readonly WeaponFrame[] Frames = [CarbineLibrary.FindFrame("frame-carbine"), CarbineLibrary.FindFrame("frame-rifle")];

    private static readonly IReadOnlyList<(string Name, CarbineLine Line)> Listed = [.. new[]
    {
        "standard", "heavy", "smooth", "light", "close", "cell", "precise", "hunter's", "field", "carbine-least", "carbine-most", "rifle-least", "rifle-most", "short-box", "rear-feed",
    }.Select(name => WeaponListTests.Listed.Single(row => row.Name == name))];

    private static readonly CarbineExample[] Examples = [.. new[] { "standard", "heavy", "smooth", "light", "close", "cell", "precise", "hunter's", "field" }
        .Select(name => CarbineLibrary.Examples.Single(e => e.Name == name))];

    private static readonly CarbinePart[] Parts = [.. new[]
    {
        "stock-hook", "stock-solid", "stock-smooth", "stock-wooden", "stock-precise",
        "handguard-open", "handguard-ribbed", "handguard-smooth", "handguard-wooden", "handguard-free",
        "sight-tube", "sight-guarded", "sight-visor", "sight-trestle", "sight-telescope",
        "muzzle-rings", "muzzle-square", "muzzle-flush", "muzzle-slim", "muzzle-chambers",
        "feed-box", "feed-short", "feed-side", "feed-drum", "feed-rack", "feed-pair", "feed-tray", "feed-screw", "feed-strips", "feed-rear", "feed-cell",
        "grip-plain", "grip-upright", "grip-cord", "grip-guarded", "grip-thumb",
    }.Select(CarbineLibrary.Find)];

    private static CarbinePart[] In(CarbineSlot slot) => [.. Parts.Where(p => p.Slot == slot)];

    /// <summary>
    /// The meshes to the bit, the bodies' names and treatments and the wear places to the last digit, how it is held, its voice, its joints and what is refused in which words. A hash for each sort, so that it is seen
    /// what turned. The forms' own bits are known to be the same on every Linux x64, as <see cref="WeaponFrameTests"/> has them; what is written in digits is first rounded far below what is seen, so that the
    /// noise of the reckoning does not show.
    /// </summary>
    [Fact]
    public void EveryLongWeaponIsTheSameToTheBit()
    {
        // The numbers in the text are written the same whatever the computer's language is. Only this test's own flow is touched.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string[] now =
        [
            "the listed " + Hash(Listed.SelectMany(row => Whole(row.Name, row.Line.Mix, row.Line.Recipe))),
            "the examples " + Hash(Examples.SelectMany(e => Whole(e.Name, CarbineMix.Of(e), CarbineBench.Middle()))),
            "the parts " + Hash(EveryPart()),
            "the joints " + Hash(Joints()),
            "the refused " + Hash(Refused()),
            "at random " + Hash(AtRandom()),
        ];
        string[] was =
        [
            "the listed 2D9FC995FD5310E9BFE3C32C5D2030CFCE9B1B51A7585823C2DC3BAEDFD741DD",
            "the examples 07695334A93C920A4117634BC0CDDB04A55790614495916CEE606A8C58414F06",
            "the parts E6701CA51CB9A8EFC683306E79B9C058BD960488E254F38BC091BD16D5247EB7",
            "the joints 25D7AEF44F9A2759C120DBAC6D346DF9D2F49EF5DD61BC01C2F620F329AF5525",
            "the refused 3BCE05AE3C26EDBD54E78D9857082BA30A48FF0F8CA8022AC998453DDE625FDD",
            "at random A45A9FAA169299C0B447CB867A6A6B48A26A1BF645825CA6B7DD633EB429EB1F",
        ];
        Assert.True(was.SequenceEqual(now), $"these are now others:\n{string.Join('\n', now.Except(was))}");
    }

    /// <summary>The file that the owner has locked, written anew from their list: letter for letter.</summary>
    [Fact]
    public void TheListsMeasuresAreTheSame() => Assert.Equal(
        File.ReadAllText(Path.Combine(WeaponListTests.Root(), "measures", "weapons.tsv")).ReplaceLineEndings("\n"), WeaponMeasures.File(WeaponListTests.Listed));

    private static WeaponSize[] Sizes(WeaponFrame frame) => [frame.Range.Least, frame.Range.Usual, frame.Range.Most];

    private static IEnumerable<string> Whole(string name, CarbineMix mix, CarbineRecipe recipe)
    {
        var size = mix.Frame.Range.As(recipe);
        return
        [
            name, new CarbineLine(mix, recipe, null, null).Write(), mix.Example?.Name ?? "none", WeaponMeasures.Of(mix, recipe).ToLine(name), WeaponVoice.Of(mix, recipe).ToString(), mix.WhyNot(recipe) ?? "",
            .. Form(mix.Frame, size, mix.Parts, mix.Finish),
        ];
    }

    private static IEnumerable<string> Form(WeaponFrame frame, WeaponSize size, CarbineParts parts, CarbineFinish finish) =>
    [
        .. frame.Assemble(size, parts, finish).Select(b => $"{b.Name} {b.Treatment} {b.Finished} {b.Along} {MeshAssert.Hash(b.Mesh)}"),
        .. frame.WornPlaces(size, parts).Select(w => w.ToString()),
        .. Holding(new CarbineFit(frame, size).Held(parts), frame.Layout(size)),
    ];

    private static IEnumerable<string> Holding(WeaponHandling held, CarbineLayout m) =>
    [
        $"{held.WristOut} {held.IsTurned} {held.GripLower} {held.FingersUp} {held.ForefingerUp} {held.ForefingerIn} {held.TriggerIn} {held.LeansMore} {held.ButtIn} {held.MuzzleRaised} {held.HeadFurther}",
        .. held.Arms.Select(a => a.ToString()),
        .. held.ArmRooms(m).Concat(held.RoomsBesideTheStock(m)).Select(a => a.ToString()),
    ];

    /// <summary>Every part in the standard's place, on both frames in the least, the usual and the most size.</summary>
    private static IEnumerable<string> EveryPart() =>
        (from frame in Frames from size in Sizes(frame) from part in Parts select (frame, size, part)).AsParallel().AsOrdered()
            .Select(at => Form(at.frame, at.size, CarbineMixes.With(at.part), CarbineLibrary.AllFinishes[0]).Prepend($"{at.frame.Key} {at.part.Key} {at.part.Name}").ToArray()).AsSequential().SelectMany(lines => lines);

    private static IEnumerable<string> Joints()
    {
        static string Box(CarbineBox b) => $"{Told(b.Back)} {Told(b.Front)} {Told(b.Low)} {Told(b.High)} {Told(b.Left)} {Told(b.Right)}";
        static IEnumerable<string> Lines(CarbineJoint joint) =>
            [$"{joint.Slot} {joint.MostTriangles} {(joint.Frozen is { } point ? $"{point.Name} {Told(point.X)} {Told(point.Y)} {Told(point.Within)}" : "none")}", Box(joint.Socket), .. joint.Rooms.Select(Box)];
        foreach (var m in Frames.SelectMany(frame => Sizes(frame).Select(frame.Layout)))
        {
            yield return m.Measures.ToString();
            var lines = Six.SelectMany(slot => Lines(CarbineJoint.Of(slot, m))).Concat(Ways.SelectMany(way => Lines(CarbineJoint.Of(CarbineSlot.Feed, m, way)))).Concat(Parts.SelectMany(part => Lines(CarbineJoint.Of(part, m))));
            foreach (var line in lines)
            {
                yield return line;
            }
        }

        foreach (var frame in Frames)
        {
            foreach (var space in In(CarbineSlot.Feed).SelectMany(feed => frame.KeptFree(frame.Layout(frame.Range.Usual), CarbineLibrary.Standard.With(feed))))
            {
                yield return $"{space.Name} {space.IsLookedThrough} {space.For} {string.Join(' ', space.Holds)} {Box(space.Box)}";
            }
        }

        foreach (var way in Ways)
        {
            yield return $"{way}: {string.Join(' ', CarbineJoint.SharedBy(way))}";
        }
    }

    /// <summary>What cannot be, in the words that tell it: parts together, sizes, reaches, choices and lines.</summary>
    private static IEnumerable<string> Refused()
    {
        var pairs = from feed in In(CarbineSlot.Feed) from other in Parts where other.Slot != CarbineSlot.Feed select CarbineMixes.With(other).With(feed);
        var grips = from grip in In(CarbineSlot.Grip) from stock in In(CarbineSlot.Stock) select CarbineParts.Stored(grip.Key, stock.Key);
        CarbineParts[] asked = [.. pairs, .. grips];
        var told = Frames.SelectMany(frame => Sizes(frame).Select(size => (Frame: frame, Size: size))).AsParallel().AsOrdered().Select(at =>
        {
            var fit = new CarbineFit(at.Frame, at.Size);
            return asked.Select(parts => $"{at.Frame.Key} {parts}: {fit.WhyNot(parts)}").ToArray();
        });
        foreach (var line in told.SelectMany(lines => lines))
        {
            yield return line;
        }

        var (least, usual, most) = (new WeaponSize(280, 160, 220, 50, 200, 80, 60, 30), WeaponRange.Carbine.Usual, new WeaponSize(700, 270, 300, 80, 330, 250, 240, 70));
        for (var place = 0; place < 8; place++)
        {
            foreach (var wrong in new[] { 70, least.Numbers()[place] - 1, most.Numbers()[place] + 1 })
            {
                yield return Words(() => WeaponSize.Of([.. usual.Numbers().Select((number, at) => at == place ? wrong : number)]).Checked());
            }
        }

        foreach (var (barrel, reach) in new[] { (300, new WeaponReach(0.3, 0.7, 0)), (360, new WeaponReach(0, 0.5, 0)), (360, new WeaponReach(0.6, 0.5, 0)), (360, new WeaponReach(0.3, 0.5, 4)), (360, new WeaponReach(0.3, 0.5, -1)) })
        {
            yield return Words(() => new CarbineLayout(usual with { BarrelMm = barrel }, CarbineMeasures.Of(CarbineBench.Middle()), reach, CarbineTarget.Places));
        }

        yield return Words(() => CarbineTarget.Frame.Layout(usual with { BarrelMm = 70 }));
        yield return Words(() => CarbineParts.Of(CarbineLibrary.Standard.All.Skip(1)));
        yield return Words(() => CarbineParts.Of(CarbineLibrary.Standard.All.Append(CarbineLibrary.Find("stock-solid"))));
        yield return Words(() => CarbineParts.Stored("stock-hook", "stock-solid"));
        yield return Words(() => CarbineParts.Stored("stock-none"));
        yield return Words(() => CarbineLibrary.FindFrame("frame-none"));
        yield return Words(() => CarbineLibrary.Default((CarbineSlot)99));
        foreach (var line in new[] { "", "weighty: stock-solid", "stock-golden", "stock-hook, stock-solid", "frame-rifle, barrel 440", "family: standard, weighty", "standard, grip-thumb, feed-rear", "frame-rifle, frame-carbine" })
        {
            yield return Words(() => CarbineLine.Read(line));
        }
    }

    /// <summary>What a hundred turns of the dice give on each frame, so that nothing new is drawn and nothing is drawn in another order.</summary>
    private static IEnumerable<string> AtRandom() => Frames.SelectMany(frame =>
    {
        // Knuth's step, so that no two slots go in time with each other.
        var state = 20261231u;
        return Enumerable.Range(0, 100)
            .Select(_ => CarbineMix.Random(n => (int)((ulong)(state = state * 1664525 + 1013904223) * (ulong)n >> 32), frame, CarbineBench.Middle(), In)).Select(mix => new CarbineLine(mix, CarbineBench.Middle(), 0.5f, 2).Write());
    });

    private static string Words(Func<object> made)
    {
        var refused = Record.Exception(made);
        return refused is null ? "not refused" : $"{refused.GetType().Name} {refused.Message.ReplaceLineEndings("\n")}";
    }

    // Nought without a sign, whatever side of it the noise is on.
    private static string Told(double millimetres) => (Math.Round(millimetres, 6) + 0.0).ToString("F6", CultureInfo.InvariantCulture);

    private static string Hash(IEnumerable<string> lines) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
}
