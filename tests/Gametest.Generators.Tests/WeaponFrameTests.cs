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
    /// The very bits of the carbine's four first examples and of sixteen mixes in which every two of their parts meet, so that no frame that is added changes it unseen. As
    /// for the standard, they have only been worked out on Linux x64.
    /// </summary>
    [Theory]
    [InlineData(0, "A125937CD452300AF6797A82D6F7EF7725C84FB56335EE151A350DAFF6ECE26C")]
    [InlineData(2, "C7C29D64C0478611D999E466EE1A2CB45824A89CCACBB62CAB90D91B5E93CFC6")]
    [InlineData(17, "836BBEE919744A1207031C85EC8132EBE327C37E345F6FCED1969F44AFE04985")]
    public void TheCarbinesMixesAreTheSameToTheBit(int i, string hash)
    {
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
            .SelectMany(parts => CarbineTarget.Build(CarbineMixes.Listed[i], parts)).Select(b => $"{b.Name} {b.Treatment} {MeshAssert.Hash(b.Mesh)}"));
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
            Assert.All(f.Range.Least.Numbers.Zip(f.Range.Usual.Numbers, f.Range.Most.Numbers), n => Assert.True(n.First < n.Second && n.Second < n.Third));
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
