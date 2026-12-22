namespace Gametest.Generators.Tests;

public class CarbineMixTests
{
    private static CarbineMix Standard => CarbineMix.Of(CarbineLibrary.Examples[0]);

    [Fact]
    public void AnExampleIsKnownAgainAndOneChangeMakesItAMixOfOnesOwn()
    {
        Assert.All(CarbineLibrary.Examples, e => Assert.Same(e, CarbineMix.Of(e).Example));
        foreach (var slot in Enum.GetValues<CarbineSlot>())
        {
            var other = CarbineLibrary.In(slot).First(p => p != Standard.Parts[slot]);
            var mixed = Standard with { Parts = Standard.Parts.With(other) };
            Assert.Null(mixed.Example);
            // And changed back it is the example again, though its list of parts is another object.
            Assert.Same(CarbineLibrary.Examples[0], (mixed with { Parts = mixed.Parts.With(CarbineLibrary.Standard[slot]) }).Example);
        }

        Assert.Null((Standard with { Finish = CarbineLibrary.Finishes[^1] }).Example);
    }

    [Fact]
    public void TheLineSaysWhatItIsMadeOf()
    {
        var heavy = CarbineMix.Of(CarbineLibrary.Examples.Single(e => e.Name == "heavy"));
        Assert.Equal("heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, dark grey, 0.35", heavy.Line(0.35f, 1));
        Assert.Equal("heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, dark grey, 1.00, copy 7", heavy.Line(1, 7));
        var own = heavy with { Finish = CarbineLibrary.FindFinish("finish-sand") };
        Assert.Equal("own mix: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, sand, 0.00", own.Line(0, 1));
    }

    [Fact]
    public void ALineThatWasWrittenDownGivesTheSameCarbineBack()
    {
        foreach (var finish in CarbineLibrary.AllFinishes)
        {
            foreach (var parts in CarbineMixes.EveryPair().Where(p => p.All.All(CarbineLibrary.All.Contains)))
            {
                var mix = new CarbineMix(parts, finish);
                var (read, condition, copy) = CarbineMix.Read(mix.Line(0.65f, 12));
                Assert.Equal(parts.Keys, read.Parts.Keys);
                Assert.Same(finish, read.Finish);
                Assert.Equal(0.65f, condition!.Value, 1e-6f);
                Assert.Equal(12, copy);
            }
        }
    }

    [Fact]
    public void ALineMaySayLessAndInAnyOrder()
    {
        var (mix, condition, copy) = CarbineMix.Read(" finish-sand ,  stock-wooden");
        Assert.Equal("stock-wooden", mix.Parts[CarbineSlot.Stock].Key);
        Assert.Equal(CarbineLibrary.Default(CarbineSlot.Sight), mix.Parts[CarbineSlot.Sight]);
        Assert.Equal("finish-sand", mix.Finish.Key);
        Assert.Null(condition);
        Assert.Null(copy);
        Assert.Same(CarbineLibrary.Finishes[0], CarbineMix.Read("muzzle-slim").Mix.Finish);
        // An example's name alone is the example.
        Assert.All(CarbineLibrary.Examples, e => Assert.Same(e, CarbineMix.Read(e.Name).Mix.Example));
    }

    [Theory]
    [InlineData("stock-golden")]
    [InlineData("stock-hook, stock-solid")]
    [InlineData("sand, green")]
    [InlineData("stock-hook, 1.5")]
    [InlineData("stock-hook, NaN")]
    [InlineData("stock-hook, 0.1, 0.2")]
    [InlineData("stock-hook, copy many")]
    [InlineData("stock-hook, copy 70000")]
    [InlineData("")]
    public void ALineThatCannotBeReadIsRefused(string line) => Assert.Throws<FormatException>(() => CarbineMix.Read(line));

    [Fact]
    public void ARandomMixMayHaveAnyPartAndAnyFinish()
    {
        // The highest and the lowest that may be drawn, and each place in turn.
        Assert.Equal(CarbineLibrary.Finishes[^1], CarbineMix.Random(n => n - 1).Finish);
        Assert.Equal(CarbineLibrary.Standard.Keys, CarbineMix.Random(_ => 0).Parts.Keys);
        var turn = 0;
        var mixes = Enumerable.Range(0, 200).Select(_ => CarbineMix.Random(n => turn++ / 3 % n)).ToArray();
        Assert.All(CarbineLibrary.All.Where(p => !p.IsRetired), p => Assert.Contains(mixes, m => m.Parts.All.Contains(p)));
        Assert.All(CarbineLibrary.Finishes, f => Assert.Contains(mixes, m => m.Finish == f));
        Assert.Throws<ArgumentNullException>(() => CarbineMix.Random(null!));
    }
}
