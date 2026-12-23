using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>
/// That the frame is a choice as the parts are: any part goes on any frame, a frame is added by one entry, and the carbine is what it was.
/// </summary>
public class WeaponFrameTests
{
    /// <summary>The frames, and one that only the tests know of.</summary>
    private static IEnumerable<WeaponFrame> Frames => CarbineLibrary.AllFrames.Append(PlainFrame.Frame);

    /// <summary>
    /// The very bits, the grain, what it is made of and the wear of the six first examples, and of 25 mixes on each weapon in which every two of their parts meet, so that nothing that is
    /// added to the library changes them unseen. In what order the bodies and the places come says nothing of how they look. As for the standard, they have only been worked out on Linux x64.
    /// </summary>
    [Theory]
    [InlineData(0, "175532D2117DAAFD19FD9F72FEF324EE250BECC8DEC0A1431DF8DF4767D33ED2")]
    [InlineData(2, "488C3134334F9C4204B15846A77BE7D88420A9B88B20D29DA0505033E8C9F94F")]
    [InlineData(17, "BBDCFBD3E1610CDA78E45D3F069AF299E639C971AC86D9995F6646AF1369A120")]
    public void TheFirstWeaponsAreTheSameToTheBit(int i, string hash)
    {
        // The numbers in the text are written the same whatever the computer's language is. Only this test's own flow is touched.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var examples = FirstExamples.Select(e => (e.Frame, e.Parts, e.Finish));
        // Of five things a sum round and round, with one of them taken once, twice or thrice, tells any two apart.
        var mixes = from frame in FirstFrames
                    from a in Enumerable.Range(0, 5)
                    from b in Enumerable.Range(0, 5)
                    select (frame, new[] { FirstParts[0][a], FirstParts[1][b], FirstParts[2][(a + b) % 5], FirstParts[3][(a + 2 * b) % 5] }, FirstFinishes[(a + b) % 4]);
        var text = string.Join("\n\n", examples.Concat(mixes).Select(asked =>
        {
            var (frame, parts, finish) = (CarbineLibrary.FindFrame(asked.Item1), CarbineParts.Stored(asked.Item2), CarbineLibrary.FindFinish(asked.Item3));
            var size = frame.Range.As(CarbineMixes.Listed[i]);
            return string.Join('\n', frame.Assemble(size, parts, finish).Select(b => $"{b.Name} {b.Treatment} {b.Along} {MeshAssert.Hash(b.Mesh)}")
                .Concat(frame.WornPlaces(size, parts).Select(w => w.ToString())).Order(StringComparer.Ordinal));
        }));
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(text))));
    }

    /// <summary>So many triangles have they had since they were made; and a line that was written of them then still opens them.</summary>
    [Theory]
    [InlineData(0, 3808)]
    [InlineData(1, 4116)]
    [InlineData(2, 4236)]
    [InlineData(3, 4244)]
    [InlineData(4, 4708)]
    [InlineData(5, 4660)]
    public void ALineOfTheFirstExamplesOpensTheSameWeapon(int place, int triangles)
    {
        var (name, frame, parts, finish) = FirstExamples[place];
        string[] words = [.. frame == "frame-carbine" ? [] : new[] { frame }, .. parts, finish, "0.35"];
        var known = CarbineLine.Read($"{name}: {string.Join(", ", words)}").Mix;
        Assert.Equal((frame, finish), (known.Frame.Key, known.Finish.Key));
        Assert.Equal(triangles, known.Frame.Assemble(known.Frame.Range.Usual, known.Parts, known.Finish).Sum(b => b.Mesh.Indices.Length / 3));
        // Also under a name that nobody knows any more, and with nothing but the parts.
        Assert.All(new[] { $"weighty: {string.Join(", ", words)}", string.Join(", ", words) }, line =>
        {
            var read = CarbineLine.Read(line).Mix;
            Assert.Equal(known.Parts.All, read.Parts.All);
            Assert.Same(known.Frame, read.Frame);
        });
    }

    // Everything that there was when feeds and grips were the frames' own.
    private static readonly string[][] FirstParts =
    [
        ["stock-hook", "stock-solid", "stock-smooth", "stock-wooden", "stock-precise"],
        ["handguard-open", "handguard-ribbed", "handguard-smooth", "handguard-wooden", "handguard-free"],
        ["sight-tube", "sight-guarded", "sight-visor", "sight-trestle", "sight-telescope"],
        ["muzzle-rings", "muzzle-square", "muzzle-flush", "muzzle-slim", "muzzle-chambers"],
    ];

    private static readonly string[] FirstFrames = ["frame-carbine", "frame-rifle"];

    private static readonly string[] FirstFinishes = ["finish-green", "finish-dark-grey", "finish-pale-grey", "finish-sand"];

    private static readonly (string Name, string Frame, string[] Parts, string Finish)[] FirstExamples =
    [
        ("standard", "frame-carbine", ["stock-hook", "handguard-open", "sight-tube", "muzzle-rings"], "finish-green"),
        ("heavy", "frame-carbine", ["stock-solid", "handguard-ribbed", "sight-guarded", "muzzle-square"], "finish-dark-grey"),
        ("smooth", "frame-carbine", ["stock-smooth", "handguard-smooth", "sight-visor", "muzzle-flush"], "finish-pale-grey"),
        ("light", "frame-carbine", ["stock-wooden", "handguard-wooden", "sight-trestle", "muzzle-slim"], "finish-sand"),
        ("precise", "frame-rifle", ["stock-precise", "handguard-free", "sight-telescope", "muzzle-chambers"], "finish-dark-grey"),
        ("hunter's", "frame-rifle", ["stock-wooden", "handguard-wooden", "sight-telescope", "muzzle-slim"], "finish-sand"),
    ];

    /// <summary>Of the carbine, whose sizes are the recipe's, this and more is asked in <see cref="CarbinePartsTests"/>.</summary>
    [Fact]
    public void EveryPartFitsEveryFrame()
    {
        Assert.DoesNotContain(CarbineLibrary.AllFrames, f => f.Key == PlainFrame.Frame.Key || f.Name == PlainFrame.Frame.Name);
        // Every part in the standard's place in some sizes, and every two parts together in the usual one.
        var asked = Frames.Where(f => f != CarbineTarget.Frame)
            .SelectMany(f => WeaponSizes.Some(f).Select(size => (Frame: f, Size: size, IsUsual: size == f.Range.Usual))).ToArray();
        string[] wrong = [.. asked.AsParallel().SelectMany(a =>
        {
            var (rules, fit) = (new CarbineRules(a.Frame, a.Size), new CarbineFit(a.Frame, a.Size));
            var choices = CarbineMixes.Each(fit);
            return (a.IsUsual ? choices.Concat(CarbineMixes.EveryPairThatFits(fit)) : choices).Select(rules.Report).Where(r => r.Length > 0).Concat(rules.FrameFaults()).ToArray();
        })];
        Assert.True(wrong.Length == 0, $"{wrong.Length} weapons break a rule:\n{string.Join("\n", wrong.Take(12))}");
    }

    /// <summary>As narrow and as few as a part's: see <see cref="WearSeams"/>.</summary>
    [Fact]
    public void TheSeamsInTheWearOfAFramesOwnBodiesAreNarrowAndFew() => Assert.All(
        from frame in CarbineLibrary.AllFrames from size in WeaponSizes.Inner(frame).Take(6) select (frame, size), asked =>
        {
            var bodies = asked.frame.Build(asked.frame.Layout(asked.size), CarbineLibrary.Standard, CarbineLibrary.AllFinishes[0]);
            Assert.Equal("", WearSeams.Fault(bodies, WearSeams.MostOfAPart));
        });

    /// <summary>Every key that has ever been released: see the parts' list in <see cref="CarbinePartsTests"/>.</summary>
    [Fact]
    public void EveryFrameEverReleasedIsStillThere()
    {
        string[] released = ["frame-carbine", "frame-rifle"];
        Assert.All(released, key => Assert.Equal(key, CarbineLibrary.FindFrame(key).Key));
        Assert.Equal(CarbineLibrary.AllFrames.Select(f => f.Key).Order(StringComparer.Ordinal), released.Order(StringComparer.Ordinal));
        Assert.Equal(CarbineLibrary.AllFrames.Count, CarbineLibrary.AllFrames.Select(f => f.Name).Distinct().Count());
        Assert.All(CarbineLibrary.AllFrames, f => Assert.Equal(!f.IsRetired, CarbineLibrary.Frames.Contains(f)));
        Assert.Throws<ArgumentException>(() => CarbineLibrary.FindFrame("no-such-key"));
    }

    [Fact]
    public void ARecipeAsksAsMuchOfAnyFrameAsOfTheCarbine()
    {
        Assert.All(CarbineMixes.Every, r => Assert.Equal(WeaponSize.Of(r), CarbineTarget.Frame.Range.As(r)));
        Assert.All(Frames, f =>
        {
            Assert.Equal(f.Range.Usual, f.Range.As(CarbineBench.Middle()));
            Assert.Equal(f.Range.Least, f.Range.As(CarbineMixes.Ends[0]));
            Assert.Equal(f.Range.Most, f.Range.As(CarbineMixes.Ends[^1]));
            Assert.All(f.Range.Least.Numbers().Zip(f.Range.Usual.Numbers(), f.Range.Most.Numbers()), n => Assert.True(n.First < n.Second && n.Second < n.Third));
        });
    }

    [Fact]
    public void AMixAndItsLineKeepTheFrame()
    {
        Assert.All(CarbineLibrary.AllFrames, frame =>
        {
            var mix = CarbineMix.Of(CarbineLibrary.Examples[0]) with { Frame = frame };
            var line = new CarbineLine(mix, CarbineBench.Middle(), 0.35f, 1).Write();
            Assert.Equal(frame != CarbineTarget.Frame, line.Contains(frame.Key, StringComparison.Ordinal));
            Assert.Same(frame, CarbineLine.Read(line).Mix.Frame);
            Assert.Same(frame, CarbineLine.Read(frame.Key).Mix.Frame);
            Assert.Throws<FormatException>(() => CarbineLine.Read($"{line}, {frame.Key}, {frame.Key}"));
        });
        Assert.All(CarbineLibrary.Examples, e =>
        {
            Assert.Contains(e.Frame, CarbineLibrary.AllFrames);
            Assert.Same(e.Frame, CarbineMix.Of(e).Frame);
        });
        Assert.Null((CarbineMix.Of(CarbineLibrary.Examples[0]) with { Frame = PlainFrame.Frame }).Example);
    }

    [Fact]
    public void ALeverOfAFrameIsOnABodyThatItHas() => Assert.All(Frames.Where(f => f.LeverArc is not null), f =>
    {
        var m = f.Layout(f.Range.Usual);
        Assert.Contains(f.Build(m, CarbineLibrary.Standard, CarbineLibrary.AllFinishes[0]), b => b.Name == f.LeverArc!(m).Body);
    });

    /// <summary>A line on a rifle tells the rifle's own millimetres, in whatever order the words come, and a carbine's line is what it was.</summary>
    [Fact]
    public void ALineTellsTheShownWeaponsOwnLengths()
    {
        var rifle = CarbineLibrary.FindFrame("frame-rifle");
        var read = CarbineLine.Read("barrel 650, magazine 100, stock-solid, frame-rifle, grip-angle 9.5, 0.35");
        var size = rifle.Range.As(read.Recipe);
        Assert.Equal((650, 100, 95, 270), (size.BarrelMm, size.MagazineMm, size.GripAngleTenthDeg, size.ReceiverMm));
        Assert.EndsWith(", 0.35, barrel 650, grip-angle 9.5, magazine 100", read.Write(), StringComparison.Ordinal);
        Assert.Equal(440, CarbineLine.Read("stock-solid, barrel 440").Recipe.BarrelMm);
        var wrong = Assert.Throws<FormatException>(() => CarbineLine.Read("frame-rifle, barrel 440"));
        Assert.Contains("is from 540 to 700 mm, not 440", wrong.Message, StringComparison.Ordinal);
        Assert.Contains("no frame, part", Assert.Throws<FormatException>(() => CarbineLine.Read("frame-gun, stock-solid")).Message, StringComparison.Ordinal);

        // Every length there is on any frame comes back, though the recipe that carries it may be another one that gives the same.
        foreach (var frame in CarbineLibrary.AllFrames)
        {
            foreach (var (place, slider) in CarbineBench.Sliders.Index())
            {
                for (var length = frame.Range.Least.Numbers()[place]; length <= frame.Range.Most.Numbers()[place]; length++)
                {
                    var asked = CarbineBench.With(CarbineBench.Middle(), slider.Key, frame.Range.AsOnTheCarbine(place, length)!.Value);
                    Assert.Equal(length, frame.Range.As(asked).Numbers()[place]);
                    var line = new CarbineLine(CarbineMix.Of(CarbineLibrary.Examples[0]) with { Frame = frame }, asked, null, null).Write();
                    Assert.Equal(frame.Range.As(asked), frame.Range.As(CarbineLine.Read(line).Recipe));
                }
            }
        }
    }

    /// <summary>The bench's weapons: each has examples of its own, begins with the first of them, and has sliders in its own numbers that each stand where they are put.</summary>
    [Fact]
    public void ThePickedWeaponBeginsWithItsFirstExampleAndHasItsOwnSliders()
    {
        Assert.Equal(CarbineLibrary.Examples, CarbineLibrary.AllFrames.SelectMany(CarbineLibrary.ExamplesOf));
        Assert.All(CarbineLibrary.Frames, frame =>
        {
            Assert.All(CarbineLibrary.ExamplesOf(frame), e => Assert.Same(frame, e.Frame));
            Assert.Same(CarbineLibrary.ExamplesOf(frame)[0], CarbineMix.FirstOf(frame).Example);
            var (sliders, usual) = (CarbineBench.SlidersOf(frame.Range), frame.Range.As(CarbineBench.Middle()).Numbers());
            Assert.Equal(CarbineBench.Sliders.Select(s => (s.Key, s.Label, s.Unit, s.Scale)), sliders.Select(s => (s.Key, s.Label, s.Unit, s.Scale)));
            foreach (var (place, slider) in sliders.Index())
            {
                Assert.All(new[] { slider.Min, slider.Min + 1, slider.Max }, own =>
                {
                    var numbers = frame.Range.As(CarbineBench.With(CarbineBench.Middle(), frame.Range, place, own)).Numbers();
                    Assert.Equal(usual.Select((n, i) => i == place ? own : n), numbers);
                });
                Assert.Throws<ArgumentOutOfRangeException>(() => CarbineBench.With(CarbineBench.Middle(), frame.Range, place, slider.Max + 1));
            }
        });
        Assert.Equal(CarbineBench.Sliders, CarbineBench.SlidersOf(WeaponRange.Carbine));

        // A frame may come before its examples.
        var first = CarbineMix.FirstOf(PlainFrame.Frame);
        Assert.Same(PlainFrame.Frame, first.Frame);
        Assert.Equal(CarbineLibrary.Standard.All, first.Parts.All);
    }

    [Fact]
    public void AFrameThatThePartsAreNotMadeForIsRefusedAndSaysWhy()
    {
        var usual = PlainFrame.Frame.Range.Usual;
        Assert.All(Frames, f => Assert.All(WeaponSizes.Ends(f), size => Assert.NotNull(f.Layout(size))));
        string Refused(WeaponSize size, WeaponReach reach) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new CarbineLayout(size, CarbineMeasures.Of(CarbineBench.Middle()), reach, CarbineTarget.Places)).Message;
        Assert.Contains("made for long weapons: a frame's barrel is from 280 to 700, not 120", Refused(usual with { BarrelMm = 120 }, WeaponReach.Carbine), StringComparison.Ordinal);
        Assert.Contains("a frame's stock is from 200", Refused(usual with { StockMm = 80 }, WeaponReach.Carbine), StringComparison.Ordinal);
        Assert.Contains("mm of the barrel bare", Refused(usual with { BarrelMm = 300 }, new WeaponReach(0.3, 0.7, 0)), StringComparison.Ordinal);
        Assert.Contains("radius of at least 8 mm", Refused(usual, new WeaponReach(0.3, 0.5, 4)), StringComparison.Ordinal);
    }

    [Fact]
    public void ANullIsRefused()
    {
        var size = PlainFrame.Frame.Range.Usual;
        Assert.Throws<ArgumentNullException>(() => PlainFrame.Frame.Assemble(null!, CarbineLibrary.Standard));
        Assert.Throws<ArgumentNullException>(() => PlainFrame.Frame.Assemble(size, null!));
        Assert.Throws<ArgumentNullException>(() => PlainFrame.Frame.WornPlaces(null!, CarbineLibrary.Standard));
        Assert.Throws<ArgumentNullException>(() => PlainFrame.Frame.WornPlaces(size, null!));
        Assert.Throws<ArgumentNullException>(() => WeaponSize.Of((CarbineRecipe)null!));
        Assert.Throws<ArgumentException>(() => WeaponSize.Of([1, 2, 3]));
    }
}
