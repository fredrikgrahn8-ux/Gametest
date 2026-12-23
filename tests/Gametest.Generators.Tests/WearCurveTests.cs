namespace Gametest.Generators.Tests;

public class WearCurveTests
{
    public static TheoryData<WearCause> Causes() => [.. Enum.GetValues<WearCause>()];

    [Fact]
    public void EveryCauseHasOneCurveInTheCausesOrder() =>
        Assert.Equal(Enum.GetValues<WearCause>(), WearCurve.All.Select(c => c.Cause));

    [Theory]
    [MemberData(nameof(Causes))]
    public void NothingIsWornWhenNewAndAllWhenHardUsed(WearCause cause)
    {
        var curve = WearCurve.All[(int)cause];
        Assert.InRange(curve.Start, 0.01f, 0.5f);
        Assert.InRange(curve.Amount(0), 0f, 0f);
        Assert.InRange(curve.Amount(curve.Start), 0f, 0f);
        Assert.Equal(1f, curve.Amount(1), 1e-6f);
        Assert.InRange(curve.Amount(-3), 0f, 0f);
        Assert.Equal(1f, curve.Amount(7), 1e-6f);
    }

    [Theory]
    [MemberData(nameof(Causes))]
    public void MoreUseOnlyAddsWear(WearCause cause)
    {
        var curve = WearCurve.All[(int)cause];
        var amounts = Enumerable.Range(0, 101).Select(i => curve.Amount(i / 100f)).ToArray();
        Assert.All(amounts.Zip(amounts.Skip(1)), pair => Assert.True(pair.Second >= pair.First));
        Assert.All(Enumerable.Range(0, 101).Where(i => i / 100f > curve.Start + 0.001f), i => Assert.True(amounts[i] > 0));
    }

    [Fact]
    public void TheFirstSignsComeAtFifteenHundredthsThenTheSootAndTheBlowsWithHardUse()
    {
        // A carbine that is only carried has no dents.
        var blows = WearCurve.All[(int)WearCause.Blows];
        Assert.InRange(blows.Amount(0.35f), 0f, 0f);
        Assert.InRange(blows.Amount(0.65f), 0.2f, 0.7f);
        var soot = WearCurve.All[(int)WearCause.PowderGas];
        Assert.InRange(soot.Amount(0.15f), 0.01f, 0.1f);
        Assert.True(WearCurve.All[(int)WearCause.Edges].Amount(0.15f) > 0.2f);
        Assert.All(WearCurve.All.Where(c => c != soot && c != blows), c =>
        {
            Assert.True(c.Start < soot.Start);
            Assert.True(c.Amount(0.15f) > 2 * soot.Amount(0.15f));
            Assert.True(c.Amount(0.35f) > soot.Amount(0.35f));
        });
    }

    [Fact]
    public void AConditionThatIsNoNumberIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => WearCurve.All[0].Amount(float.NaN));
}
