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
    /// The very bits, the grain and the wear of the carbine's four first examples and of sixteen mixes in which every two of their parts meet, so that no frame that is added changes it unseen. As
    /// for the standard, they have only been worked out on Linux x64.
    /// </summary>
    [Theory]
    [InlineData(0, "A71BF286DC090B04AAE3D7EA57BD70F086DECD890EE191E1607E4524F5E2B14A")]
    [InlineData(2, "18EA17432649EDDC8F03A252186637040E26A058E91C4214E78FEE627FF627DD")]
    [InlineData(17, "825B4D19BB5A0B7A5BD1950BE4A5D3546EFD8E6D092C2D1D9E2884D5EF062634")]
    public void TheCarbinesMixesAreTheSameToTheBit(int i, string hash)
    {
        // The numbers in the text are written the same whatever the computer's language is. Only this test's own flow is touched.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string[][] keys =
        [
            ["stock-hook", "stock-solid", "stock-smooth", "stock-wooden"],
            ["handguard-open", "handguard-ribbed", "handguard-smooth", "handguard-wooden"],
            ["sight-tube", "sight-guarded", "sight-visor", "sight-trestle"],
            ["muzzle-rings", "muzzle-square", "muzzle-flush", "muzzle-slim"],
        ];
        var examples = Enumerable.Range(0, 4).Select(k => CarbineParts.Stored(keys.Select(slot => slot[k])));
        // Of four things two sums without carry tell any two apart: a field of four elements.
        int[] twice = [0, 2, 3, 1];
        var mixes = Enumerable.Range(0, 16).Select(k => (A: k / 4, B: k % 4))
            .Select(k => CarbineParts.Stored(keys[0][k.A], keys[1][k.B], keys[2][k.A ^ k.B], keys[3][k.A ^ twice[k.B]]));
        var text = string.Join('\n', examples.Concat(mixes)
            .SelectMany(parts => CarbineTarget.Build(CarbineMixes.Listed[i], parts).Select(b => $"{b.Name} {b.Treatment} {b.Along} {MeshAssert.Hash(b.Mesh)}")
                .Concat(CarbineTarget.WearPlaces(CarbineMixes.Listed[i], parts).Select(w => w.ToString()))));
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(text))));
    }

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
            var rules = new CarbineRules(a.Frame, a.Size);
            var choices = Enum.GetValues<CarbineSlot>().SelectMany(CarbineMixes.In).Select(CarbineLibrary.Standard.With);
            return (a.IsUsual ? choices.Concat(CarbineMixes.EveryPair()) : choices).Select(rules.Report).Where(r => r.Length > 0).Concat(rules.FrameFaults()).ToArray();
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
            Assert.Throws<ArgumentOutOfRangeException>(() => new CarbineLayout(size, CarbineMeasures.Of(CarbineBench.Middle()), reach)).Message;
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
